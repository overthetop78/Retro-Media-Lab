namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _peripheralTicks, _nextPeripheralEvent;

    public ulong Ticks { get; private set; }

    public void AdvanceCycles(int cycles)
    {
        uint remaining = (uint)cycles, generation = _signalGeneration;
        while (_nextPeripheralEvent <= Ticks + remaining)
        {
            int step = checked((int)(_nextPeripheralEvent - Ticks));
            Ticks += (uint)step; remaining -= (uint)step;
            SynchronizePeripherals();
            if (generation != _signalGeneration) return;
            _external.AdvanceCycles(step);
            if (generation != _signalGeneration) return;
        }
        Ticks += remaining;
        if (remaining != 0 || cycles == 0) _external.AdvanceCycles((int)remaining);
    }
}
