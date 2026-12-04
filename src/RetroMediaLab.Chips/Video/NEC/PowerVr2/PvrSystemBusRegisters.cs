using System.Diagnostics;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollySystemBus;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

internal static unsafe partial class PvrSystemBusRegisters
{
    private static void WriteSbChannel2Start(uint address, uint data)
    {
        if ((data & 1) != 0)
            Sh4DreamcastRuntime.AddressSpace.DmaRegisters.StartChannel2();
        else if (SB_C2DST != 0)
            Sh4DreamcastRuntime.AddressSpace.DmaRegisters.Channel2StopRequested = true;
    }

    private static void DoPvrDma()
    {
        uint source = SB_PDSTAR;
        uint destination = SB_PDSTAP;
        uint length = SB_PDLEN;
        Sh4AddressSpace memory = Sh4DreamcastRuntime.AddressSpace;
        uint[] dmaRegisters = memory.DmaRegisters.Registers;
        uint operation = dmaRegisters[16];

        if (0x8201 != (operation & 0xFFFF8201))
        {
            Trace.TraceInformation($"DMAC: DMAOR has invalid settings ({operation:X}) !");
            SB_PDST = 0;
            return;
        }

        uint first = 0x08000000 | ((SB_PDAPRO & 0x7f) << 20);
        uint end = 0x08100000 + (((SB_PDAPRO >> 8) & 0x7f) << 20);
        SB_PDSTARD = source;
        SB_PDSTAPD = destination;
        SB_PDLEND = 0;
        if (source < first || source >= end || (source >> 26) != 3)
        {
            SB_PDST = 0;
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.PvrDmaInvalidAddress);
            return;
        }
        uint allowed = Math.Min(length, end - source);
        Debug.WriteLine($"PVR-DMA {source:x} {(SB_PDDIR != 0 ? "<-" : "->")} {destination:x} len {length:x}");
        if (SB_PDDIR != 0)
            memory.CopyBlockWithoutMmu(source, destination, allowed);
        else
            memory.CopyBlockWithoutMmu(destination, source, allowed);

