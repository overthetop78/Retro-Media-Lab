namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal static class C68kCompilationConstants
{
    internal enum Point : uint { None, Execute, Complete }
    internal enum Helper
    {
        ReadByte, ReadWord, ReadLong, ReadLongDecrement,
        WriteByte, WriteWord, WriteLong, WriteLongDecrement, SetExecutionPc, ResetSignal,
        FetchWord, ReadDataRegister, WriteDataRegister, ReadAddressRegister, WriteAddressRegister, ReadWindowByte
    }
    internal enum ImmediateOperation : ushort
    {
        Or = 0x0000, And = 0x0200, Subtract = 0x0400,
        Add = 0x0600, ExclusiveOr = 0x0A00, Compare = 0x0C00
    }
    internal const int OperandRegisterMask = 7;
    internal const int OperandModeShift = 3;
    internal const int InstructionSizeShift = 6;
    internal const int InstructionSizeMask = 3;
    internal const int RegisterXShift = 9;
    internal const ushort OperationFamilyMask = 0xFF00;
    internal const ushort OriCcr = 0x003C, OriSr = 0x007C;
    internal const ushort AndiCcr = 0x023C, AndiSr = 0x027C;
    internal const ushort EoriCcr = 0x0A3C, EoriSr = 0x0A7C;
    internal const ushort MoveqTag = 0x7000;
    internal const ushort ExchangeDataTag = 0xC140;
    internal const ushort ExchangeAddressTag = 0xC148;
    internal const ushort ExchangeMixedTag = 0xC188;
    internal enum Family : ushort
    {
        MoveByte = 0x1000, MoveLong = 0x2000, MoveWord = 0x3000,
        Quick = 0x5000, Or = 0x8000, Subtract = 0x9000, Compare = 0xB000,
        And = 0xC000, Add = 0xD000
    }
    internal const ushort FamilyMask = 0xF000;
    internal const ushort DirectionMask = 0x0100;
    internal enum UnaryOperation : ushort
    {
        NegateExtend = 0x4000, Clear = 0x4200, Negate = 0x4400, Not = 0x4600, Test = 0x4A00
    }
    internal const ushort IllegalTag = 0x4AFC;
    internal const ushort SwapTag = 0x4840;
    internal const ushort ExtendWordTag = 0x4880, ExtendLongTag = 0x48C0;
    internal const ushort OperandFormMask = 0xFFC0, TasTag = 0x4AC0;
    internal enum BitOperation { Test, Change, Clear, Set }
    internal const ushort DynamicBitMask = 0xF100, DynamicBitFamily = 0x0100;
    internal const ushort StaticBitFamily = 0x0800;
    internal const ushort MovepReadWordTag = 0x0108, MovepReadLongTag = 0x0148;
    internal const ushort MovepWriteWordTag = 0x0188, MovepWriteLongTag = 0x01C8;
    internal const int MovepByteStride = 2;
    internal const ushort MoveFromSrTag = 0x40C0, MoveToCcrTag = 0x44C0, MoveToSrTag = 0x46C0;
    internal const ushort LeaMask = 0xF1C0, LeaTag = 0x41C0;
    internal const ushort PeaTag = 0x4840, JsrTag = 0x4E80, JumpTag = 0x4EC0;
    internal const ushort LinkTag = 0x4E50, LinkSpTag = 0x4E57;
    internal const ushort UnlinkTag = 0x4E58, UnlinkSpTag = 0x4E5F;
    internal const ushort AddressToUspTag = 0x4E60, UspToAddressTag = 0x4E68;
    internal const ushort RegisterFormMask = 0xFFF8;
    internal const ushort ResetTag = 0x4E70, NopTag = 0x4E71, StopTag = 0x4E72;
    internal const ushort RteTag = 0x4E73, RtsTag = 0x4E75, TrapVTag = 0x4E76, RtrTag = 0x4E77;
    internal const ushort TrapTag = 0x4E40, TrapMask = 0xFFF0, TrapNumberMask = 0x000F;
    internal const ushort LineATag = 0xA000, LineFTag = 0xF000;
    internal const uint PrivilegedControlDebit = 4, ResetControlDebit = 132;
    internal const ushort BranchFamily = 0x6000;
    internal const int ConditionShift = 8, ConditionMask = 15;
    internal const uint BranchTakenDebit = 10, BranchNotTakenByteDebit = 8;
    internal const uint BranchNotTakenWordDebit = 12, BranchSubroutineDebit = 18;
    internal const uint DbConditionTrueDebit = 12, DbExpiredDebit = 14;
    internal const uint SetConditionTrueDebit = 6, SetConditionFalseDebit = 4;
    internal const ushort ChkTag = 0x4180;
    internal const ushort MultiplyUnsignedTag = 0xC0C0, MultiplySignedTag = 0xC1C0;
    internal const ushort DivideUnsignedTag = 0x80C0, DivideSignedTag = 0x81C0;
    internal const uint SignedMinimum = 0x80000000, SignedWordMinimum = 0xFFFF8000;
    internal const uint SignedWordMaximum = 0x7FFF;
    internal const ushort NegateDecimalTag = 0x4800;
    internal const ushort DecimalPairMask = 0xF1F0, AddDecimalTag = 0xC100, SubtractDecimalTag = 0x8100;
    internal const uint DecimalLowMask = 0x0F, DecimalHighMask = 0xF0;
    internal const uint DecimalDigitMaximum = 9, DecimalAdjustment = 6;
    internal const uint DecimalMaximum = 0x99, DecimalNegation = 0x9A;
    internal const uint DecimalHighAdjustment = 0xA0, DecimalLowOverflow = 0x0A;
    internal const uint DecimalHighStep = 0x10;
    internal const ushort MultipleMask = 0xFB80, MultipleTag = 0x4880;
    internal const ushort MultipleReadMask = 0x0400, MultipleLongMask = 0x0040;
    internal const uint MultipleCyclesPerByte = 2;
    internal const ushort ShiftFamily = 0xE000;
    internal enum MemoryShift { ArithmeticRight, ArithmeticLeft, LogicalRight, LogicalLeft, ExtendRight, ExtendLeft, RotateRight, RotateLeft }
    internal const int MemoryShiftSelection = 9;
    internal const ushort ShiftRegisterCountMask = 0x0020;
    internal const int ShiftKindShift = 3, ShiftKindMask = 3;
    internal const uint ShiftCountMask = 0x3F, ShiftCyclesPerBit = 2;
    internal enum RegisterShift { Arithmetic, Logical, Extend, Rotate }
    internal enum Word
    {
        Carry, Overflow, NotZero, Negative, Extend, InterruptMask, Supervisor,
        UserStack, ProgramCounter, Status, IrqLine, CycleToDo, CycleIo, CycleSup, Dirty,
        ExecutionPc, ExecutionCycles, Opcode, Exit, Point, FetchBias, FetchReady, FetchValue, Mode, Variant, ReadStart, ReadLength, ReadMask, ReadByteXor, Count
    }
    internal const int RegisterCount = 8;
    internal const int RegisterBytes = RegisterCount * sizeof(uint);
    internal const int RegisterPageShift = 5;
    internal const ulong DataRegisterSpace = 1;
    internal const ulong AddressRegisterSpace = 2;
    internal const ulong FetchSpace = 3;
    internal const ulong CodeSpace = 4;
    internal const ulong ReadDataSpace = 5;
    internal const int DispatchAddressBits = 32, InstructionAlignmentShift = 1;
    internal const int ArenaBytes = 16 * 1024 * 1024;
    internal const int FetchAddressBits = 32;
    internal const int FetchPageShift = 16;
    internal const int FetchPageBytes = 1 << FetchPageShift;
    internal const string FrontendId = "537c1946-8a24-4b7f-b180-b3c79595feb8";
    internal const ulong FrontendRevision = 7;
    internal const ulong StateRevision = 3;
    internal const ulong HelperRevision = 2;
    internal const int MaximumBindings = 4096;
    internal const ulong BodyBudget = 1;
    internal const string StateError = "Invalid C68k native continuation.";
}
