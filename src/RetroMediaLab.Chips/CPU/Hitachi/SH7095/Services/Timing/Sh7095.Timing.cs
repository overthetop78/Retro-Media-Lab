namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _peripheralTicks, _nextPeripheralEvent;

    public ulong Ticks { get; private set; }

    public void AdvanceCycles(int cycles)
    {
        if (cycles < 0) throw new ArgumentOutOfRangeException(nameof(cycles));
        uint remaining = (uint)cycles, generation = _signalGeneration;
        while (_nextPeripheralEvent <= Ticks + remaining)
        {
            int step = _nextPeripheralEvent <= Ticks ? 0 : checked((int)(_nextPeripheralEvent - Ticks));
            Ticks += (uint)step; _elapsedClocks += (uint)step; remaining -= (uint)step;
            SynchronizePeripherals();
            if (generation != _signalGeneration)
            {
                if (_watchdogResetGeneration != _signalGeneration) return;
                generation = _signalGeneration;
            }
            if (step == 0 && _nextPeripheralEvent <= Ticks)
                throw new InvalidOperationException("The peripheral event did not advance its deadline.");
            _external.AdvanceCycles(step);
            if (generation != _signalGeneration)
            {
                if (_watchdogResetGeneration != _signalGeneration) return;
                generation = _signalGeneration;
            }
        }
        Ticks += remaining; _elapsedClocks += remaining;
        if (remaining != 0 || cycles == 0) _external.AdvanceCycles((int)remaining);
    }
}
