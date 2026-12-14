using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using System.Diagnostics;


namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;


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
