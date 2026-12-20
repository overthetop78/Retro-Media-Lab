using System.IO;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed partial class Sh4Machine
{
    public static int PeripheralServiceQuantum => Sh4Scheduler.TimeSlice;
    public int RegisterPeripheralEvent(int tag, RetroMediaLab.Chips.Common.Timing.ChipSchedulerCallback callback) => Scheduler.Register(tag, callback);
    public Sh4DmaPort DmaPort => new(Memory.DmaRegisters);
    public Sh4FirmwareMemory MemoryAccess => new(Memory);

    public void SetExternalInterrupt(int level, bool pending) =>
        Memory.Interrupts.SetPending(level switch
        {
            ExternalInterruptLevel6 => Sh4InterruptId.Irl9,
            ExternalInterruptLevel4 => Sh4InterruptId.Irl11,
            ExternalInterruptLevel2 => Sh4InterruptId.Irl13,
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        }, pending);

    public int RegisterPeripheralEvent(Func<int> callback) => Scheduler.Register(0, (_, _, _, _) => callback());
    public void RequestPeripheralEvent(int id, int cycles) => Scheduler.Request(id, cycles);
    public void UnregisterPeripheralEvent(int id) => Scheduler.Unregister(id);
    public bool IsPeripheralEventScheduled(int id) => Scheduler.IsScheduled(id);
    public void CapturePeripheralEvent(BinaryWriter writer, int id) => Scheduler.Serialize(writer, id);
    public void RestorePeripheralEvent(BinaryReader reader, int id) => Scheduler.Deserialize(reader, id);
#if DC_PROFILER
    public static void AdvanceProfilingPeriod() => Sh4DreamcastProfiler.Periodical();
#endif
    public void BindExternalClockSlots(Func<Sh4SchedulerSaveSlots> provider) => Scheduler.BindExternalSaveSlots(provider);
}
