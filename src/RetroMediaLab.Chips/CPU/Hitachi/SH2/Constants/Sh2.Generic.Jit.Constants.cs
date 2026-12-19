namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal static partial class Sh2GenericJitConstants
{
    internal enum Point : uint { None, Execute, Complete }
    internal enum Word
    {
        ProgramCounter, PendingCounter, GlobalBase, VectorBase, Procedure,
        InterruptDelay, ExceptionTrap, Branch, Status, Accumulator, PollingEpoch,
        Point, Opcode, FetchAddress, ReadValue, ReadSucceeded, ReadAllowed, RuntimeMemoryFlags,
        Cycles, BusDeadline, Mode, Variant, Count
    }
    internal enum Helper
    {
        Read8, Read16, Read32, Write8, Write16, Write32,
        Charge, Illegal, IllegalSlot, Sleep, DtIdleWindow, RefreshReadPage
    }
    internal const int RegisterCount = 16, RegisterBytes = RegisterCount * sizeof(uint);
    internal const uint RegisterBits = sizeof(uint) * 8;
    internal const int RegisterPageShift = 6, PointBits = sizeof(byte) * 8;
    internal const ulong RegisterSpace = 1, PointMask = byte.MaxValue;
    internal const ulong IdleAccelerationProfile = 1;
    internal const uint DtLoopOpcode = 0x8BFD;
    internal const long MacLongMinimum = -(1L << 47), MacLongMaximum = (1L << 47) - 1;
    internal const uint PcAdvance = 4, InstructionBytes = sizeof(ushort);
    internal const uint StatusMask = 0x3F3;
    internal const int QuotientBit = 8, DivisorSignBit = 9, SaturationBit = 1;
    internal const int DelayedBranch = 1, ImmediateBranch = 2;
    internal const string FrontendId = "e3e3a8b8-9803-4f15-9b26-2f19559d68e5";
    internal const ulong FrontendRevision = 1, HelperRevision = 1;
    internal const uint HotThreshold = 2, RetryDispatches = 64;
    internal const int MaximumBindings = 4096, DependencyPageShift = 10;
    internal const ulong BodyBudget = 1;
    internal const ulong LayoutHashOffset = 14695981039346656037UL, LayoutHashPrime = 1099511628211UL;
    internal const string StateError = "Invalid generic SH-2 native continuation.";
    internal const string ClockError = "Generic SH-2 clocks belong to the existing bus driver.";
}
