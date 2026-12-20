using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private Dynarec.Value DivideUnsignedLow(Dynarec.Value dividend, Dynarec.Value divisor)
    {
        divisor = Low(divisor);
        Dynarec.Value high = High(dividend), low = Low(dividend);
        Dynarec.Value remainder = U(0), quotient = U(0);
        // This loop builds a finite native arithmetic sequence; it is not an
        // interpreter callback or a runtime loop through guest instructions.
        for (int bit = checked((int)(2 * Sh4CompilationConstants.RegisterBits)) - 1; bit >= 0; bit--)
        {
            Dynarec.Value source = bit >= Sh4CompilationConstants.RegisterBits ? high : low;
            int position = bit % checked((int)Sh4CompilationConstants.RegisterBits);
            Dynarec.Value carry = Binary(Dynarec.IrOp.ShiftRight, remainder,
                U(Sh4CompilationConstants.RegisterBits - 1));
            Dynarec.Value shifted = Or(Binary(Dynarec.IrOp.ShiftLeft, remainder, U(1)),
                And(Binary(Dynarec.IrOp.ShiftRight, source, U(checked((uint)position))), 1));
            Dynarec.Value subtract = Or(carry,
                Zero(Binary(Dynarec.IrOp.LessUnsigned, shifted, divisor)));
            remainder = Choose(subtract, Sub(shifted, divisor), shifted);
            quotient = Or(Binary(Dynarec.IrOp.ShiftLeft, quotient, U(1)), subtract);
        }
        return Choose(Zero(divisor), U(0), quotient);
    }

    private bool TryEmitDivision(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_div1:
            {
                Dynarec.Value status = LoadState((int)Sh4ContextLayout.SrStatus, Dynarec.DataType.I32);
                Dynarec.Value oldQ = NonZero(And(status, Sh4CompilationConstants.QMask));
                Dynarec.Value m = NonZero(And(status, Sh4CompilationConstants.MMask));
                Dynarec.Value qXorM = Xor(oldQ, m);
                Dynarec.Value source = Read(op.Source1), divisor = Read(op.Source2), t = Read(op.Source3);
                Dynarec.Value q = Binary(Dynarec.IrOp.ShiftRight, source, U(31));
                Dynarec.Value shifted = Or(Binary(Dynarec.IrOp.ShiftLeft, source, U(1)), t);
                Dynarec.Value result = Choose(qXorM, Add(shifted, divisor), Sub(shifted, divisor));
                Dynarec.Value borrow = EmitBinary(Dynarec.IrOp.LessUnsigned, shifted, result, Dynarec.DataType.I32);
                Dynarec.Value carry = EmitBinary(Dynarec.IrOp.LessUnsigned, result, shifted, Dynarec.DataType.I32);
                q = Xor(q, Xor(m, Choose(qXorM, carry, borrow)));
                Dynarec.Value nextStatus = Or(And(status, ~Sh4CompilationConstants.QMask), Choose(q, U(Sh4CompilationConstants.QMask), U(0)));
                StoreState((int)Sh4ContextLayout.SrStatus, nextStatus);
                Write(op.Destination, result);
                Write(op.Destination2, Zero(Xor(q, m)));
                return true;
            }
            case shop_div32p2:
            {
                Dynarec.Value remainder = Read(op.Source1), divisor = Read(op.Source2), t = Read(op.Source3);
                Dynarec.Value negative = NonZero(And(t, 0x80000000));
                Dynarec.Value odd = NonZero(And(t, 1));
                Dynarec.Value positiveDivisor = EmitBinary(Dynarec.IrOp.LessSigned, U(0), divisor, Dynarec.DataType.I32);
                Dynarec.Value negativeResult = Sub(remainder, positiveDivisor);
                negativeResult = Choose(odd, Add(negativeResult, divisor), negativeResult);
                Dynarec.Value positiveResult = Choose(odd, remainder, Sub(remainder, divisor));
                Write(op.Destination, Choose(negative, negativeResult, positiveResult));
                return true;
            }
            case shop_div32u:
            case shop_div32s:
            {
                bool signed = op.Operation == shop_div32s;
                Dynarec.Value low = Read(op.Source1), divisor = Read(op.Source2), high = Read(op.Source3);
                Dynarec.Value dividend = EmitBinary(Dynarec.IrOp.Or,
                    EmitBinary(Dynarec.IrOp.ShiftLeft, Extend(high, false), U(Sh4CompilationConstants.RegisterBits), Dynarec.DataType.I64),
                    Extend(low, false), Dynarec.DataType.I64);
                Dynarec.Value zero = Zero(divisor);
                Dynarec.Value quotient;
                Dynarec.Value remainder;
                if (!signed)
                {
                    quotient = DivideUnsignedLow(dividend, Extend(divisor, false));
                    quotient = Choose(zero, U(0), quotient);
                    remainder = Sub(low, Binary(Dynarec.IrOp.Multiply, quotient, divisor));
                }
                else
                {
                    Dynarec.Value negativeDividend = EmitBinary(Dynarec.IrOp.LessSigned, dividend, Constant(0UL), Dynarec.DataType.I32);
                    Dynarec.Value adjusted = EmitBinary(Dynarec.IrOp.Add, dividend, Extend(negativeDividend, false), Dynarec.DataType.I64);
                    Dynarec.Value negativeDivisor = EmitBinary(Dynarec.IrOp.LessSigned, divisor, U(0), Dynarec.DataType.I32);
                    Dynarec.Value magnitude = Choose(negativeDividend,
                        EmitBinary(Dynarec.IrOp.Subtract, Constant(0UL), adjusted, Dynarec.DataType.I64), adjusted);
                    Dynarec.Value divisorMagnitude = Choose(negativeDivisor, Sub(U(0), divisor), divisor);
                    quotient = DivideUnsignedLow(magnitude, Extend(divisorMagnitude, false));
                    quotient = Choose(Xor(negativeDividend, negativeDivisor), Sub(U(0), quotient), quotient);
                    quotient = Choose(zero, U(0), quotient);
                    remainder = Sub(Low(adjusted), Binary(Dynarec.IrOp.Multiply, quotient, divisor));
                    Dynarec.Value differentSigns = EmitBinary(Dynarec.IrOp.LessSigned, Xor(high, divisor), U(0), Dynarec.DataType.I32);
                    quotient = Sub(quotient, differentSigns);
                    Dynarec.Value negativeHigh = EmitBinary(Dynarec.IrOp.LessSigned, high, U(0), Dynarec.DataType.I32);
                    remainder = Sub(remainder, Binary(Dynarec.IrOp.And, Zero(differentSigns), negativeHigh));
                }
                Write(op.Destination, quotient);
                Write(op.Destination2, remainder);
                return true;
            }
            default:
                return false;
        }
    }
}
