using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _dmaBudget;

    private int _nextDmaChannel;

    private int FirstDmaChannel => (_io[0x1b3] & 8) != 0 ? _nextDmaChannel : 0;

    private bool _inDma;

    private bool DmaReady()
    {
        if ((_io[0x1b3] & 7) != 1) return false;
        for (int channel = 0; channel < C.DmaChannelCount; channel++)
        {
            uint control = Io32(0x18c + channel * 16);
            if ((control & 3) == 1 && ((control & 0x200) != 0 || _dreq[channel])) return true;
        }
        return false;
    }
}
