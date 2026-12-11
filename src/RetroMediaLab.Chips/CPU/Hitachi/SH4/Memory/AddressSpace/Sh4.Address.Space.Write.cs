using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    internal void Write<T>(uint address, T value) where T : unmanaged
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
            {
                WriteAcrossMemoryBoundary(address, value);
                return;
            }
            WriteManagedValue(pointer + offset, value);
            return;
        }

        int id = (int)mapping;
        switch (sizeof(T))
        {
            case 1:
                WriteHandlers8[id]!(address, Unsafe.BitCast<T, byte>(value));
                break;
            case 2:
                WriteHandlers16[id]!(address, Unsafe.BitCast<T, ushort>(value));
                break;
            case 4:
                WriteHandlers32[id]!(address, Unsafe.BitCast<T, uint>(value));
                break;
            case 8:
            {
                ulong bits = Unsafe.BitCast<T, ulong>(value);
                WriteHandlers32[id]!(address, (uint)bits);
                WriteHandlers32[id]!(address + 4, (uint)(bits >> 32));
                break;
            }
            default:
                Sh4HostRuntime.Die("Invalid size");
                break;
        }
    }

    private void WriteAcrossMemoryBoundary<T>(uint address, T value) where T : unmanaged
    {
        byte* source = (byte*)&value;
        uint remaining = (uint)sizeof(T);
        while (remaining != 0)
        {
            nuint pointer = GetBlockMapping(address, out uint contiguous);
            uint count = Math.Min(remaining, contiguous);
            if (pointer != 0)
            {
                CopyManagedMemory(pointer, source, count);
            }
            else if (count >= sizeof(uint))
            {
                count = sizeof(uint);
                Write32(address, *(uint*)source);
            }
            else if (count >= sizeof(ushort))
            {
                count = sizeof(ushort);
                Write16(address, *(ushort*)source);
            }
            else
                Write8(address, *source);
            source += count;
            address = unchecked(address + count);
            remaining -= count;
        }
    }

    internal void Write8(uint address, byte data) => Write(address, data);
    internal void Write16(uint address, ushort data) => Write(address, data);
    internal void Write32(uint address, uint data) => Write(address, data);
    internal void Write64(uint address, ulong data) => Write(address, data);


}
