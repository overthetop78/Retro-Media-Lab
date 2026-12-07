using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Sh7095MemoryArea DecodeArea(uint address)
    {
        if (address < 0x08000000) return Sh7095MemoryArea.Cached;
        if (address is >= 0x20000000 and < 0x28000000) return Sh7095MemoryArea.CacheThrough;
        if (address is >= 0x40000000 and < 0x48000000) return Sh7095MemoryArea.AssociativePurge;
        if (address is >= 0x60000000 and < 0x80000000) return Sh7095MemoryArea.AddressArray;
        if (address is >= 0xc0000000 and < 0xc0001000) return Sh7095MemoryArea.DataArray;
        if (address is >= 0xffff8000 and < 0xffffc000) return Sh7095MemoryArea.SdramMode;
        if (address >= 0xfffffe00) return Sh7095MemoryArea.InternalRegisters;
        return Sh7095MemoryArea.Reserved;
    }

    // DecodeArea describes the hardware map. Until undefined accesses are specified,
    // dispatch deliberately retains the former coarse selector, including aliases.
    // Keeping classification separate avoids an extra chain of tests on every access
    // without assigning a new bus value or exception to reserved/SDRAM mode accesses.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint DecodeCompatibleRegion(uint address) => address >> 29;
}
