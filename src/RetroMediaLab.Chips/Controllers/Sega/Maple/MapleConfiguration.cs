using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.AtomiswaveKey;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal sealed partial class MapleConfigMap
{

    private static byte GetBtFromSgn(short value) => (byte)((value + 32768) >> 8);

    internal static readonly uint[] AtomiswaveButtons = new uint[32]
    {
        (uint)Button2, (uint)Button1, (uint)Button0, (uint)Start,
        (uint)Up, (uint)Down, (uint)Left, (uint)Right,
        (uint)Button4, (uint)Button4, (uint)Button3, (uint)Coin,
        (uint)Service, (uint)Test, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };

    internal static readonly uint[] AtomiswaveLightGunButtons = new uint[32]
    {
        (uint)Button1, (uint)Button0, (uint)Trigger, (uint)Start,
        (uint)Up, (uint)Down, (uint)Left, (uint)Right,
        (uint)Button4, (uint)Button3, (uint)Button2, (uint)Coin,
        (uint)Service, (uint)Test, 0, 0,
        (uint)Button0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };

    private uint PlayerNumber() => _device.PlayerNumber;

    internal void GetInput(PlainJoystickState joystick)
    {
        MapleInputState state = MapleConfiguration.InputState[PlayerNumber()];
        if (MapleSettings.Platform.IsConsole)
        {
            joystick.Keys = state.Keys;
            for (int axis = 0; axis < (int)PlainJoystickAxis.Count; axis++)
                joystick.Joy[axis] = GetBtFromSgn(state.FullAxes[axis]);
            joystick.Trigger[(int)PlainJoystickTrigger.R] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R] >> 8);
            joystick.Trigger[(int)PlainJoystickTrigger.L] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L] >> 8);
            joystick.Trigger[(int)PlainJoystickTrigger.L2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L2] >> 8);
            joystick.Trigger[(int)PlainJoystickTrigger.R2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R2] >> 8);
        }
        else if (MapleSettings.Platform.IsAtomiswave)
        {
#if LIBRETRO
            joystick.Keys = state.Keys;
#else
            uint[] mapping = MapleSettings.Input.LightGunGame ? AtomiswaveLightGunButtons : AtomiswaveButtons;
            joystick.Keys = uint.MaxValue;
            for (int i = 0; i < AtomiswaveButtons.Length; i++)
            {
                if ((state.Keys & (1u << i)) == 0)
                    joystick.Keys &= ~mapping[i];
            }
#endif
            if (MapleArcadeDevices.Devices?.Inputs is { } game)
            {
                for (int axis = 0; axis < (int)PlainJoystickAxis.Count; axis++)
                {
                    var definition = game.Axes[axis];
                    if (definition.Name is null)
                    {
                        joystick.Joy[axis] = 0x80;
                        continue;
                    }

                    if (definition.Type == MapleArcadeAxisType.Full)
                    {
                        joystick.Joy[axis] = definition.Axis switch
                        {
                            0 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.X1]),
                            1 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.Y1]),
                            2 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.X2]),
                            3 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.Y2]),
                            _ => 0x80
                        };
                    }
                    else
                    {
                        joystick.Joy[axis] = definition.Axis switch
                        {
                            4 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R] >> 8),
                            5 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L] >> 8),
                            6 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R2] >> 8),
                            7 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L2] >> 8),
                            _ => 0
                        };
                    }
                    if (definition.Inverted)
                        joystick.Joy[axis] = joystick.Joy[axis] == 0 ? (byte)0xff : (byte)(0x100 - joystick.Joy[axis]);
                }
            }
            else
            {
                joystick.Joy[(int)PlainJoystickAxis.X1] = GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.X1]);
                joystick.Joy[(int)PlainJoystickAxis.Y1] = GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.Y1]);
                joystick.Joy[(int)PlainJoystickAxis.X2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R] >> 8);
                joystick.Joy[(int)PlainJoystickAxis.Y2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L] >> 8);
            }
        }
    }

    internal void GetAbsCoordinates(out int x, out int y)
    {
        MapleInputState state = MapleConfiguration.InputState[PlayerNumber()];
        x = state.AbsolutePosition.X;
        y = state.AbsolutePosition.Y;
    }

    internal void GetMouseInput(out byte buttons, out int x, out int y, out int wheel)
    {
        MapleInputState state = MapleConfiguration.InputState[PlayerNumber()];
        buttons = state.MouseButtons;
        x = state.RelativePosition.X;
        y = state.RelativePosition.Y * (InvertMouseY ? -1 : 1);
        wheel = state.RelativePosition.Wheel;
        state.RelativePosition = default;
    }

}

internal static partial class MapleConfiguration
{
    internal static int GetPortCount(MapleDeviceType type) => type switch
    {
        MapleDeviceType.SegaController or MapleDeviceType.SegaControllerXl => 2,
        MapleDeviceType.LightGun or MapleDeviceType.TwinStick or MapleDeviceType.AsciiStick
            or MapleDeviceType.RacingController => 1,
        _ => 0
    };

