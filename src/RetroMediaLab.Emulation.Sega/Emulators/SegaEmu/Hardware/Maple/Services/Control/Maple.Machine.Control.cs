namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{
    public static void NotifyTerminate() => MapleLink.Notify(MapleLinkEvent.Terminate);

    public static void CreateDevices() => MapleConfiguration.CreateDevices();

    public static void ReconnectPort(int port) => MapleInterface.ReconnectDevice(port, MapleSettings.ExpansionSlotCount);

    public static void DestroyDevices(bool full = true) => MapleConfiguration.DestroyDevices(full);

    public static void NotifyVBlank() => MapleInterface.VBlank();

}
