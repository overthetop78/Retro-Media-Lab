using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly byte[] _nativeReadPolicy = [1];

    private Sh2NativeReadMap GetNativeReadMap()
    {
        if (UbcEnabled || _physicalBus is not null) return default; // External reads must complete their physical transaction.
        Sh2NativeReadMap map = _external is ISh2NativeMappedBus provider ? provider.GetNativeReadMap() : default;
        if (_memoryMode == Sh7095MemoryMode.DirectMapped && !map.WordRegions.IsEmpty)
        {
            // Both external areas address the same physical words in this mode.
            ReadOnlySpan<Sh2WordReadRegion> regions = map.WordRegions.Span;
            var views = new Sh2WordReadRegion[checked(regions.Length * 2)];
            for (int i = 0; i < regions.Length; i++)
            {
                Sh2WordReadRegion region = regions[i];
                if ((ulong)region.Start + (uint)region.Memory.Length > Sh7095Constants.PhysicalAddressMask + 1UL)
                    throw new ArgumentOutOfRangeException(nameof(region));
                views[i] = region;
                views[i + regions.Length] = region with { Start = region.Start + Sh7095Constants.PhysicalAddressMask + 1 };
            }
            return new(default) { WordRegions = views, StableInstructionWindows = map.StableInstructionWindows };
        }
        return map.Pages.IsEmpty ? default : new(map.Pages, _io, _nativeReadPolicy);
    }

    private bool TryMapInstructionWords(uint address, out ReadOnlyMemory<byte> memory, out uint start)
    {
        if (!_ubcEnabled && _physicalBus is null && _memoryMode == Sh7095MemoryMode.DirectMapped
            && DecodeCompatibleRegion(address) < 2
            && _external.TryMapInstructionWords(address & Sh7095Constants.PhysicalAddressMask, out memory, out start))
        {
            start |= address & ~Sh7095Constants.PhysicalAddressMask;
            return true;
        }
        memory = default;
        start = 0;
        return false;
    }

    private bool TryMapFetch(uint address, out ReadOnlyMemory<byte> memory, out uint start, out int waitStates)
    {
        waitStates = 0; uint area = DecodeCompatibleRegion(address), physical = address & Sh7095Constants.PhysicalAddressMask;
        if (area == 6) { memory = _cache; start = address & ~4095u; return true; }
        if (area < 2)
        {
            if (_physicalBus is not null && (_memoryMode == Sh7095MemoryMode.DirectMapped
                || area != 0 || (_io[0x92] & 1) == 0))
            { memory = default; start = 0; return false; }
            if (_memoryMode == Sh7095MemoryMode.DirectMapped)
            {
                if (_external.TryMapFetch(physical, out memory, out start, out waitStates))
                {
                    start |= address & 0xe0000000;
                    if (area == 0 && (_io[0x92] & 3) == 1) waitStates = 0;
                    return true;
                }
                memory = default; start = 0; return false;
            }
            if (area == 0 && (_io[0x92] & 1) != 0)
            {
                int line = FindLine(physical);
                if (line < 0 && _physicalBus is not null)
                { memory = default; start = 0; return false; }
                if (line >= 0)
                {
                    if (_physicalBus is not null && IsLittleEndianCacheAddress(physical))
                    { memory = _cache.AsMemory(line * 16 + ((int)(physical & 14) ^ 2), 2); start = address & ~1u; }
                    else { memory = _cache.AsMemory(line * 16, 16); start = address & ~15u; }
                    return true;
                }
                if ((_io[0x92] & 2) != 0 && _external.TryMapFetch(physical, out memory, out start, out waitStates))
                { start |= address & 0xe0000000; return true; }
            }
            else if (_external.TryMapFetch(physical, out memory, out start, out waitStates))
            { start |= address & 0xe0000000; return true; }
        }
        memory = default; start = 0; return false;
    }
}
