namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _peripheralTicks, _nextPeripheralEvent;

    public ulong Ticks { get; private set; }

    public void AdvanceCycles(int cycles)
    {
        Ticks += (uint)cycles;
        if (Ticks >= _nextPeripheralEvent) SynchronizePeripherals();
        _external.AdvanceCycles(cycles);
    }
}
