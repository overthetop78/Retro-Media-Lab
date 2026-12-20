using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    /// <summary>Accélère les délais mécaniques ; le transfert non DMA conserve son horloge matérielle.</summary>
    private int _mechanicalSpeedPercent = Intel8271Constants.PercentageScale;
    public int MechanicalSpeedPercent
    {
        get => _mechanicalSpeedPercent;
        set { ArgumentOutOfRangeException.ThrowIfNegative(value); _mechanicalSpeedPercent = value; }
    }

    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions
            .AggressiveInlining)]
    private int MechanicalDelay(int ticks)
    {
        int speed = _mechanicalSpeedPercent;

        if (speed == Intel8271Constants.PercentageScale)
            return Math.Max(1, ticks);

        if (speed == 0)
            return 1;

        return Math.Max(1, checked((int)(
            (long)ticks * Intel8271Constants.PercentageScale / speed)));
    }

}
