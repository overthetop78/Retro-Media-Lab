using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void SetFeatures()
    {
        switch (Current.Features)
        {
            case C.EnableEightBit: Current.EightBit = true; break;
            case C.DisableEightBit: Current.EightBit = false; break;
            case C.PreserveSettings: Current.PreserveSettings = true; break;
            case C.RevertSettings: Current.PreserveSettings = false; break;
            default: Finish(C.AbortError); return;
        }
        Finish();
    }
}