        SB_PDSTARD += allowed;
        SB_PDSTAPD += allowed;
        SB_PDLEND = allowed;
        if (allowed < length)
        {
            SB_PDST = 0;
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.PvrDmaOverrun);
            return;
        }

        dmaRegisters[0] = source + length;
        dmaRegisters[3] |= 2;
        dmaRegisters[2] = 0;
        SB_PDST = 0;
        HollyInterruptController.RaiseInterrupt(HollyInterruptId.PvrDma);
    }

    private static void WriteSbPvrDmaStart(uint address, uint data)
    {
        if ((data & 1) != 0)
        {
            SB_PDST = 1;
            DoPvrDma();
        }
    }

    private static uint CalculateStartLinkAddress()
    {
        bool wide = SB_SDWLT != 0;
        uint result = ReadSortRam(unchecked(SB_SDSTAW + SB_SDDIV * (wide ? 4u : 2u)), wide);
        SB_SDDIV++;
        return result;
    }

    private static uint ReadSortRam(uint address, bool wide)
    {
        var memory = Sh4DreamcastRuntime.AddressSpace;
        uint offset = address & memory.RamMask;
        uint size = wide ? 4u : 2u;
        if (size <= memory.RamSize - offset)
        {
            byte* pointer = (byte*)Unsafe.AsPointer(ref Sh4AddressSpace.MainRam[offset]);
            return wide ? Unsafe.ReadUnaligned<uint>(pointer) : Unsafe.ReadUnaligned<ushort>(pointer);
        }
        uint value = 0;
        for (int i = 0; i < size; i++)
            value |= (uint)Sh4AddressSpace.MainRam[(offset + (uint)i) & memory.RamMask] << (8 * i);
        return value;
    }

    private static void SubmitSortBursts(uint offset, uint count)
    {
        var memory = Sh4DreamcastRuntime.AddressSpace;
        const uint burstSize = 32;
        while (count != 0)
        {
            uint contiguous = Math.Min(count, (memory.RamSize - offset) / burstSize);
            if (contiguous != 0)
            {
                PowerVr2Ta.VertexData((Sh4StoreQueueBuffer*)Unsafe.AsPointer(ref Sh4AddressSpace.MainRam[offset]), contiguous);
                offset = (offset + contiguous * burstSize) & memory.RamMask;
                count -= contiguous;
            }
            else
            {
                Sh4StoreQueueBuffer burst = default;
                byte* data = (byte*)&burst;
                for (uint i = 0; i < burstSize; i++)
                    data[i] = Sh4AddressSpace.MainRam[(offset + i) & memory.RamMask];
                PowerVr2Ta.VertexData(&burst, 1);
                offset = (offset + burstSize) & memory.RamMask;
                count--;
            }
        }
    }

    private static void DoSortDma()
    {
        Debug.WriteLine($"Sort-DMA SB_SDSTAW {SB_SDSTAW:x} SB_SDDIV {SB_SDDIV:x} SB_SDBAAW {SB_SDBAAW:x}");
        SB_SDDIV = 0;
        uint linkAddress = CalculateStartLinkAddress();
        // Brent's detector follows the actual traversal without allocating one entry per packet.
        ulong checkpoint = 0;
        ulong distance = 0;
        ulong power = 1;
        bool haveCheckpoint = false;

        while (SB_SDST != 0 && linkAddress != 2)
        {
            uint ramMask = Sh4DreamcastRuntime.AddressSpace.RamMask;
            uint offset = SB_SDLAS == 1 ? unchecked(linkAddress * 32) : linkAddress & ~31u;
            uint effectiveAddress = unchecked(SB_SDBAAW + offset) & ramMask;
            uint tablePosition = unchecked(SB_SDSTAW + SB_SDDIV * (SB_SDWLT == 0 ? 2u : 4u)) & ramMask;
            ulong state = ((ulong)tablePosition << 32) | (linkAddress == 1 ? uint.MaxValue : effectiveAddress);
            if (!haveCheckpoint)
            {
                checkpoint = state;
                haveCheckpoint = true;
            }
            else if (state == checkpoint)
            {
                Debug.WriteLine($"Sort-DMA cyclic list at {effectiveAddress:X8}, table {tablePosition:X8}");
                return;
            }
            else if (++distance == power)
            {
                checkpoint = state;
                power <<= 1;
                distance = 0;
            }

            if (linkAddress == 1)
            {
                linkAddress = CalculateStartLinkAddress();
                continue;
            }

            uint burstCount = ReadSortRam(unchecked(effectiveAddress + 0x18), wide: true);
            // Sega System Architecture, Current Data Size: 4..255, or 0 for 8192 bytes.
            if (burstCount == 0)
                burstCount = 256;
            else if (burstCount < 4 || burstCount > 255)
            {
                Debug.WriteLine($"Sort-DMA invalid data size at {effectiveAddress:X8}");
                return;
            }
            linkAddress = ReadSortRam(unchecked(effectiveAddress + 0x1C), wide: true);
            SubmitSortBursts(effectiveAddress, burstCount);
        }

        if (SB_SDST == 0)
            return;
        SB_SDST = 0;
        SB_SDSTAW += 32;
        HollyInterruptController.RaiseInterrupt(HollyInterruptId.PvrSortDma);
    }

    private static void WriteSbSortDmaStart(uint address, uint data)
    {
        if ((data & 1) == 0)
        {
            // Transfers run synchronously. A stalled traversal has no queued work to drain.
            SB_SDST = 0;
        }
        else if (SB_SDST == 0)
        {
            SB_SDST = 1;
            DoSortDma();
        }
    }

    internal static partial void Init()
    {
        Registers.SetWriteHandler<uint>(SB_PDST_addr, WriteSbPvrDmaStart);
        Registers.SetWriteHandler<uint>(SB_C2DST_addr, WriteSbChannel2Start);
        Registers.SetWriteHandler<uint>(SB_SDST_addr, WriteSbSortDmaStart);
    }

    internal static partial void Term()
    {
    }

    internal static partial void Reset(bool hard)
    {
    }
}
