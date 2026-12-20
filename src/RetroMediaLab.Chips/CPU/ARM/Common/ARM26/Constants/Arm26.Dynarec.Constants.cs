using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants;

internal static class Arm26DynarecConstants
{
    internal const int CacheBits = 10;
    internal const int CacheEntries = 1 << CacheBits;
    internal const uint HashMultiplier = 0x9e3779b9;
    internal const int CompileThreshold = 8;
    internal const int MaximumCompiledInstructions = 2048;
    internal const uint UnshiftedRegisterMask = 0xff0;
    // Classes 0 et 1 exclusivement ; les opérations modifiant le PSR restent interprétées.
    internal const uint CandidateRejectMask =
        ((Arm26Constants.InstructionClassMask & ~Arm26Constants.InstructionClassImmediateData) << Arm26Constants.InstructionClassShift) | Arm26Constants.SetFlags;
    internal const int BlockCacheBits = 12;
    internal const int BlockCacheSets = 1 << BlockCacheBits;
    internal const int BlockCacheWays = 4;
    internal const int BlockCacheEntries = BlockCacheSets * BlockCacheWays;
    internal const int MaximumBlockInstructions = 16;
    internal const int BlockCompileThreshold = 8;
    internal const string BlockMethodName = "Arm26Block";
}
