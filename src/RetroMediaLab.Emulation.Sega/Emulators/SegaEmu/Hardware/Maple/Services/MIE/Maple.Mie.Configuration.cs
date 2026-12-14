using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal static byte[]? Eeprom;

    internal static readonly uint[] NaomiButtons = new uint[32] {
        NAOMI_BTN2_KEY, NAOMI_BTN1_KEY, NAOMI_BTN0_KEY, NAOMI_START_KEY, NAOMI_UP_KEY, NAOMI_DOWN_KEY,
        NAOMI_LEFT_KEY, NAOMI_RIGHT_KEY, NAOMI_BTN5_KEY, NAOMI_BTN4_KEY, NAOMI_BTN3_KEY, NAOMI_COIN_KEY,
        NAOMI_SERVICE_KEY, NAOMI_TEST_KEY, NAOMI_BTN6_KEY, NAOMI_BTN7_KEY, NAOMI_RELOAD_KEY, NAOMI_BTN8_KEY,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };


    internal static string? GetCurrentGameButtonName(DreamcastKey key)
    {
        if (MapleArcadeDevices.Devices?.Inputs is not { } game || key == DreamcastKey.None || key > DreamcastKey.LastBitmapButton)
            return null;
        int position = BitOperations.TrailingZeroCount((uint)key);
        if (position >= NaomiButtons.Length)
            return null;
        uint arcadeKey = MapleSettings.Platform.IsNaomi ? NaomiButtons[position]
            : (MapleSettings.Input.LightGunGame ? MapleConfigMap.AtomiswaveLightGunButtons : MapleConfigMap.AtomiswaveButtons)[position];
        for (int i = 0; game.Buttons[i].Source != 0; i++)
            if (game.Buttons[i].Source == arcadeKey)
                return game.Buttons[i].Name;
        return null;
    }


    internal static string? GetCurrentGameAxisName(DreamcastKey axis)
    {
        if (MapleArcadeDevices.Devices?.Inputs is not { } game || axis == DreamcastKey.None)
            return null;
        for (int i = 0; game.Axes[i].Name is not null; i++)
        {
            switch (game.Axes[i].Axis)
            {
                case 0:
                    if (axis is not (DreamcastKey.AxisLeft or DreamcastKey.AxisRight)) continue;
                    break;
                case 1:
                    if (axis is not (DreamcastKey.AxisUp or DreamcastKey.AxisDown)) continue;
                    break;
                case 2:
                    if (axis is not (DreamcastKey.Axis2Left or DreamcastKey.Axis2Right)) continue;
                    break;
                case 3:
                    if (axis is not (DreamcastKey.Axis2Up or DreamcastKey.Axis2Down)) continue;
                    break;
                case 4: if (axis != DreamcastKey.AxisRt) continue; break;
                case 5: if (axis != DreamcastKey.AxisLt) continue; break;
                case 6: if (axis != DreamcastKey.AxisRt2) continue; break;
                case 7: if (axis != DreamcastKey.AxisLt2) continue; break;
                default: continue;
            }
            return game.Axes[i].Name;
        }
        return null;
    }

}

internal sealed unsafe partial class MapleMieImpl
{

