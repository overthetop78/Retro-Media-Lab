namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    internal readonly partial struct CpuBus
    {
        public int ResolveInterruptVector(int level, int vector)
        {
            int resolved = owner.ResolveInterruptVector(level, vector);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return resolved;
        }

        public void AcknowledgeInterrupt(int level, int vector)
        {
            if (level == 16 && vector == 11 && owner._nmiPending)
            {
                owner._nmiPending = false;
                owner.UpdateInterrupt();
                return;
            }
            if (level == 15 && vector == 12 && owner._ubcPending && !owner._resolvedExternalInterrupt)
            {
                owner._ubcPending = false;
                owner.UpdateInterrupt();
                return;
            }
            // On-chip interrupt flags are level-sensitive and cleared by software.
            // Only the external interrupt controller owns an external acknowledge.
            if (owner._resolvedExternalInterrupt)
            {
                owner._resolvedExternalInterrupt = false;
                owner._external.AcknowledgeInterrupt(level, vector);
                if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            }
        }
    }
}
