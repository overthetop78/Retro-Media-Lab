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

    private static void CreateNaomiDevices()
    {
        string gameId = MapleSettings.Content.GameId;
        Create(NaomiJamma, 0, 5);
        if (MapleSettings.Naomi.Slave)
            return;
        if (gameId is "THE TYPING OF THE DEAD" or " LUPIN THE THIRD  -THE TYPING-" or "------La Keyboardxyu------")
        {
            Debug.WriteLine($"Enabling keyboard for game {gameId}");
            Create(Keyboard, 1, 5, 0);
            Create(Keyboard, 2, 5, 1);
            MapleSettings.Input.KeyboardGame = true;
        }
        else if (gameId.StartsWith("MKG TKOB", StringComparison.Ordinal)
            || gameId is "VIRTUA FIGHTER 4 JAPAN" or "VF4 EVOLUTION JAPAN" or "VF4 FINAL TUNED JAPAN")
        {
            Create(RfidReaderWriter, 1, 5, 0);
            Create(RfidReaderWriter, 2, 5, 1);
            if (gameId.StartsWith("MKG TKOB", StringComparison.Ordinal))
            {
                InsertRfidCard(0);
                InsertRfidCard(1);
            }
        }
        else if (gameId == "THE KING OF ROUTE66")
        {
            Create(SegaController, 1, 5);
            Create(Microphone, 1, 0);
        }
        else if ((MapleSettings.Platform.System == Sh4PlatformSystem.Naomi))
        {
            Create(SegaController, 1, 5);
            Create(SegaVmu, 1, 0);
            Create(SegaController, 2, 5);
            Create(SegaVmu, 2, 0);
        }
        if (MapleSettings.MultiboardSlaves <= 1
            && gameId is " DERBY OWNERS CLUB WE ---------" or " DERBY OWNERS CLUB ------------" or " DERBY OWNERS CLUB II-----------")
            MapleArcadeDevices.Require().InitializeDerbyCards();
    }


    internal static MapleMie? GetMieDevice()
    {
        MapleDevice? device = MapleInterface.Devices[0, 5];
        return device is null || device.DeviceType != NaomiJamma ? null : (MapleMie)device;
    }

}
