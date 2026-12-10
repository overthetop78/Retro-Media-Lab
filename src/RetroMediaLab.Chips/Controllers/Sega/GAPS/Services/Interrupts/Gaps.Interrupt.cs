using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private void SetInterrupt() => _setInterrupt(_interruptPending && Registers[GapsInterruptEnable] != 0);

    public void SetPciIrq(int level)
    {
        _interruptPending = level != 0;
        SetInterrupt();
    }

}
