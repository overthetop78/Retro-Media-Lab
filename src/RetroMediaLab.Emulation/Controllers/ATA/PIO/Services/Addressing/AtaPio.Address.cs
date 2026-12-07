using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private bool TryAddress(out long block)
    {
        block = 0;
        if (!ValidImage() || _addressWrapped) return false;
        if ((Current.Head & C.LbaMode) != 0)
            block = LbaAddress();
        else if (!TryChsAddress(out block)) return false;
        return block < Capacity;
    }
}
