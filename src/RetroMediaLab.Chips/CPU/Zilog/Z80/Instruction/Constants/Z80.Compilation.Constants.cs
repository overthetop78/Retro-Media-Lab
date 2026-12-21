namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

internal static class Z80InstructionCompilationConstants
{
    internal enum Stage : byte { Boundary, Execute, Conditional, IndexedBits }
    internal enum Page : byte { Base, Cb, Ed, Ix, Iy, IndexedCb }
    internal enum Word
    {
        Pc, Sp, Af, Bc, De, Hl, Ix, Iy, Wz, Af2, Bc2, De2, Hl2,
        R, R2, Iff1, Iff2, Halt, Im, I, NmiState, NmiPending, IrqState,
        AfterEi, Cycles, EffectiveAddress, LastFetch,
        Continuation, OpcodePage, Opcode, WindowReady, MemoryValue, Target, Count
    }

    internal static int Offset(Word slot) => checked((int)slot * sizeof(uint));
    internal const int ModeOffset = (((int)Word.Count + 1) & ~1) * sizeof(uint);
    internal const int VariantOffset = ModeOffset + sizeof(ulong);
    internal const int NativeEntriesOffset = VariantOffset + sizeof(ulong);
    internal const int StateBytes = NativeEntriesOffset + sizeof(ulong);
    internal const int StateWords = StateBytes / sizeof(uint);
    internal const int ByteBits = sizeof(byte) * 8;
    internal const int WordBits = sizeof(ushort) * ByteBits;
    internal const int StateBits = sizeof(uint) * ByteBits;
    internal const int PageKeyShift = ByteBits;
    internal const int OpcodeKeyShift = 2 * ByteBits;
    internal const uint ByteMask = byte.MaxValue;
    internal const uint WordMask = ushort.MaxValue;
    internal const uint PairUpperMask = ~WordMask;
    internal const uint WordSign = 1u << (WordBits - 1);
    internal const int WordOverflowFlagShift = 13;
    internal const uint ByteUpperMask = ~ByteMask;
    internal const uint PairWithoutHighByte = ~(ByteMask << ByteBits);
    internal const int RegisterMask = 7;
    internal const int RegisterFieldShift = 3;
    internal const int GroupFieldShift = 6;
    internal const int NibbleMask = 15;
    internal const int RefreshValueMask = 0x7f;
    internal const int RefreshHighBit = 0x80;
    internal const int DecimalMaximum = 0x99;
    internal const int DecimalDigitMaximum = 9;
    internal const int DecimalLowCorrection = 6;
    internal const int DecimalHighCorrection = 0x60;
    internal const int ExtraTable = 5;
    internal const int SmallFlagsBits = ByteBits;
    internal const int LargeFlagsBits = 2 * ByteBits + 1;
    internal const int FlagsTableCount = 7;
    internal const ulong FirstFlagsSpace = 1;
    internal const ulong DataReadSpace = FirstFlagsSpace + FlagsTableCount;
    internal const ulong DataWriteSpace = DataReadSpace + 1;
    internal const ulong CodeReadSpace = DataWriteSpace + 1;
    internal const int WindowPageShift = 10;
    internal const int WindowPageBytes = 1 << WindowPageShift;
    internal const int WindowPageCount = 1 << (WordBits - WindowPageShift);
    internal const int WindowSlotCount = 3 * WindowPageCount;
    internal const int BeforeHelper = 0;
    internal const int InputHelper = 1;
    internal const int OutputHelper = 2;
    internal const int ChargeHelper = 3;
    internal const int FinishHelper = 4;
    internal const int SynchronizeHelper = 5;
    internal const int FirstFlagsReadHelper = 6;
    internal const int ReadDataHelper = FirstFlagsReadHelper + FlagsTableCount;
    internal const int WriteDataHelper = ReadDataHelper + 1;
    internal const int ReadCodeHelper = WriteDataHelper + 1;
    internal const ulong CodeSpace = CodeReadSpace + 1;
    internal const int ArenaBytes = 32 * 1024 * 1024;
    internal const ulong ContinuationBudget = 1;
    internal const uint BoundaryReady = 0;
    internal const uint BoundaryConsumed = 1;
    internal const int MaximumBindings = 16384;
    internal const int DefaultBlockInstructions = 16;
    internal const int CycleRatioShift = 5;
    internal const int CycleShiftMask = 31;
    internal const string FrontendId = "1a7d423e-b1c8-57bb-b03e-e39bb6b78a54";
    internal const ulong FrontendRevision = 4;
    internal const ulong StateRevision = 3;
    internal const ulong HelperRevision = 4;
    internal const string StateError = "Z80 instruction native continuation state is inconsistent.";
    internal const string PlatformError = "Native Z80 compilation is not supported on this host.";
    internal const string ClockError = "Z80 instruction clocks were advanced outside USE_CYCLES.";
    internal const string FlagsError = "Z80 native flags table access is invalid.";
}
