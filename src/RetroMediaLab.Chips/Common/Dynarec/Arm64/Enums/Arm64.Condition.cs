namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal enum Condition : byte { Equal, NotEqual, Carry, NoCarry, Negative, Positive, Overflow, NoOverflow, Higher, LowerOrSame, GreaterOrEqual, Less, Greater, LessOrEqual, Always }
}
