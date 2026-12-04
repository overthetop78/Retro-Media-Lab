using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollyInterruptId;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollySystemBus;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static unsafe partial class MapleInterface
{
    private enum MaplePattern : uint
    {
        Start,
        SdckbOccupy = 2,
        Reset,
        SdckbOccupyCancel,
        Nop = 7
    }

    internal static readonly MapleDevice?[,] Devices = new MapleDevice?[MapleDevices.PortCount, 6];

    private static int _schedulerId;
    internal static int SchedulerId => _schedulerId;

    internal static bool DdtPendingReset;
    internal static readonly List<(uint Address, int Start, int Count)> DmaOut = new();
    private static uint[] _replyWords = [];
    private static int _replyWordCount;
    // DMA RAM occupies area 3 (26 offset bits). A START descriptor consumes
    // two control words and at least one request word, and yields at most one reply.
    internal const int MaximumDmaReplyCount = (1 << 26) / (3 * sizeof(uint));
    internal const int MaximumDmaReplyWords = MaximumDmaReplyCount * DmaOutputWordCount;

    internal static void ClearDmaReplies()
    {
        DmaOut.Clear();
        _replyWordCount = 0;
    }

    internal static Span<uint> ReserveDmaReply(uint address, int count)
    {
        if ((uint)count > DmaOutputWordCount)
            throw new System.IO.InvalidDataException("Maple DMA reply length");
        if (DmaOut.Count >= MaximumDmaReplyCount || _replyWordCount > MaximumDmaReplyWords - count)
            throw new System.IO.InvalidDataException("Maple DMA reply total");
        int start = _replyWordCount;
        int end = checked(start + count);
        if (end > _replyWords.Length)
        {
            int growth = _replyWords.Length <= Array.MaxLength / 2 ? _replyWords.Length * 2 : Array.MaxLength;
            Array.Resize(ref _replyWords, Math.Min(MaximumDmaReplyWords,
                Math.Max(end, Math.Max(DmaOutputWordCount, growth))));
        }
        DmaOut.Add((address, start, count));
        _replyWordCount = end;
        return _replyWords.AsSpan(start, count);
    }

    internal static ReadOnlySpan<uint> GetDmaReply(int start, int count) =>
        _replyWords.AsSpan(start, count);
    internal static bool SdckbOccupied;

    internal static partial void VBlank()
    {
        if ((SB_MDEN & 1) != 0)
        {
            if (SB_MDTSEL == 1)
            {
                if (DdtPendingReset)
                {
                    Debug.WriteLine("DDT vblank ; reset pending");
                }
                else
                {
                    SB_MDST = 1;
                    DoDma();
                    if (((SB_MSYS >> 12) & 1) != 0)
                        DdtPendingReset = true;
                }
            }
            else
            {
                DdtPendingReset = false;
                if (SdckbOccupied)
                    Schedule(0, 0, 0, 0);
            }
            SdckbOccupied = false;
        }
        if (MapleSettings.Platform.IsConsole)
            HandleReconnect();
    }

    private static void WriteMshtcl(uint address, uint data)
    {
        if ((data & 1) != 0)
            DdtPendingReset = false;
    }

    private static void WriteMdst(uint address, uint data)
    {
        if ((data & 1) != 0)
        {
            if ((SB_MDEN & 1) != 0)
            {
                SB_MDST = 1;
                DoDma();
            }
        }
    }

    private static void WriteMden(uint address, uint data)
    {
        SB_MDEN = data & 1;
        if ((data & 1) == 0 && SB_MDST != 0)
            Trace.TraceInformation("Maple DMA abort ?");
    }

#if STRICT_MODE
    private static bool CheckMdapro(uint address)
    {
        uint area = (address >> 26) & 7;
        uint bottom = (((SB_MDAPRO >> 8) & 0x7f) << 20) | 0x08000000;
        uint top = ((SB_MDAPRO & 0x7f) << 20) | 0x080fffe0;
        if (area != 3 || address < bottom || address > top)
        {
            Trace.TraceInformation($"MAPLE ERROR : Invalid address: {address:x8}. SB_MDAPRO: {(SB_MDAPRO >> 8) & 0x7f:x} {SB_MDAPRO & 0x7f:x}");
            return false;
        }
        return true;
    }

    private static void WriteMdstar(uint address, uint data)
    {
        SB_MDSTAR = data & 0x1fffffe0;
        if (!CheckMdapro(SB_MDSTAR))
            HollyInterruptController.RaiseInterrupt(MapleInvalidAddress);
    }
#endif

    private static uint GetPort(uint address)
    {
        for (int i = 0; i < 6; i++)
            if (((1u << i) & address) != 0)
                return (uint)i;
        return 5;
    }

    private static readonly uint[] LastKeys = new uint[MapleDevices.PortCount];
    internal const int DmaOutputWordCount = 1024 / sizeof(uint);
    private static readonly uint[] InputBuffer = new uint[1024 / sizeof(uint)];

    private static void DoDma()
    {
        Sh4HostRuntime.Verify((SB_MDEN & 1) != 0);
        Sh4HostRuntime.Verify((SB_MDST & 1) != 0);

        Debug.WriteLine($"Maple: DoMapleDma SB_MDSTAR={SB_MDSTAR:x}");
        uint address = SB_MDSTAR;
#if STRICT_MODE
        if (!CheckMdapro(address))
        {
            HollyInterruptController.RaiseInterrupt(MapleInvalidAddress);
            SB_MDST = 0;
            return;
        }
#endif

        MapleMachine.RefreshInput?.Invoke(MapleConfiguration.InputState);
        if (MapleSettings.Platform.IsNaomi)
        {
            for (int i = 0; i < MapleConfiguration.InputState.Length; i++)
            {
                uint keys = MapleConfiguration.InputState[i].Keys;
                if ((keys & (uint)DreamcastKey.ButtonInsertCard) == 0 && (LastKeys[i] & (uint)DreamcastKey.ButtonInsertCard) != 0)
                    MapleArcadeDevices.Require().InsertCard(i);
                LastKeys[i] = keys;
            }
        }

        bool swapMsb = SB_MMSEL == 0;
        uint transferOut = 0;
        uint transferIn = 0;
        bool last = false;
        uint* output = stackalloc uint[DmaOutputWordCount];
        while (!last)
        {
            uint header1 = Sh4DreamcastRuntime.AddressSpace.Read32WithoutMmu(address);
            uint header2 = Sh4DreamcastRuntime.AddressSpace.Read32WithoutMmu(address + 4) & 0x1fffffe0;

            last = (header1 >> 31) == 1;
            uint payloadLength = (header1 & 0xff) + 1;
            var operation = (MaplePattern)((header1 >> 8) & 7);
            uint bus = (header1 >> 16) & 3;

            switch (operation)
            {
                case MaplePattern.Start:
                {
#if STRICT_MODE
                    if (!CheckMdapro(header2) || !CheckMdapro(address + (2 + payloadLength) * sizeof(uint) - 1))
                    {
#else
                    if (Sh4DreamcastRuntime.AddressSpace.GetMemoryPointer(header2, 1) == null)
                    {
                        Trace.TraceInformation($"DMA Error: destination not in system ram: {header2:x}");
#endif
                        header2 = 0;
                    }

                    uint* data = (uint*)Sh4DreamcastRuntime.AddressSpace.GetMemoryPointer(address + 8, payloadLength * sizeof(uint));
                    if (data == null && (Sh4DreamcastRuntime.AddressSpace.GetMemoryPointer(address + 8, 1) == null
                        || payloadLength * sizeof(uint) > 0x10000000u - (address + 8)))
                    {
                        Trace.TraceWarning($"MAPLE ERROR : INVALID SB_MDSTAR value 0x{address:X}");
                        SB_MDST = 0;
                        ClearDmaReplies();
                        return;
                    }
                    uint rawHeader = data != null ? data[0] : Sh4DreamcastRuntime.AddressSpace.Read32WithoutMmu(address + 8);
                    uint frameHeader = swapMsb ? BinaryPrimitives.ReverseEndianness(rawHeader) : rawHeader;
                    uint command = frameHeader & 0xff;
                    uint recipient = (frameHeader >> 8) & 0xff;

                    uint port = 5;
                    MapleDevice? device = Devices[bus, 5];
                    if (device is not null && MapleConfiguration.GetPortCount(device.DeviceType) != 0)
                    {
                        port = GetPort(recipient);
                        if (port != 5)
                            device = Devices[bus, port];
                    }

                    if (device is not null)
                    {
                        uint outputLength;
                        fixed (uint* input = InputBuffer)
                        {
                            if (swapMsb || data == null)
                            {
                                for (uint i = 0; i < payloadLength; i++)
                                {
                                    uint value = data != null ? data[i]
                                        : Sh4DreamcastRuntime.AddressSpace.Read32WithoutMmu(address + 8 + i * sizeof(uint));
                                    input[i] = swapMsb ? BinaryPrimitives.ReverseEndianness(value) : value;
                                }
                                data = input;
                            }
                            outputLength = device.RawDma(data, payloadLength * sizeof(uint), output);
                        }
                        transferIn += payloadLength * sizeof(uint) + 3;
                        transferOut += outputLength + 3;
#if STRICT_MODE
                        if (!CheckMdapro(unchecked(header2 + outputLength - 1)))
                        {
                            HollyInterruptController.RaiseInterrupt(MapleOverrun);
                            SB_MDST = 0;
                            ClearDmaReplies();
                            return;
                        }
#endif
                        if (swapMsb)
                            for (uint i = 0; i < outputLength / 4; i++)
                                output[i] = BinaryPrimitives.ReverseEndianness(output[i]);
                        int wordCount = checked((int)(outputLength / sizeof(uint)));
                        new ReadOnlySpan<uint>(output, wordCount).CopyTo(ReserveDmaReply(header2, wordCount));
                    }
                    else
                    {
                        if (port != 5 && command != 1)
                            Trace.TraceInformation($"MAPLE: Unknown device bus {bus} port {port} cmd {command} reci {recipient}");
                        ReserveDmaReply(header2, 1)[0] = uint.MaxValue;
                    }

                    address += (2 + payloadLength) * sizeof(uint);
                    break;
                }

                case MaplePattern.SdckbOccupy:
                {
                    MapleDevice? device = Devices[(header1 >> 16) & 3, 5];
                    if (device is not null)
                    {
                        SdckbOccupied = SdckbOccupied || device.GetLightGunPosition();
                        transferIn++;
                    }
                    address += sizeof(uint);
                    break;
                }

                case MaplePattern.SdckbOccupyCancel:
                    SdckbOccupied = false;
                    address += sizeof(uint);
                    break;

                case MaplePattern.Reset:
                    address += sizeof(uint);
                    transferIn++;
                    break;

                case MaplePattern.Nop:
                    address += sizeof(uint);
                    break;

                default:
                    Trace.TraceInformation($"MAPLE: Unknown maple_op == {(uint)operation} length {payloadLength * 4}");
                    address += sizeof(uint);
                    break;
            }
        }

        if (!SdckbOccupied)
        {
            uint cycles = Sh4Scheduler.CyclesForTransfer(transferIn, 2_000_000 / 8);
            cycles += Sh4Scheduler.CyclesForTransfer(transferOut, 740_000 / 8);
            cycles = Math.Min(cycles, (uint)Sh4Scheduler.MainClock);
            Sh4DreamcastRuntime.Scheduler.Request(_schedulerId, (int)cycles);
        }
    }

    private static int Schedule(int tag, int cycles, int jitter, nint argument)
    {
        if ((SB_MDEN & 1) != 0)
        {
            foreach (var (address, start, count) in DmaOut)
            {
                if (address == 0)
                {
                    HollyInterruptController.RaiseInterrupt(MapleOverrun);
                    continue;
                }
                if (count == 0)
                    continue;
                uint size = (uint)count * sizeof(uint);
                if ((address >> 26) != 3 || size > 0x10000000u - address
                    || Sh4DreamcastRuntime.AddressSpace.GetMemoryPointer(address, 1) == null
                    || Sh4DreamcastRuntime.AddressSpace.GetMemoryPointer(address + size - 1, 1) == null)
                {
                    HollyInterruptController.RaiseInterrupt(MapleOverrun);
                    continue;
                }
                ReadOnlySpan<uint> payload = GetDmaReply(start, count);
                fixed (uint* data = payload)
                    Sh4DreamcastRuntime.AddressSpace.WriteBlockWithoutMmu(address, data, size);
            }
            SB_MDST = 0;
            HollyInterruptController.RaiseInterrupt(MapleDma);
        }
        else
        {
            Trace.TraceInformation("WARNING: MAPLE DMA ABORT");
            SB_MDST = 0;
        }
        ClearDmaReplies();
        return 0;
    }

    private static void WriteMdapro(uint address, uint data)
    {
        if ((data >> 16) == 0x6155)
            SB_MDAPRO = data & 0x00007f7f;
    }

    internal static partial void Init()
    {
        Registers.SetWriteHandler<uint>(SB_MDST_addr, WriteMdst);
        Registers.SetWriteHandler<uint>(SB_MDEN_addr, WriteMden);
        Registers.SetWriteHandler<uint>(SB_MSHTCL_addr, WriteMshtcl);
        Registers.SetWriteOnly<uint>(SB_MDAPRO_addr, WriteMdapro);
#if STRICT_MODE
        Registers.SetWriteHandler<uint>(SB_MDSTAR_addr, WriteMdstar);
#endif

        _schedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, Schedule);
    }

    private static ulong _reconnectTime;

    internal static partial void Reset(bool hard)
    {
        DdtPendingReset = false;
        SB_MDTSEL = 0;
        SB_MDEN = 0;
        SB_MDST = 0;
        SB_MSYS = 0x3a980000;
        SB_MSHTCL = 0;
        SB_MDAPRO = 0x00007f00;
        SB_MMSEL = 1;
        ClearDmaReplies();
        _reconnectTime = 0;
    }

    internal static partial void Term()
    {
        MapleConfiguration.DestroyDevices();
        Sh4DreamcastRuntime.Scheduler.Unregister(_schedulerId);
        _schedulerId = -1;
    }

    internal static partial void ReconnectDevices()
    {
        MapleConfiguration.DestroyDevices();
        _reconnectTime = Sh4DreamcastRuntime.Scheduler.Now64() + Sh4Scheduler.MainClock / 10;
    }

    internal static partial void ReconnectDevice(int bus, int port)
    {
        if (port == 5)
        {
            for (int i = 0; i <= 5; i++)
            {
                MapleDevice? device = Devices[bus, i];
                Devices[bus, i] = null;
                device?.Dispose();
            }
        }
        else
        {
            MapleDevice? device = Devices[bus, port];
            Devices[bus, port] = null;
            device?.Dispose();
        }
        _reconnectTime = Sh4DreamcastRuntime.Scheduler.Now64() + Sh4Scheduler.MainClock / 10;
    }

    private static void HandleReconnect()
    {
        if (_reconnectTime != 0 && _reconnectTime <= Sh4DreamcastRuntime.Scheduler.Now64())
        {
            _reconnectTime = 0;
            MapleConfiguration.CreateDevices();
        }
    }
}
