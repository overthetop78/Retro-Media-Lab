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

    private static void VmuDigest()
    {
        if (!MapleSettings.GgpoEnabled)
            return;
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        for (int bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (int port = 0; port < 6; port++)
        {
            if (MapleInterface.Devices[bus, port] is { } device)
            {
                ReadOnlyMemory<byte>? data = device.GetData();
                if (data is { } bytes)
                    digest.AppendData(bytes.Span);
            }
        }
        digest.GetHashAndReset().CopyTo(MapleSettings.VmuDigest, 0);
    }

}
