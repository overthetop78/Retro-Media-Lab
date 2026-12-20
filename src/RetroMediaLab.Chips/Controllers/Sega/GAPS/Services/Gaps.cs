namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps : IGaps
{
    private IGapsPciBus? _device;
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

    public void Attach(IGapsPciBus? bus) => _device = bus;

}
