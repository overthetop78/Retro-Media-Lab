using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public static class MapleMachine
{
    public static int PortCount => MapleConfiguration.InputState.Length;

    public static void SetControllerInput(int port, uint keys, short x, short y, ushort leftTrigger, ushort rightTrigger)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        input.Keys = keys;
        input.FullAxes[(int)PlainJoystickAxis.X1] = x;
        input.FullAxes[(int)PlainJoystickAxis.Y1] = y;
        input.HalfAxes[(int)PlainJoystickTrigger.L] = leftTrigger;
        input.HalfAxes[(int)PlainJoystickTrigger.R] = rightTrigger;
    }

    public static void ConfigureStorage(string systemDirectory, string contentDirectory) =>
        MapleHostStorage.Configure(systemDirectory, contentDirectory);

    public static bool AnyStorageEnabled() => MapleLink.AnyStorageEnabled();
    public static void SetMultiboardSlaves(int count) => MapleSettings.MultiboardSlaves = count;
    public static void BindHost(Func<bool> usePhysicalVmuMemory, Action<Action> runOnEmulationThread) =>
        MapleLink.BindHost(usePhysicalVmuMemory, runOnEmulationThread);

    public static void NotifyStart() => MapleLink.Notify(MapleLinkEvent.Start);
    public static void NotifyTerminate() => MapleLink.Notify(MapleLinkEvent.Terminate);
    public static void NotifyLoadState() => MapleLink.Notify(MapleLinkEvent.LoadState);
    public static void CreateDevices() => MapleConfiguration.CreateDevices();
    public static void DestroyDevices(bool full = true) => MapleConfiguration.DestroyDevices(full);
    public static void SerializeDevices(BinaryWriter writer) => MapleConfiguration.SerializeDevices(writer);
    public static void DeserializeDevices(BinaryReader reader, int version, bool rollback) =>
        MapleConfiguration.DeserializeDevices(reader, version, rollback);
}
