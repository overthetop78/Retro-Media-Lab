using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Common;

internal static partial class M68000CompilationArithmetic
{
    private static readonly uint[] RotationReciprocals =
    [
        RotationReciprocal(M68000Constants.ByteBits + 1),
        RotationReciprocal(M68000Constants.WordBits + 1),
        RotationReciprocal(M68000Constants.LongBits + 1)
    ];

    private static uint RotationReciprocal(uint period)
        => (M68000Constants.ShiftReciprocalScale + period - 1) / period;

    internal static Dynarec.Value ShiftRemainder(Dynarec.RegionBuilder builder,
        Dynarec.Value count, uint period)
    {
        int index = period switch
        {
            M68000Constants.ByteBits + 1 => 0,
            M68000Constants.WordBits + 1 => 1,
            M68000Constants.LongBits + 1 => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(period))
        };
        // Register shift counts are masked to 0..63 before this translation.
        // For periods 9, 17 and 33 the reciprocal gives the exact quotient.
        Dynarec.Value quotient = Shr(builder,
            Op(builder, Dynarec.IrOp.Multiply, count, Const(builder, RotationReciprocals[index])),
            M68000Constants.ShiftReciprocalBits);
        return Sub(builder, count, Op(builder, Dynarec.IrOp.Multiply, quotient, Const(builder, period)));
    }
}
