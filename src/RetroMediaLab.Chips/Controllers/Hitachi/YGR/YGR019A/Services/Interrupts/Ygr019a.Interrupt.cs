namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public void CdIrq(byte flags)
    {
        _cdIrqFlags |= flags;

        if ((_cdIrqFlags & _hirqMask) != 0)
            requestCdInterrupt();
    }
}
