using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private J.Value DivideUnsignedLow(J.Value dividend, J.Value divisor)
        => _b.Binary(J.IrOp.DivideWideWordUnsignedLow, dividend, Low(divisor), J.IrType.I32);

    private bool TryEmitDivision(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_div1:
            {
                J.Value status = _b.LoadState((int)Sh4ContextLayout.SrStatus, J.IrType.I32);
                J.Value oldQ = NonZero(And(status, N.QMask));
                J.Value m = NonZero(And(status, N.MMask));
                J.Value qXorM = Xor(oldQ, m);
                J.Value source = Read(op.Source1), divisor = Read(op.Source2), t = Read(op.Source3);
                J.Value q = Binary(J.IrOp.ShiftRight, source, U(31));
                J.Value shifted = Or(Binary(J.IrOp.ShiftLeft, source, U(1)), t);
                J.Value result = _b.Choose(qXorM, Add(shifted, divisor), Sub(shifted, divisor));
                J.Value borrow = _b.Binary(J.IrOp.LessUnsigned, shifted, result, J.IrType.I32);
                J.Value carry = _b.Binary(J.IrOp.LessUnsigned, result, shifted, J.IrType.I32);
                q = Xor(q, Xor(m, _b.Choose(qXorM, carry, borrow)));
                J.Value nextStatus = Or(And(status, ~N.QMask), _b.Choose(q, U(N.QMask), U(0)));
                _b.StoreState((int)Sh4ContextLayout.SrStatus, nextStatus);
                Write(op.Destination, result);
                Write(op.Destination2, Zero(Xor(q, m)));
                return true;
            }
            case shop_div32p2:
            {
                J.Value remainder = Read(op.Source1), divisor = Read(op.Source2), t = Read(op.Source3);
                J.Value negative = NonZero(And(t, 0x80000000));
                J.Value odd = NonZero(And(t, 1));
                J.Value positiveDivisor = _b.Binary(J.IrOp.LessSigned, U(0), divisor, J.IrType.I32);
                J.Value negativeResult = Sub(remainder, positiveDivisor);
                negativeResult = _b.Choose(odd, Add(negativeResult, divisor), negativeResult);
                J.Value positiveResult = _b.Choose(odd, remainder, Sub(remainder, divisor));
                Write(op.Destination, _b.Choose(negative, negativeResult, positiveResult));
                return true;
            }
            case shop_div32u:
            case shop_div32s:
            {
                bool signed = op.Operation == shop_div32s;
                J.Value low = Read(op.Source1), divisor = Read(op.Source2), high = Read(op.Source3);
                J.Value dividend = _b.Binary(J.IrOp.Or,
                    _b.Binary(J.IrOp.ShiftLeft, Extend(high, false), U(Sh4PortableConstants.RegisterBits), J.IrType.I64),
                    Extend(low, false), J.IrType.I64);
                J.Value zero = Zero(divisor);
                J.Value quotient;
                J.Value remainder;
                if (!signed)
                {
                    quotient = DivideUnsignedLow(dividend, Extend(divisor, false));
                    quotient = _b.Choose(zero, U(0), quotient);
                    remainder = Sub(low, Binary(J.IrOp.Multiply, quotient, divisor));
                }
                else
                {
                    J.Value negativeDividend = _b.Binary(J.IrOp.LessSigned, dividend, _b.Constant(0UL), J.IrType.I32);
                    J.Value adjusted = _b.Binary(J.IrOp.Add, dividend, Extend(negativeDividend, false), J.IrType.I64);
                    J.Value negativeDivisor = _b.Binary(J.IrOp.LessSigned, divisor, U(0), J.IrType.I32);
                    J.Value magnitude = _b.Choose(negativeDividend,
                        _b.Binary(J.IrOp.Subtract, _b.Constant(0UL), adjusted, J.IrType.I64), adjusted);
                    J.Value divisorMagnitude = _b.Choose(negativeDivisor, Sub(U(0), divisor), divisor);
                    quotient = DivideUnsignedLow(magnitude, Extend(divisorMagnitude, false));
                    quotient = _b.Choose(Xor(negativeDividend, negativeDivisor), Sub(U(0), quotient), quotient);
                    quotient = _b.Choose(zero, U(0), quotient);
                    remainder = Sub(Low(adjusted), Binary(J.IrOp.Multiply, quotient, divisor));
                    J.Value differentSigns = _b.Binary(J.IrOp.LessSigned, Xor(high, divisor), U(0), J.IrType.I32);
                    quotient = Sub(quotient, differentSigns);
                    J.Value negativeHigh = _b.Binary(J.IrOp.LessSigned, high, U(0), J.IrType.I32);
                    remainder = Sub(remainder, Binary(J.IrOp.And, Zero(differentSigns), negativeHigh));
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
