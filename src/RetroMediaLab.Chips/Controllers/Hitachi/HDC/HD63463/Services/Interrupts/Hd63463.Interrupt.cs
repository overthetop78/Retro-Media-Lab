using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool _irq;

    private byte _interruptMode;

    public bool Irq => _irq;

    public Action<bool>? InterruptChanged { get; set; }

    private void UpdateInterrupt()
    {
        var value = (_status & ~_interruptMode & Hd63463Constants.InterruptMask) != 0;
        if (_irq == value) return;
        _irq = value;
        InterruptChanged?.Invoke(value);
    }
}
