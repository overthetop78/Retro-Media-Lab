using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void Reset()
    {
        Array.Clear(Registers);
        "GAPSPCI_BRIDGE_2\0"u8.CopyTo(Registers);
        "SEGA"u8.CopyTo(Registers.AsSpan(ManufacturerOffset));
        _dmaOffset = 0;
        _interruptPending = false;
        SetInterrupt();
    }

}
