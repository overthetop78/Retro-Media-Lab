using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using T = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private void DecimalAdjust(bool subtract)
            {
                J.Value original = ByteRegister(C.Ax);
                J.Value carry = Has(C.Carry);
                J.Value lowAdjust = Or(Binary(J.IrOp.LessUnsigned,
                    Const(C.DecimalDigitMaximum), And(original, C.DecimalDigitMask)), Has(C.Auxiliary));
                J.Value lowAmount = Const(subtract ? unchecked((uint)-C.DecimalAdjustment) : C.DecimalAdjustment);
                J.Value value = Add(original, _b.Choose(lowAdjust, lowAmount, Const(0)));
                Flag(C.Auxiliary, lowAdjust);
                J.Value highAdjust = Or(Binary(J.IrOp.LessUnsigned, Const(C.PackedDecimalMaximum), original), carry);
                J.Value highAmount = Const(subtract ? unchecked((uint)-C.DecimalHighDigitAdjustment) : C.DecimalHighDigitAdjustment);
                value = Add(value, _b.Choose(highAdjust, highAmount, Const(0)));
                Flag(C.Carry, highAdjust);
                ByteRegister(C.Ax, Apply(Cpu80186Ir.SetResult(_b, value, Load(N.Word.Flags), false)));
            }

            private void AsciiAdjust(bool subtract)
            {
                J.Value low = ByteRegister(C.Ax);
                J.Value adjusted = Or(Binary(J.IrOp.LessUnsigned,
                    Const(C.DecimalDigitMaximum), And(low, C.DecimalDigitMask)), Has(C.Auxiliary));
                J.Value amount = Const(subtract ? unchecked((uint)-C.DecimalAdjustment) : C.DecimalAdjustment);
                J.Value high = ByteRegister(C.HighAccumulatorByte);
                J.Value changedHigh = subtract ? Sub(high, Const(1)) : Add(high, Const(1));
                ByteRegister(C.HighAccumulatorByte, _b.Choose(adjusted, changedHigh, high));
                low = _b.Choose(adjusted, Add(low, amount), low);
                ByteRegister(C.Ax, And(low, C.DecimalDigitMask));
                Flag(C.Auxiliary, adjusted);
                Flag(C.Carry, adjusted);
            }

            private int AsciiMultiplyAdjust(int radix)
            {
                if (radix == 0)
                {
                    RaiseIf(Const(1), C.DivideVector, false, T.ExceptionDecode);
                    return T.ExceptionDecode;
                }
                J.Value value = ByteRegister(C.Ax);
                J.Value quotient = Binary(J.IrOp.DivideUnsigned32, value, Const(checked((uint)radix)));
                J.Value remainder = Sub(value, Binary(J.IrOp.Multiply, quotient, Const(checked((uint)radix))));
                ByteRegister(C.HighAccumulatorByte, quotient);
                ByteRegister(C.Ax, Apply(Cpu80186Ir.SetResult(_b, remainder, Load(N.Word.Flags), false)));
                return T.AsciiMultiplyAdjust;
            }

            private int AsciiDivideAdjust()
            {
                J.Value low = ByteRegister(C.Ax);
                J.Value high = ByteRegister(C.HighAccumulatorByte);
                J.Value radix = Fetch();
                J.Value value = Add(low, Binary(J.IrOp.Multiply, high, radix));
                Register(C.Ax, Apply(Cpu80186Ir.SetResult(_b, value, Load(N.Word.Flags), false)));
                return T.AsciiDivideAdjust;
            }
        }
    }
}
