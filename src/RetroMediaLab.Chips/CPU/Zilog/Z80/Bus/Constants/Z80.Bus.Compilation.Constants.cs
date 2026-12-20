namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants;

internal static class Z80BusCompilationConstants
{
    internal enum Point : uint
    {
        None, DecodeBase, DecodeEd, DecodeCb, DecodeIndexedCb,
        BusCompleted, InternalCompleted, Complete
    }

    internal enum Word
    {
        AF, BC, DE, HL, AlternateAF, AlternateBC, AlternateDE, AlternateHL,
        IX, IY, SP, PC, I, R, WZ, Q,
        Flow, Operation, Index, Opcode, RegisterCode, PairCode, Low,
        Address, TemporaryWord, InstructionAddress, InternalClocks,
        FlagsModified, SampledData, Iff2, InterruptMode, InterruptSequence, Point, Count
    }

    internal const int ModeOffset = ((int)Word.Count * sizeof(uint) + sizeof(ulong) - 1)
        & -sizeof(ulong);
    internal const int VariantOffset = ModeOffset + sizeof(ulong);
    internal const int StateBytes = VariantOffset + sizeof(ulong);
    internal const int StateWords = StateBytes / sizeof(uint);
    internal enum Helper
    {
        Retire, Fetch, Cycle, Internal, InterruptControl, Control,
        ReleaseWrite, Boundary, Unsupported, Finish, Synchronize,
        ConditionalInternal, ConditionalRead
    }
    internal enum InterruptAction { Disable, Enable, SetMode, ReturnNmi }
    internal enum ControlAction { Halted, InterruptSequence }
    internal const int FieldBits = 8;
    internal const int FlowShift = FieldBits;
    internal const int OpcodeShift = FieldBits * 2;
    internal const int IndexShift = FieldBits * 3;
    internal const int OperationShift = FieldBits * 4;
    internal const int RegisterShift = FieldBits * 5;
    internal const int PairShift = FieldBits * 6;
    internal const int InterruptShift = FieldBits * 7;
    internal const uint InterruptModeMask = 3;
    internal const uint InterruptSequenceFlag = 4;
    internal const uint NmiVector = 0x66;
    internal const uint Mode1Vector = 0x38;
    internal const uint ByteMask = byte.MaxValue;
    internal const uint WordMask = ushort.MaxValue;
    internal const int ByteBits = sizeof(byte) * 8;
    internal const int MaximumBindings = 4096;
    internal const ulong DataSpace = 1;
    internal const ulong CodeSpace = 2;
    internal const ulong FirstFlagsSpace = CodeSpace + 1;
    internal const int FirstFlagsReadHelper = (int)Helper.ConditionalRead + 1;
    internal const int AddressBits = 16;
    internal const int PageShift = 8;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const ulong ContinuationBudget = 1;
    internal const string FrontendId = "9389ec8a-7ac1-47ae-8dd5-4db4fc788330";
    internal const ulong FrontendRevision = 2;
    internal const ulong StateRevision = 1;
    internal const ulong HelperRevision = 3;
    internal const string StateError = "Invalid Z80 pin-sequencer native continuation.";
    internal const string PlatformError = "Native code is unavailable on this host.";
    internal const string ClockError = "The Z80 pin sequencer owns its external clock.";
}
