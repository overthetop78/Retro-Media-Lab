using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Contracts;

namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;

public sealed partial class Sn74S163
{
    /// <summary>Capture the rising edge without publishing connected outputs.</summary>
    /// <remarks>The board guarantees CLK low and no pending capture. It captures
    /// every receiver of a shared edge before publishing any receiver.</remarks>
    public void CaptureRisingEdge() => CaptureRisingClock();

    /// <summary>Resolve the captured edge and publish changed output pins.</summary>
    public void PublishClockEdge() => ResolveClock();

    /// <summary>Deliver the falling edge after resolving the rising edge.</summary>
    public void ReceiveFallingEdge() => ReceiveFallingClock();

    /// <summary>Resolve a represented interval ending at its last rising edge.</summary>
    /// <remarks>The board guarantees CLK low and no pending capture, bounds the
    /// interval before each unrepresented observation or input change, and supplies
    /// the waveform origin in this counter's input clock coordinates. Intermediate
    /// callbacks are not replayed. The result contains Q0..Q3 and RCO in bit 4;
    /// the board publishes the network after all receivers reach the same edge.</remarks>
    public byte AdvanceRepresentedClockPeriods(
        int periods, Sn74S163PeriodicInputPattern inputs, long originClock)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        return ResolveRepresentedClockPeriods(periods, inputs.Table, originClock);
    }

    /// <summary>Resolve a long represented interval with the same pin contract.</summary>
    /// <remarks>Only the final period uses the bounded capture table; the existing
    /// long-range calculation retains the complete elapsed clock count.</remarks>
    public byte AdvanceRepresentedClockRange(
        long periods, Sn74S163PeriodicInputPattern inputs, long originClock)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        return ResolveRepresentedClockRange(periods, inputs.Table, originClock);
    }
}