    internal MapleMieImpl()
    {
        if (MapleSettings.Naomi.DrivingSimSlave == 0 && !MapleSettings.Naomi.Slave)
        {
            string gameId = MapleSettings.Content.GameId;
            if (gameId == "POWER STONE 2 JAPAN")
            {
                Debug.WriteLine($"Enabling 4-player setup for game {gameId}");
                IoBoards.Add(new Jvs83713551FourPlayer(1, this));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId is "DYNAMIC GOLF" or "KICK '4' CASH"
                || gameId.StartsWith("SHOOTOUT POOL", StringComparison.Ordinal)
                || gameId.StartsWith("CRACKIN'DJ", StringComparison.Ordinal))
            {
                Debug.WriteLine($"Enabling JVS rotary encoders for game {gameId}");
                if (gameId.StartsWith("SHOOTOUT POOL", StringComparison.Ordinal))
                    IoBoards.Add(new Jvs83713938Shootout(1, this));
                else if (gameId == "KICK '4' CASH")
                    IoBoards.Add(new Jvs83713938Kick4Cash(1, this));
                else if (gameId.StartsWith("CRACKIN'DJ", StringComparison.Ordinal))
                    IoBoards.Add(new Jvs83713938CrackinDj(1, this));
                else
                    IoBoards.Add(new Jvs83713938(1, this));
                IoBoards.Add(new Jvs83713551(2, this));
                MapleSettings.Input.MouseGame = true;
            }
            else if (gameId == "OUTTRIGGER     JAPAN")
            {
                Debug.WriteLine($"Enabling JVS rotary encoders for game {gameId}");
                IoBoards.Add(new Jvs83713938(1, this));
                IoBoards.Add(new Jvs83713551NoAnalog(2, this));
            }
            else if (gameId == "SEGA MARINE FISHING JAPAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844(1, this));
            }
            else if (gameId == "RINGOUT 4X4 JAPAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713551(1, this));
                IoBoards.Add(new Jvs83713551(2, this, 2));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId is "VIRTUA ATHLETE" or "ROYAL RUMBLE" or "BEACH SPIKERS JAPAN" or "MJ JAPAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713551(1, this, 2));
                IoBoards.Add(new Jvs83713551(2, this, 0));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId == "NINJA ASSAULT")
            {
                Debug.WriteLine($"Enabling lightgun setup for game {gameId}");
                IoBoards.Add(new JvsNamcoJyu(1, this));
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId is "THE MAZE OF THE KINGS" or " CONFIDENTIAL MISSION ---------"
                or "DEATH CRIMSON OX" or "LUPIN THE THIRD  -THE SHOOTING-"
                || gameId.StartsWith("hotd2", StringComparison.Ordinal))
            {
                Debug.WriteLine($"Enabling lightgun as analog setup for game {gameId}");
                IoBoards.Add(new Jvs83713551(1, this) { LightGunAsAnalog = true });
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId == "MAZAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoFcb(1, this));
                IoBoards.Add(new JvsNamcoFcb(2, this));
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId == " BIOHAZARD  GUN SURVIVOR2")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoFca(1, this));
            }
            else if (gameId == "INU NO OSANPO")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844Encoders(1, this));
            }
            else if (gameId is " TOUCH DE UNOH -------------" or " TOUCH DE UNOH 2 -----------" or "MIRAI YOSOU STUDIO")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844Touch(1, this));
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId == "WORLD KICKS")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoV226(1, this));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId == "WORLD KICKS PCB")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoV226Pcb(1, this, 2));
                IoBoards.Add(new JvsNamcoV226Pcb(2, this));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId == "WAVE RUNNER GP")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844WaveRunner(1, this));
            }
            else if (gameId == "  18WHEELER")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844EighteenWheeler(1, this));
            }
            else if (gameId is "F355 CHALLENGE JAPAN" or "TOKYO BUS GUIDE")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                var board = new Jvs83713844Racing(1, this);
                IoBoards.Add(board);
                if (gameId == "TOKYO BUS GUIDE")
                    board.SetTokyoBusMode(true);
            }
            else if (gameId.StartsWith("MKG TKOB", StringComparison.Ordinal)
                || gameId.StartsWith("MUSHIKING", StringComparison.Ordinal)
                || gameId == "MUSHIUSA '04 1ST VER0.900-")
            {
                IoBoards.Add(new Jvs83713551Mushiking(1, this));
            }
            else if (gameId == "ANPANMAN POPCORN KOUJOU 2")
            {
                IoBoards.Add(new Jvs83713844(1, this));
            }
            else if (gameId == "SAMBA DE AMIGO")
            {
                IoBoards.Add(new Jvs83713844Samba(1, this));
            }
            else
            {
                if (gameId is "POKASUKA GHOST (JAPANESE)" or "TOUCH DE ZUNO (JAPAN)")
                    MapleSettings.Input.LightGunGame = true;
                IoBoards.Add(new Jvs83713551(1, this));
            }
            _derby = gameId.StartsWith(" DERBY", StringComparison.Ordinal) && MapleSettings.MultiboardSlaves >= 2;
        }

        string path = GetEepromPath();
        FileStream? stream = null;
        if (path.Length != 0)
        {
            try { stream = File.OpenRead(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (stream is not null)
        {
            using (stream)
            {
                int count = 0;
                try
                {
                    count = stream.ReadAtLeast(_eeprom, _eeprom.Length, false);
                }
                catch (IOException)
                {
                }
                if (count != _eeprom.Length)
                    Trace.TraceWarning($"Failed or truncated read of EEPROM '{path}'");
            }
            Debug.WriteLine($"Loaded EEPROM from {path}");
        }
        else if (MapleArcadeDevices.Devices?.DefaultEeprom is { } defaults)
        {
            Debug.WriteLine("Using default EEPROM file");
            defaults.AsSpan(0, _eeprom.Length).CopyTo(_eeprom);
        }
        else
        {
            Debug.WriteLine($"EEPROM file not found at {path} and no default found");
            Array.Clear(_eeprom);
        }
        if (MapleSettings.GgpoEnabled)
            System.Security.Cryptography.MD5.HashData(_eeprom, MapleSettings.EepromDigest);
        Eeprom = _eeprom;
    }

}
