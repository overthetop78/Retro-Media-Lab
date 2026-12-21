using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using AddressMode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using BusPhase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private void CompileDirectModify(CapturedInstruction instruction)
            {
                Dynarec.Value low = DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                Dynarec.Value pointer = low, baseAddress, address;
                uint cycles;
                switch (_mode)
                {
                    case AddressMode.ZeroPage:
                    case AddressMode.ZeroPageX:
                        if (_mode == AddressMode.ZeroPageX)
                        {
                            DirectByte(pointer);
                            pointer = Byte(Add(pointer, Load(Cpu6502CompilationConstants.Word.X)));
                        }
                        baseAddress = address = pointer;
                        cycles = _mode == AddressMode.ZeroPage
                            ? Cpu6502CompilationConstants.ZeroPageModifyCycles
                            : Cpu6502CompilationConstants.ZeroIndexedModifyCycles;
                        break;
                    case AddressMode.Absolute:
                    case AddressMode.AbsoluteX:
                        baseAddress = Pair(low, DirectByte(Const(unchecked((ushort)(instruction.Address + 2)))));
                        address = _mode == AddressMode.Absolute ? baseAddress
                            : Word(Add(baseAddress, Load(Cpu6502CompilationConstants.Word.X)));
                        if (_mode == AddressMode.AbsoluteX)
                            DirectByte(Or(And(baseAddress, Cpu6502Constants.PageMask), Byte(address)));
                        cycles = _mode == AddressMode.Absolute
                            ? Cpu6502CompilationConstants.AbsoluteModifyCycles
                            : Cpu6502CompilationConstants.AbsoluteIndexedModifyCycles;
                        break;
                    default:
                        throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                }
                Dynarec.Value original = DirectByte(address);
                Dynarec.Value originalFlags = Load(Cpu6502CompilationConstants.Word.P);
                Dynarec.Value modified = ModifyValue(original);
                Dynarec.Value middleFlags = Load(Cpu6502CompilationConstants.Word.P);
                ModifiedOperation(modified);
                Dynarec.Value finalFlags = Or(Load(Cpu6502CompilationConstants.Word.P), Const(Unused));
                Store(Cpu6502CompilationConstants.Word.P, finalFlags);
                Store(Cpu6502CompilationConstants.Word.FlagsBefore, originalFlags);
                Store(Cpu6502CompilationConstants.Word.InstructionAddress, Const(instruction.Address));
                Store(Cpu6502CompilationConstants.Word.Pc, Const(instruction.Next));
                Store(Cpu6502CompilationConstants.Word.Low, low);
                Store(Cpu6502CompilationConstants.Word.Pointer, pointer);
                Store(Cpu6502CompilationConstants.Word.Base, baseAddress);
                Store(Cpu6502CompilationConstants.Word.Address, address);
                Store(Cpu6502CompilationConstants.Word.Data, original);
                Store(Cpu6502CompilationConstants.Word.Operation, Const((uint)_operation));
                Store(Cpu6502CompilationConstants.Word.AddressMode, Const((uint)_mode));
                Store(Cpu6502CompilationConstants.Word.RepeatedCycles, Const(0));
                Store(Cpu6502CompilationConstants.Word.Phase, Const((uint)BusPhase.RmwOriginal));
                Store(Cpu6502CompilationConstants.Word.HardwareInterrupt, Const(0));
                Store(Cpu6502CompilationConstants.Word.OpcodeHeld, Const(0));
                Store(Cpu6502CompilationConstants.Word.HeldSync, Const(0));
                Store(Cpu6502CompilationConstants.Word.Advanced, Const(1));
                StoreState(Cpu6502CompilationConstants.Offset(Cpu6502CompilationConstants.Word.P), originalFlags);
                Dynarec.Value status = CallService(Cpu6502CompilationConstants.CommitModifyHelper,
                    Dynarec.DataType.I32, [address, original, modified, Const(cycles), middleFlags, finalFlags]);
                _completedCycles += cycles;
                Guard(NonZero(And(status, Cpu6502CompilationConstants.ReadBudgetReached)),
                    Destination(), Dynarec.ExitReason.Stop, _completedCycles);
                Guard(NonZero(And(status, Cpu6502CompilationConstants.ReadInterruptPending)),
                    Destination(), Dynarec.ExitReason.Interrupt, _completedCycles);
                Guard(NonZero(And(status, Cpu6502CompilationConstants.ReadCapabilityChanged)),
                    Destination(), Dynarec.ExitReason.None, _completedCycles);
                EmittedInstructions++;
            }
        }
    }
}
