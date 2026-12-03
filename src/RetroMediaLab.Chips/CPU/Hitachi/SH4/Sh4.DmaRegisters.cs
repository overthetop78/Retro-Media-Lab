using System.Diagnostics;
using RetroMediaLab.Chips.Dreamcast.Holly;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollySystemBus;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4DmaRegisters
{
    private const int BurstBytes = 32;
    private const uint TransferEnd = 2;
    private const uint AddressError = 4;
    private const uint OperationAddress = 0xFFA00040;
    // Sega System Architecture (1999-09-03), p.22: TA burst writes peak at 640 MB/s.
    // This is the uncontended minimum per 32-byte packet, not an exact bus model:
    // FIFO waits and C2DPRYC/C2DMAXL arbitration (p.291) are not represented here.
    private static readonly int BurstWriteCycles = (int)Sh4Scheduler.CyclesForTransfer(BurstBytes, 640_000_000);
    internal int Channel2ScheduleId { get; private set; } = -1;
    internal bool Channel2StopRequested { get; set; }

    internal uint Channel2Control => Registers[11];

    internal uint DmaOperation { set => SetValue(OperationAddress, value); }

    private static readonly Sh4InterruptId[] ChannelInterrupts =
    [
        Sh4InterruptId.DmacDmte0, Sh4InterruptId.DmacDmte1,
        Sh4InterruptId.DmacDmte2, Sh4InterruptId.DmacDmte3
    ];

    internal unsafe void StartChannel2()
    {
        if (SB_C2DST != 0)
            return;
        uint operation = Registers[16];
        uint source = Registers[8] & 0x1FFFFFE0;
        uint length = SB_C2DLEN;

        if ((operation & OperationMask) != 0x8201)
        {
            Trace.TraceInformation($"DMAC: DMAOR has invalid settings ({operation:X}) !");
            return;
        }

        if (source >> 26 != 3)
        {
            Trace.TraceWarning($"DMAC: invalid source address {Registers[8]:x} dest {SB_C2DSTAT:x} len {SB_C2DLEN:x}");
            Registers[16] |= AddressError;
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.Ch2Dma);
            return;
        }

        SB_C2DST = 1;
        Debug.WriteLine($">> DMAC: Ch2 DMA SRC={source:X} DST={SB_C2DSTAT:X} LEN={SB_C2DLEN:X}");
        Channel2StopRequested = false;
        _memory.Scheduler.Request(Channel2ScheduleId, BurstWriteCycles);
    }

    private int RunChannel2(int tag, int cycles, int jitter, nint argument)
    {
        uint bursts = Channel2StopRequested ? 1u : 1u + (uint)jitter / (uint)BurstWriteCycles;
        if (!TransferChannel2(Math.Min(SB_C2DLEN, bursts * BurstBytes)))
        {
            Registers[16] |= AddressError;
            SB_C2DST = 0;
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.Ch2Dma);
            return 0;
        }
        if (SB_C2DLEN != 0)
        {
            if (Channel2StopRequested)
                SB_C2DST = 0;
            else
                _memory.Scheduler.Request(Channel2ScheduleId, BurstWriteCycles - jitter % BurstWriteCycles);
            return 0;
        }

        Registers[11] |= TransferEnd;
        SB_C2DST = 0;
        HollyInterruptController.RaiseInterrupt(HollyInterruptId.Ch2Dma);
        return 0;
    }

    private unsafe bool TransferChannel2(uint bytes)
    {
        uint address = SB_C2DSTAT;
        bool texture = (address & 0x01000000) != 0;
        bool linear = ((address & 0x02000000) != 0 ? SB_LMMODE1 : SB_LMMODE0) == 0;
        uint remaining = bytes;
        while (remaining != 0)
        {
            uint source = Registers[8] & 0x1FFFFFE0;
            if (source >> 26 != 3 || _memory.RamSize == 0)
                return false;
            uint count = Math.Min(remaining, _memory.RamSize - (source & _memory.RamMask));
            count = Math.Min(count, 0x10000000u - source);
            byte* data = _memory.GetMemoryPointer(source, count);
            if (count == 0 || data == null)
                return false;
            if (!texture)
            {
                PvrMemory.TaWrite(address & 0x01FFFFE0, (Sh4StoreQueueBuffer*)data, count / BurstBytes);
            }
            else
            {
                uint offset = address & 0x00FFFFFF;
                count = Math.Min(count, 0x01000000u - offset);
                if (linear)
                    _memory.CopyBlockWithoutMmu(0xA4000000 | offset, source, count);
                else
                    for (uint i = 0; i < count; i += sizeof(uint))
                        PvrMemory.Write32(0xA5000000 + offset + i, _memory.Read32WithoutMmu(source + i), internalWrite: false);
                address = (address & 0xFF000000) | ((offset + count) & 0x00FFFFFF);
                SB_C2DSTAT = address;
            }

            Registers[8] += count;
            Registers[10] = (Registers[10] - count / BurstBytes) & 0xFFFFFF;
            SB_C2DLEN -= count;
            remaining -= count;
        }
        return true;
    }

    private void WriteChannelControl(int channel, uint value)
    {
        int index = channel * 4;
        uint control = value & (channel < 2 ? 0xFF0FFFF7u : 0xFF0AFFF7u);
        Registers[index + 3] = control;

        if ((control & 3) == 1 && (Registers[16] & 1) != 0)
        {
            if ((control >> 8 & 15) == 4)
            {
                uint transferSize = control >> 4 & 7;
                uint sourceMode = control >> 12 & 3;
                uint destinationMode = control >> 14 & 3;
                if (transferSize > 4 || sourceMode == 3 || destinationMode == 3)
                {
                    // Reserved encodings do not start a transfer or assert TE.
                    Trace.TraceWarning($"DMAC: reserved manual mode ch:{channel} TS:{transferSize} SM:{sourceMode} DM:{destinationMode}");
                    _interrupts.SetPending(ChannelInterrupts[channel], (control & TransferEnd) != 0);
                    _interrupts.SetMask(ChannelInterrupts[channel], (control & 4) != 0);
                    return;
                }
                Debug.WriteLine($"DMAC: Manual DMA ch:{channel} TS:{transferSize} src: {Registers[index]:X8} dst: {Registers[index + 1]:X8} len: {Registers[index + 2]:X8} SM: {sourceMode}, DM: {destinationMode}");
                uint source = Registers[index];
                uint length = Registers[index + 2];
                uint destination = Registers[index + 1];
                int sourceStep;
                int destinationStep;
                switch (sourceMode)
                {
                    case 1:
                        sourceStep = 1;
                        break;
                    case 2:
                        sourceStep = -1;
                        break;
                    default:
                        sourceStep = 0;
                        break;
                }
                switch (destinationMode)
                {
                    case 1:
                        destinationStep = 1;
                        break;
                    case 2:
                        destinationStep = -1;
                        break;
                    default:
                        destinationStep = 0;
                        break;
                }

                switch (transferSize)
                {
                    case 0:
                        sourceStep *= sizeof(ulong);
                        destinationStep *= sizeof(ulong);
                        for (; length != 0; length--)
                        {
                            ulong data = _memory.Read64(source);
                            _memory.Write64(destination, data);
                            source = unchecked(source + (uint)sourceStep);
                            destination = unchecked(destination + (uint)destinationStep);
                        }
                        break;
                    case 1:
                        for (; length != 0; length--)
                        {
                            byte data = _memory.Read8(source);
                            _memory.Write8(destination, data);
                            source = unchecked(source + (uint)sourceStep);
                            destination = unchecked(destination + (uint)destinationStep);
                        }
                        break;
                    case 2:
                        sourceStep *= sizeof(ushort);
                        destinationStep *= sizeof(ushort);
                        for (; length != 0; length--)
                        {
                            ushort data = _memory.Read16(source);
                            _memory.Write16(destination, data);
                            source = unchecked(source + (uint)sourceStep);
                            destination = unchecked(destination + (uint)destinationStep);
                        }
                        break;
                    case 4:
                        length *= BurstBytes / sizeof(uint);
                        goto default;
                    default:
                        sourceStep *= sizeof(uint);
                        destinationStep *= sizeof(uint);
                        for (; length != 0; length--)
                        {
                            uint data = _memory.Read32(source);
                            _memory.Write32(destination, data);
                            source = unchecked(source + (uint)sourceStep);
                            destination = unchecked(destination + (uint)destinationStep);
                        }
                        break;
                }

                Registers[index + 3] |= TransferEnd;
                Registers[index] = source;
                Registers[index + 1] = destination;
                Registers[index + 2] = length;
            }

            _interrupts.SetPending(ChannelInterrupts[channel], (Registers[index + 3] & TransferEnd) != 0);
            _interrupts.SetMask(ChannelInterrupts[channel], (Registers[index + 3] & 4) != 0);
        }
    }

    internal override void Initialize()
    {
        base.Initialize();
        if (Channel2ScheduleId < 0)
            Channel2ScheduleId = _memory.Scheduler.Register(0, RunChannel2);
        SetReadWrite(0xFFA00000, 4);
        SetReadWrite(0xFFA00004, 4);
        SetReadWrite(0xFFA00008, 4, 0x00FFFFFF);
        SetWriteHandler32(0xFFA0000C, (_, value) => WriteChannelControl(0, value));

        SetReadWrite(0xFFA00010, 4);
        SetReadWrite(0xFFA00014, 4);
        SetReadWrite(0xFFA00018, 4, 0x00FFFFFF);
        SetWriteHandler32(0xFFA0001C, (_, value) => WriteChannelControl(1, value));

        SetReadWrite(0xFFA00020, 4);
        SetReadWrite(0xFFA00024, 4);
        SetReadWrite(0xFFA00028, 4, 0x00FFFFFF);
        SetWriteHandler32(0xFFA0002C, (_, value) => WriteChannelControl(2, value));

        SetReadWrite(0xFFA00030, 4);
        SetReadWrite(0xFFA00034, 4);
        SetReadWrite(0xFFA00038, 4, 0x00FFFFFF);
        SetWriteHandler32(0xFFA0003C, (_, value) => WriteChannelControl(3, value));

        SetReadWrite(OperationAddress, 4, 0x00008307);
        Reset();
    }

    internal override void Reset()
    {
        base.Reset();
        if (Channel2ScheduleId >= 0)
            _memory.Scheduler.Request(Channel2ScheduleId, -1);
        Channel2StopRequested = false;
    }

    internal override void Terminate()
    {
        _memory.Scheduler.Unregister(Channel2ScheduleId);
        Channel2ScheduleId = -1;
        base.Terminate();
    }
}
