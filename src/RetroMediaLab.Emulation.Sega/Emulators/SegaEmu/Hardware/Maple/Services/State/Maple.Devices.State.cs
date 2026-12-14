using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.AtomiswaveKey;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleConfiguration
{

    internal static void SerializeDevices(BinaryWriter writer, Action<BinaryWriter>? captureController)
    {
        captureController?.Invoke(writer);
        for (int bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (int port = 0; port < 6; port++)
        {
            MapleDevice? device = MapleInterface.Devices[bus, port];
            writer.Write((byte)(device?.DeviceType ?? None));
            device?.Serialize(writer);
        }
    }


    internal static void DeserializeDevices(BinaryReader reader, int version, bool rollback, Action<BinaryReader, int>? restoreController)
    {
        if (!rollback)
            DestroyDevices(false);
        Span<byte> eeprom = stackalloc byte[128];
        if (version < 818)
        {
            reader.BaseStream.ReadExactly(eeprom);
            reader.BaseStream.Seek(128, SeekOrigin.Current);
            reader.ReadBoolean();
        }
        restoreController?.Invoke(reader, version);
        for (uint bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (uint port = 0; port < 6; port++)
        {
            var type = (MapleDeviceType)reader.ReadByte();
            if (type != None)
            {
                if (!rollback && type != NaomiJamma)
                    Create(type, bus, port);
                MapleInterface.Devices[bus, port]!.Deserialize(reader, version);
            }
        }
        if (version < 818 && MapleDevices.Eeprom is { } destination)
            eeprom.CopyTo(destination);
    }

}
