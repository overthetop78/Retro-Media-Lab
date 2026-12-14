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

    private static void Create(MapleDeviceType type, uint bus, uint port, int playerNumber = -1)
    {
        if (MapleInterface.Devices[bus, port] is not null)
            return;
        bool physicalStorage = MapleLink.GetMapleLink(bus, port)?.StorageEnabled ?? false;
        var device = MapleDevices.Create(type, physicalStorage);
        if (device is not null)
        {
            device.Bus = MapleMachine.Bus;
            device.Setup(bus, port, playerNumber);
            MapleInterface.Devices[bus, port] = device;
        }
    }


    internal static void CreateDevices()
    {
        MapleSettings.Input.LightGunGame = false;
        MapleSettings.Input.KeyboardGame = false;
        MapleSettings.Input.MouseGame = false;
        MapleSettings.Input.FourPlayerGames = false;
        switch (MapleSettings.Platform.System)
        {
            case Sh4PlatformSystem.Dreamcast:
                CreateDreamcastDevices();
                break;
            case Sh4PlatformSystem.Naomi:
            case Sh4PlatformSystem.Naomi2:
                CreateNaomiDevices();
                break;
            case Sh4PlatformSystem.Atomiswave:
                CreateAtomiswaveDevices();
                break;
            case Sh4PlatformSystem.SystemSp:
                if (MapleSettings.Content.GameId == "INW PUPPY 2008 VER1.001")
                    MapleSettings.Input.LightGunGame = true;
                return;
            default:
                Sh4Machine.Die("Unknown system");
                break;
        }
        VmuDigest();
    }


    internal static void DestroyDevices(bool full = true)
    {
        for (int bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (int port = 0; port <= 5; port++)
        {
            if (MapleInterface.Devices[bus, port] is { } device && (full || device.DeviceType != NaomiJamma))
            {
                MapleInterface.Devices[bus, port] = null;
                device.Dispose();
            }
        }
    }

}
