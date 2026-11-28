using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDevices;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;

using RetroMediaLab.Chips.Dreamcast;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static partial class MapleDevices
{
    internal const string SegaControllerName = "Dreamcast Controller";
    internal const string SegaVmuName = "Visual Memory";
    internal const string SegaKeyboardName = "Emulated Dreamcast Keyboard";
    internal const string SegaMouseName = "Emulated Dreamcast Mouse";
    internal const string SegaDreameyeName1 = "Dreamcast Camera Flash  Device";
    internal const string SegaDreameyeName2 = "Dreamcast Camera Flash LDevice";
    internal const string SegaMicName = "MicDevice for Dreameye";
    internal const string SegaPurupuruName = "Puru Puru Pack";
    internal const string SegaLightGunName = "Dreamcast Gun";
    internal const string SegaTwinStickName = "Twin Stick";
    internal const string AsciiStickName = "ASCII STICK";
    internal const string MaracasControllerName = "Maracas Controller";
    internal const string FishingControllerName = "Dreamcast Fishing Controller";
    internal const string PopnMusicControllerName = "pop'n music controller";
    internal const string RacingControllerName = "Racing Controller";
    internal const string DenshaControllerName = "TAITO 001 Controller";
    internal const string SegaBrand = "Produced By or Under License From SEGA ENTERPRISES,LTD.";

    internal const uint ButtonC = 1u << 0;
    internal const uint ButtonB = 1u << 1;
    internal const uint ButtonA = 1u << 2;
    internal const uint ButtonStart = 1u << 3;
    internal const uint DpadUp = 1u << 4;
    internal const uint DpadDown = 1u << 5;
    internal const uint DpadLeft = 1u << 6;
    internal const uint DpadRight = 1u << 7;
    internal const uint ButtonY = 1u << 9;
    internal const uint ButtonX = 1u << 10;
    internal const uint Dpad2Up = 1u << 12;
    internal const uint Dpad2Down = 1u << 13;
    internal const uint Dpad2Left = 1u << 14;
    internal const uint Dpad2Right = 1u << 15;
    internal const uint ButtonReload = 1u << 16;

    internal static void MutualExclusion(ref uint keyCode, uint mask)
    {
        if ((keyCode & mask) == 0)
            keyCode |= mask;
    }
}

internal abstract partial class MapleDevice
{
    internal void Setup(uint bus, uint port = 5, int playerNumber = -1)
    {
        MaplePort = (byte)((bus << 6) | (1u << (int)port));
        BusPort = (byte)port;
        BusId = (byte)bus;
        LogicalPort = string.Concat((char)('A' + BusId), BusPort == 5 ? 'x' : (char)('1' + BusPort));
        PlayerNumber = playerNumber == -1 ? BusId : (byte)playerNumber;
        Config = new MapleConfigMap(this);
        OnSetup();
        MapleInterface.Devices[bus, port] = this;
    }

    public virtual void Dispose() => Config = null!;
}

internal abstract unsafe partial class MapleBase
{
    protected bool RelayMapleLink()
    {
        var link = MapleLink.GetMapleLink(BusId, BusPort);
        return link is null || link.Send(*InMessage);
    }
}

internal class MapleSegaController : MapleBase
{
    protected virtual uint GetCapabilities() => 0xfe060f00;

    protected virtual ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        return (ushort)(keyCode | 0xf901);
    }

    protected virtual uint GetAnalogAxis(int index, PlainJoystickState state)
    {
        if (index is 2 or 3)
        {
            sbyte x = (sbyte)(state.Joy[(int)PlainJoystickAxis.X1] - 128);
            sbyte y = (sbyte)(state.Joy[(int)PlainJoystickAxis.Y1] - 128);
            LimitJoystickMagnitude(128, ref x, ref y);
            return (uint)((index == 2 ? x : y) + 128);
        }
        if (index == 0)
            return state.Trigger[(int)PlainJoystickTrigger.R];
        if (index == 1)
            return state.Trigger[(int)PlainJoystickTrigger.L];
        return 0x80;
    }

    internal override MapleDeviceType DeviceType => SegaController;

    protected virtual string DeviceName => SegaControllerName;
    protected virtual string DeviceBrand => SegaBrand;
    protected virtual uint GetCurrent(bool maximum) => maximum ? 0x01f4u : 0x01aeu;

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_0_Input);
                W32(GetCapabilities());
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString(DeviceName, 30);
                WString(DeviceBrand, 60);
                W16(GetCurrent(false));
                W16(GetCurrent(true));
                if (command == MDC_AllStatusReq)
                {
                    WBytes("Version 1.010,1998/09/28,315-6211-AB   ,Analog Module : The 4th Edition.5/8  +DF"u8);
                    return MDRS_DeviceStatusAll;
                }
                return MDRS_DeviceStatus;

            case MDCF_GetCondition:
                PlainJoystickState state = new();
                Config.GetInput(state);
                W32(MFID_0_Input);
                W16(GetButtonState(state));
                for (int i = 0; i < 6; i++)
                    W8(GetAnalogAxis(i, state));
                return MDRS_DataTransfer;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"maple_sega_controller: Unknown maple command {command}");
                return MDRE_UnknownCmd;
        }
    }
}

internal sealed class MapleAtomiswaveController : MapleSegaController
{
    protected override uint GetCapabilities() => 0xff663f00;

    protected override ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Up | AtomiswaveKey.Down));
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Left | AtomiswaveKey.Right));
        return (ushort)(keyCode | (uint)AtomiswaveKey.Trigger);
    }

    protected override uint GetAnalogAxis(int index, PlainJoystickState state)
        => index < 2 || index > 5 ? 0x80u : state.Joy[index - 2];
}

internal sealed class MapleTwinStick : MapleSegaController
{
    protected override uint GetCapabilities() => 0xfefe0000;

    protected override ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        MutualExclusion(ref keyCode, Dpad2Up | Dpad2Down);
        MutualExclusion(ref keyCode, Dpad2Left | Dpad2Right);
        return (ushort)(keyCode | 0x0101);
    }

    internal override MapleDeviceType DeviceType => TwinStick;
    protected override uint GetAnalogAxis(int index, PlainJoystickState state) => 0x80;
    protected override string DeviceName => SegaTwinStickName;
    protected override uint GetCurrent(bool maximum) => maximum ? 0x012cu : 0x00dcu;
}

