using RetroMediaLab.Chips.Controllers.Sega.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.YGR;


public sealed partial class Ygr{

    public bool DreqAsserted()
    {
        if (FifoEmpty() && (_transferControl & 5) == 5)
            return false;
        else if (FifoFull())
            return false;
        else
            return ((_transferControl >> 2) & 1) != 0;
    }

    public bool CheckABusWait(uint address, int size)
    {
        if ((address & 0x7FFF) <= 0xFFF && (address & 0x3F) <= 2)
        {
            if (size == 1 && _fifoCount != 0)
                return false;
            else if (size == 2 && _fifoCount >= 2)
                return false;
            else
                return ((_transferControl >> 2) & 1) != 0;
        }

        return false;
    }
}
