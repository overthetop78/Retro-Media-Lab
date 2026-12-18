using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private void Jump(J.Value logical)
        {
            SetPc(logical);
            Call(N.Helper.SetExecutionPc, logical);
        }
        private void ExceptionBody(int vector)
        {
            Store(N.Word.ExecutionCycles,
                Sub(Cycles, U(checked((uint)ExceptionCycles[vector]))));
            PreIo();
            PushLong(Sub(Pc, Load(N.Word.FetchBias)));
            PushWord(ReadStatusBits());
            Store(N.Word.Supervisor, U(Supervisor));
            Jump(ReadMemory(U(checked((uint)(vector * sizeof(uint)))), C.LongBits));
        }
        private void PrivilegeViolation(bool postBefore)
        {
            SwapStacks();
            if (postBefore) PostIo();
            ExceptionBody(PrivilegeViolationException);
        }
        private void ExceptionWithStackSelection(int vector)
        {
            _b.BeginIf(Equal(Load(N.Word.Supervisor), 0));
            SwapStacks();
            _b.EndIf();
            ExceptionBody(vector);
        }
    }
}
