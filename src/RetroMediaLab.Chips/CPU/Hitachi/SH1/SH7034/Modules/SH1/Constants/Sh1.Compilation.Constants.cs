namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal static class Sh1CompilationConstants
{
    internal enum Point : uint { None, Execute, Complete, DelaySlot }
    internal enum Helper { Read8, Read16, Read32, Write8, Write16, Write32, CheckWait, HandleBiosFunction, ReadRegister, WriteRegister }
    internal const uint LongReadWaitSize = 2;
    internal const uint StatusMask = 0x000003F3;
    internal const uint BranchDisplacementMask = 0x0FFF, BranchDisplacementSign = 0x0800;
    internal const int BranchDisplacementBits = 12;
    internal const uint BranchTakenCycles = 3, DelayedBranchCycles = 2, ExceptionReturnCycles = 4;
    internal const uint LongSign = 0x80000000, LongPositiveMaximum = 0x7FFFFFFF;
    internal const uint AccumulatorSign = 0x00008000, AccumulatorNegativeLimit = 0xFFFF8000;
    internal const uint AccumulatorPositiveLimit = 0x00007FFF, AccumulatorHighExtension = 0xFFFF0000;
    internal const int SaturationBit = 1, QuotientBit = 8, DivisorSignBit = 9;
    internal const uint IllegalVector = 4;
    internal enum Word
    {
        Status, GlobalBase, VectorBase, MultiplyHigh, MultiplyLow,
        Procedure, ProgramCounter, Delay, Cycles,
        Point, Opcode, FetchAddress, DelayAddress, Profile, Mode, Variant, Count
    }
    internal const int RegisterCount = 16;
    internal const int RegisterBytes = RegisterCount * sizeof(uint);
    internal const uint RegisterBits = sizeof(uint) * 8;
    internal const int RegisterPageShift = 6;
    internal const int OpcodeBits = sizeof(ushort) * 8;
    internal const int PointBits = sizeof(byte) * 8;
    internal const ulong PointMask = byte.MaxValue;
    internal const uint Sh1Profile = 1;
    internal const ulong RegisterSpace = 1;
    internal const ulong CodeSpace = 2;
    internal const int DispatchAddressBits = 32;
    internal const int CodePageShift = 10;
    internal const int InstructionAlignmentShift = 1;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const string FrontendId = "3cf5a8e1-7c03-4bc5-8e76-1cb7ce844850";
    internal const ulong FrontendRevision = 2, StateRevision = 1, HelperRevision = 2;
    internal const ulong BodyBudget = 1;
    internal const string StateError = "Invalid SH-1/SH-2 native continuation.";
}
