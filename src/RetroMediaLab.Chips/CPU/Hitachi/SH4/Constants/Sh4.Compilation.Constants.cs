namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static class Sh4CompilationConstants
{
    internal const int VirtualRegionShift = 29;
    internal const uint RegisterBits = sizeof(uint) * 8;
    internal const uint ControlRegion = 7;

    internal enum Helper
    {
        Read8, Read16, Read32, Read64,
        Write8, Write16, Write32, Write64,
        SyncSr, SyncFpscr, Prefetch, Illegal,
        Debug1, Debug3, FloatProtected, FloatConvert, FloatInnerProduct,
        FloatTransform, FloatSineCosine, FloatFusedMultiplyAdd, RaiseException, UpdateInterrupts, Fallback, InvalidateCode,
        CodeRead8, CodeRead16, CodeRead32, CodeRead64
    }
    internal const ulong VirtualSpace = 1, CodeSpace = 2;
    internal const int KeyModeOffset = 384, KeyVariantOffset = 392;
    internal const int CapturedInstructionBytes = sizeof(uint) + sizeof(ushort);
    internal const int NativeCycleRatio = 1, ColdExceptionCycles = 5, NativeExceptionRefund = 4;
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
    internal const int InstructionPointOffset = 400;
    internal const int PrepaidCyclesOffset = InstructionPointOffset + sizeof(ulong);
    internal const int ResumeWordOffset = 416, ResumeWideOffset = 424;
    internal const int ResumeReadWord = (int)Helper.CodeRead64 + 1;
    internal const int ResumeReadWide = ResumeReadWord + 1, ResumeWrite = ResumeReadWord + 2;
    internal const int ResumeKinds = ResumeWrite + 1;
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
    internal const ulong FrontendRevision = 3, StateRevision = 3, HelperRevision = 3;
    internal const int HostMxcsrRoundingShift = 13, HostFpcrRoundingShift = 22;
    internal const uint HostRoundingMask = 3, HostRoundTowardZero = 3;
    internal const uint HostMxcsrFlushOutput = 1u << 15;
    internal const ulong HostFpcrFlushOutput = 1UL << 24;
    internal const int MaximumBindings = 4096, DependencyPageShift = 12;
    internal const int ArenaBytes = 16 * 1024 * 1024;
}
