using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed partial class PortableEmitter
        {
            private J.Value UnpackSample(J.Value data)
            {
                J.Value sign = Sar(Shl(And(data, 0x8000), 16), 1);
                J.Value exponent = And(Shr(data, 11), 15);
                J.Value bits = And(data, 0x7FF);
                J.Value implicitBit = _b.Choose(B(J.IrOp.LessUnsigned, exponent, U(12)), U(0x800), U(0));
                bits = Xor(Shl(Or(bits, implicitBit), 19), sign);
                J.Value clampedExponent = _b.Choose(B(J.IrOp.LessUnsigned, exponent, U(11)), exponent, U(11));
                return And(B(J.IrOp.ShiftArithmetic, bits, Add(U(8), clampedExponent)), 0xFFFFFF);
            }

            private J.Value PackSample(J.Value value)
            {
                J.Value input = Shl(value, 8);
                J.Value sign = Sar(input, 31);
                J.Value normalized = Or(Shl(Xor(input, sign), 1), U(1u << 19));
                J.Value exponent = _b.Unary(J.IrOp.CountLeadingZeros32, normalized, J.IrType.I32);
                J.Value shift = B(J.IrOp.Subtract, exponent, Eq(exponent, U(12)));
                J.Value rightShift = B(J.IrOp.Subtract, U(19), shift);
                J.Value result = And(B(J.IrOp.ShiftArithmetic, input, rightShift), 0x87FF);
                return Or(result, Shl(exponent, 11));
            }
        }
    }
}
