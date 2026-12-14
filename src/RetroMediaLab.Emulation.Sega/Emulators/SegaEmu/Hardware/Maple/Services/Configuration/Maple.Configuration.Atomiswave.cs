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

    internal static bool AtomiswaveCoinChute(int slot)
    {
#if LIBRETRO
        return (InputState[slot].Keys & (uint)Coin) != 0;
#else
        for (int i = 0; i < MapleConfigMap.AtomiswaveButtons.Length; i++)
        {
            if ((InputState[slot].Keys & (1u << i)) == 0 && MapleConfigMap.AtomiswaveButtons[i] == (uint)Coin)
                return true;
        }
        return false;
#endif
    }


    private static void CreateAtomiswaveDevices()
    {
        string gameId = MapleSettings.Content.GameId;
        Create(SegaController, 0, 5);
        Create(SegaController, 1, 5);
        if (MapleArcadeDevices.Devices?.Inputs is { } game && game.Axes[0].Name is not null)
        {
            Create(SegaController, 2, 5, 0);
            Create(SegaController, 3, 5, 1);
        }
        else if (gameId is "GUILTY GEAR isuka" or "Dirty Pigskin Football")
        {
            Debug.WriteLine($"Enabling 4-player setup for game {gameId}");
            Create(SegaController, 2, 5);
            Create(SegaController, 3, 5);
            MapleSettings.Input.FourPlayerGames = true;
        }
        else if (gameId is "Sports Shooting USA" or "SEGA CLAY CHALLENGE" or "RANGER MISSION" or "EXTREME HUNTING" or "Fixed BOOT strapper")
        {
            Debug.WriteLine($"Enabling lightgun setup for game {gameId}");
            Create(LightGun, 2, 5, 0);
            Create(LightGun, 3, 5, 1);
            MapleSettings.Input.LightGunGame = true;
        }
        else if (gameId is "BASS FISHING SIMULATOR VER.A" or "DRIVE")
        {
            Create(Mouse, 2, 5, 0);
            Create(Mouse, 3, 5, 1);
            if (gameId == "DRIVE")
            {
                ((MaplePeripheralBase)MapleInterface.Devices[2, 5]!).Config.InvertMouseY = true;
                ((MaplePeripheralBase)MapleInterface.Devices[3, 5]!).Config.InvertMouseY = true;
            }
            MapleSettings.Input.MouseGame = true;
        }
    }

}
