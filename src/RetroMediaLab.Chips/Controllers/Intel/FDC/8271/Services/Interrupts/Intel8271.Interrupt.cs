using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private byte _status;
    public bool Nmi => (_status & Intel8271Constants.Interrupt) != 0;
    public Action<bool>? NmiChanged { get; set; }

    private void SetStatus(byte value)
    {
        bool changed =
            ((_status ^ value) & Intel8271Constants.Interrupt) != 0;

        _status = value;

        if (changed)
            NotifyInterruptChanged();
    }
}
