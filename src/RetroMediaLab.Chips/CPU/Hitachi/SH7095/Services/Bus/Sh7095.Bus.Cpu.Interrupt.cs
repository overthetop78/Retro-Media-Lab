namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public readonly partial struct CpuBus
    {
        public void AcknowledgeInterrupt(int level, int vector)
        {
            // On-chip interrupt flags are level-sensitive and cleared by software.
            // Only the external interrupt controller owns an external acknowledge.
            if (level == owner._externalLevel && vector == owner._externalVector)
                owner._external.AcknowledgeInterrupt(level, vector);
        }
    }
}
