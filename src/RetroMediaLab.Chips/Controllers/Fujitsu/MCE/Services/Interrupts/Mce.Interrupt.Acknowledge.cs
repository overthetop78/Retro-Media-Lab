namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public int AcknowledgeInterrupt(int level)
    {
        unchecked
        {
            PendingInterrupts &= unchecked((byte)((~(1 << level))));
            if ((level == 2))
            {
                _registers[(0)].High &= unchecked((byte)((~1)));
            }

            UpdateSubIrq(unchecked((uint)(((unchecked((int)(PendingInterrupts)) & unchecked((int)(_registers[((50 >> 1))].Low))) >> 1))));
            return unchecked((int)(4294967295u));
        }
    }
}
