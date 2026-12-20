namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _nextDmaChannel;
    private bool _dmaCycleStealPriority;

    private int FirstDmaChannel => (_io[0x1b3] & 8) != 0 || _dmaCycleStealPriority ? _nextDmaChannel : 0;

    private bool _inDma;

    private bool DmaReady()
    {
        if (!UseDmaTiming) return false;
        if ((_io[0x91] & 0x10) != 0 || (_io[0x1b3] & 7) != 1) return false;
        return ((_io[0x18f] & 3) == 1 && !ForbiddenDmaChannel(0) && ((_io[0x18e] & 2) != 0 || RequestedDma(0)))
            || ((_io[0x19f] & 3) == 1 && !ForbiddenDmaChannel(1) && ((_io[0x19e] & 2) != 0 || RequestedDma(1)));
    }
}
