using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    public bool Irq => _irq;
    public bool Drq => _drq;
    public bool Nmi => _irq || _drq;
    public Action<bool>? NmiChanged { get; set; }
    private void SetInterrupts(bool irq, bool drq)
    {
        var previous = _irq || _drq;
        _irq = irq;
        _drq = drq;
        var level = irq || drq;
        if (previous != level) NmiChanged?.Invoke(level);
    }
}
