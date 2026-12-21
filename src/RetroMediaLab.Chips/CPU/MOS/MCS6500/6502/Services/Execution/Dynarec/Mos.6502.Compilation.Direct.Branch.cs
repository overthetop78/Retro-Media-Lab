using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private void CompileDirectBranch(CapturedInstruction instruction)
            {
                Dynarec.Value displacement = DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                Dynarec.Value taken = BranchTaken();
                Dynarec.Value signed = Binary(Dynarec.IrOp.ShiftArithmetic,
                    ShiftLeft(displacement, Cpu6502CompilationConstants.ByteSignExtendShift),
                    Const((uint)Cpu6502CompilationConstants.ByteSignExtendShift));
                Dynarec.Value target = Word(Add(Const(instruction.Next), signed));
                Dynarec.Value crossing = And(taken, NotBool(Equal(
                    And(target, Cpu6502Constants.PageMask),
                    Const((uint)(instruction.Next & Cpu6502Constants.PageMask)))));

                BeginIf(taken);
                DirectByte(Const(instruction.Next));
                BeginIf(crossing);
                DirectByte(Or(Const((uint)(instruction.Next & Cpu6502Constants.PageMask)), Byte(target)));
                EndIf();
                EndIf();

                Dynarec.Value flags = Load(Cpu6502CompilationConstants.Word.P);
                Store(Cpu6502CompilationConstants.Word.FlagsBefore, flags);
                Store(Cpu6502CompilationConstants.Word.InstructionAddress, Const(instruction.Address));
                Store(Cpu6502CompilationConstants.Word.Low, displacement);
                Store(Cpu6502CompilationConstants.Word.Pointer, displacement);
                Store(Cpu6502CompilationConstants.Word.Base,
                    Choose(taken, Const(instruction.Next), Load(Cpu6502CompilationConstants.Word.Base)));
                Store(Cpu6502CompilationConstants.Word.Pc, Choose(taken, target, Const(instruction.Next)));
                Store(Cpu6502CompilationConstants.Word.P, Or(flags, Const(Unused)));
                Store(Cpu6502CompilationConstants.Word.Operation, Const((uint)_operation));
                Store(Cpu6502CompilationConstants.Word.AddressMode, Const((uint)_mode));
                Store(Cpu6502CompilationConstants.Word.RepeatedCycles, Const(0));
                Store(Cpu6502CompilationConstants.Word.Phase, Const((uint)Phase.Opcode));
                Store(Cpu6502CompilationConstants.Word.HardwareInterrupt, Const(0));
                Store(Cpu6502CompilationConstants.Word.OpcodeHeld, Const(0));
                Store(Cpu6502CompilationConstants.Word.HeldSync, Const(0));
                Store(Cpu6502CompilationConstants.Word.Advanced, Const(1));

                Dynarec.Value cycles = Add(Const(Cpu6502CompilationConstants.ImmediateReadCycles), Add(taken, crossing));
                Dynarec.Value status = CallService(Cpu6502CompilationConstants.CommitReadCyclesHelper,
                    Dynarec.DataType.I32,
                    [cycles, Or(flags, Const(Cpu6502CompilationConstants.BranchTimingFlag))], 0, false);
                _completedCycles += Cpu6502CompilationConstants.ImmediateReadCycles;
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
