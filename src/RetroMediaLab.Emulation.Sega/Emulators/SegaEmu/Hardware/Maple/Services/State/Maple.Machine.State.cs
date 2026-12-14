using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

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