internal sealed class MapleAsciiStick : MapleSegaController
{
    protected override uint GetCapabilities() => 0xff070000;

    protected override ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        return (ushort)(keyCode | 0xf800);
    }

    internal override MapleDeviceType DeviceType => AsciiStick;
    protected override uint GetAnalogAxis(int index, PlainJoystickState state) => 0x80;
    protected override string DeviceName => AsciiStickName;
    protected override uint GetCurrent(bool maximum) => maximum ? 0x0172u : 0x010eu;
}

internal partial class MapleSegaVmu : MapleBase
{
    private static readonly byte[] DefaultVmu =
    [
        0x78, 0x9c, 0xed, 0xd2, 0x31, 0x4e, 0x02, 0x61, 0x10, 0x06, 0xd0, 0x8f, 0x04, 0x28, 0x4c, 0x2c,
        0x28, 0x2d, 0x0c, 0xa5, 0x57, 0xe0, 0x16, 0x56, 0x16, 0x76, 0x14, 0x1e, 0xc4, 0x03, 0x50, 0x98,
        0x50, 0x40, 0x69, 0xc1, 0x51, 0x28, 0xbc, 0x8e, 0x8a, 0x0a, 0xeb, 0xc2, 0xcf, 0x66, 0x13, 0x1a,
        0x13, 0xa9, 0x30, 0x24, 0xe6, 0xbd, 0xc9, 0x57, 0xcc, 0x4c, 0x33, 0xc5, 0x2c, 0xb3, 0x48, 0x6e,
        0x67, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x4e, 0xaf, 0xdb, 0xe4, 0x7a, 0xd2, 0xcf, 0x53, 0x16,
        0x6d, 0x46, 0x99, 0xb6, 0xc9, 0x78, 0x9e, 0x3c, 0x5f, 0x9c, 0xfb, 0x3c, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x80, 0x5f, 0xd5, 0x45, 0xfd, 0xef, 0xaa, 0xca, 0x6b, 0xde, 0xf2, 0x9e, 0x55,
        0x3e, 0xf2, 0x99, 0xaf, 0xac, 0xb3, 0x49, 0x95, 0xef, 0xd4, 0xa9, 0x9a, 0xdd, 0xdd, 0x0f, 0x9d,
        0x52, 0xca, 0xc3, 0x91, 0x7f, 0xb9, 0x9a, 0x0f, 0x6e, 0x92, 0xfb, 0xee, 0xa1, 0x2f, 0x6d, 0x76,
        0xe9, 0x64, 0x9b, 0xcb, 0xf4, 0xf2, 0x92, 0x61, 0x33, 0x79, 0xfc, 0xeb, 0xb7, 0xe5, 0x44, 0xf6,
        0x77, 0x19, 0x06, 0xef,
    ];

    protected FileStream? File;
    protected readonly byte[] FlashData = new byte[128 * 1024];
    protected readonly byte[] LcdData = new byte[192];
    private readonly byte[] _lcdDataDecoded = new byte[48 * 32];
    private bool _fullSaveNeeded;

    internal override MapleDeviceType DeviceType => SegaVmu;

