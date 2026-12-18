namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants;

internal static class Cpu6502JitConstants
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
    internal const int PhaseKeyShift = 16;
    internal const int OperationKeyShift = 24;
    internal const int AddressModeKeyShift = 32;
    internal const int RepeatedKeyShift = 40;
    internal const ulong PresentOnlyVariant = 1;
    internal const ulong SinglePhaseVariant = 2;
    internal const uint ReadSuccess = 1u << 8;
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
    internal const int CompleteHelper = 3;
    internal const int BranchSampleHelper = 4;
    internal const int ResolveVectorHelper = 5;
    internal const int AcceptHeldOpcodeHelper = 6;
    internal const int FinishOpcodeHelper = 7;
    internal const int ResetCompleteHelper = 8;
    internal const int MemoryLockHelper = 9;
    internal const int EndCycleHelper = 10;
    internal const int HelperCount = 11;
    internal const uint PhaseReady = 0;
    internal const uint PhaseChanged = 1;
    internal const uint PhaseConsumed = 2;
    internal const uint HotThreshold = 8;
    internal const uint RetryDispatches = 8;
    internal const int MaximumBindings = 16384;
    internal const int DependencyPageShift = 12;
    internal const string FrontendId = "7a0328ea-2dbb-5ca6-9856-399324426693";
    internal const ulong FrontendRevision = 1;
    internal const ulong StateRevision = 1;
    internal const ulong HelperRevision = 1;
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
