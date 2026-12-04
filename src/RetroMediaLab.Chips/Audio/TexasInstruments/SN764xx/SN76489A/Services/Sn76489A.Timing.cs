
namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Périodes d'entrée avant le prochain front interne ou la fin du transfert en cours.</summary>
    public int ClocksUntilNextEvent
    {
        get
        {
            var divided = Sn76489AConstants.ClockDivider - _divider;
            return _transferClocks > 0 && _transferClocks < divided ? _transferClocks : divided;
        }
    }

    // Internal only: the BBC public deadline still observes every /16 edge.
    private int ClocksUntilGeneratorEvent
    {
        get
        {
            int steps = 1;
            if (!_chipSelected || !_writeEnabled)
                steps = Math.Max(1, Math.Min(Math.Min(_counts[0], _counts[1]), Math.Min(_counts[2], _counts[3])));
            int clocks = steps * Sn76489AConstants.ClockDivider - _divider;
            return _transferClocks > 0 ? Math.Min(clocks, _transferClocks) : clocks;
        }
    }

    /// <summary>Avance d'une période d'entrée ; les compteurs internes travaillent après division par seize.</summary>
    public void Tick()
    {
        if (_publishing) throw new InvalidOperationException("Cannot clock the PSG from an output callback.");
        if (!_advancingClockSource) DetachClockSource();
        _inputClockCount = checked(_inputClockCount + 1);
        bool completed = _transferClocks == 1;
        if (_transferClocks != 0)
            --_transferClocks;
        bool divided = ++_divider == Sn76489AConstants.ClockDivider;
        bool outputMayChange = false;
        if (divided) { _divider = 0; outputMayChange = ClockDivided(); }
        if (completed) ResolveReady();
        if (outputMayChange) UpdateOutput();
        if (completed) { PublishReady(); PublishReadyDeadline(); }
    }

    /// <summary>Avance des périodes complètes sans entrée intermédiaire ; chaque front interne garde son ordre.</summary>
    public void AdvanceClocks(int clocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(clocks);
        if (_publishing && clocks != 0) throw new InvalidOperationException("Cannot clock the PSG from an output callback.");
        if (!_advancingClockSource && clocks != 0) DetachClockSource();
        _ = checked(_inputClockCount + clocks);
        if (clocks > Sn76489AConstants.ClockDivider)
        {
            AdvanceStableClocks(clocks);
            return;
        }
        while (clocks > 0)
        {
            int distance = Math.Min(clocks, Sn76489AConstants.ClockDivider - _divider);
            if (_transferClocks > 0) distance = Math.Min(distance, _transferClocks);
            bool completed = _transferClocks > 0 && distance == _transferClocks;
            _inputClockCount += distance;
            if (_transferClocks > 0) _transferClocks -= distance;
            clocks -= distance;
            _divider += distance;
            bool divided = _divider == Sn76489AConstants.ClockDivider;
            bool outputMayChange = false;
            if (divided) { _divider = 0; outputMayChange = ClockDivided(); }
            if (completed) ResolveReady();
            if (outputMayChange) UpdateOutput();
            if (completed) { PublishReady(); PublishReadyDeadline(); }
        }
    }

    private void AdvanceStableClocks(int clocks)
    {
        while (clocks > 0)
        {
            int distance = Math.Min(clocks, clocks > Sn76489AConstants.ClockDivider
                ? ClocksUntilGeneratorEvent : Sn76489AConstants.ClockDivider - _divider);
            if (_transferClocks > 0) distance = Math.Min(distance, _transferClocks);
            bool completed = _transferClocks > 0 && distance == _transferClocks;
            _inputClockCount += distance;
            if (_transferClocks > 0) _transferClocks -= distance;
            clocks -= distance;
            _divider += distance;
            bool divided = _divider >= Sn76489AConstants.ClockDivider;
            bool outputMayChange = false;
            if (divided)
            {
                if (_divider >= 2 * Sn76489AConstants.ClockDivider)
                {
                    int skipped = _divider / Sn76489AConstants.ClockDivider - 1;
                    _divider %= Sn76489AConstants.ClockDivider;
                    for (int channel = 0; channel < Sn76489AConstants.ChannelCount; channel++)
                        _counts[channel] -= skipped;
                }
                else _divider -= Sn76489AConstants.ClockDivider;
                outputMayChange = ClockDivided();
            }
            if (completed) ResolveReady();
            if (outputMayChange) UpdateOutput();
            if (completed) { PublishReady(); PublishReadyDeadline(); }
        }
    }

    private bool ClockDivided()
    {
        --_counts[0];
        --_counts[1];
        --_counts[2];
        bool changed = _counts[0] <= 0 || _counts[1] <= 0 || _counts[2] <= 0;
        if (changed) ClockTones();
        if (--_counts[Sn76489AConstants.NoiseChannel] <= 0)
            changed |= ClockNoise();
        if (_chipSelected && _writeEnabled)
        {
            ApplyData(_busData);
            changed = true;
        }
        return changed;
    }

}
