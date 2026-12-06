namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal enum Condition : byte
    {
        Overflow, NoOverflow, Carry, NoCarry, Zero, NotZero, BelowOrEqual, Above,
        Sign, NoSign, Parity, NoParity, Less, GreaterOrEqual, LessOrEqual, Greater
    }
}
