namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void AdvanceTimer(int elapsedCycles)
    {
        unchecked
        {
            if ((Timer != 0))
            {
                Timer -= elapsedCycles;
                if ((Timer <= 0))
                {
                    Timer += ((unchecked((int)(_registers[((48 >> 1))].Low)) + 1) * (384 * 4));
                    if (((unchecked((int)(_registers[((50 >> 1))].Low)) & 8) != 0))
                    {
                        PendingInterrupts |= unchecked((byte)((1 << 3)));
                        UpdateSubIrq(unchecked((uint)(((unchecked((int)(PendingInterrupts)) & unchecked((int)(_registers[((50 >> 1))].Low))) >> 1))));
                    }
                }
            }
        }
    }
}
