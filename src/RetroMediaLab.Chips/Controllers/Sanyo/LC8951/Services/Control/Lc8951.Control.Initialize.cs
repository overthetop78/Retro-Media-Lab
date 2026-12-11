using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private void cdc_init()
    {
        unchecked
        {
            ClearState();
            if (((unchecked((int)(hardware_type)) == 2) || (unchecked((int)(hardware_type)) == 3)))
            {
                cdc.ar_mask = unchecked((byte)(31));
            }
            else
            {
                cdc.ar_mask = unchecked((byte)(15));
            }
        }
    }
}
