namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants;

internal static class Cpu80186CompilationConstants
{
    internal const uint ByteMask = byte.MaxValue;
    internal const uint WordMask = ushort.MaxValue;
    internal const uint ByteSign = 1u << (ByteBits - 1);
    internal const uint WordSign = 1u << (WordBits - 1);
    internal const int ByteBits = sizeof(byte) * 8;
    internal const int WordBits = sizeof(ushort) * ByteBits;
    internal const int StateBits = sizeof(uint) * ByteBits;
    internal const int AsciiReciprocalShift = WordBits;
    internal const uint AsciiReciprocalScale = 1u << AsciiReciprocalShift;
    internal const int NibbleBits = ByteBits / 2;
    internal const uint AuxiliaryCarryBit = Cpu80186Constants.DecimalDigitMask + 1u;
    internal const int GeneralRegisterCount = 8;
    internal const int DecrementOpcodeMask = 0x08;
    internal const int SegmentCount = 4;
    internal const uint RestoredFlagsMask = 0x0fd5;
    internal const uint LowStatusFlagsMask = 0xd5;
    internal const uint HighStatusFlagsMask = 0xff00;
    internal const uint BreakpointVector = 3;
    internal const uint OverflowVector = 4;

    internal enum Stage : byte
    {
        Boundary, FetchOpcode, Execute, ModRm, Shift, Enter, Radix, Exception, Complete, Transfer, Prefix, PrefixLimit
    }

    internal enum Word
    {
        Ax, Cx, Dx, Bx, Sp, Bp, Si, Di,
        Es, Cs, Ss, Ds, Ip, Flags, Start, SegmentOverride, Repeat,
        Halted, InterruptDelay, SuppressSingleStep, EnteredInterrupt,
        RepeatContinuation, ContinuingRepeat, RepeatStart, RepeatSegment,
        SuspendedOpcode, SuspendedEnd, SuspendedSegmentOverride, SuspendedRepeat,
        Waiting, PrefixPending, PrefixTrace, LockPrefix, RepeatBusLock,
        InterruptStatus, PeripheralRelocation,
        Continuation, Opcode, ModRm, AcquiredCount, OperandSegment, OperandOffset,
        OperandRegister, Allocation, TransferIp, CoprocessorBusy, InstructionCycles, ExceptionVector, ExceptionFault,
        ExceptionEntered, PrefixCycles, PrefixCount, Recording, ExecutionPrepared, Count
    }

    internal static int Offset(Word word) => checked((int)word * sizeof(uint));
    internal const int ModeOffset = (((int)Word.Count + 1) & ~1) * sizeof(uint);
    internal const int VariantOffset = ModeOffset + sizeof(ulong);
    internal const int StateBytes = VariantOffset + sizeof(ulong);
    internal const int StateWords = StateBytes / sizeof(uint);
    internal const int OpcodeKeyShift = ByteBits;
    internal const int ModRmKeyShift = 2 * ByteBits;
    internal const int CountKeyShift = 3 * ByteBits;
    // Hors préfixes, les instructions actuellement implémentées acquièrent au plus
    // ModRM + déplacement 16 bits + immédiat 16 bits. Garder une capacité explicite.
    internal const int FetchHistoryCapacity = 8;
    internal const int BeforeHelper = 0;
    internal const int FetchHelper = 1;
    internal const int ReadByteHelper = 2;
    internal const int ReadWordHelper = 3;
    internal const int WriteByteHelper = 4;
    internal const int WriteWordHelper = 5;
    internal const int InputByteHelper = 6;
    internal const int InputWordHelper = 7;
    internal const int OutputByteHelper = 8;
    internal const int OutputWordHelper = 9;
    internal const int OutputAccumulatorHelper = 10;
    internal const int FlushHelper = 11;
    internal const int InterruptHelper = 12;
    internal const int PrefixHelper = 13;
    internal const int FinishHelper = 14;
    internal const int FinishPrefixesHelper = 15;
    internal const int SynchronizeHelper = 16;
    internal const int StartExecutionHelper = 17;
    internal const uint BoundaryConsumed = 0;
    internal const uint BoundaryFetch = 1;
    internal const uint BoundaryResume = 2;
    internal const int MaximumBindings = 16384;
    internal const ulong DataSpace = 1;
    internal const ulong CodeSpace = 2;
    internal const int DispatchAddressBits = 16;
    internal static readonly int GuestAddressBits = System.Numerics.BitOperations.Log2(Cpu80186Constants.AddressMask) + 1;
    internal const int PageShift = 8;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const ulong ContinuationBudget = 1;
    internal const string FrontendId = "e967a40b-0653-5474-89ba-7622a252cf58";
    internal const ulong FrontendRevision = 3;
    internal const ulong StateRevision = 1;
    internal const ulong HelperRevision = 3;
    internal const string StateError = "80186 native continuation state is inconsistent.";
    internal const string ClockError = "80186 execution clocks were advanced outside instruction finalization.";

}
