using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal static partial class Sh2CompilationConstants
{
    internal enum Point : uint { None, Execute, Complete }
    internal enum Word
    {
        ProgramCounter, PendingCounter, GlobalBase, VectorBase, Procedure,
        InterruptDelay, ExceptionTrap, Branch, Status, Accumulator, PollingEpoch,
        Point, Opcode, FetchAddress, ReadValue, ReadSucceeded, ReadAllowed, RuntimeMemoryFlags,
        Cycles, BusDeadline, Mode, Variant,
        ExecutionEnd, PendingClocks, ExecutionRequests, IrqLevel, Words, Length, ChainEnabled,
        Register0, Count = Register0 + RegisterCount
    }
    internal enum Helper
    {
        Read8, Read16, Read32, Write8, Write16, Write32,
        Charge, Illegal, IllegalSlot, Sleep, DtIdleWindow, RefreshReadPage,
        ReadMemoryFault32, ReadMemoryFault64, WriteMemoryFault32, AdvanceInstruction,
        WordMiss8, WordMiss16, WordMiss32,
        WordWriteMiss8, WordWriteMiss16, WordWriteMiss32
    }
    internal const int RegisterCount = 16;
    internal const uint RegisterBits = sizeof(uint) * 8;
    internal const ulong OpcodeSpace = 13;
    internal const int DispatchAddressBits = 32, InstructionAlignmentShift = 1;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const ulong IdleAccelerationProfile = 1;
    internal const ulong DeferredClockProfile = 32;
    internal const uint DtLoopOpcode = 0x8BFD;
    internal const long MacLongMinimum = -(1L << 47), MacLongMaximum = (1L << 47) - 1;
    internal const uint PcAdvance = 4, InstructionBytes = sizeof(ushort);
    internal const uint StatusMask = 0x3F3;
    internal const int QuotientBit = 8, DivisorSignBit = 9, SaturationBit = 1;
    internal const int DelayedBranch = 1, ImmediateBranch = 2;
    internal const string FrontendId = "e3e3a8b8-9803-4f15-9b26-2f19559d68e5";
    internal const ulong FrontendRevision = 12, HelperRevision = 6;
    internal const int OpcodeBits = sizeof(ushort) * 8;
    // Let the arena limit native bytes independently of the size of the opcode space.
    internal const int MaximumBindings = 1 << OpcodeBits;
    internal const int WordsPerKey = sizeof(ulong) / sizeof(ushort);
    internal const uint FirstSequenceId = ushort.MaxValue + 1u;
    internal const uint AdvanceId = FirstSequenceId + MaximumBindings;
    internal const ulong AdvanceAddress = (ulong)AdvanceId << InstructionAlignmentShift;
    internal const uint BodyMask = AdvanceId - 1;
    internal const int LengthShift = OpcodeBits + 1, CostShift = LengthShift + 2;
    internal const int InterruptMaskShift = 4;
    internal const ulong LayoutHashOffset = 14695981039346656037UL, LayoutHashPrime = 1099511628211UL;
    internal const string StateError = "Invalid generic SH-2 native continuation.";
}
