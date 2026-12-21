using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using AddressMode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Operation = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using BusPhase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private void CompileDirectStore(CapturedInstruction instruction)
            {
                Dynarec.Value low = DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                Dynarec.Value pointer = low, baseAddress, address;
                uint cycles;
                switch (_mode)
                {
                    case AddressMode.ZeroPage:
                    case AddressMode.ZeroPageX:
                    case AddressMode.ZeroPageY:
                        if (_mode != AddressMode.ZeroPage)
                        {
                            DirectByte(pointer);
                            pointer = Byte(Add(pointer, Index()));
                        }
                        baseAddress = address = pointer;
                        cycles = _mode == AddressMode.ZeroPage
                            ? Cpu6502CompilationConstants.ZeroPageStoreCycles
                            : Cpu6502CompilationConstants.ZeroIndexedStoreCycles;
                        break;
                    case AddressMode.Absolute:
                    case AddressMode.AbsoluteX:
                    case AddressMode.AbsoluteY:
                        baseAddress = Pair(low, DirectByte(Const(unchecked((ushort)(instruction.Address + 2)))));
                        address = _mode == AddressMode.Absolute ? baseAddress : Word(Add(baseAddress, Index()));
                        cycles = _mode == AddressMode.Absolute
                            ? Cpu6502CompilationConstants.AbsoluteStoreCycles
                            : Cpu6502CompilationConstants.AbsoluteIndexedStoreCycles;
                        break;
                    case AddressMode.IndexedIndirect:
                    case AddressMode.IndirectIndexed:
                        if (_mode == AddressMode.IndexedIndirect)
                        {
                            DirectByte(pointer);
                            pointer = Byte(Add(pointer, Load(Cpu6502CompilationConstants.Word.X)));
                        }
                        low = DirectByte(pointer);
                        baseAddress = Pair(low, DirectByte(Byte(Add(pointer, Const(1)))));
                        address = _mode == AddressMode.IndexedIndirect
                            ? baseAddress : Word(Add(baseAddress, Load(Cpu6502CompilationConstants.Word.Y)));
                        cycles = Cpu6502CompilationConstants.IndirectStoreCycles;
                        break;
                    default:
                        throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                }
                if (_mode is AddressMode.AbsoluteX or AddressMode.AbsoluteY or AddressMode.IndirectIndexed)
                    DirectByte(Or(And(baseAddress, Cpu6502Constants.PageMask), Byte(address)));

                Dynarec.Value value = _operation switch
                {
                    Operation.Sta => Load(Cpu6502CompilationConstants.Word.A),
                    Operation.Stx => Load(Cpu6502CompilationConstants.Word.X),
                    Operation.Sty => Load(Cpu6502CompilationConstants.Word.Y),
                    _ => throw new InvalidOperationException(Cpu6502CompilationConstants.StateError)
                };
                Dynarec.Value flags = Load(Cpu6502CompilationConstants.Word.P);
                Store(Cpu6502CompilationConstants.Word.FlagsBefore, flags);
                Store(Cpu6502CompilationConstants.Word.InstructionAddress, Const(instruction.Address));
                Store(Cpu6502CompilationConstants.Word.Pc, Const(instruction.Next));
                Store(Cpu6502CompilationConstants.Word.Low, low);
                Store(Cpu6502CompilationConstants.Word.Pointer, pointer);
                Store(Cpu6502CompilationConstants.Word.Base, baseAddress);
                Store(Cpu6502CompilationConstants.Word.Address, address);
                Store(Cpu6502CompilationConstants.Word.Data, value);
                Store(Cpu6502CompilationConstants.Word.P, Or(flags, Const(Unused)));
                Store(Cpu6502CompilationConstants.Word.Operation, Const((uint)_operation));
                Store(Cpu6502CompilationConstants.Word.AddressMode, Const((uint)_mode));
                Store(Cpu6502CompilationConstants.Word.RepeatedCycles, Const(0));
                Store(Cpu6502CompilationConstants.Word.Phase, Const((uint)BusPhase.Data));
                Store(Cpu6502CompilationConstants.Word.HardwareInterrupt, Const(0));
                Store(Cpu6502CompilationConstants.Word.OpcodeHeld, Const(0));
                Store(Cpu6502CompilationConstants.Word.HeldSync, Const(0));
                Store(Cpu6502CompilationConstants.Word.Advanced, Const(1));
                Dynarec.Value status = CallService(Cpu6502CompilationConstants.CommitStoreHelper,
                    Dynarec.DataType.I32, [address, value, Const(cycles)]);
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