    internal override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        writer.Write(FlashData);
        writer.Write(LcdData);
        writer.Write(_lcdDataDecoded);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        reader.BaseStream.ReadExactly(FlashData);
        reader.BaseStream.ReadExactly(LcdData);
        reader.BaseStream.ReadExactly(_lcdDataDecoded);
        foreach (byte value in LcdData)
        {
            if (value != 0)
            {
                Config.SetImage(_lcdDataDecoded);
                UpdateMapleLinkScreen();
                break;
            }
        }
        _fullSaveNeeded = true;
    }

    private void UpdateMapleLinkScreen()
    {
        var link = MapleLink.GetMapleLink(BusId, BusPort);
        if (link is null)
            return;
        MapleMessage message = default;
        message.Command = (byte)MDCF_BlockWrite;
        message.Destination = MaplePort;
        message.Origin = (byte)(BusId << 6);
        message.PushData(MFID_2_LCD);
        message.PushData(0u);
        message.PushData((ReadOnlySpan<byte>)LcdData);
        link.Send(message);
    }

    protected virtual bool FullSave()
    {
        if (File is null)
            return false;
        try
        {
            File.Seek(0, SeekOrigin.Begin);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError($"VMU {LogicalPort}: I/O error");
            return false;
        }
        try
        {
            File.Write(FlashData);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError($"Failed to write the VMU {LogicalPort} to disk");
            return false;
        }
        _fullSaveNeeded = false;
        return true;
    }

    private void InitializeVmu()
    {
        Trace.TraceInformation($"Initialising empty VMU {LogicalPort}...");
        using var input = new MemoryStream(DefaultVmu, writable: false);
        using var compressed = new ZLibStream(input, CompressionMode.Decompress);
        int decodedSize = 0;
        bool decoded = false;
        try
        {
            decodedSize = compressed.ReadAtLeast(FlashData, FlashData.Length, false);
            decoded = compressed.ReadByte() == -1;
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
        }
        Sh4HostRuntime.Verify(decoded);
        Sh4HostRuntime.Verify(decodedSize == FlashData.Length);
        FullSave();
    }

    internal override void OnSetup()
    {
        Array.Clear(FlashData);
        Array.Clear(LcdData);
        string readPath = MapleHostStorage.GetVmuPath(LogicalPort, false);
        bool readOpened = false;
        using (Stream? input = MapleHostStorage.OpenFile(readPath, "rb"))
        {
            if (input is null)
            {
                Trace.TraceInformation($"Unable to open VMU file \"{readPath}\", creating new file");
            }
            else
            {
                readOpened = true;
                int count = 0;
                try
                {
                    count = input.ReadAtLeast(FlashData, FlashData.Length, false);
                }
                catch (IOException)
                {
                }
                if (count != FlashData.Length)
                    Trace.TraceWarning($"Failed to read the VMU file \"{readPath}\" from disk");
            }
        }
        string writePath = MapleHostStorage.GetVmuPath(LogicalPort, true);
        try
        {
            File = new FileStream(writePath, FileMode.Open, FileAccess.ReadWrite);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try
            {
                File = new FileStream(writePath, FileMode.Create, FileAccess.ReadWrite);
            }
            catch (Exception createError) when (createError is IOException or UnauthorizedAccessException)
            {
                Trace.TraceError($"Failed to create VMU save file \"{writePath}\"");
            }
            if (File is not null && readOpened && FullSave())
                MapleHostStorage.Remove(readPath);
        }

        byte sum = 0;
        foreach (byte value in FlashData)
            sum |= value;
        if (sum == 0)
            InitializeVmu();
        _fullSaveNeeded = false;
    }

    public override void Dispose()
    {
        try
        {
            File?.Dispose();
        }
        catch (IOException)
        {
        }
        finally
        {
            try
            {
                Array.Clear(LcdData);
                UpdateMapleLinkScreen();
            }
            finally
            {
                base.Dispose();
            }
        }
    }

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_1_Storage | MFID_2_LCD | MFID_3_Clock);
                W32(0x403f7e7e);
                W32(0x00100500);
                W32(0x00410f00);
                W8(0xff);
                W8(0);
                WString(SegaVmuName, 30);
                WString(SegaBrand, 60);
                W16(0x007c);
                W16(0x0082);
                if (command == MDC_AllStatusReq)
                {
                    WBytes("Version 1.005,1999/04/15,315-6208-03,SEGA Visual Memory System BIOS Produced by "u8);
                    return MDRS_DeviceStatusAll;
                }
                return MDRS_DeviceStatus;

            case MDCF_GetMediaInfo:
            {
                uint function = R32();
                switch (function)
                {
                    case MFID_1_Storage:
                        Debug.WriteLine($"VMU {LogicalPort} GetMediaInfo storage");
                        W32(MFID_1_Storage);
                        if (BinaryPrimitives.ReadUInt16LittleEndian(FlashData.AsSpan(0xff * 512 + 0x40)) != 0xff)
                        {
                            W16(0xff);
                            W16(0);
                            W16(0xff);
                            W16(0xfe);
                            W16(1);
                            W16(0xfd);
                            W16(0xd);
                            W8(0);
                            W8(0);
                            W16(0xc8);
                            W16(0x1f);
                            W32(0);
                        }
                        else
                        {
                            WBytes(FlashData.AsSpan(0xff * 512 + 0x40, 24));
                        }
                        return MDRS_DataTransfer;

                    case MFID_2_LCD:
                        uint partition = R32();
                        if (partition != 0)
                        {
                            Trace.TraceInformation($"VMU: MDCF_GetMediaInfo -> bad input |{partition:X8}|, returning MDRE_UnknownCmd");
                            return MDRE_UnknownCmd;
                        }
                        Debug.WriteLine($"VMU {LogicalPort} GetMediaInfo LCD");
                        W32(MFID_2_LCD);
                        W8(47);
                        W8(31);
                        W8(1 << 4);
                        W8(2);
                        return MDRS_DataTransfer;

                    default:
                        Trace.TraceInformation($"VMU: MDCF_GetMediaInfo -> Bad function used |{function:X8}|, returning -2");
                        return MDRE_UnknownFunction;
                }
            }

            case MDCF_BlockRead:
            {
                uint function = R32();
                switch (function)
                {
                    case MFID_1_Storage:
                        W32(MFID_1_Storage);
                        uint location = R32();
                        uint block = BinaryPrimitives.ReverseEndianness(location) & 0xffff;
                        W32(location);
                        if (block > 255)
                        {
                            Debug.WriteLine($"Block read : {block}");
                            Debug.WriteLine("BLOCK READ ERROR");
                            block &= 255;
                        }
                        else
                        {
                            Debug.WriteLine($"VMU {LogicalPort} block read: Block {block} addr {block * 512:x} len 512");
                        }
                        WBytes(FlashData.AsSpan((int)block * 512, 512));
                        return MDRS_DataTransfer;

                    case MFID_2_LCD:
                        Debug.WriteLine($"VMU {LogicalPort} read LCD");
                        W32(MFID_2_LCD);
                        W32(R32());
                        WBytes(FlashData.AsSpan(0, 192));
                        return MDRS_DataTransfer;

                    case MFID_3_Clock:
                        if (R32() != 0)
                        {
                            Trace.TraceInformation("VMU: Block read: MFID_3_Clock : invalid params");
                            return MDRE_TransmitAgain;
                        }
                        W32(MFID_3_Clock);
                        DateTime now = DateTime.Now;
                        W8((uint)(now.Year % 256));
                        W8((uint)(now.Year / 256));
                        W8((uint)now.Month);
                        W8((uint)now.Day);
                        W8((uint)now.Hour);
                        W8((uint)now.Minute);
                        W8((uint)now.Second);
                        W8(0);
                        Debug.WriteLine($"VMU: CLOCK Read-> datetime is {now:yyyy/MM/dd ~ HH:mm:ss}!");
                        return MDRS_DataTransfer;

                    default:
                        Trace.TraceInformation($"VMU: cmd MDCF_BlockRead -> Bad function |{function:X8}| used, returning -2");
                        return MDRE_UnknownFunction;
                }
            }

            case MDCF_BlockWrite:
            {
                uint function = R32();
                switch (function)
                {
                    case MFID_1_Storage:
                    {
                        uint location = BinaryPrimitives.ReverseEndianness(R32());
                        uint block = location & 0xffff;
                        uint phase = (location >> 16) & 0xff;
                        uint address = block * 512 + phase * (512 / 4);
                        uint length = ReadCount;
                        Debug.WriteLine($"VMU {LogicalPort} block write: Block {block} Phase {phase} addr {address:x} len {length}");
                        if (address + length > FlashData.Length)
                        {
                            Trace.TraceInformation($"Failed to write VMU {LogicalPort}: overflow");
                            Skip(length);
                            return MDRE_FileError;
                        }
                        Span<byte> bytes = FlashData.AsSpan((int)address, (int)length);
                        RBytes(bytes);
                        if (File is not null)
                        {
                            if (_fullSaveNeeded)
                            {
                                if (!FullSave())
                                    return MDRE_FileError;
                            }
                            else
                            {
                                try
                                {
                                    File.Seek(address, SeekOrigin.Begin);
                                    if (bytes.IsEmpty)
                                    {
                                        Trace.TraceError($"Failed to save VMU {LogicalPort}: I/O error");
                                        return MDRE_FileError;
                                    }
                                    File.Write(bytes);
                                }
                                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                                {
                                    Trace.TraceError($"Failed to save VMU {LogicalPort}: I/O error");
                                    return MDRE_FileError;
                                }
                            }
                        }
                        return MDRS_DeviceReply;
                    }

                    case MFID_2_LCD:
                        Debug.WriteLine($"VMU {LogicalPort} LCD write");
                        R32();
                        RBytes(LcdData);
                        for (int y = 0; y < 32; y++)
                        {
                            int destination = y * 48;
                            int source = 6 * y + 5;
                            for (int x = 0; x < 6; x++)
                            {
                                byte column = LcdData[source--];
                                for (int bit = 0; bit < 8; bit++)
                                {
                                    _lcdDataDecoded[destination++] = (column & 1) != 0 ? (byte)0 : (byte)0xff;
                                    column >>= 1;
                                }
                            }
                        }
                        Config.SetImage(_lcdDataDecoded);
                        RelayMapleLink();
                        return MDRS_DeviceReply;

                    case MFID_3_Clock:
                        if (R32() != 0 || ReadCount != 8)
                        {
                            Trace.TraceInformation($"VMU {LogicalPort} clock write invalid params: rcount {ReadCount}");
                            return MDRE_TransmitAgain;
                        }
                        Span<byte> time = stackalloc byte[8];
                        RBytes(time);
                        Debug.WriteLine($"VMU: CLOCK Write-> datetime is {time[0] + time[1] * 256:D4}/{time[2]:D2}/{time[3]:D2} ~ {time[4]:D2}:{time[5]:D2}:{time[6]:D2}! Nothing set tho ...");
                        return MDRS_DeviceReply;

                    default:
                        Trace.TraceInformation($"VMU: command MDCF_BlockWrite -> Unknown function {function:x}");
                        return MDRE_UnknownFunction;
                }
            }

            case MDCF_GetLastError:
                return MDRS_DeviceReply;

            case MDCF_SetCondition:
                switch (R32())
                {
                    case MFID_3_Clock:
                        byte on = R8();
                        byte duration = R8();
                        R16();
                        Trace.TraceInformation($"BEEP: {on}/{duration}");
                        AicaSoundGenerator.VmuBeep(on, duration);
                        RelayMapleLink();
                        return MDRS_DeviceReply;

                    default:
                        Trace.TraceInformation("VMU: command MDCF_SetCondition -> Bad function used, returning MDRE_UnknownFunction");
                        return MDRE_UnknownFunction;
                }

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                AicaSoundGenerator.VmuBeep(0, 0);
                return MDRS_DeviceReply;

            default:
                Debug.WriteLine($"Unknown MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }

    internal override ReadOnlyMemory<byte>? GetData() => FlashData;
}

