using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private Dynarec.Value FloatingBits(Sh4ShilParameter parameter, bool wide)
    {
        if (!wide) return Read(parameter);
        Dynarec.Value high = Extend(Read(parameter, lane: 0), false);
        Dynarec.Value low = Extend(Read(parameter, lane: 1), false);
        return EmitBinary(Dynarec.IrOp.Or,
            EmitBinary(Dynarec.IrOp.ShiftLeft, high, U(Sh4CompilationConstants.RegisterBits), Dynarec.DataType.I64), low, Dynarec.DataType.I64);
    }

    private void WriteFloatingBits(Sh4ShilParameter parameter, Dynarec.Value bits, bool wide)
    {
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
            case shop_fsqrt:
                EmitProtectedFloating(op);
                return true;
            case shop_fabs:
            case shop_fneg:
            {
                Dynarec.Value bits = FloatingBits(op.Source1, wide);
                if (wide)
                    bits = EmitBinary(op.Operation == shop_fabs ? Dynarec.IrOp.And : Dynarec.IrOp.Xor,
                        bits, Constant(op.Operation == shop_fabs ? 0x7FFFFFFFFFFFFFFFUL : 0x8000000000000000UL), Dynarec.DataType.I64);
                else
                    bits = op.Operation == shop_fabs ? And(bits, Sh4CompilationConstants.FloatMagnitude) : Xor(bits, U(Sh4CompilationConstants.FloatSign));
                WriteFloatingBits(op.Destination, bits, wide);
                return true;
            }
            case shop_fseteq:
            case shop_fsetgt:
            {
                Dynarec.Value left = FloatingBits(op.Source1, wide), right = FloatingBits(op.Source2, wide);
                Dynarec.DataType integer = wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
                Dynarec.Value sign = wide ? Constant(0x8000000000000000UL) : U(Sh4CompilationConstants.FloatSign);
                Dynarec.Value magnitude = wide ? Constant(0x7FFFFFFFFFFFFFFFUL) : U(Sh4CompilationConstants.FloatMagnitude);
                Dynarec.Value infinity = wide ? Constant(0x7FF0000000000000UL) : U(Sh4CompilationConstants.FloatInfinity);
                Dynarec.Value zero = wide ? Constant(0UL) : U(0);
                Dynarec.Value lm = EmitBinary(Dynarec.IrOp.And, left, magnitude, integer);
                Dynarec.Value rm = EmitBinary(Dynarec.IrOp.And, right, magnitude, integer);
                Dynarec.Value nan = Or(EmitBinary(Dynarec.IrOp.LessUnsigned, infinity, lm, Dynarec.DataType.I32),
                    EmitBinary(Dynarec.IrOp.LessUnsigned, infinity, rm, Dynarec.DataType.I32));
                Dynarec.Value bothZero = EmitBinary(Dynarec.IrOp.Equal, EmitBinary(Dynarec.IrOp.Or, lm, rm, integer), zero, Dynarec.DataType.I32);
                Dynarec.Value result;
                if (op.Operation == shop_fseteq)
                    result = Or(EmitBinary(Dynarec.IrOp.Equal, left, right, Dynarec.DataType.I32), bothZero);
                else
                {
                    Dynarec.Value negativeLeft = EmitBinary(Dynarec.IrOp.LessSigned, left, zero, Dynarec.DataType.I32);
                    Dynarec.Value negativeRight = EmitBinary(Dynarec.IrOp.LessSigned, right, zero, Dynarec.DataType.I32);
                    Dynarec.Value leftKey = Choose(negativeLeft, Not(left), EmitBinary(Dynarec.IrOp.Xor, left, sign, integer));
                    Dynarec.Value rightKey = Choose(negativeRight, Not(right), EmitBinary(Dynarec.IrOp.Xor, right, sign, integer));
                    result = EmitBinary(Dynarec.IrOp.And, Zero(bothZero),
                        EmitBinary(Dynarec.IrOp.LessUnsigned, rightKey, leftKey, Dynarec.DataType.I32), Dynarec.DataType.I32);
                }
                Write(op.Destination, Binary(Dynarec.IrOp.And, result, Zero(nan)));
                return true;
            }
            default:
                return false;
        }
    }
}
