namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public void CdIrq(byte flags)
    {
        _cdIrqHigh |= (ushort)(flags & CdIrqValidMask);

        if ((_cdIrqHigh & _cdMaskHigh) != 0)
            requestCdInterrupt();
    }

    public void CompleteCdSector()
    {
        CdIrq(CdSectorDetectedFlag);
    }
}