internal sealed class MapleMicrophone : MapleBase
{
    private uint _gain;
    private bool _sampling;
    private bool _eightKhz;

    public override void Dispose()
    {
        try
        {
            if (_sampling)
                MapleAudioRecording.Stop();
        }
        finally
        {
            base.Dispose();
        }
    }

    internal override MapleDeviceType DeviceType => Microphone;

    internal override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        writer.Write(_gain);
        writer.Write(_sampling);
        writer.Write(_eightKhz);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        if (_sampling)
            MapleAudioRecording.Stop();
        base.Deserialize(reader, version);
        _gain = reader.ReadUInt32();
        _sampling = reader.ReadBoolean();
        _eightKhz = reader.ReadBoolean();
        if (version < 818)
        {
            Span<byte> obsolete = stackalloc byte[480 - sizeof(uint) - sizeof(bool) * 2];
            reader.BaseStream.ReadExactly(obsolete);
        }
        if (_sampling)
            MapleAudioRecording.Start(_eightKhz);
    }

    internal override void OnSetup()
    {
        _gain = 0xf;
        _sampling = false;
        _eightKhz = false;
    }

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                Debug.WriteLine("maple_microphone::dma MDC_DeviceRequest");
                W32(MFID_4_Mic);
                W32(0xf0000000);
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString(SegaMicName, 30);
                WString(SegaBrand, 60);
                W16(0x012c);
                W16(0x012c);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;

            case MDC_DeviceReset:
                Debug.WriteLine("maple_microphone::dma MDC_DeviceReset");
                if (_sampling)
                    MapleAudioRecording.Stop();
                OnSetup();
                return MDRS_DeviceReply;

            case MDCF_MICControl:
            {
                uint function = R32();
                if (function != MFID_4_Mic)
                {
                    Trace.TraceInformation($"maple_microphone::dma UNHANDLED function 0x{function:x8}");
                    return MDRE_UnknownFunction;
                }

                uint subcommand = R8();
                uint dt1 = R8();
                ushort dt23 = R16();
                switch (subcommand)
                {
                    case 0x01:
                        _gain = dt1;
                        W32(MFID_4_Mic);
                        Span<byte> data = stackalloc byte[240 * 2];
                        uint samples = MapleAudioRecording.Record(data, 240);
                        if ((samples & 1) != 0)
                            data.Slice((int)(samples * 2), 2).Clear();
                        W8((_sampling ? 4u : 0u) | (_eightKhz ? 1u : 0u));
                        W8(_gain);
                        W8(0);
                        W8(samples);
                        WBytes(data[..(int)(((samples + 1) >> 1) << 2)]);
                        return MDRS_DataTransfer;

                    case 0x02:
                        Debug.WriteLine($"maple_microphone::dma MDCF_MICControl Basic_Control DT1 {dt1:x2}");
                        _eightKhz = ((dt1 >> 2) & 3) == 1;
                        if (((dt1 & 0x80) == 0x80) != _sampling)
                        {
                            if (_sampling)
                                MapleAudioRecording.Stop();
                            else
                                MapleAudioRecording.Start(_eightKhz);
                            _sampling = (dt1 & 0x80) == 0x80;
                        }
                        return MDRS_DeviceReply;

                    case 0x03:
                        _gain = dt1;
                        Debug.WriteLine($"maple_microphone::dma MDCF_MICControl set gain {_gain:x}");
                        return MDRS_DeviceReply;

                    case 0x04:
                        Debug.WriteLine($"maple_microphone::dma MDCF_MICControl EXTU_BIT 0x{dt1:x8}");
                        return MDRS_DeviceReply;

                    case 0x05:
                        Debug.WriteLine($"maple_microphone::dma MDCF_MICControl Volume_Mode 0x{dt1:x8}");
                        return MDRS_DeviceReply;

                    case MDRE_TransmitAgain:
                        Trace.TraceWarning("maple_microphone::dma MDCF_MICControl MDRE_TransmitAgain");
                        return MDRS_DeviceReply;

                    default:
                        Trace.TraceInformation($"maple_microphone::dma UNHANDLED DT1 {dt1:x2} DT23 {dt23:x4}");
                        return MDRE_UnknownFunction;
                }
            }

            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"maple_microphone::dma UNHANDLED MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }
}

