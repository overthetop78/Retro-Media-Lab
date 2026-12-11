using RetroMediaLab.Chips.Common.Memory;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyPvrDma
{
    private uint CalculateStartLinkAddress()
    {
        bool wide = _holly.SB_SDWLT != 0;
        uint result = ReadSortRam(unchecked(_holly.SB_SDSTAW + _holly.SB_SDDIV * (wide ? 4u : 2u)), wide);
        _holly.SB_SDDIV++;
        return result;
    }

    private uint ReadSortRam(uint address, bool wide)
    {
        IHollyMemory memory = _holly.Host;
        uint offset = address & memory.RamMask;
        uint size = wide ? 4u : 2u;
        if (size <= memory.RamSize - offset)
        {
            byte* pointer = (byte*)Unsafe.AsPointer(ref _holly.Host.Ram[offset]);
            return wide ? Unsafe.ReadUnaligned<uint>(pointer) : Unsafe.ReadUnaligned<ushort>(pointer);
        }
        uint value = 0;
        for (int i = 0; i < size; i++)
            value |= (uint)_holly.Host.Ram[(offset + (uint)i) & memory.RamMask] << (8 * i);
        return value;
    }

    private void SubmitSortBursts(uint offset, uint count)
    {
        IHollyMemory memory = _holly.Host;
        const uint burstSize = 32;
        while (count != 0)
        {
            uint contiguous = Math.Min(count, (memory.RamSize - offset) / burstSize);
            if (contiguous != 0)
            {
                _holly.Graphics.SubmitSort((MemoryBurst32*)Unsafe.AsPointer(ref _holly.Host.Ram[offset]), contiguous);
                offset = (offset + contiguous * burstSize) & memory.RamMask;
                count -= contiguous;
            }
            else
            {
                MemoryBurst32 burst = default;
                byte* data = (byte*)&burst;
                for (uint i = 0; i < burstSize; i++)
                    data[i] = _holly.Host.Ram[(offset + i) & memory.RamMask];
                _holly.Graphics.SubmitSort(&burst, 1);
                offset = (offset + burstSize) & memory.RamMask;
                count--;
            }
        }
    }

    private void DoSortDma()
    {
        Debug.WriteLine($"{HollyDiagnostics.SortDMASBSDSTAW}{_holly.SB_SDSTAW:x}{HollyDiagnostics.SBSDDIV}{_holly.SB_SDDIV:x}{HollyDiagnostics.SBSDBAAW}{_holly.SB_SDBAAW:x}");
        _holly.SB_SDDIV = 0;
        uint linkAddress = CalculateStartLinkAddress();
        // Brent's detector follows the actual traversal without allocating one entry per packet.
        ulong checkpoint = 0;
        ulong distance = 0;
        ulong power = 1;
        bool haveCheckpoint = false;

        while (_holly.SB_SDST != 0 && linkAddress != 2)
        {
            uint ramMask = _holly.Host.RamMask;
            uint offset = _holly.SB_SDLAS == 1 ? unchecked(linkAddress * 32) : linkAddress & ~31u;
            uint effectiveAddress = unchecked(_holly.SB_SDBAAW + offset) & ramMask;
            uint tablePosition = unchecked(_holly.SB_SDSTAW + _holly.SB_SDDIV * (_holly.SB_SDWLT == 0 ? 2u : 4u)) & ramMask;
            ulong state = ((ulong)tablePosition << 32) | (linkAddress == 1 ? uint.MaxValue : effectiveAddress);
            if (!haveCheckpoint)
            {
                checkpoint = state;
                haveCheckpoint = true;
            }
            else if (state == checkpoint)
            {
                Debug.WriteLine($"{HollyDiagnostics.SortDMACyclicListAt}{effectiveAddress:X8}{HollyDiagnostics.Table}{tablePosition:X8}");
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

            uint burstCount = ReadSortRam(unchecked(effectiveAddress + HollyBusConstants.SortDataSizeOffset), wide: true);
            // Sega System Architecture, Current HollyDiagnostics.Data Size: 4..255, or 0 for 8192 bytes.
            if (burstCount == 0)
                burstCount = 256;
            else if (burstCount < 4 || burstCount > 255)
            {
                Debug.WriteLine($"{HollyDiagnostics.SortDMAInvalidDataSizeAt}{effectiveAddress:X8}");
                return;
            }
            linkAddress = ReadSortRam(unchecked(effectiveAddress + HollyBusConstants.SortNextLinkOffset), wide: true);
            SubmitSortBursts(effectiveAddress, burstCount);
        }

        if (_holly.SB_SDST == 0)
            return;
        _holly.SB_SDST = 0;
        _holly.SB_SDSTAW += 32;
        _holly.Interrupts.RaiseInterrupt(HollyInterruptId.PvrSortDma);
    }

    private void WriteSbSortDmaStart(uint address, uint data)
    {
        if ((data & 1) == 0)
        {
            // Transfers run synchronously. A stalled traversal has no queued work to drain.
            _holly.SB_SDST = 0;
        }
        else if (_holly.SB_SDST == 0)
        {
            _holly.SB_SDST = 1;
            DoSortDma();
        }
    }

}
