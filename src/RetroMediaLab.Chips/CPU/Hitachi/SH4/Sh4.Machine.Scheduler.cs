using System.IO;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static partial class Sh4Machine
{
    public static int PeripheralServiceQuantum => Sh4Scheduler.TimeSlice;
    public static int RegisterPeripheralEvent(int tag, RetroMediaLab.Chips.Common.Timing.ChipSchedulerCallback callback) => Scheduler.Register(tag, callback);
    public static Sh4DmaPort DmaPort => new(Memory.DmaRegisters);
    public static Sh4FirmwareMemory MemoryAccess => new(Memory);

    public static void SetExternalInterrupt(int level, bool pending) =>
        Memory.Interrupts.SetPending(level switch
        {
            ExternalInterruptLevel6 => Sh4InterruptId.Irl9,
            ExternalInterruptLevel4 => Sh4InterruptId.Irl11,
            ExternalInterruptLevel2 => Sh4InterruptId.Irl13,
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        }, pending);

    public static int RegisterPeripheralEvent(Func<int> callback) => Scheduler.Register(0, (_, _, _, _) => callback());
    public static void RequestPeripheralEvent(int id, int cycles) => Scheduler.Request(id, cycles);
    public static void UnregisterPeripheralEvent(int id) => Scheduler.Unregister(id);
    public static bool IsPeripheralEventScheduled(int id) => Scheduler.IsScheduled(id);
    public static void CapturePeripheralEvent(BinaryWriter writer, int id) => Scheduler.Serialize(writer, id);
    public static void RestorePeripheralEvent(BinaryReader reader, int id) => Scheduler.Deserialize(reader, id);
    public static int AudioSampleEventId => Sh4DreamcastAudioClock.SampleSchedulerId;
    public static int AudioRtcEventId => Sh4DreamcastAudioClock.RtcSchedulerId;
    public static void BindExternalClockSlots(Func<Sh4SchedulerSaveSlots> provider) => Scheduler.BindExternalSaveSlots(provider);
}
