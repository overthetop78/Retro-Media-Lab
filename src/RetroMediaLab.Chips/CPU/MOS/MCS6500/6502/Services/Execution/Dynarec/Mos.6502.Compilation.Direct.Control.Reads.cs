using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Operation = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using AddressMode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private void CompileDirectControlRead(CapturedInstruction instruction)
            {
                Dynarec.Value previousFlags = Load(Cpu6502CompilationConstants.Word.P);
                Dynarec.Value target = Const(instruction.Next);
                Dynarec.Value low = Dynarec.Value.None, pointer = Dynarec.Value.None;
                Dynarec.Value baseAddress = Dynarec.Value.None, address = Dynarec.Value.None;
                Dynarec.Value stack = Load(Cpu6502CompilationConstants.Word.S);
                Dynarec.Value restoredFlags = Dynarec.Value.None, accumulator = Dynarec.Value.None;
                uint cycles;
                if (_operation == Operation.Jmp)
                {
                    low = DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                    pointer = low;
                    Dynarec.Value high = DirectByte(Const(unchecked((ushort)(instruction.Address + 2))));
                    baseAddress = target = Pair(low, high);
                    cycles = Cpu6502CompilationConstants.AbsoluteJumpCycles;
                    if (_mode == AddressMode.Indirect)
                    {
                        low = DirectByte(baseAddress);
                        high = DirectByte(Or(And(baseAddress, Cpu6502Constants.PageMask),
                            Byte(Add(baseAddress, Const(1)))));
                        target = Pair(low, high);
                        cycles = Cpu6502CompilationConstants.IndirectJumpCycles;
                    }
                }
                else
                {
                    DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                    DirectByte(Or(Const(Cpu6502Constants.StackBase), stack));
                    stack = Byte(Add(stack, Const(1)));
                    Dynarec.Value value = DirectByte(Or(Const(Cpu6502Constants.StackBase), stack));
                    cycles = Cpu6502CompilationConstants.PullCycles;
                    if (_operation == Operation.Pla) accumulator = value;
                    else if (_operation == Operation.Plp)
                        restoredFlags = Or(And(value, unchecked((uint)~Break)), Const(Unused));
                    else
                    {
                        if (_operation == Operation.Rti)
                        {
                            restoredFlags = Or(And(value, unchecked((uint)~Break)), Const(Unused));
                            stack = Byte(Add(stack, Const(1)));
                            value = DirectByte(Or(Const(Cpu6502Constants.StackBase), stack));
                        }
                        low = value;
                        stack = Byte(Add(stack, Const(1)));
                        Dynarec.Value high = DirectByte(Or(Const(Cpu6502Constants.StackBase), stack));
                        address = target = Pair(low, high);
                        if (_operation == Operation.Rts)
                        {
                            DirectByte(address);
                            target = Word(Add(address, Const(1)));
                        }
                        cycles = Cpu6502CompilationConstants.ReturnCycles;
                    }
                }

                // Every potentially faulting read precedes all guest state changes.
                Store(Cpu6502CompilationConstants.Word.FlagsBefore, previousFlags);
                Store(Cpu6502CompilationConstants.Word.InstructionAddress, Const(instruction.Address));
                Store(Cpu6502CompilationConstants.Word.Pc, target);
                if (_operation != Operation.Jmp) Store(Cpu6502CompilationConstants.Word.S, stack);
                if (!low.IsNone) Store(Cpu6502CompilationConstants.Word.Low, low);
                if (!pointer.IsNone) Store(Cpu6502CompilationConstants.Word.Pointer, pointer);
                if (!baseAddress.IsNone) Store(Cpu6502CompilationConstants.Word.Base, baseAddress);
                if (!address.IsNone) Store(Cpu6502CompilationConstants.Word.Address, address);
                if (!accumulator.IsNone) Store(Cpu6502CompilationConstants.Word.A, Nz(accumulator));
                if (!restoredFlags.IsNone) Store(Cpu6502CompilationConstants.Word.P, restoredFlags);
                Store(Cpu6502CompilationConstants.Word.Operation, Const((uint)_operation));
                Store(Cpu6502CompilationConstants.Word.AddressMode, Const((uint)_mode));
                Store(Cpu6502CompilationConstants.Word.RepeatedCycles, Const(0));
                Store(Cpu6502CompilationConstants.Word.Phase, Const((uint)Phase.Opcode));
                Store(Cpu6502CompilationConstants.Word.HardwareInterrupt, Const(0));
                Store(Cpu6502CompilationConstants.Word.OpcodeHeld, Const(0));
                Store(Cpu6502CompilationConstants.Word.HeldSync, Const(0));
                Store(Cpu6502CompilationConstants.Word.Advanced, Const(1));
                if (!restoredFlags.IsNone)
                {
                    uint decimalKey = 1u << Cpu6502CompilationConstants.DecimalKeyShift;
                    Store(Cpu6502CompilationConstants.Word.ModeLow,
                        Or(Const((uint)_key.Mode & ~decimalKey), Choose(NonZero(And(restoredFlags, Decimal)),
                            Const(decimalKey), Const(0))));
                }
                Dynarec.Value irqFlags = _operation == Operation.Plp
                    ? previousFlags : Load(Cpu6502CompilationConstants.Word.P);
                Dynarec.Value status = CallService(Cpu6502CompilationConstants.CommitReadCyclesHelper,
                    Dynarec.DataType.I32, [Const(cycles), irqFlags], 0, false);
                _completedCycles += cycles;
                Dynarec.Value precise = NonZero(And(status,
                    Cpu6502CompilationConstants.ReadInterruptPending | Cpu6502CompilationConstants.ReadCapabilityChanged));
                Store(Cpu6502CompilationConstants.Word.VariantLow, Choose(precise,
                    Const((uint)(Cpu6502CompilationConstants.AtomicReadVariant | Cpu6502CompilationConstants.PreciseReadVariant)),
                    Const((uint)Cpu6502CompilationConstants.AtomicReadVariant)));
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