internal sealed unsafe class MaplePurupuru : MapleBase
{
    private ushort _ast = 19;
    private ushort _astMs = 5000;
    private uint _vibset;

    internal override MapleDeviceType DeviceType => PurupuruPack;

    internal override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        writer.Write(_ast);
        writer.Write(_astMs);
        writer.Write(_vibset);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        _ast = reader.ReadUInt16();
        _astMs = reader.ReadUInt16();
        _vibset = reader.ReadUInt32();
    }

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_8_Vibration);
                W32(0x00000101);
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString(SegaPurupuruName, 30);
                WString(SegaBrand, 60);
                W16(0x00c8);
                W16(0x0640);
                if (command == MDC_AllStatusReq)
                {
                    WBytes("Version 1.000,1998/11/10,315-6211-AH   ,Vibration Motor:1,Fm:4 - 30Hz,Pow:7     "u8);
                    return MDRS_DeviceStatusAll;
                }
                return MDRS_DeviceStatus;

            case MDCF_GetCondition:
                W32(MFID_8_Vibration);
                W32(_vibset);
                return MDRS_DataTransfer;

            case MDCF_GetMediaInfo:
                W32(MFID_8_Vibration);
                W32(0x3b07e010);
                return MDRS_DataTransfer;

            case MDCF_BlockRead:
                W32(MFID_8_Vibration);
                W32(0);
                W16(2);
                W16(_ast);
                return MDRS_DataTransfer;

            case MDCF_BlockWrite:
                _ast = InMessage->Data[10];
                _astMs = (ushort)(_ast * 250 + 250);
                RelayMapleLink();
                return MDRS_DeviceReply;

            case MDCF_SetCondition:
                _vibset = InMessage->ReadData<uint>(1);
                byte positive = (byte)((_vibset >> 8) & 7);
                byte negative = (byte)((_vibset >> 12) & 7);
                byte frequency = (byte)((_vibset >> 16) & 0xff);
                short increment = (short)((_vibset >> 24) & 0xff);
                if ((_vibset & 0x8000) != 0)
                    increment = (short)-increment;
                else if ((_vibset & 0x0800) == 0)
                    increment = 0;
                bool continuous = (_vibset & 1) != 0;
                float power = (float)Math.Min((positive + negative) / 7.0, 1.0);
                uint duration;
                if (frequency > 0 && (!continuous || increment != 0))
                    duration = (uint)Math.Min(1000 * (increment != 0 ? Math.Abs(increment) * Math.Max(positive, negative) : 1) / frequency, _astMs);
                else
                    duration = _astMs;
                float inclination;
                if (increment == 0 || power == 0)
                    inclination = 0;
                else
                    inclination = (float)(frequency / (1000.0 * increment * Math.Max(positive, negative)));
                Config.SetVibration(power, inclination, duration);
                RelayMapleLink();
                return MDRS_DeviceReply;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"UNKOWN MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }
}

internal sealed class MapleKeyboard : MapleBase
{
    internal override MapleDeviceType DeviceType => Keyboard;

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_6_Keyboard);
                W8((byte)MapleSettings.Input.KeyboardLanguage);
                switch (MapleSettings.Input.KeyboardLanguage)
                {
                    case DreamcastKeyboardLayout.Jp:
                        W8(2);
                        break;
                    case DreamcastKeyboardLayout.Us:
                        W8(5);
                        break;
                    default:
                        W8(6);
                        break;
                }
                W8(0);
                W8(0x80);
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString(SegaKeyboardName, 30);
                WString(SegaBrand, 60);
                W16(0x01ae);
                W16(0x01f5);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;

            case MDCF_GetCondition:
                Span<byte> keys = stackalloc byte[6];
                Config.GetKeyboardInput(out byte shift, keys);
                W32(MFID_6_Keyboard);
                W8(shift);
                W8(0);
                foreach (byte key in keys)
                    W8(key);
                return MDRS_DataTransfer;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"Keyboard: unknown MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }
}

internal sealed class MapleMouseDevice : MapleBase
{
    internal override MapleDeviceType DeviceType => Mouse;

    private static ushort ConvertDelta(int delta) => (ushort)Math.Min(0x3ff, Math.Max(0, delta + 0x200));

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_9_Mouse);
                W32(0x00070e00);
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString(SegaMouseName, 30);
                WString(SegaBrand, 60);
                W16(0x0190);
                W16(0x01f4);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;

            case MDCF_GetCondition:
                Config.GetMouseInput(out byte buttons, out int x, out int y, out int wheel);
                W32(MFID_9_Mouse);
                W8(buttons);
                W8(0);
                W8(0);
                W8(0);
                W16(ConvertDelta(x));
                W16(ConvertDelta(y));
                W16(ConvertDelta(wheel));
                W16(ConvertDelta(0));
                W16(ConvertDelta(0));
                W16(ConvertDelta(0));
                W16(ConvertDelta(0));
                W16(ConvertDelta(0));
                return MDRS_DataTransfer;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"Mouse: unknown MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }
}

