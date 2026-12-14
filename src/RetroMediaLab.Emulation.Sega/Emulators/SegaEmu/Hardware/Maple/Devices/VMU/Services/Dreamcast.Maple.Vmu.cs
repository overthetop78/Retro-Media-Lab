using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal partial class DreamcastMapleVmu(Action<int, int, EmulationPeripheralScreen?> publishScreen) : MapleHostedPeripheral(SegaVmu)
{
    private const int ScreenWidth = 48;
    private const int ScreenHeight = 32;
    private const string SegaVmuName = "Visual Memory";
    private const string SegaBrand = "Produced By or Under License From SEGA ENTERPRISES,LTD.";

    protected FileStream? File;
    protected readonly byte[] FlashData = new byte[128 * 1024];
    protected readonly byte[] LcdData = new byte[192];
    private readonly byte[] _lcdDataDecoded = new byte[ScreenWidth * ScreenHeight];
    private bool _fullSaveNeeded;

    private void PublishScreen()
    {
        var pixels = new byte[ScreenWidth * ScreenHeight];
        for (int row = 0; row < ScreenHeight; row++)
            _lcdDataDecoded.AsSpan((ScreenHeight - 1 - row) * ScreenWidth, ScreenWidth)
                .CopyTo(pixels.AsSpan(row * ScreenWidth, ScreenWidth));
        publishScreen(BusId, BusPort, new EmulationPeripheralScreen(BusId, BusPort, ScreenWidth, ScreenHeight, pixels));
    }

    protected override void WriteState(BinaryWriter writer)
    {
        writer.Write(FlashData);
        writer.Write(LcdData);
        writer.Write(_lcdDataDecoded);
    }

    protected override void ReadState(BinaryReader reader, int version)
    {
        reader.BaseStream.ReadExactly(FlashData);
        reader.BaseStream.ReadExactly(LcdData);
        reader.BaseStream.ReadExactly(_lcdDataDecoded);
        PublishScreen();
        foreach (byte value in LcdData)
        {
            if (value != 0)
            {
                UpdateMapleLinkScreen();
                break;
            }
        }
        _fullSaveNeeded = true;
    }

    private void UpdateMapleLinkScreen()
    {
        if (!HasPhysicalLink)
            return;
        MapleMessage message = default;
        message.Command = (byte)MDCF_BlockWrite;
        message.Destination = MaplePort;
        message.Origin = (byte)(BusId << 6);
        message.PushData(MFID_2_LCD);
        message.PushData(0u);
        message.PushData((ReadOnlySpan<byte>)LcdData);
        SendPhysicalFrame(message);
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

    protected void InitializeScreen()
    {
        Array.Fill(_lcdDataDecoded, (byte)0xff);
        PublishScreen();
    }

    private void InitializeVmu()
    {
        Trace.TraceInformation($"Initialising empty VMU {LogicalPort}...");
        DreamcastVmuImage.Initialize(FlashData);
        FullSave();
    }

    protected override void Initialize()
    {
        Array.Clear(FlashData);
        Array.Clear(LcdData);
        (File, string? previousPath) = DreamcastHostStorage.OpenVmu(LogicalPort, FlashData);
        if (previousPath is not null && FullSave())
            DreamcastHostStorage.RemoveVmuFile(previousPath);

        byte sum = 0;
        foreach (byte value in FlashData)
            sum |= value;
        if (sum == 0)
            InitializeVmu();
        _fullSaveNeeded = false;
        InitializeScreen();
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
                publishScreen(BusId, BusPort, null);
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
                        PublishScreen();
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
                        SetTone(on, duration);
                        RelayMapleLink();
                        return MDRS_DeviceReply;

                    default:
                        Trace.TraceInformation("VMU: command MDCF_SetCondition -> Bad function used, returning MDRE_UnknownFunction");
                        return MDRE_UnknownFunction;
                }

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                SetTone(0, 0);
                return MDRS_DeviceReply;

            default:
                Debug.WriteLine($"Unknown MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }

    protected override ReadOnlyMemory<byte>? GetPersistentData() => FlashData;
}

internal sealed unsafe class DreamcastMapleLinkVmu(Action<int, int, EmulationPeripheralScreen?> publishScreen)
    : DreamcastMapleVmu(publishScreen)
{
    private readonly bool[] _cachedBlocks = new bool[256];
    private bool _userNotified;

    protected override void Initialize()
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
        InitializeScreen();
    }

    protected override bool FullSave()
    {
        Debug.WriteLine("Full save ignored for MapleLink VMU");
        return true;
    }

    protected override void WriteState(BinaryWriter writer)
    {
        throw new InvalidDataException("Can't save linked VMU data");
    }

    protected override void ReadState(BinaryReader reader, int version)
    {
        Span<byte> savedData = stackalloc byte[128 * 1024];
        FlashData.AsSpan().CopyTo(savedData);
        base.ReadState(reader, version);
        savedData.CopyTo(FlashData);
    }

    private bool CheckPhysicalLink()
    {
        bool connected = HasPhysicalLink;
        if (!connected)
            Trace.TraceError($"MapleLinkVmu[{LogicalPort}]: MapleLink is null");
        return connected;
    }

    private uint ReadBlock(uint block)
    {
        if (_cachedBlocks[block])
            return MDRS_JVSNone;
        if (!CheckPhysicalLink())
            return MDRS_JVSNone;

        MapleMessage request = default;
        request.Command = (byte)MDCF_BlockRead;
        request.Origin = InMessage->Origin;
        request.Destination = InMessage->Destination;
        request.PushData(MFID_1_Storage);
        request.PushData(block << 24);
        if (ExchangePhysicalFrame(request, out MapleMessage reply) && reply.Size == 130)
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
                        if (!CheckPhysicalLink())
                            return MDRE_FileError;
                        if (!ExchangePhysicalFrame(*InMessage, out MapleMessage reply))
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
                        if (!CheckPhysicalLink())
                            return MDRE_FileError;
                        if (!HandlePhysicalError(*InMessage))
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

    protected override bool IsLinkReady() => IsPhysicalLinkConnected;
}
