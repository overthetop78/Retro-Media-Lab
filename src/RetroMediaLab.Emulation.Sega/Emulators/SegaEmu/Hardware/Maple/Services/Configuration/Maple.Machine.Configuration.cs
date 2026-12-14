namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{

    public static void ConfigurePort(int port, MapleDeviceType device, ReadOnlySpan<MapleDeviceType> expansions)
    {
        if (expansions.Length > ExpansionSlotCount)
            throw new ArgumentOutOfRangeException(nameof(expansions));

        MapleSettings.MainDevices[port] = device;
        for (int slot = 0; slot < ExpansionSlotCount; slot++)
            MapleSettings.ExpansionDevices[port, slot] = slot < expansions.Length ? expansions[slot] : MapleDeviceType.None;
    }


    public static void ConfigureStorage(Func<string> arcadePath) => MapleHostStorage.Configure(arcadePath);

}
