using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;


public sealed partial class Ygr{

    public void CdIrq(byte flags)
    {
        _cdIrqFlags |= flags;
        if ((_cdIrqFlags & _hirqMask) != 0)
            sendSh1Interrupt(71, readSh1InterruptPriorityB() & 0xF);
    }
}
