using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps : IGaps
{
    private IRtl8139? _device;
    private readonly Action _resetDevice;
    private readonly Action<bool> _setInterrupt;
    private readonly byte[] Ram = new byte[GapsRamSize];
    private readonly byte[] Registers = new byte[GapsBridgeSize];
    private uint _dmaOffset;
    private bool _interruptPending;

    public Gaps(Action resetDevice, Action<bool> setInterrupt)
    {
        _resetDevice = resetDevice;
        _setInterrupt = setInterrupt;
    }

    public void Attach(IRtl8139? device) => _device = device;

}
