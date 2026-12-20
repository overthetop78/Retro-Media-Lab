namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Common;

internal static class M68000CompilationConstants
{
    internal const int ByteBits = sizeof(byte) * 8;
    internal const int WordBits = sizeof(ushort) * 8;
    internal const int LongBits = sizeof(uint) * 8;
    internal const int ShiftReciprocalBits = WordBits;
    internal const uint ShiftReciprocalScale = 1u << ShiftReciprocalBits;
    internal const uint ByteMask = byte.MaxValue;
    internal const uint WordMask = ushort.MaxValue;
    internal const uint LongMask = uint.MaxValue;
    internal const int CarryShift = ByteBits;
    internal const int SignShift = ByteBits - 1;
    internal const uint CarryFlag = 1u << CarryShift;
    internal const uint NegativeFlag = 1u << SignShift;
    internal const uint OverflowFlag = NegativeFlag;
    internal const uint CcrCarry = 1;
    internal const uint CcrOverflow = 2;
    internal const uint CcrZero = 4;
    internal const uint CcrNegative = 8;
    internal const uint CcrExtend = 16;
    internal const uint CcrMask = CcrCarry | CcrOverflow | CcrZero | CcrNegative | CcrExtend;
    internal const uint StatusTraceMask = 1u << (WordBits - 1);
    internal const uint StatusInterruptMask = 7u << ByteBits;
    internal const int StatusSupervisorShift = 11;
    internal const int LongCarryShift = LongBits - CarryShift - 1;
}