internal class MapleLightGun : MapleBase
{
    protected virtual uint TransformKeyCode(uint keyCode)
    {
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        if ((keyCode & ButtonReload) == 0)
            keyCode &= ~ButtonA;
        return keyCode | 0xff01;
    }

    internal override MapleDeviceType DeviceType => LightGun;

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_7_LightGun | MFID_0_Input);
                W32(0);
                W32(0xfe000000);
                W32(0);
                W8(1);
                W8(0);
                WString(SegaLightGunName, 30);
                WString(SegaBrand, 60);
                W16(0x0069);
                W16(0x0120);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;

            case MDCF_GetCondition:
                PlainJoystickState state = new();
                Config.GetInput(state);
                W32(MFID_0_Input);
                W16(TransformKeyCode(state.Keys));
                W16(0);
                W32(0x80808080);
                return MDRS_DataTransfer;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"Light gun: unknown MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }

    internal override bool GetLightGunPosition()
    {
        PlainJoystickState state = new();
        Config.GetInput(state);
        Config.GetAbsCoordinates(out int x, out int y);
        if ((state.Keys & ButtonReload) == 0)
            PvrScanGenerator.ReadLightgunPosition(-1, -1);
        else
            PvrScanGenerator.ReadLightgunPosition(x, y);
        return true;
    }
}

internal sealed class MapleAtomiswaveLightGun : MapleLightGun
{
    protected override uint TransformKeyCode(uint keyCode)
    {
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Up | AtomiswaveKey.Down));
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Left | AtomiswaveKey.Right));
        return (keyCode & (uint)AtomiswaveKey.Trigger) == 0 ? ~(uint)AtomiswaveKey.Button0 : uint.MaxValue;
    }
}

internal sealed class MapleMaracasController : MapleSegaController
{
    protected override uint GetCapabilities() => 0x0f093c00;
    protected override ushort GetButtonState(PlainJoystickState state) => (ushort)(state.Keys | 0xf6f0);
    internal override MapleDeviceType DeviceType => MaracasController;
    protected override uint GetAnalogAxis(int index, PlainJoystickState state) => index < 2 || index > 5 ? 0u : state.Joy[index - 2];
    protected override string DeviceName => MaracasControllerName;
    protected override uint GetCurrent(bool maximum) => maximum ? 0x0546u : 0x044cu;
}

internal sealed class MapleFishingController : MapleSegaController
{
    private uint _analogToDpad = uint.MaxValue;

    protected override uint GetCapabilities() => 0xfe063f00;

    protected override ushort GetButtonState(PlainJoystickState state)
    {
        byte x = state.Joy[(int)PlainJoystickAxis.X1];
        if (x < 0x30)
        {
            _analogToDpad &= ~DpadLeft;
            _analogToDpad |= DpadRight;
        }
        else if (x > 0xd0)
        {
            _analogToDpad &= ~DpadRight;
            _analogToDpad |= DpadLeft;
        }
        else
        {
            if (x >= 0x40)
                _analogToDpad |= DpadLeft;
            if (x <= 0xc0)
                _analogToDpad |= DpadRight;
        }

        byte y = state.Joy[(int)PlainJoystickAxis.Y1];
        if (y < 0x30)
        {
            _analogToDpad &= ~DpadUp;
            _analogToDpad |= DpadDown;
        }
        else if (y > 0xd0)
        {
            _analogToDpad &= ~DpadDown;
            _analogToDpad |= DpadUp;
        }
        else
        {
            if (y >= 0x40)
                _analogToDpad |= DpadUp;
            if (y <= 0xc0)
                _analogToDpad |= DpadDown;
        }

        uint keyCode = state.Keys & _analogToDpad;
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        return (ushort)(keyCode | 0xf901);
    }

    internal override MapleDeviceType DeviceType => FishingController;

    protected override uint GetAnalogAxis(int index, PlainJoystickState state) => index switch
    {
        0 => state.Trigger[(int)PlainJoystickTrigger.R],
        1 => state.Joy[(int)PlainJoystickAxis.X3],
        2 => state.Joy[(int)PlainJoystickAxis.X1],
        3 => state.Joy[(int)PlainJoystickAxis.Y1],
        4 => state.Joy[(int)PlainJoystickAxis.X2],
        5 => state.Joy[(int)PlainJoystickAxis.Y2],
        _ => 0x80
    };

    protected override string DeviceName => FishingControllerName;
    protected override uint GetCurrent(bool maximum) => maximum ? 0x0960u : 0x0258u;
}

internal sealed class MaplePopnMusicController : MapleSegaController
{
    protected override uint GetCapabilities() => 0xff060000;
    protected override ushort GetButtonState(PlainJoystickState state) => (ushort)(state.Keys | 0xf100);
    internal override MapleDeviceType DeviceType => PopnMusicController;
    protected override uint GetAnalogAxis(int index, PlainJoystickState state) => index is 0 or 1 ? 0u : 0x80u;
    protected override string DeviceName => PopnMusicControllerName;
    protected override uint GetCurrent(bool maximum) => maximum ? 0x012cu : 0x00aau;
}

internal sealed class MapleRacingController : MapleSegaController
{
    protected override uint GetCapabilities() => 0xfe000700;

    protected override ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        if (state.Joy[(int)PlainJoystickAxis.X1] < 0x40)
            keyCode &= ~DpadLeft;
        else if (state.Joy[(int)PlainJoystickAxis.X1] > 0xbe)
            keyCode &= ~DpadRight;
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        return (ushort)(keyCode | 0xff01);
    }

    internal override MapleDeviceType DeviceType => RacingController;

    protected override uint GetAnalogAxis(int index, PlainJoystickState state) => index switch
    {
        0 => state.Trigger[(int)PlainJoystickTrigger.R],
        1 => state.Trigger[(int)PlainJoystickTrigger.L],
        2 => state.Joy[(int)PlainJoystickAxis.X1],
        _ => 0x80
    };

    protected override string DeviceName => RacingControllerName;
    protected override uint GetCurrent(bool maximum) => maximum ? 0x0226u : 0x01b8u;
}