    internal static readonly MapleInputState[] InputState = [new(), new(), new(), new()];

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

    private static void Create(MapleDeviceType type, uint bus, uint port, int playerNumber = -1)
    {
        if (MapleInterface.Devices[bus, port] is not null)
            return;
        bool physicalStorage = MapleLink.GetMapleLink(bus, port)?.StorageEnabled ?? false;
        MapleDevices.Create(type, physicalStorage)?.Setup(bus, port, playerNumber);
    }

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
        else if (MapleSettings.Platform.IsNaomi1)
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
                MapleInterface.Devices[2, 5]!.Config.InvertMouseY = true;
                MapleInterface.Devices[3, 5]!.Config.InvertMouseY = true;
            }
            MapleSettings.Input.MouseGame = true;
        }
    }

    private static void CreateDreamcastDevices()
    {
        for (uint bus = 0; bus < MapleDevices.PortCount; bus++)
        {
            MapleDeviceType main = MapleSettings.MainDevices[bus];
            if (main == None)
                continue;

            Create(main, bus, 5);
            for (uint slot = 0; slot < MapleSettings.ExpansionSlotCount; slot++)
            {
                MapleDeviceType expansion = MapleSettings.ExpansionDevices[bus, slot];
                if (expansion != None)
                    Create(expansion, bus, slot);
            }
        }
    }

    private static void VmuDigest()
    {
        if (!MapleSettings.GgpoEnabled)
            return;
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        for (int bus = 0; bus < MapleDevices.PortCount; bus++)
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
                Sh4HostRuntime.Die("Unknown system");
                break;
        }
        VmuDigest();
    }

    internal static void DestroyDevices(bool full = true)
    {
        for (int bus = 0; bus < MapleDevices.PortCount; bus++)
        for (int port = 0; port <= 5; port++)
        {
            if (MapleInterface.Devices[bus, port] is { } device && (full || device.DeviceType != NaomiJamma))
            {
                MapleInterface.Devices[bus, port] = null;
                device.Dispose();
            }
        }
    }

    internal static void SerializeDevices(BinaryWriter writer)
    {
        writer.Write(MapleInterface.DdtPendingReset);
        writer.Write(MapleInterface.SdckbOccupied);
        writer.Write((uint)MapleInterface.DmaOut.Count);
        foreach (var (address, start, count) in MapleInterface.DmaOut)
        {
            writer.Write(address);
            writer.Write((uint)count);
            foreach (uint value in MapleInterface.GetDmaReply(start, count))
                writer.Write(value);
        }
        for (int bus = 0; bus < MapleDevices.PortCount; bus++)
        for (int port = 0; port < 6; port++)
        {
            MapleDevice? device = MapleInterface.Devices[bus, port];
            writer.Write((byte)(device?.DeviceType ?? None));
            device?.Serialize(writer);
        }
    }

    internal static void DeserializeDevices(BinaryReader reader, int version, bool rollback)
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
        MapleInterface.DdtPendingReset = reader.ReadBoolean();
        if (version >= 842)
            MapleInterface.SdckbOccupied = reader.ReadBoolean();
        MapleInterface.ClearDmaReplies();
        if (version >= 818)
        {
            uint size = reader.ReadUInt32();
            try
            {
                if (size > MapleInterface.MaximumDmaReplyCount)
                    throw new InvalidDataException("Maple DMA reply count");
                if (reader.BaseStream.CanSeek && size > (ulong)(reader.BaseStream.Length - reader.BaseStream.Position) / (2 * sizeof(uint)))
                    throw new InvalidDataException("Maple DMA reply count");
                for (uint i = 0; i < size; i++)
                {
                    uint address = reader.ReadUInt32();
                    uint wordCount = reader.ReadUInt32();
                    if (wordCount > MapleInterface.DmaOutputWordCount)
                        throw new InvalidDataException("Maple DMA reply length");
                    if (reader.BaseStream.CanSeek && (ulong)wordCount * sizeof(uint) > (ulong)(reader.BaseStream.Length - reader.BaseStream.Position))
                        throw new InvalidDataException("Maple DMA reply payload");
                    Span<uint> words = MapleInterface.ReserveDmaReply(address, (int)wordCount);
                    for (int word = 0; word < words.Length; word++)
                        words[word] = reader.ReadUInt32();
                }
            }
            catch { MapleInterface.ClearDmaReplies(); throw; }
        }
        for (uint bus = 0; bus < MapleDevices.PortCount; bus++)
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

    internal static MapleMie? GetMieDevice()
    {
        MapleDevice? device = MapleInterface.Devices[0, 5];
        return device is null || device.DeviceType != NaomiJamma ? null : (MapleMie)device;
    }
}
