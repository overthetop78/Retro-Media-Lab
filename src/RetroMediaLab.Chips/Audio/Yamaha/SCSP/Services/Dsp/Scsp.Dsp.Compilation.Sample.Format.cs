using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed partial class PortableEmitter
        {
            private Dynarec.Value UnpackSample(Dynarec.Value data)
            {
                Dynarec.Value sign = Sar(Shl(And(data, 0x8000), 16), 1);
                Dynarec.Value exponent = And(Shr(data, 11), 15);
                Dynarec.Value bits = And(data, 0x7FF);
                Dynarec.Value implicitBit = Choose(B(Dynarec.IrOp.LessUnsigned, exponent, U(12)), U(0x800), U(0));
                bits = Xor(Shl(Or(bits, implicitBit), 19), sign);
                Dynarec.Value clampedExponent = Choose(B(Dynarec.IrOp.LessUnsigned, exponent, U(11)), exponent, U(11));
                return And(B(Dynarec.IrOp.ShiftArithmetic, bits, Add(U(8), clampedExponent)), 0xFFFFFF);
            }

            private Dynarec.Value PackSample(Dynarec.Value value)
            {
                Dynarec.Value input = Shl(value, 8);
                Dynarec.Value sign = Sar(input, 31);
                Dynarec.Value normalized = Or(Shl(Xor(input, sign), 1), U(1u << 19));
                Dynarec.Value exponent = CountLeadingZeros(normalized);
                Dynarec.Value shift = B(Dynarec.IrOp.Subtract, exponent, Eq(exponent, U(12)));
                Dynarec.Value rightShift = B(Dynarec.IrOp.Subtract, U(19), shift);
                Dynarec.Value result = And(B(Dynarec.IrOp.ShiftArithmetic, input, rightShift), 0x87FF);
                return Or(result, Shl(exponent, 11));
            }
        }
    }
}
