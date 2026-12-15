using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;
public sealed partial class Ygr
{
    public bool DreqAsserted()
    {
        int control = _transferControl;
        if ((control & 4) == 0 || _fifoCount >= FifoSize)
            return false;
        return (control & 1) == 0 || _fifoCount != 0;
    }

    public bool CheckABusWait(uint address, int size)
    {
        if ((address & 0x7FFF) > 0xFFF || (address & 0x3F) > 2)
            return false;
        if ((_transferControl & 4) == 0)
            return false;
        return size switch
        {
            1 => _fifoCount == 0,
            2 => _fifoCount < 2,
            _ => true
        };
    }
}
