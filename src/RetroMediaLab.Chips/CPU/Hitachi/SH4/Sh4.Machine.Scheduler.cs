using System.IO;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static partial class Sh4Machine
{
    public static int RegisterPeripheralEvent(Func<int> callback) => Scheduler.Register(0, (_, _, _, _) => callback());
    public static void RequestPeripheralEvent(int id, int cycles) => Scheduler.Request(id, cycles);
    public static void UnregisterPeripheralEvent(int id) => Scheduler.Unregister(id);
    public static bool IsPeripheralEventScheduled(int id) => Scheduler.IsScheduled(id);
    public static void CapturePeripheralEvent(BinaryWriter writer, int id) => Scheduler.Serialize(writer, id);
    public static void RestorePeripheralEvent(BinaryReader reader, int id) => Scheduler.Deserialize(reader, id);
}
