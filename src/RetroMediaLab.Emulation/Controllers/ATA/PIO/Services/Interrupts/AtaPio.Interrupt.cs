using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public bool Irq => _irq;

    public Action<bool>? InterruptChanged { get; set; }

    private void UpdateInterrupt()
    {
        var irq = (_control & (C.DisableInterrupt | C.SoftwareReset)) == 0
            && _disk(_unit) is not null && Current.Interrupt;
        if (irq == _irq) return;
        _irq = irq;
        InterruptChanged?.Invoke(irq);
    }
}
