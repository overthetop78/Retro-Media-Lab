using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    internal T Read<T>(uint address) where T : unmanaged
    {
        uint page = address >> 24;
        nuint mapping = MemoryInformation[page];
        nuint pointer = mapping & ~(nuint)HandlerMax;
        if (pointer != 0)
        {
            uint mask = uint.MaxValue >> (int)(mapping & HandlerMax);
            uint offset = address & mask;
            uint remaining = (mask & 0x00ffffff) - (offset & 0x00ffffff);
            if ((uint)sizeof(T) - 1 > remaining)
                return ReadAcrossMemoryBoundary<T>(address);
            return *(T*)(pointer + offset);
        }

        int id = (int)mapping;
        switch (sizeof(T))
        {
            case 1:
                return Unsafe.BitCast<byte, T>(ReadHandlers8[id]!(address));
            case 2:
                return Unsafe.BitCast<ushort, T>(ReadHandlers16[id]!(address));
            case 4:
                return Unsafe.BitCast<uint, T>(ReadHandlers32[id]!(address));
            case 8:
            {
                ulong value = ReadHandlers32[id]!(address);
                value |= (ulong)ReadHandlers32[id]!(address + 4) << 32;
                return Unsafe.BitCast<ulong, T>(value);
            }
            default:
                Sh4HostRuntime.Die("Invalid size");
                return default;
        }
    }

    private T ReadAcrossMemoryBoundary<T>(uint address) where T : unmanaged
    {
        T value = default;
        byte* output = (byte*)&value;
        uint remaining = (uint)sizeof(T);
        while (remaining != 0)
        {
            nuint pointer = GetBlockMapping(address, out uint contiguous);
            uint count = Math.Min(remaining, contiguous);
            if (pointer != 0)
                Unsafe.CopyBlockUnaligned(output, (void*)pointer, count);
            else if (count >= sizeof(uint))
            {
                count = sizeof(uint);
                *(uint*)output = Read32(address);
            }
            else if (count >= sizeof(ushort))
            {
                count = sizeof(ushort);
                *(ushort*)output = Read16(address);
            }
            else
                *output = Read8(address);
            output += count;
            address = unchecked(address + count);
            remaining -= count;
        }
        return value;
    }

    internal byte Read8(uint address) => Read<byte>(address);
    internal ushort Read16(uint address)
    {
        nuint mapping = MemoryInformation[address >> 24];
        nuint pointer = mapping & ~(nuint)HandlerMax;
        if (pointer == 0)
            return ReadHandlers16[(int)mapping]!(address);

        uint mask = uint.MaxValue >> (int)(mapping & HandlerMax);
        uint offset = address & mask;
        if ((offset & 0x00ffffff) == (mask & 0x00ffffff))
            return ReadAcrossMemoryBoundary<ushort>(address);
        return *(ushort*)(pointer + offset);
    }
    internal uint Read32(uint address) => Read<uint>(address);
    internal ulong Read64(uint address) => Read<ulong>(address);


}
