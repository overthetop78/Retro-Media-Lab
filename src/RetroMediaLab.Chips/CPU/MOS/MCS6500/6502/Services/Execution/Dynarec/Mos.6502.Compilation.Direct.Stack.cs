using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Operation = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using BusPhase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private void CompileDirectStack(CapturedInstruction instruction)
            {
                bool call = _operation == Operation.Jsr;
                Dynarec.Value low = DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                Dynarec.Value stack = Load(Cpu6502CompilationConstants.Word.S);
                Dynarec.Value address = Or(Const(Cpu6502Constants.StackBase), stack);
                Dynarec.Value nextStack = Byte(Subtract(stack, Const(call ? 2u : 1u)));
                Dynarec.Value flags = Load(Cpu6502CompilationConstants.Word.P);
                ushort returnPc = call ? unchecked((ushort)(instruction.Address + 2)) : instruction.Next;
                Dynarec.Value value = call ? Const(returnPc)
                    : _operation == Operation.Pha ? Load(Cpu6502CompilationConstants.Word.A)
                    : Or(flags, Const(Break | Unused));
                Store(Cpu6502CompilationConstants.Word.FlagsBefore, flags);
                Store(Cpu6502CompilationConstants.Word.InstructionAddress, Const(instruction.Address));
                Store(Cpu6502CompilationConstants.Word.Pc, Const(returnPc));
                if (call) Store(Cpu6502CompilationConstants.Word.Low, low);
                Store(Cpu6502CompilationConstants.Word.P, Or(flags, Const(Unused)));
                Store(Cpu6502CompilationConstants.Word.Operation, Const((uint)_operation));
                Store(Cpu6502CompilationConstants.Word.AddressMode, Const((uint)_mode));
                Store(Cpu6502CompilationConstants.Word.RepeatedCycles, Const(0));
                Store(Cpu6502CompilationConstants.Word.Phase, Const((uint)(call ? BusPhase.JsrDummy : BusPhase.StackPush)));
                Store(Cpu6502CompilationConstants.Word.HardwareInterrupt, Const(0));
                Store(Cpu6502CompilationConstants.Word.OpcodeHeld, Const(0));
                Store(Cpu6502CompilationConstants.Word.HeldSync, Const(0));
                Store(Cpu6502CompilationConstants.Word.Advanced, Const(1));
                Dynarec.Value status = CallService(Cpu6502CompilationConstants.CommitStackHelper,
                    Dynarec.DataType.I32, [address, value, nextStack, low, Const(call ? 1u : 0u)]);
                Store(Cpu6502CompilationConstants.Word.S, nextStack);
                _completedCycles += call ? Cpu6502CompilationConstants.CallCycles : Cpu6502CompilationConstants.PushCycles;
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
