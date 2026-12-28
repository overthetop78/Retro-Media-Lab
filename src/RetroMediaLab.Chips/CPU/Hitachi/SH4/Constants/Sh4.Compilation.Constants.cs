namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static class Sh4CompilationConstants
{
    internal const int VirtualRegionShift = 29;
    internal const uint RegisterBits = sizeof(uint) * 8;
    internal const uint ControlRegion = 7;

    internal const ulong FscaSpace = 6;
    internal const int FscaAddressBits = 19;
    internal const int FscaTableBytes = 0x10000 * sizeof(ulong);
    internal enum Helper
    {
        Read8, Read16, Read32, Read64,
        Write8, Write16, Write32, Write64,
        SyncSr, SyncFpscr, Prefetch, Illegal,
        Debug1, Debug3, FloatProtected, FloatConvert, FloatInnerProduct,
        FloatTransform, FloatFusedMultiplyAdd, RaiseException,
        UpdateInterrupts, Fallback, InvalidateCode,
        CodeRead8, CodeRead16, CodeRead32, CodeRead64,
        FloatCommit32, FloatCommit64, SynchronizeTime, ReadFsca64
    }
    internal const ulong VirtualSpace = 1, CodeSpace = 2, RamReadSpace = 4, StoreQueueSpace = 5;
    internal const uint StoreQueueBase = 0xE0000000, StoreQueueOffsetMask = 0x3F;
    internal const int StoreQueueRegionShift = 26, StoreQueuePageShift = 6;
    internal const int DirectReadRegionShift = 24;
    internal const int KeyModeOffset = 384, KeyVariantOffset = 392;
    internal const int CapturedInstructionBytes = sizeof(uint) + sizeof(ushort);
    internal const uint MainRamBase = 0x0C000000, MainRamWindowEnd = 0x20000000;
    internal const uint FirstRamWindowMask = 0x1FFF0000, PhysicalAddressMask = 0x1FFFFFFF;
    internal const uint RamMirrorBytes = 64 * 1024 * 1024;
    internal const uint WindowsCeClock = 0xFFFFFDE7, WindowsCeCounter = 0xFFFFFD05;
    internal const uint WindowsCeGetProcedure = 0xFFFFFDED, WindowsCeAuthentication = 0xFFFF0001;
    internal const uint HighWordMask = 0xFFFF0000, PageOffsetMask = 0xFFF;
    internal const int WindowsCeServiceCycles = 100, WindowsCeCounterShift = 4;
    internal const ulong MillisecondsPerSecond = 1000;
    internal const string AuthFunction = "UA_QueryD\0";
    internal const string AuthIntercepted = "GetProcAddressW('UA_QueryD') intercepted";
    internal const string AuthCalled = "UA_QueryD called";
    internal const uint FpscrCodeMask = 0x003C0F83;
    internal const uint StatusCodeMask = 0x70008000;
    internal const ulong MmuMode = 1UL << 32;
    internal const ulong RollbackMode = 1UL << 33;
    internal const ulong ConfigurationModeMask = MmuMode | RollbackMode;
    // Le solde identifie uniquement les préfixes qui se terminent à l'échéance.
    // Les adresses de bus, le point de faute et les dépendances restent sur 32 bits.
    internal const int PcBits = sizeof(uint) * 8;
    internal const int IssueBits = 5;
    internal const int BudgetShift = PcBits + IssueBits;
    internal const int DispatchBits = BudgetShift + 15;
    internal const ulong FullBlockMask = (1UL << BudgetShift) - 1;
    internal static ulong DispatchAddress(uint pc, uint issue) => pc | ((ulong)issue << PcBits);
    internal static uint IssueAt(ulong address) => (uint)((address & FullBlockMask) >> PcBits);
    internal static uint BudgetAt(ulong address) => (uint)(address >> BudgetShift);
    internal static uint GuestPc(ulong address) => unchecked((uint)address);
    internal const int InstructionPointOffset = 400;
    internal const int PrepaidCyclesOffset = InstructionPointOffset + sizeof(ulong);
    internal const int ResumeWordOffset = 416, ResumeWideOffset = 424;
    internal const int ResumeReadWord = (int)Helper.SynchronizeTime + 1;
    internal const int ResumeReadWide = ResumeReadWord + 1, ResumeWrite = ResumeReadWord + 2;
    internal const int ResumeProtectedFloating = ResumeWrite + 1;
    internal const int ResumeKinds = ResumeProtectedFloating + 1;
    internal const ulong ContinuationCodeSpace = 3;
    internal const ulong RecipeHashBasis = 14695981039346656037UL, RecipeHashPrime = 1099511628211UL;
    internal const float NominalClockMegahertz = 200f;
    internal const uint StoreQueueRegion = 0x38;
    internal const string DebugOneFormat = "debug_1: {0:X8}";
    internal const string DebugThreeFormat = "debug_3: {0:X8}, {1:X8}, {2:X8}";
    internal const uint QMask = 1u << 8, MMask = 1u << 9;
    internal const uint FloatSign = 0x80000000, FloatMagnitude = 0x7FFFFFFF;
    internal const uint FloatInfinity = 0x7F800000, FloatCanonicalNaN = 0x7FBFFFFF;
    internal const string ParameterError = "Invalid SH-4 SHIL parameter.";
    internal const string StateError = "Invalid SH-4 portable native state.";
    internal const string KeyStateError = "Invalid SH-4 native key at {0:X8}: expected {1:X16}/{2:X16}, actual {3:X16}/{4:X16}.";
    internal const string ContextCommitError = "SH-4 context reservation was not committed at its requested address.";
    internal const string ContextAlreadyBound = "SH-4 context storage is already bound.";
    internal const string FrontendId = "1d14acc1-d365-4453-8772-ce69863d71e2";
    internal const ulong FrontendRevision = 23, StateRevision = 4, HelperRevision = 10;
    internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
    internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
    internal const uint HostMxcsrFlushOutput = 1u << 15;
    internal const uint HostMxcsrStatusMask = 0x3F, HostMxcsrInexact = 1u << 5;
    internal const ulong HostFpsrStatusMask = 0x9F, HostFpsrInexact = 1UL << 4;
    internal const ulong DoubleMagnitude = 0x7FFFFFFFFFFFFFFFUL;
    internal const ulong DoubleInfinity = 0x7FF0000000000000UL;
    internal const uint FloatExponent = 0x7F800000;
    internal const uint FloatFraction = 0x007FFFFF, FloatHiddenBit = 0x00800000;
    internal const int FloatFractionBits = 23, FloatExponentBias = 127;
    internal const int DoubleFractionBits = 52, DoubleExponentBias = 1023;
    internal const ulong DoubleFraction = 0x000FFFFFFFFFFFFFUL, DoubleHiddenBit = 0x0010000000000000UL;
    internal const ulong FloatIntegerBoundary = 0x4F000000UL;
    internal const ulong DoubleIntegerPositiveBoundary = 0x41E0000000000000UL;
    internal const ulong DoubleIntegerNegativeBoundary = 0x41E0000000200000UL;
    internal const uint VectorFloatingExceptionEnables = 0xB80;
    internal const uint ReciprocalSqrtOpcodeMask = 0xF0FF, ReciprocalSqrtOpcode = 0xF07D;
    internal const ulong HostFpcrFlushOutput = 1UL << 24;
    internal const int MetadataSweepInterval = 4096, DependencyPageShift = 12;
    internal const int ArenaBytes = 128 * 1024 * 1024;
    internal const int BlockInstructions = 16;
}
