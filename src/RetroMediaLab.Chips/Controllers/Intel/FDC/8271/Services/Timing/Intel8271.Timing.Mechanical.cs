using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    /// <summary>Accélère les délais mécaniques ; le transfert non DMA conserve son horloge matérielle.</summary>
    private int _mechanicalSpeedPercent = C.PercentageScale;
    public int MechanicalSpeedPercent
    {
        get => _mechanicalSpeedPercent;
        set { ArgumentOutOfRangeException.ThrowIfNegative(value); _mechanicalSpeedPercent = value; }
    }

    private int MechanicalDelay(int ticks) => MechanicalSpeedPercent == 0 ? 1 :
        Math.Max(1, checked((int)((long)ticks * C.PercentageScale / MechanicalSpeedPercent)));
}
