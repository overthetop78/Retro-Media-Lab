using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public readonly partial struct CpuBus : ISh2InstructionObserver
    {
        public bool InstructionObservationEnabled => owner.UbcEnabled;
        public void BeforeInstruction(uint pc) => owner.ObserveUbcCycle(pc, 0, 2, false, instruction: true);
        public void AfterInstruction(uint instructionPc, uint nextPc)
        {
            if (owner._ubcAfterInstruction == 0) return;
            owner._ubcAfterInstruction = 0;
            owner._ubcPending = true;
            owner.UpdateInterrupt();
        }
    }
}
