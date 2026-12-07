using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private bool TryChsAddress(out long block)
    {
        block = 0;
        var head = Current.Head & C.HeadMask;
        if (Current.Heads == 0 || Current.Sectors == 0 || head >= Current.Heads
            || Current.Sector == 0 || Current.Sector > Current.Sectors) return false;
        var cylinder = Current.CylinderLow | Current.CylinderHigh << C.ByteBits;
        block = ((long)cylinder * Current.Heads + head) * Current.Sectors + Current.Sector - 1;
        return true;
    }
}
