namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void AcknowledgeInterrupt(int level)
    {
        unchecked
        {
            PendingInterrupts &= (byte)~(1 << level);
            if (level == MainCpuInterruptLevel)
                _registers[ResetRegister].High &= (byte)~MainCpuInterruptRequestMask;

            UpdateSubIrq((uint)((PendingInterrupts & _registers[InterruptMaskRegister].Low) >> InterruptPriorityShift));
        }
    }
}
