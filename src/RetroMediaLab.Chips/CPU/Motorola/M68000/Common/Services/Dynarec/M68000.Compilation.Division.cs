using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Common;

internal static partial class M68000CompilationArithmetic
{
    internal static Dynarec.Value DivideUnsigned(Dynarec.RegionBuilder builder,
        Dynarec.Value dividend, Dynarec.Value divisor)
    {
        Dynarec.Value remainder = Const(builder, 0), quotient = Const(builder, 0);
        for (int bit = M68000Constants.LongBits - 1; bit >= 0; bit--)
        {
            Dynarec.Value carry = Shr(builder, remainder, M68000Constants.LongBits - 1);
            Dynarec.Value shifted = Or(builder, Shl(builder, remainder, 1),
                And(builder, Shr(builder, dividend, bit), 1));
            Dynarec.Value subtract = Or(builder, carry,
                Zero(builder, Op(builder, Dynarec.IrOp.LessUnsigned, shifted, divisor)));
            remainder = builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32,
                subtract, Sub(builder, shifted, divisor), shifted);
            quotient = Or(builder, Shl(builder, quotient, 1), subtract);
        }
        return builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32,
            NonZero(builder, divisor), quotient, Const(builder, 0));
    }

    internal static Dynarec.Value DivideSigned(Dynarec.RegionBuilder builder,
        Dynarec.Value dividend, Dynarec.Value divisor)
    {
        Dynarec.Value zero = Const(builder, 0);
        Dynarec.Value negativeDividend = Op(builder, Dynarec.IrOp.LessSigned, dividend, zero);
        Dynarec.Value negativeDivisor = Op(builder, Dynarec.IrOp.LessSigned, divisor, zero);
        Dynarec.Value quotient = DivideUnsigned(builder,
            builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32,
                negativeDividend, Sub(builder, zero, dividend), dividend),
            builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32,
                negativeDivisor, Sub(builder, zero, divisor), divisor));
        return builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32,
            Xor(builder, negativeDividend, negativeDivisor), Sub(builder, zero, quotient), quotient);
    }
}
