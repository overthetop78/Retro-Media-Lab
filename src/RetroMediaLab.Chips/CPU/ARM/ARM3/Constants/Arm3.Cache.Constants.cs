using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM3.Constants;

public static class Arm3Constants
{
    public const int CacheCoprocessor = 15;
    public const int CacheIdRegister = 0;
    public const int CacheFlushRegister = 1;
    public const int CacheControlRegister = 2;
    public const int CacheableRegister = 3;
    public const int CacheUpdateableRegister = 4;
    public const int CacheDisruptiveRegister = 5;
    public const uint Arm3Identification = 0x41560300;
    public const uint CacheEnable = 1;
    public const uint CacheShared = 2;
    public const int CacheRegionShift = 21;
    public const int CacheSets = 4;
    public const int CacheWays = 64;
    public const int CacheLineWords = 4;
    internal const int CacheLineCount = CacheSets * CacheWays;
    internal const int CacheWordCount = CacheLineCount * CacheLineWords;
    internal const int CacheStateBytes = CacheWordCount * sizeof(uint) +
        CacheLineCount * (sizeof(uint) + sizeof(byte));
    public const int NoPendingCacheLine = -1;
    public const int CacheLineBytes = CacheLineWords * C.WordBytes;
    public const uint CacheLineMask = CacheLineBytes - 1;
    public const int CacheLineShift = 4;
    public const uint CacheUserTag = 0x04000000;
    public const int CacheReplacementInitial = 1;
    public const int CacheReplacementFeedback = 0x40;
}
