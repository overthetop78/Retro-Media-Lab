using RetroMediaLab.Chips.Common.Memory;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyPvrDma
{
    private void WriteSbChannel2Start(uint address, uint data)
    {
        if ((data & 1) != 0)
            StartChannel2();
        else if (_holly.SB_C2DST != 0)
            _holly.Host.Dma.Channel2StopRequested = true;
    }

    private unsafe void StartChannel2()
    {
        IHollyMemory memory = _holly.Host;
        IHollyCpuDma dma = _holly.Host.Dma;
        uint[] registers = dma.Registers;
        if (_holly.SB_C2DST != 0)
            return;
        uint operation = registers[DmaOperationIndex];
        uint source = registers[Channel2SourceIndex] & HollyBusConstants.PhysicalBurstAddressMask;
        uint length = _holly.SB_C2DLEN;

        if ((operation & OperationMask) != HollyBusConstants.DmaOperationValue)
        {
            Trace.TraceInformation($"{HollyDiagnostics.DMACDMAORHasInvalidSettings}{operation:X}{HollyDiagnostics.Separator}");
            return;
        }

        if (source >> 26 != 3)
        {
            Trace.TraceWarning($"{HollyDiagnostics.DMACInvalidSourceAddress}{registers[Channel2SourceIndex]:x}{HollyDiagnostics.DestinationLabel}{_holly.SB_C2DSTAT:x}{HollyDiagnostics.LengthLabel}{_holly.SB_C2DLEN:x}");
            registers[DmaOperationIndex] |= AddressError;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.Ch2Dma);
            return;
        }

        _holly.SB_C2DST = 1;
#if HOLLY_DMA_TRACE
        Debug.WriteLine($"{HollyDiagnostics.DMACCh2DMASRC}{source:X}{HollyDiagnostics.DST}{_holly.SB_C2DSTAT:X}{HollyDiagnostics.LEN}{_holly.SB_C2DLEN:X}");
#endif
        dma.Channel2StopRequested = false;
        _holly.Host.Request(dma.Channel2ScheduleId, BurstWriteCycles);
    }

    private int RunChannel2(int tag, int cycles, int jitter, nint argument)
    {
        if (_holly.SB_C2DST == 0) return 0;
        IHollyCpuDma dma = _holly.Host.Dma;
        uint[] registers = dma.Registers;
        uint delay = (uint)Math.Max(0, jitter);
        ulong bursts = dma.Channel2StopRequested ? 1UL : 1UL + delay / (uint)BurstWriteCycles;
        uint length = _holly.SB_C2DLEN == 0 ? MaximumTransferLength : _holly.SB_C2DLEN;
        if (!TransferChannel2((uint)Math.Min(length, bursts * BurstBytes)))
        {
            registers[DmaOperationIndex] |= AddressError;
            _holly.SB_C2DST = 0;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.Ch2Dma);
            return 0;
        }
        if (_holly.SB_C2DLEN != 0)
        {
            if (dma.Channel2StopRequested)
                _holly.SB_C2DST = 0;
            else
                _holly.Host.Request(dma.Channel2ScheduleId, BurstWriteCycles - (int)(delay % (uint)BurstWriteCycles));
            return 0;
        }

        registers[Channel2ControlIndex] |= TransferEnd;
        _holly.SB_C2DST = 0;
        _holly.Interrupts.RaiseInterrupt(HollyInterruptId.Ch2Dma);
        return 0;
    }

    private unsafe bool TransferChannel2(uint bytes)
    {
        IHollyMemory memory = _holly.Host;
        IHollyCpuDma dma = _holly.Host.Dma;
        uint[] registers = dma.Registers;
        uint address = _holly.SB_C2DSTAT;
        bool texture = (address & HollyBusConstants.TexturePathBit) != 0;
        bool linear = ((address & HollyBusConstants.SecondaryBusAddressBit) != 0 ? _holly.SB_LMMODE1 : _holly.SB_LMMODE0) == 0;
        uint remaining = bytes;
        while (remaining != 0)
        {
            uint source = registers[Channel2SourceIndex] & HollyBusConstants.PhysicalBurstAddressMask;
            if (source >> 26 != 3 || memory.RamSize == 0)
                return false;
            uint offsetInRam = source & memory.RamMask;
            if (offsetInRam >= memory.RamSize) return false;
            uint count = Math.Min(remaining, memory.RamSize - offsetInRam);
            count = Math.Min(count, HollyBusConstants.DmaRamAreaEndUnsigned - source);
            if (count == 0 || count % BurstBytes != 0) return false;
            byte* data = memory.GetMemoryPointer(source, count);
            if (count == 0 || data == null)
                return false;
            if (!texture)
            {
                _holly.Graphics.WriteTa(address & HollyBusConstants.TaBurstAddressMask, (MemoryBurst32*)data, count / BurstBytes);
            }
            else
            {
                uint offset = address & HollyBusConstants.DmaCounterMask;
                count = Math.Min(count, HollyBusConstants.TexturePathBitUnsigned - offset);
                if (linear)
                    memory.CopyBlockWithoutMmu(HollyBusConstants.TextureLinearWindow | offset, source, count);
                else
                    for (uint i = 0; i < count; i += sizeof(uint))
                        _holly.Graphics.WriteTexture32(HollyBusConstants.TextureInterleavedWindow + offset + i, memory.Read32WithoutMmu(source + i));
                address = (address & HollyBusConstants.AddressAreaMask) | ((offset + count) & HollyBusConstants.DmaCounterMask);
                _holly.SB_C2DSTAT = address;
            }

            registers[Channel2SourceIndex] += count;
            registers[Channel2CountIndex] = (registers[Channel2CountIndex] - count / BurstBytes) & HollyBusConstants.DmaCounterMask;
            uint length = _holly.SB_C2DLEN == 0 ? MaximumTransferLength : _holly.SB_C2DLEN;
            _holly.SB_C2DLEN = length - count;
            remaining -= count;
        }
        return true;
    }

}
