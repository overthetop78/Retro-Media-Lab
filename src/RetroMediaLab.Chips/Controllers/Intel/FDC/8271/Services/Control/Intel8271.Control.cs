using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private uint _sequencerGeneration;
    private Phase _phase;

    private void SetPhase(Phase value)
    {
        if (_phase == value)
            return;

        _phase = value;
        NotifyDriveChanged();
    }
    public bool Active => _phase != Phase.Idle;
}