internal sealed class MapleDenshaController : MapleSegaController
{
    protected override uint GetCapabilities() => 0xff0f3f00;
    protected override ushort GetButtonState(PlainJoystickState state) => (ushort)(state.Keys | 0xf000);
    internal override MapleDeviceType DeviceType => DenshaDeGoController;

    protected override uint GetAnalogAxis(int index, PlainJoystickState state)
    {
        if (index is 2 or 3)
            return 0;
        if (index is 0 or 1 or 4 or 5)
            return 0xff;
        return 0xff;
    }

    protected override string DeviceName => DenshaControllerName;
    protected override uint GetCurrent(bool maximum) => maximum ? 0x01f4u : 0x00dcu;
}

internal sealed class MapleFullController : MapleSegaController
{
    protected override uint GetCapabilities() => 0xffff3f00;

    protected override ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        MutualExclusion(ref keyCode, Dpad2Up | Dpad2Down);
        MutualExclusion(ref keyCode, Dpad2Left | Dpad2Right);
        return (ushort)keyCode;
    }

    protected override uint GetAnalogAxis(int index, PlainJoystickState state)
    {
        if (index is 4 or 5)
        {
            sbyte x = (sbyte)(state.Joy[(int)PlainJoystickAxis.X2] - 128);
            sbyte y = (sbyte)(state.Joy[(int)PlainJoystickAxis.Y2] - 128);
            LimitJoystickMagnitude(128, ref x, ref y);
            return (uint)((index == 4 ? x : y) + 128);
        }
        return base.GetAnalogAxis(index, state);
    }

    protected override string DeviceName => "Dreamcast PantherDC Controller";
    internal override MapleDeviceType DeviceType => SegaControllerXl;
}

internal sealed unsafe class MapleDreamParaParaController : MapleDevice
{
    private const ushort Start = 1 << 0;
    private const ushort Left = 1 << 1;
    private const ushort Select = 1 << 2;
    private const ushort Right = 1 << 3;
    private const ushort ArrowUpperLeft = 1 << 9;
    private const ushort ArrowUp = 1 << 10;
    private const ushort ArrowLeft = 1 << 11;
    private const ushort ArrowUpperRight = 1 << 12;
    private const ushort ArrowRight = 1 << 15;

    private static ushort Unshift(uint value)
    {
        ushort result = 0;
        for (int input = 1, output = 0; input < 32; input += 2, output++)
        {
            if ((value & (1u << input)) != 0)
                result |= (ushort)(1 << output);
        }
        return result;
    }

    internal override MapleDeviceType DeviceType => DreamParaParaController;

    private ushort GetState()
    {
        ushort result = 0;
        PlainJoystickState state = new();
        Config.GetInput(state);
        if ((state.Keys & ButtonStart) != 0)
            result |= Start;
        if ((state.Keys & DpadLeft) != 0)
            result |= Left;
        if ((state.Keys & ButtonReload) != 0)
            result |= Select;
        if ((state.Keys & DpadRight) != 0)
            result |= Right;
        if ((state.Keys & ButtonA) != 0)
            result |= ArrowLeft;
        if ((state.Keys & ButtonB) != 0)
            result |= ArrowUpperLeft;
        if ((state.Keys & ButtonX) != 0)
            result |= ArrowUp;
        if ((state.Keys & ButtonY) != 0)
            result |= ArrowUpperRight;
        if ((state.Keys & ButtonC) != 0)
            result |= ArrowRight;
        return result;
    }

    internal override uint RawDma(uint* input, uint inputLength, uint* output)
    {
        uint outputLength = 0;
        if (input[0] == 0x08000000)
        {
            *output++ = 0x80888888;
            Span<byte> name = new(output, 24);
            name.Clear();
            "Flycast DreamParaPara"u8.CopyTo(name);
            outputLength = 4 + 24;
        }
        else
        {
            uint state = (ushort)~GetState();
            byte method = (byte)((Unshift(input[0]) >> 11) & 3);
            uint value14 = (byte)Unshift(input[0]);
            uint value18 = Unshift(input[1]);
            uint key0 = value18 & 0xff;
            uint key1 = value18 >> 8;
            uint checksum = 0;
            output[0] = 0;
            output[1] = 0;

            switch (method)
            {
                case 0:
                    output[1] |= ((state & 0xff) ^ key1) << 24;
                    output[0] |= (((state >> 8) & 0xff) ^ key0) << 8;
                    output[1] |= (((state >> 16) & 0xff) ^ key1) << 16;
                    output[0] |= (((state >> 24) & 0xff) ^ key0) << 16;
                    checksum |= (value14 & 0xf) << 4;
                    checksum |= value14 >> 4;
                    checksum ^= key0;
                    checksum |= (value18 & 0xff & key1 & 0xf8) << 5;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[0] |= checksum & 0x00ff;
                    break;

                case 1:
                    output[1] |= (state & 0xff) << 8;
                    output[1] |= (((state >> 8) & 0xff) ^ key1) << 16;
                    output[1] |= ((state >> 16) & 0xff) ^ key0;
                    output[1] |= ((state >> 24) & 0xff) << 24;
                    checksum |= value14 ^ key1;
                    checksum |= ((value14 | key0) & 0x1f) << 8;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[0] |= checksum & 0x00ff;
                    break;

                case 2:
                    output[1] |= ((state & 0xff) ^ key1) << 24;
                    output[1] |= (((state >> 8) & 0xff) ^ key1) << 8;
                    output[1] |= ((state >> 16) & 0xff) << 16;
                    output[0] |= ((state >> 24) & 0xff) ^ key0;
                    checksum |= (value14 & 0xc0) >> 6;
                    checksum |= (value14 & 0x3f) << 2;
                    checksum |= (value18 & 0x7c) << 6;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[1] |= checksum & 0x00ff;
                    break;

                case 3:
                    output[1] |= (state & 0xff) << 8;
                    output[1] |= ((state >> 8) & 0xff) ^ key0;
                    output[0] |= ((state >> 16) & 0xff) << 16;
                    output[1] |= (((state >> 24) & 0xff) ^ key1) << 24;
                    checksum |= ~key1 & 0xff;
                    checksum |= ((key0 ^ value14) & 0x1f) << 8;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[1] |= (checksum & 0x00ff) << 16;
                    break;
            }
            outputLength = 8;
        }

        Sh4HostRuntime.Verify((byte)(outputLength / 4) * 4 == outputLength);
        return outputLength;
    }
}

