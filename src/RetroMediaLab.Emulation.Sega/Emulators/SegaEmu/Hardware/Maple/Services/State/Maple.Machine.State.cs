namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{

    public static void ClearDigests()
    {
        Array.Clear(MapleSettings.EepromDigest);
        Array.Clear(MapleSettings.VmuDigest);
    }

    public static void SerializeDevices(BinaryWriter writer, Action<BinaryWriter>? captureController = null) => MapleConfiguration.SerializeDevices(writer, captureController);

    public static void DeserializeDevices(BinaryReader reader, int version, bool rollback, Action<BinaryReader, int>? restoreController = null) =>
        MapleConfiguration.DeserializeDevices(reader, version, rollback, restoreController);

}
