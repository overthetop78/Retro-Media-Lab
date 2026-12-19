using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private J.Value FloatingBits(Sh4ShilParameter parameter, bool wide)
    {
        if (!wide) return Read(parameter);
        J.Value high = Extend(Read(parameter, lane: 0), false);
        J.Value low = Extend(Read(parameter, lane: 1), false);
        return _b.Binary(J.IrOp.Or,
            _b.Binary(J.IrOp.ShiftLeft, high, U(Sh4PortableConstants.RegisterBits), J.IrType.I64), low, J.IrType.I64);
    }

    private J.Value Floating(Sh4ShilParameter parameter, bool wide)
        => _b.Unary(J.IrOp.Bitcast, FloatingBits(parameter, wide), wide ? J.IrType.F64 : J.IrType.F32);

    private void WriteFloating(Sh4ShilParameter parameter, J.Value value, bool wide, bool normalizeNaN)
    {
        J.Value bits = _b.Unary(J.IrOp.Bitcast, value, wide ? J.IrType.I64 : J.IrType.I32);
#if SH4_STRICT_MODE
        if (normalizeNaN)
        {
            J.Value magnitude = wide
                ? _b.Binary(J.IrOp.And, bits, _b.Constant(0x7FFFFFFFFFFFFFFFUL), J.IrType.I64)
                : And(bits, N.FloatMagnitude);
            J.Value infinity = wide ? _b.Constant(0x7FF0000000000000UL) : U(N.FloatInfinity);
            J.Value nan = _b.Binary(J.IrOp.LessUnsigned, infinity, magnitude, J.IrType.I32);
            bits = _b.Choose(nan, wide ? _b.Constant(0x7FF7FFFFFFFFFFFFUL) : U(N.FloatCanonicalNaN), bits);
        }
#endif
        if (wide)
        {
            Write(parameter, High(bits), 0);
            Write(parameter, Low(bits), 1);
        }
        else Write(parameter, bits);
    }

    private bool TryEmitFloating(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        switch (op.Operation)
        {
            case shop_fadd:
            case shop_fsub:
            case shop_fmul:
            case shop_fdiv:
            {
                J.IrOp operation = op.Operation switch
                {
                    shop_fadd => J.IrOp.FloatAdd,
                    shop_fsub => J.IrOp.FloatSubtract,
                    shop_fmul => J.IrOp.FloatMultiply,
                    _ => J.IrOp.FloatDivide
                };
                J.Value result = Binary(operation, Floating(op.Source1, wide), Floating(op.Source2, wide));
                WriteFloating(op.Destination, result, wide, normalizeNaN: true);
                return true;
            }
            case shop_fsqrt:
            {
                J.Value result = _b.Unary(J.IrOp.FloatSqrt, Floating(op.Source1, wide), wide ? J.IrType.F64 : J.IrType.F32);
                WriteFloating(op.Destination, result, wide, normalizeNaN: false);
                return true;
            }
            case shop_fabs:
            case shop_fneg:
            {
                J.Value bits = FloatingBits(op.Source1, wide);
                if (wide)
                    bits = _b.Binary(op.Operation == shop_fabs ? J.IrOp.And : J.IrOp.Xor,
                        bits, _b.Constant(op.Operation == shop_fabs ? 0x7FFFFFFFFFFFFFFFUL : 0x8000000000000000UL), J.IrType.I64);
                else
                    bits = op.Operation == shop_fabs ? And(bits, N.FloatMagnitude) : Xor(bits, U(N.FloatSign));
                WriteFloating(op.Destination,
                    _b.Unary(J.IrOp.Bitcast, bits, wide ? J.IrType.F64 : J.IrType.F32), wide, normalizeNaN: false);
                return true;
            }
            case shop_fseteq:
            case shop_fsetgt:
            {
                J.Value left = FloatingBits(op.Source1, wide), right = FloatingBits(op.Source2, wide);
                J.IrType integer = wide ? J.IrType.I64 : J.IrType.I32;
                J.Value sign = wide ? _b.Constant(0x8000000000000000UL) : U(N.FloatSign);
                J.Value magnitude = wide ? _b.Constant(0x7FFFFFFFFFFFFFFFUL) : U(N.FloatMagnitude);
                J.Value infinity = wide ? _b.Constant(0x7FF0000000000000UL) : U(N.FloatInfinity);
                J.Value zero = wide ? _b.Constant(0UL) : U(0);
                J.Value lm = _b.Binary(J.IrOp.And, left, magnitude, integer);
                J.Value rm = _b.Binary(J.IrOp.And, right, magnitude, integer);
                J.Value nan = Or(_b.Binary(J.IrOp.LessUnsigned, infinity, lm, J.IrType.I32),
                    _b.Binary(J.IrOp.LessUnsigned, infinity, rm, J.IrType.I32));
                J.Value bothZero = _b.Binary(J.IrOp.Equal, _b.Binary(J.IrOp.Or, lm, rm, integer), zero, J.IrType.I32);
                J.Value result;
                if (op.Operation == shop_fseteq)
                    result = Or(_b.Binary(J.IrOp.Equal, left, right, J.IrType.I32), bothZero);
                else
                {
                    J.Value negativeLeft = _b.Binary(J.IrOp.LessSigned, left, zero, J.IrType.I32);
                    J.Value negativeRight = _b.Binary(J.IrOp.LessSigned, right, zero, J.IrType.I32);
                    J.Value leftKey = _b.Choose(negativeLeft, Not(left), _b.Binary(J.IrOp.Xor, left, sign, integer));
                    J.Value rightKey = _b.Choose(negativeRight, Not(right), _b.Binary(J.IrOp.Xor, right, sign, integer));
                    result = _b.Binary(J.IrOp.And, Zero(bothZero),
                        _b.Binary(J.IrOp.LessUnsigned, rightKey, leftKey, J.IrType.I32), J.IrType.I32);
                }
                Write(op.Destination, Binary(J.IrOp.And, result, Zero(nan)));
                return true;
            }
            default:
                return false;
        }
    }
}
