namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

/// <summary>Borrowed stable arrays matching the SH7095 4-way, 64-set, 16-byte cache.</summary>
/// <remarks>Only existing hits in cache RAM, low ROM, cartridge ROM and SDRAM may bypass
/// the bus. Those reads have zero wait and no bus/polling side effects; cache hits update the borrowed LRU array. The arrays
/// must remain the same for this CPU's lifetime; their contents remain live. Policy[0]
/// is nonzero only while this layout applies. The CPU pins each array during Execute.</remarks>
public readonly record struct Sh2NativeReadCache(ReadOnlyMemory<byte> Cache, ReadOnlyMemory<uint> Tags,
    ReadOnlyMemory<byte> Valid, ReadOnlyMemory<byte> Control, ReadOnlyMemory<byte> Policy, Memory<byte> Lru)
{
    // This optional contract describes one exact layout, not every SH-2 cache.
    internal const int WayCount = 4;
    internal const int SetCount = 64;
    internal const int LineBytes = 16;
    internal const int LineCount = WayCount * SetCount;
    internal const int CapacityBytes = LineCount * LineBytes;
}

public interface ISh2NativeReadCacheBus
{
    Sh2NativeReadCache GetNativeReadCache();
}
