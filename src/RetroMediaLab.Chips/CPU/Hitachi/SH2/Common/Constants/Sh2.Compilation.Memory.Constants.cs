using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal static partial class Sh2CompilationConstants
{
    internal const ulong MappedReadProfile = 2, CachedReadProfile = 4, WordReadProfile = 8;
    internal const int WordPageShift = 16, WordPageBytes = 1 << WordPageShift;
    internal const ulong ChainedReadProfile = 16;
    internal const ulong WordWriteProfile = 64;
    // One entry per instruction in a word page. The full address disambiguates aliases.
    internal const int ChainEntryShift = 4;
    internal const int ChainTableBits = WordPageShift - InstructionAlignmentShift + ChainEntryShift;
    internal const int ChainWordCount = (1 << ChainTableBits) / sizeof(ulong);
    internal const uint ChainIndexMask = (WordPageBytes - 1u) & ~1u;
    [Flags]
    internal enum MemoryFlags : uint { Mapped = 1, Cached = 2, MapControl = 4, WordWrites = 8 }
    internal static class Space
    {
        internal const ulong Physical = 2, Cache = 3, Tags = 4, Valid = 5;
        internal const ulong Control = 6, CachePolicy = 7, Lru = 8;
        internal const ulong Pointers = 9, ShadowPointers = 10, MapControl = 11, MapPolicy = 12;
        internal const ulong Words = 14;
        internal const ulong Chains = 15;
    }
    internal const int PhysicalBits = 29;
    internal const uint PhysicalMask = (1u << PhysicalBits) - 1;
    internal const uint UncachedStart = 0x20000000, MappedEnd = 0x40000000;
    internal const int ReadPageShift = Sh2ReadPageMap.PageShift, ReadPageBytes = Sh2ReadPageMap.PageSize;
    internal const int ReadPageCount = Sh2ReadPageMap.PageCount;
    internal const int PointerTableBits = 20;
    internal const int CacheBytes = Contracts.Sh2NativeReadCache.CapacityBytes;
    internal const int CacheLines = Contracts.Sh2NativeReadCache.LineCount;
    internal const int CacheSets = Contracts.Sh2NativeReadCache.SetCount;
    internal const int CacheWays = CacheLines / CacheSets, CacheLineBytes = CacheBytes / CacheLines;
    internal const int CacheLineShift = 4, CacheSetBits = 6, CacheTagShift = CacheLineShift + CacheSetBits;
    internal const int CacheRamAreaShift = 29;
    internal const uint CacheRamArea = 6;
    internal const uint PureRomEnd = 0x00004000, PureCartridgeStart = 0x02000000, PureRamEnd = 0x06040000;
    internal const uint CacheControlOffset = 0x92;
    internal const uint CacheEnabled = 1, CacheReadModeMask = 5, CacheTwoWays = 8;
    internal const uint LruWay0Mask = 0x07, LruWay1Mask = 0x39, LruWay2Mask = 0x3E;
    internal const uint LruWay1Bits = 0x20, LruWay2Bits = 0x14, LruWay3Bits = 0x0B;
    internal const int CacheControlBytes = 512;
    internal const int MinimumMapControlBytes = (int)CacheControlOffset + 1;
    internal const string MemoryError = "Invalid borrowed SH-2 native memory view.";
}
