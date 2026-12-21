namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants;

internal static class Cpu6809CompilationConstants
{
    internal enum Stage : byte
    {
        Boundary, FetchOpcode, Execute, Indexed, Stack, Transfer, InterruptReturn
    }

    internal enum Word
    {
        A, B, Dp, Cc, X, Y, U, S, Pc, WordResult, ImmediateStoreFlags,
        PendingPage, IndexedCycles, Sync, Cwai, FreeRun, StackInitialized,
        Continuation, Opcode, Page, Post, Prefixes, Basis, Alignment,
        StartProcessorLow, StartProcessorHigh, ModeLow, ModeHigh,
        VariantLow, VariantHigh, Count
    }

    internal const int StateBytes = (int)Word.Count * sizeof(uint);
    internal const int StateWordBits = sizeof(uint) * Cpu6809Constants.ByteBits;
    internal static int Offset(Word word) => checked((int)word * sizeof(uint));
    internal const int OpcodeKeyShift = 8;
    internal const int PageKeyShift = 16;
    internal const int PostKeyShift = 24;
    internal const int FreeRunKeyShift = 32;
    internal const int BeforeHelper = 0;
    internal const int ReadHelper = 1;
    internal const int WriteHelper = 2;
    internal const int IdleHelper = 3;
    internal const int PadHelper = 4;
    internal const int BusStatusHelper = 5;
    internal const int SynchronizeHelper = 6;
    internal const int FinishHelper = 7;
    internal const int HelperCount = 8;
    internal const uint BoundaryReady = 0;
    internal const uint BoundaryConsumed = 1;
    internal const int MaximumBindings = 16384;
    internal const ulong DataSpace = 1;
    internal const ulong CodeSpace = 2;
    internal const int AddressBits = 16;
    internal const int PageShift = 8;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const ulong ContinuationBudget = 1;
    internal const string FrontendId = "1b883ee5-aa44-58cf-9632-4aa190b9edaf";
    internal const ulong FrontendRevision = 3;
    internal const ulong StateRevision = 1;
    internal const ulong HelperRevision = 1;
    internal const string StateError = "6809 native continuation state is inconsistent.";
    internal const string ClockError = "6809 bus cycles were advanced without callback accounting.";
    internal const byte ReturnEntireMask = 0xfe;
    internal const byte ReturnPcMask = 0x80;
    internal const int ReturnEntireCycles = 15;
    internal const int ReturnFastCycles = 6;
    internal const uint ByteMask = byte.MaxValue;
    internal const uint WordMask = ushort.MaxValue;
    internal const uint DecimalDigitMaximum = 9;
    internal const uint DecimalLowCorrection = 0x06;
    internal const uint DecimalHighThreshold = 0x99;
    internal const uint DecimalHighCorrection = 0x60;
}