internal static partial class MapleDevices
{
    internal static MapleDevice? Create(MapleDeviceType type)
    {
        switch (type)
        {
            case SegaController:
                if (!MapleSettings.Platform.IsAtomiswave)
                    return new MapleSegaController();
                return new MapleAtomiswaveController();
            case Microphone:
                return new MapleMicrophone();
            case SegaVmu:
                return new MapleSegaVmu();
            case PurupuruPack:
                return new MaplePurupuru();
            case Keyboard:
                return new MapleKeyboard();
            case Mouse:
                return new MapleMouseDevice();
            case LightGun:
                if (!MapleSettings.Platform.IsAtomiswave)
                    return new MapleLightGun();
                return new MapleAtomiswaveLightGun();
            case NaomiJamma:
                return MapleMie.Create();
            case TwinStick:
                return new MapleTwinStick();
            case AsciiStick:
                return new MapleAsciiStick();
            case MaracasController:
                return new MapleMaracasController();
            case FishingController:
                return new MapleFishingController();
            case PopnMusicController:
                return new MaplePopnMusicController();
            case RacingController:
                return new MapleRacingController();
            case DenshaDeGoController:
                return new MapleDenshaController();
            case SegaControllerXl:
                return new MapleFullController();
            case DreamParaParaController:
                return new MapleDreamParaParaController();
            case RfidReaderWriter:
                return MapleRfidReaderWriter.Create();
            default:
                Trace.TraceError($"Invalid device type {(int)type}");
                break;
        }
        return null;
    }
}

internal sealed unsafe class MapleLinkVmu : MapleSegaVmu
{
    private readonly bool[] _cachedBlocks = new bool[256];
    private bool _userNotified;

    internal override void OnSetup()
    {
        Array.Clear(_cachedBlocks);
        if (File is not null)
        {
            try
            {
                File.Dispose();
            }
            catch (IOException)
            {
            }
            finally
            {
                File = null;
            }
        }
        Array.Clear(FlashData);
        Array.Clear(LcdData);
    }

    protected override bool FullSave()
    {
        Debug.WriteLine("Full save ignored for MapleLink VMU");
        return true;
    }

    internal override void Serialize(BinaryWriter writer)
    {
        throw new InvalidDataException("Can't save linked VMU data");
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        Span<byte> savedData = stackalloc byte[128 * 1024];
        FlashData.AsSpan().CopyTo(savedData);
        base.Deserialize(reader, version);
        savedData.CopyTo(FlashData);
    }

    private MapleLink? GetMapleLink()
    {
        MapleLink? link = MapleLink.GetMapleLink(BusId, BusPort);
        if (link is null)
            Trace.TraceError($"MapleLinkVmu[{LogicalPort}]: MapleLink is null");
        return link;
    }

    private uint ReadBlock(uint block)
    {
        if (_cachedBlocks[block])
            return MDRS_JVSNone;
        MapleLink? link = GetMapleLink();
        if (link is null)
            return MDRS_JVSNone;

        MapleMessage request = default;
        request.Command = (byte)MDCF_BlockRead;
        request.Origin = InMessage->Origin;
        request.Destination = InMessage->Destination;
        request.PushData(MFID_1_Storage);
        request.PushData(block << 24);
        if (link.SendReceive(request, out MapleMessage reply) && reply.Size == 130)
        {
            Debug.WriteLine($"MapleLinkVmu[{LogicalPort}]: read block {block}");
            new ReadOnlySpan<byte>(reply.Data + 8, 4 * 128).CopyTo(FlashData.AsSpan((int)block * 4 * 128));
            _cachedBlocks[block] = true;
        }
        else
        {
            Trace.TraceError($"Failed to read VMU {LogicalPort}: I/O error");
            return MDRE_FileError;
        }
        return MDRS_JVSNone;
    }

    protected override uint Dma(uint command)
    {
        if (ReadCount >= 4)
        {
            uint function = InMessage->ReadData<uint>(0);
            if (function == MFID_1_Storage)
            {
                switch (command)
                {
                    case MDCF_BlockWrite:
                    {
                        if (!_userNotified)
                        {
                            Sh4HostNotifications.Notify("ATTENTION: You are saving to a physical VMU", 6000,
                                "Do not disconnect the VMU or close the game");
                            _userNotified = true;
                        }
                        MapleLink? link = GetMapleLink();
                        if (link is null)
                            return MDRE_FileError;
                        if (!link.SendReceive(*InMessage, out MapleMessage reply))
                        {
                            Trace.TraceError($"Failed to write VMU {LogicalPort}: I/O error");
                            return MDRE_FileError;
                        }
                        if (reply.Command != MDRS_DeviceReply)
                            return reply.Command;
                        byte block = InMessage->Data[7];
                        _cachedBlocks[block] = true;
                        Debug.WriteLine($"MapleLinkVmu[{LogicalPort}]: write block {block}");
                        break;
                    }

                    case MDCF_BlockRead:
                    {
                        byte block = InMessage->Data[7];
                        uint result = ReadBlock(block);
                        if (result != MDRS_JVSNone)
                            return result;
                        break;
                    }

                    case MDCF_GetMediaInfo:
                        ReadBlock(255);
                        break;

                    case MDCF_GetLastError:
                    {
                        MapleLink? link = GetMapleLink();
                        if (link is null)
                            return MDRE_FileError;
                        if (!link.HandleGetLastError(*InMessage))
                        {
                            Trace.TraceError($"MapleLinkVmu[{LogicalPort}]::GetLastError: I/O error");
                            return MDRE_FileError;
                        }
                        break;
                    }

                    default:
                        break;
                }
            }
        }
        return base.Dma(command);
    }

    internal override bool LinkStatus() => MapleLink.GetMapleLink(BusId, BusPort)?.IsConnected ?? false;
}

internal static partial class MapleDevices
{
    internal static void CreateMapleLinkVmu(uint bus, uint port)
    {
        Trace.TraceInformation($"MapleLinkVmu created on {bus},{port}");
        new MapleLinkVmu().Setup(bus, port);
    }
}
