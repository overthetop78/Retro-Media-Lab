namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _peripheralTicks, _nextPeripheralEvent;

    public ulong Ticks { get; private set; }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void AdvanceCycles(int cycles)
    {
        if (cycles < 0) throw new ArgumentOutOfRangeException(nameof(cycles));
        if (_inDackSignal || _fallingClockEdge) throw new InvalidOperationException("A DACK signal callback cannot recursively advance the clock.");
        ulong end = Ticks + (uint)cycles;
        if (_nextPeripheralEvent > end && (_dackReleaseAt == 0 || _dackReleaseAt > end || DackChanged is null))
        {
            Ticks = end;
            _elapsedClocks += (uint)cycles;
            _external.AdvanceCycles(cycles);
            return;
        }
        AdvanceCyclesCore(cycles);
    }

    private void AdvanceCyclesCore(int cycles)
    {
        uint remaining = (uint)cycles, generation = _signalGeneration;
        while (_nextPeripheralEvent <= Ticks + remaining || DackChanged is not null && _dackReleaseAt != 0 && _dackReleaseAt <= Ticks + remaining)
        {
            bool batched = _physicalBus is null && _nextPeripheralEvent < _nextNonDmaEvent
                && AdvanceLogicalDmaBatch(ref remaining);
            if (generation != _signalGeneration)
            {
                if (_watchdogResetGeneration != _signalGeneration) return;
                generation = _signalGeneration;
            }
            if (batched) continue;
            if (_nextPeripheralEvent > Ticks + remaining && (DackChanged is null || _dackReleaseAt == 0 || _dackReleaseAt > Ticks + remaining)) break;
            bool falling = DackChanged is not null && _dackReleaseAt != 0 && _dackReleaseAt <= _nextPeripheralEvent;
            ulong deadline = falling ? _dackReleaseAt - 1 : _nextPeripheralEvent;
            int step = deadline <= Ticks ? 0 : checked((int)(deadline - Ticks));
            Ticks += (uint)step; _elapsedClocks += (uint)step; remaining -= (uint)step;
            try
            {
                _fallingClockEdge = falling;
                if (falling)
                {
                    EndDackBeat();
                    if (!_executingCpu && !_inDma && !_processingPhysicalBus && _cpuTransition != CpuTransition.None)
                    {
                        _fallingClockEdge = false; // The reset/restore supersedes this half-clock.
                        CompleteCpuTransition();
                    }
                }
                else SynchronizePeripherals();
                if (generation != _signalGeneration)
                {
                    if (_watchdogResetGeneration != _signalGeneration) return;
                    generation = _signalGeneration;
                }
                if (!falling && step == 0 && _nextPeripheralEvent <= Ticks)
                    throw new InvalidOperationException("The peripheral event did not advance its deadline.");
                if (!falling || step != 0) _external.AdvanceCycles(step);
                if (generation != _signalGeneration)
                {
                    if (_watchdogResetGeneration != _signalGeneration) return;
                    generation = _signalGeneration;
                }
            }
            finally { _fallingClockEdge = false; }
        }
        Ticks += remaining; _elapsedClocks += remaining;
        if (remaining != 0 || cycles == 0) _external.AdvanceCycles((int)remaining);
    }
}
