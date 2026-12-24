using RetroMediaLab.Chips.Logic.Common.Contracts;
using RetroMediaLab.Chips.Logic.Common.Services;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{

    public void ReceiveClockSource(RationalClockSource source)
    {
        if (_publishing || _advancingClockSource)
            throw new InvalidOperationException();
        var input = new RationalClockInput(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(input.NextTime, TimeNanoseconds);
        if (input.NextHigh == _clockHigh)
            throw new ArgumentException(null, nameof(source));
        if (_transferClocks > 0 && !ReadyTarget)
            _ = input.TimeAfterEdges((input.NextHigh ? 0 : 1) + ClockEdgesPerPeriod * (_transferClocks - 1));
        _clockInput = input; _hasClockSource = true;
        PublishReadyDeadline();
    }

    private long? NextReadyEvent
    {
        get
        {
            long? due = _readyDue;
            if (_hasClockSource && _transferClocks > 0 && !ReadyTarget)
            {
                long completion = _clockInput.TimeAfterEdges((_clockInput.NextHigh ? 0 : 1) + ClockEdgesPerPeriod * (_transferClocks - 1));
                if (due is null || completion < due) due = completion;
            }
            return due;
        }
    }

    private void DetachClockSource()
    {
        if (!_hasClockSource) return;
        _hasClockSource = false;
        PublishReadyDeadline();
    }

    private void AdvancePeriodicClockTo(long timeNanoseconds, bool includeTargetEdge)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(timeNanoseconds, TimeNanoseconds);
        if (_publishing || _advancingClockSource)
        {
            if (timeNanoseconds != TimeNanoseconds)
                throw new InvalidOperationException();
            return;
        }
        _advancingClockSource = true;
        try
        {
            while (_hasClockSource && (TimeNanoseconds < timeNanoseconds
                || includeTargetEdge && _clockInput.NextTime == timeNanoseconds))
            {
                int distance = ClocksUntilGeneratorEvent;
                long clockDate = _clockInput.TimeAfterEdges((_clockInput.NextHigh ? 0 : 1) + ClockEdgesPerPeriod * (distance - 1));
                long next = Math.Min(clockDate, timeNanoseconds);
                if (_readyDue is { } ready && ready < next) next = ready;
                // No divider/transfer boundary occurs in this prefix. All
                // input levels and clocks are materialized before observing READY.
                int edges = _clockInput.EdgesBefore(next);
                if (edges != 0)
                {
                    int rising = (edges + (_clockInput.NextHigh ? 1 : 0)) / ClockEdgesPerPeriod;
                    // Validate the component counter before committing its transport cursor.
                    _ = checked(_inputClockCount + rising);
                    _clockInput.Advance(edges);
                    _clockHigh = !_clockInput.NextHigh;
                    AdvanceClocks(rising);
                }
                AdvanceTo(next); // Canonical timed READY resolver; guarded against source recursion.
                if (!_hasClockSource) break;
                if (clockDate == next && (includeTargetEdge || next < timeNanoseconds))
                {
                    _ = checked(_inputClockCount + 1);
                    _clockInput.Advance(1);
                    _clockHigh = true;
                    Tick();
                    if (!_hasClockSource) break;
                }
                // An arbitrary observation may coincide with an input edge
                // before the next divider boundary. Materialize that edge too.
                if (includeTargetEdge && _clockInput.NextTime == next)
                {
                    bool high = _clockInput.NextHigh;
                    if (high) _ = checked(_inputClockCount + 1);
                    _clockInput.Advance(1);
                    _clockHigh = high;
                    if (high) Tick();
                }
                PublishReadyDeadline();
                if (next == timeNanoseconds) break;
            }
            AdvanceTo(timeNanoseconds);
        }
        finally { _advancingClockSource = false; }
    }
}
