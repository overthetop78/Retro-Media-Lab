using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private void Jump(Dynarec.Value logical)
        {
            SetPc(logical);
            Call(C68kConstants.Helper.SetExecutionPc, logical);
        }
        private void ExceptionBody(int vector)
        {
            Store(C68kConstants.Word.ExecutionCycles,
                Sub(Cycles, U(checked((uint)ExceptionCycles[vector]))));
            PreIo();
            PushLong(Sub(Pc, Load(C68kConstants.Word.FetchBias)));
            PushWord(ReadStatusBits());
            Store(C68kConstants.Word.Supervisor, U(Supervisor));
            Jump(ReadMemory(U(checked((uint)(vector * sizeof(uint)))), M68000Constants.LongBits));
        }
        private void PrivilegeViolation(bool postBefore)
        {
            SwapStacks();
            if (postBefore) PostIo();
            ExceptionBody(PrivilegeViolationException);
        }
        private void ExceptionWithStackSelection(int vector)
        {
            BeginIf(Equal(Load(C68kConstants.Word.Supervisor), 0));
            SwapStacks();
            EndIf();
            ExceptionBody(vector);
        }
    }
}
