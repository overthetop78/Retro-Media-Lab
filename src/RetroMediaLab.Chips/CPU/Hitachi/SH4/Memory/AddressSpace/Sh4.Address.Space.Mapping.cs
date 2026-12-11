using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static nuint GetBlockMapping(uint address, out uint contiguousBytes)
    {
        nuint mapping = MemoryInformation[address >> 24];
        nuint pointer = mapping & ~(nuint)HandlerMax;
        contiguousBytes = 0x01000000 - (address & 0x00ffffff);
        if (pointer == 0)
            return 0;

        uint mask = uint.MaxValue >> (int)(mapping & HandlerMax);
        uint offset = address & mask;
        contiguousBytes = Math.Min(contiguousBytes - 1, mask - offset) + 1;
        return pointer + offset;
    }

    private static uint FindMask(uint mask)
    {
        uint allBits = uint.MaxValue;
        uint shift = 0;
        while (mask != allBits >> (int)shift)
            shift++;
        return shift;
    }

    internal void MapHandler(int handler, uint start, uint end)
    {
        Debug.Assert(start < 0x100);
        Debug.Assert(end < 0x100);
        Debug.Assert(start <= end);
        for (uint i = start; i <= end; i++)
            MemoryInformation[i] = (nuint)handler;
    }

    internal void MapBlock(nuint address, uint start, uint end, uint mask)
    {
        Debug.Assert(start < 0x100);
        Debug.Assert(end < 0x100);
        Debug.Assert(start <= end);
        Debug.Assert((address & 0xFF) == 0);
        Debug.Assert(address != 0);
        uint offset = 0;
        for (uint i = start; i <= end; i++)
        {
            MemoryInformation[i] = address + (offset & mask) + FindMask(mask) - (offset & mask);
            offset += 0x1000000;
        }
    }

    internal void MirrorMapping(uint newRegion, uint start, uint size)
    {
        uint end = start + size - 1;
        Debug.Assert(start < 0x100);
        Debug.Assert(end < 0x100);
        Debug.Assert(start <= end);
        Debug.Assert(!(start >= newRegion && end <= newRegion));
        uint destination = newRegion;
        for (uint i = start; i <= end; i++)
        {
            MemoryInformation[destination & 0xFF] = MemoryInformation[i & 0xFF];
            destination++;
        }
    }

    internal void InitializeAddressMap()
    {
        Array.Clear(ReadHandlers8);
        Array.Clear(ReadHandlers16);
        Array.Clear(ReadHandlers32);
        Array.Clear(WriteHandlers8);
        Array.Clear(WriteHandlers16);
        Array.Clear(WriteHandlers32);
        Array.Clear(MemoryInformation);
        _lastRegisteredHandler = 0;

        int defaultHandler = RegisterHandler(null, null, null, null, null, null);
        Debug.Assert(defaultHandler == 0);
    }

    internal void TerminateAddressMap()
    {
    }


}
