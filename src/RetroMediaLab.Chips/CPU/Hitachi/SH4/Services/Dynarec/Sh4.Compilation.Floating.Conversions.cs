using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void PublishNativeFloatingCauses(Dynarec.Value causes)
    {
        Dynarec.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr, Or(And(previous, ~(0x3Fu << 12)),
            Or(Binary(Dynarec.IrOp.ShiftLeft, causes, U(12)),
                Binary(Dynarec.IrOp.ShiftLeft, And(causes, 0x1F), U(2)))));
    }

    private Dynarec.Value IntegerTopBit(Dynarec.Value value)
    {
        Dynarec.Value top = U(0);
        for (int shift = 16; shift != 0; shift >>= 1)
        {
            Dynarec.Value upper = Binary(Dynarec.IrOp.ShiftRight, value, U((uint)shift));
            Dynarec.Value present = NonZero(upper);
            top = Choose(present, Add(top, U((uint)shift)), top);
            value = Choose(present, upper, value);
        }
        return top;
    }

    private bool TryEmitNativeConversion(Sh4ShilOpcode op)
    {
        if (op.Operation == shop_cvt_f2i_t)
        {
            EmitNativeFloatToInteger(op);
            return true;
        }
        if (op.Operation is not (shop_cvt_i2f_n or shop_cvt_i2f_z)) return false;
        Dynarec.Value value = Read(op.Source1);
        Dynarec.Value sign = And(value, Sh4CompilationConstants.FloatSign);
        Dynarec.Value magnitude = Choose(NonZero(sign), Sub(U(0), value), value);
        Dynarec.Value top = IntegerTopBit(magnitude);
        if (op.DoublePrecision)
        {
            Dynarec.Value fraction = EmitUnary(Dynarec.IrOp.ZeroExtend, magnitude, Dynarec.DataType.I64);
            fraction = EmitBinary(Dynarec.IrOp.ShiftLeft, fraction,
                Sub(U(Sh4CompilationConstants.DoubleFractionBits), top), Dynarec.DataType.I64);
            fraction = EmitBinary(Dynarec.IrOp.And, fraction, Constant(Sh4CompilationConstants.DoubleFraction), Dynarec.DataType.I64);
            Dynarec.Value exponent = EmitUnary(Dynarec.IrOp.ZeroExtend,
                Add(top, U(Sh4CompilationConstants.DoubleExponentBias)), Dynarec.DataType.I64);
            exponent = EmitBinary(Dynarec.IrOp.ShiftLeft, exponent,
                U(Sh4CompilationConstants.DoubleFractionBits), Dynarec.DataType.I64);
            Dynarec.Value wideSign = EmitUnary(Dynarec.IrOp.ZeroExtend, sign, Dynarec.DataType.I64);
            wideSign = EmitBinary(Dynarec.IrOp.ShiftLeft, wideSign, U(Sh4CompilationConstants.RegisterBits), Dynarec.DataType.I64);
            Dynarec.Value bits = EmitBinary(Dynarec.IrOp.Or, wideSign,
                EmitBinary(Dynarec.IrOp.Or, exponent, fraction, Dynarec.DataType.I64), Dynarec.DataType.I64);
            PublishNativeFloatingCauses(U(0));
            WriteFloatingBits(op.Destination, Choose(NonZero(magnitude), bits, Constant(0UL)), true);
            return true;
        }
        Dynarec.Value shiftCount = Choose(Binary(Dynarec.IrOp.LessUnsigned,
            U(Sh4CompilationConstants.FloatFractionBits), top), Sub(top, U(Sh4CompilationConstants.FloatFractionBits)), U(0));
        Dynarec.Value retained = Binary(Dynarec.IrOp.ShiftRight, magnitude, shiftCount);
        Dynarec.Value lost = Sub(magnitude, Binary(Dynarec.IrOp.ShiftLeft, retained, shiftCount));
        Dynarec.Value half = Binary(Dynarec.IrOp.ShiftLeft, U(1), Sub(shiftCount, U(1)));
        Dynarec.Value roundUp = Binary(Dynarec.IrOp.And,
            Binary(Dynarec.IrOp.Equal, And(ContextWord(Sh4ContextLayout.Fpscr), 3), U(0)),
            Binary(Dynarec.IrOp.And, NonZero(shiftCount), Or(
                Binary(Dynarec.IrOp.LessUnsigned, half, lost), Binary(Dynarec.IrOp.And,
                    Binary(Dynarec.IrOp.Equal, lost, half), And(retained, 1)))));
        retained = Add(retained, roundUp);
        Dynarec.Value carry = NonZero(Binary(Dynarec.IrOp.ShiftRight, retained,
            U(Sh4CompilationConstants.FloatFractionBits + 1)));
        retained = Choose(carry, Binary(Dynarec.IrOp.ShiftRight, retained, U(1)), retained);
        top = Add(top, carry);
        Dynarec.Value result = Or(sign, Or(And(retained, Sh4CompilationConstants.FloatFraction),
            Binary(Dynarec.IrOp.ShiftLeft, Add(top, U(Sh4CompilationConstants.FloatExponentBias)),
                U(Sh4CompilationConstants.FloatFractionBits))));
        result = Choose(NonZero(magnitude), result, U(0));
        Dynarec.Value precise = NonZero(lost);
        Dynarec.Value protectedPath = Binary(Dynarec.IrOp.And, precise,
            NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 7)));
        BeginIf(Zero(protectedPath));
        PublishNativeFloatingCauses(Choose(precise, U((uint)Sh4FpuCause.Inexact), U(0)));
        WriteFloatingBits(op.Destination, result, false);
        EndIf();
        BeginIf(protectedPath);
        EmitProtectedFloating(op);
        EndIf();
        return true;
    }

    private void EmitNativeFloatToInteger(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        Dynarec.Value bits = FloatingBits(op.Source1, wide);
        if (!wide) bits = EmitUnary(Dynarec.IrOp.ZeroExtend, bits, Dynarec.DataType.I64);
        Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, bits,
            Constant(wide ? Sh4CompilationConstants.DoubleMagnitude : Sh4CompilationConstants.FloatMagnitude), Dynarec.DataType.I64);
        Dynarec.Value negative = Zero(EmitBinary(Dynarec.IrOp.Equal,
            EmitBinary(Dynarec.IrOp.And, bits, Constant(wide ? 0x8000000000000000UL : Sh4CompilationConstants.FloatSign), Dynarec.DataType.I64),
            Constant(0UL), Dynarec.DataType.I32));
        Dynarec.Value limit = Constant(wide ? Sh4CompilationConstants.DoubleIntegerPositiveBoundary : Sh4CompilationConstants.FloatIntegerBoundary);
        Dynarec.Value valid = EmitBinary(Dynarec.IrOp.LessUnsigned, magnitude, limit, Dynarec.DataType.I32);
        Dynarec.Value negativeValid = wide
            ? EmitBinary(Dynarec.IrOp.LessUnsigned, magnitude, Constant(Sh4CompilationConstants.DoubleIntegerNegativeBoundary), Dynarec.DataType.I32)
            : Zero(EmitBinary(Dynarec.IrOp.LessUnsigned, limit, magnitude, Dynarec.DataType.I32));
        valid = Choose(negative, negativeValid, valid);
        uint fractionBits = (uint)(wide ? Sh4CompilationConstants.DoubleFractionBits : Sh4CompilationConstants.FloatFractionBits);
        uint bias = (uint)(wide ? Sh4CompilationConstants.DoubleExponentBias : Sh4CompilationConstants.FloatExponentBias);
        Dynarec.Value exponent = EmitUnary(Dynarec.IrOp.Truncate,
            EmitBinary(Dynarec.IrOp.ShiftRight, magnitude, U(fractionBits), Dynarec.DataType.I64), Dynarec.DataType.I32);
        exponent = Sub(exponent, U(bias));
        Dynarec.Value mantissa = EmitBinary(Dynarec.IrOp.Or,
            EmitBinary(Dynarec.IrOp.And, magnitude, Constant(wide ? Sh4CompilationConstants.DoubleFraction : Sh4CompilationConstants.FloatFraction), Dynarec.DataType.I64),
            Constant(wide ? Sh4CompilationConstants.DoubleHiddenBit : Sh4CompilationConstants.FloatHiddenBit), Dynarec.DataType.I64);
        Dynarec.Value integer = Choose(Binary(Dynarec.IrOp.LessSigned, exponent, U(fractionBits)),
            EmitBinary(Dynarec.IrOp.ShiftRight, mantissa, Sub(U(fractionBits), exponent), Dynarec.DataType.I64),
            EmitBinary(Dynarec.IrOp.ShiftLeft, mantissa, Sub(exponent, U(fractionBits)), Dynarec.DataType.I64));
        integer = Choose(Binary(Dynarec.IrOp.LessSigned, exponent, U(0)), Constant(0UL), integer);
        Dynarec.Value result = EmitUnary(Dynarec.IrOp.Truncate, integer, Dynarec.DataType.I32);
        result = Choose(negative, Sub(U(0), result), result);
        Dynarec.Value nan = EmitBinary(Dynarec.IrOp.LessUnsigned,
            Constant(wide ? Sh4CompilationConstants.DoubleInfinity : Sh4CompilationConstants.FloatInfinity), magnitude, Dynarec.DataType.I32);
        result = Choose(valid, result, Choose(Binary(Dynarec.IrOp.And, Zero(negative), Zero(nan)), U(0x7FFFFFFF), U(0x80000000)));
        Dynarec.Value protectedPath = Binary(Dynarec.IrOp.And, Zero(valid),
            NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 11)));
        BeginIf(Zero(protectedPath));
        PublishNativeFloatingCauses(Choose(valid, U(0), U((uint)Sh4FpuCause.Invalid)));
        Write(op.Destination, result);
        EndIf();
        BeginIf(protectedPath);
        EmitProtectedFloating(op);
        EndIf();
    }
}
