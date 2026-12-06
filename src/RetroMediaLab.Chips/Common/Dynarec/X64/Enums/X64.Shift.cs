namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal enum Shift : byte { RotateLeft, RotateRight, RotateCarryLeft, RotateCarryRight, Left, Right, ArithmeticRight = 7 }
}
