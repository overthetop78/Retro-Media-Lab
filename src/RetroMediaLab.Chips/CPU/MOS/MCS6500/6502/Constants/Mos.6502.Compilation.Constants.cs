namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants;

internal static class Cpu6502CompilationConstants
{
    internal enum Word
    {
        A, X, Y, S, P, Pc, InstructionAddress, Phase, FlagsBefore,
        Low, Pointer, Data, Base, Address, Vector, HardwareInterrupt,
        NopRemaining, OpcodeHeld, ResetHeld, HeldSync, Operation,
        AddressMode, RepeatedCycles, Advanced, ModeLow, ModeHigh,
        VariantLow, VariantHigh, Count
    }

    internal const int StateBytes = (int)Word.Count * sizeof(uint);
    internal static int Offset(Word word) => checked((int)word * sizeof(uint));
    internal const int ModelBits = 8;
    internal const ulong ModelMask = (1UL << ModelBits) - 1;
    internal const int DecimalKeyShift = 8;
    internal const int ResetSamplingKeyShift = 9;
    internal const int PhaseKeyShift = 16;
    internal const int OperationKeyShift = 24;
    internal const int AddressModeKeyShift = 32;
    internal const int RepeatedKeyShift = 40;
    internal const ulong PresentOnlyVariant = 1;
    internal const ulong SinglePhaseVariant = 2;
    internal const uint ReadSuccess = 1u << 8;
    internal const uint OpcodePhaseConsumed = 1u << 9;
    internal const uint OpcodePhaseChanged = 1u << 10;
    internal const uint OpcodeDiverted = 1u << 11;
    internal const int OpcodeCount = byte.MaxValue + 1;
    internal const int MetadataWordBytes = sizeof(uint);
    internal const int MetadataWordShift = 2;
    internal const int MetadataModeShift = 8;
    internal const int MetadataRepeatedShift = 16;
    internal const int MetadataPhaseShift = 24;
    internal const int MetadataAddressBits = 10;
    internal const ulong MetadataSpace = 1;
    internal const int BeforePhaseHelper = 0;
    internal const int ReadHelper = 1;
    internal const int WriteHelper = 2;
    internal const int FinishPhaseHelper = 3;
    internal const int ResolveVectorHelper = 4;
    internal const int ReadOpcodeHelper = 5;
    internal const int FinishOpcodeAndEndCycleHelper = 6;
    internal const int ResetCompleteHelper = 7;
    internal const int MemoryLockHelper = 8;
    internal const int EndCycleHelper = 9;
    internal const int InvalidateCodeHelper = 10;
    internal const int DecodeActualOpcodeHelper = 11;
    internal const int CommitReadCyclesHelper = 12;
    internal const int ReadMetadataHelper = 13;
    internal const int ReadDirectHelper = 14;
    internal const int CommitStoreHelper = 15;
    internal const int CommitModifyHelper = 16;
    internal const int CommitStackHelper = 17;
    internal const int HelperCount = 18;
    internal const uint CallCycles = 6;
    internal const uint PushCycles = 3;
    internal const uint PullCycles = 4;
    internal const uint ReturnCycles = 6;
    internal const uint AbsoluteJumpCycles = 3;
    internal const uint IndirectJumpCycles = 5;
    internal const ulong AtomicReadVariant = 4;
    internal const ulong PreciseReadVariant = 8;
    internal const ulong DirectReadSpace = 2;
    internal const int DirectAddressBits = 16;
    internal const int DirectPageShift = 8;
    internal const int DirectPageBytes = 1 << DirectPageShift;
    internal const int CachedRegisterCount = 5;
    internal const uint ReadBudgetReached = 1;
    internal const uint ReadInterruptPending = 2;
    internal const uint ReadCapabilityChanged = 4;
    internal const uint ImmediateReadCycles = 2;
    internal const uint ZeroPageReadCycles = 3;
    internal const uint AbsoluteReadCycles = 4;
    internal const uint ZeroIndexedReadCycles = 4;
    internal const uint IndirectIndexedReadCycles = 5;
    internal const uint IndexedIndirectReadCycles = 6;
    internal const int ReadExtraCyclesShift = 8;
    internal const uint BranchTimingFlag = 1u << 8;
    internal const uint ZeroPageStoreCycles = 3;
    internal const uint ZeroIndexedStoreCycles = 4;
    internal const uint AbsoluteStoreCycles = 4;
    internal const uint AbsoluteIndexedStoreCycles = 5;
    internal const uint IndirectStoreCycles = 6;
    internal const uint ZeroPageModifyCycles = 5;
    internal const uint ZeroIndexedModifyCycles = 6;
    internal const uint AbsoluteModifyCycles = 6;
    internal const uint AbsoluteIndexedModifyCycles = 7;
    internal const int DefaultBlockInstructions = 16;
    internal const int CapturedInstructionBytes = sizeof(ushort) + sizeof(byte);
    internal const int SingleByteInstructionLength = 1;
    internal const int TwoByteInstructionLength = 2;
    internal const int ThreeByteInstructionLength = 3;
    internal const uint MaximumBlockCycles = DefaultBlockInstructions * MaximumPhaseCycles;
    internal const uint MaximumPhaseCycles = 8;
    internal const uint PhaseReady = 0;
    internal const uint PhaseChanged = 1;
    internal const uint PhaseConsumed = 2;
    internal const int MaximumBindings = 16384;
    internal const ulong CodeSpace = 3;
    internal const ulong PhaseDependencyGeneration = ulong.MaxValue;
    internal const ulong PhaseRecipeKeyPc = 0;
    internal const int ArenaBytes = 32 * 1024 * 1024;
    internal const string FrontendId = "7a0328ea-2dbb-5ca6-9856-399324426693";
    internal const ulong FrontendRevision = 21;
    internal const ulong StateRevision = 1;
    internal const ulong HelperRevision = 14;
    internal const string StateError = "6502 native phase state is inconsistent.";
    internal const string ClockError = "6502 native transfer has an unfinished clock phase.";
    internal const string MemoryError = "6502 native metadata access is outside the decode table.";
    internal const int StateWordBits = 32;
    internal const uint WordMask = ushort.MaxValue;
    internal const int SignBitShift = 7;
    internal const int ByteSignExtendShift = StateWordBits - 8;
    internal const byte CmosLongNopRepeatedCycles = 5;
    internal const uint ArrLowThreshold = 5;
    internal const uint ArrHighThreshold = 0x50;
    internal const uint ByteMask = byte.MaxValue;
    internal const uint NibbleMask = 0x0f;
    internal const uint UpperNibbleMask = 0xf0;
    internal const int NibbleBits = 4;
    internal const uint DecimalDigitMaximum = 9;
    internal const uint DecimalLowCorrection = 6;
    internal const uint DecimalLowCarry = 0x10;
    internal const uint DecimalHighThreshold = 0xa0;
    internal const uint DecimalHighCorrection = 0x60;
}
