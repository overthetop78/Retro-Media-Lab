using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private long LbaAddress() => Current.Sector | (long)Current.CylinderLow << C.LbaCylinderLowShift
        | (long)Current.CylinderHigh << C.LbaCylinderHighShift
        | (long)(Current.Head & C.HeadMask) << C.LbaHeadShift;
}
