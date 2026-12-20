using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM3.Constants;

internal static class Arm3Constants
{
    internal const int CacheCoprocessor = 15;
    internal const int CacheIdRegister = 0;
    internal const int CacheFlushRegister = 1;
    internal const int CacheControlRegister = 2;
    internal const int CacheableRegister = 3;
    internal const int CacheUpdateableRegister = 4;
    internal const int CacheDisruptiveRegister = 5;
    internal const uint Arm3Identification = 0x41560300;
    internal const uint CacheEnable = 1;
    internal const uint CacheShared = 2;
    internal const int CacheRegionShift = 21;
    internal const int CacheSets = 4;
    internal const int CacheWays = 64;
    internal const int CacheLineWords = 4;
    internal const int CacheLineCount = CacheSets * CacheWays;
    internal const int CacheWordCount = CacheLineCount * CacheLineWords;
    internal const int CacheStateBytes = CacheWordCount * sizeof(uint) +
        CacheLineCount * (sizeof(uint) + sizeof(byte));
    internal const int NoPendingCacheLine = -1;
    internal const int CacheLineBytes = CacheLineWords * Arm26Constants.WordBytes;
    internal const uint CacheLineMask = CacheLineBytes - 1;
    internal const int CacheLineShift = 4;
    internal const uint CacheUserTag = 0x04000000;
    internal const int CacheReplacementInitial = 1;
    internal const int CacheReplacementFeedback = 0x40;
}
