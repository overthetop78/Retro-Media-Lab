
namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;


internal sealed partial class Sh4Scheduler
{
    internal const int MainClock = 200_000_000;
    internal const int TimeSlice = 448;

    private Func<Sh4SchedulerSaveSlots> _externalSaveSlots = null!;
    private Sh4SchedulerSaveSlots SaveSlots => _externalSaveSlots();
    internal void BindExternalSaveSlots(Func<Sh4SchedulerSaveSlots> provider) => _externalSaveSlots = provider;

    internal static uint CyclesForTransfer(uint size, uint unitsPerSecond)
        => (uint)((ulong)MainClock * size / unitsPerSecond);
}

public readonly record struct Sh4SchedulerSaveSlots(
    int Audio, int AudioRtc, int Media, int Input, int PeripheralDma, int RenderEnd, int VideoSync);
