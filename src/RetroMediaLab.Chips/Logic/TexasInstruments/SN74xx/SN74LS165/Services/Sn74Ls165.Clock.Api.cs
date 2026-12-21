namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services;

public sealed partial class Sn74Ls165
{
    /// <summary>Stable periods available while retaining the current CLK phase.</summary>
    public long StablePeriodsAtCurrentPhase => StableClockPeriodsAtCurrentPhase;

    /// <summary>Advance stable periods without changing the initial CLK phase.</summary>
    public long AdvanceStablePeriods(long maximumClocks)
        => AdvanceStableClockPeriods(maximumClocks);

    /// <summary>Advance up to eight represented periods and return pre-edge QH
    /// samples, first in bit 7, with their known-bit mask. Inputs must remain
    /// stable; the consumer represents observations instead of replaying callbacks.
    /// CLK ends in its original phase.</summary>
    public void AdvanceSampledPeriods(int periods, out byte values, out byte known)
        => RepresentSampledPeriods(periods, out values, out known);

    /// <summary>Try to represent constant loaded periods and SH/LD pulses.
    /// The caller bounds the interval before any unrepresented input or output
    /// change. A rejected request leaves the state unchanged.</summary>
    public bool TryAdvanceLoadedPeriods(long clocks, long loadPulses)
        => TryAdvanceConstantLoadedPeriods(clocks, loadPulses);
}
