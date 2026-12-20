using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private void DecimalAdjust(bool subtract)
            {
                Dynarec.Value original = ByteRegister(Cpu80186Constants.Ax);
                Dynarec.Value carry = Has(Cpu80186Constants.Carry);
                Dynarec.Value lowAdjust = Or(Binary(Dynarec.IrOp.LessUnsigned,
                    Const(Cpu80186Constants.DecimalDigitMaximum), And(original, Cpu80186Constants.DecimalDigitMask)), Has(Cpu80186Constants.Auxiliary));
                Dynarec.Value lowAmount = Const(subtract ? unchecked((uint)-Cpu80186Constants.DecimalAdjustment) : Cpu80186Constants.DecimalAdjustment);
                Dynarec.Value value = Add(original, _b.Choose(lowAdjust, lowAmount, Const(0)));
                Flag(Cpu80186Constants.Auxiliary, lowAdjust);
                Dynarec.Value highAdjust = Or(Binary(Dynarec.IrOp.LessUnsigned, Const(Cpu80186Constants.PackedDecimalMaximum), original), carry);
                Dynarec.Value highAmount = Const(subtract ? unchecked((uint)-Cpu80186Constants.DecimalHighDigitAdjustment) : Cpu80186Constants.DecimalHighDigitAdjustment);
                value = Add(value, _b.Choose(highAdjust, highAmount, Const(0)));
                Flag(Cpu80186Constants.Carry, highAdjust);
                ByteRegister(Cpu80186Constants.Ax, Apply(Cpu80186Ir.SetResult(_b, value, Load(Cpu80186JitConstants.Word.Flags), false)));
            }

            private void AsciiAdjust(bool subtract)
            {
                Dynarec.Value low = ByteRegister(Cpu80186Constants.Ax);
                Dynarec.Value adjusted = Or(Binary(Dynarec.IrOp.LessUnsigned,
                    Const(Cpu80186Constants.DecimalDigitMaximum), And(low, Cpu80186Constants.DecimalDigitMask)), Has(Cpu80186Constants.Auxiliary));
                Dynarec.Value amount = Const(subtract ? unchecked((uint)-Cpu80186Constants.DecimalAdjustment) : Cpu80186Constants.DecimalAdjustment);
                Dynarec.Value high = ByteRegister(Cpu80186Constants.HighAccumulatorByte);
                Dynarec.Value changedHigh = subtract ? Sub(high, Const(1)) : Add(high, Const(1));
                ByteRegister(Cpu80186Constants.HighAccumulatorByte, _b.Choose(adjusted, changedHigh, high));
                low = _b.Choose(adjusted, Add(low, amount), low);
                ByteRegister(Cpu80186Constants.Ax, And(low, Cpu80186Constants.DecimalDigitMask));
                Flag(Cpu80186Constants.Auxiliary, adjusted);
                Flag(Cpu80186Constants.Carry, adjusted);
            }

            private int AsciiMultiplyAdjust(int radix)
            {
                if (radix == 0)
                {
                    RaiseIf(Const(1), Cpu80186Constants.DivideVector, false, Cpu80186Timings.ExceptionDecode);
                    return Cpu80186Timings.ExceptionDecode;
                }
                Dynarec.Value value = ByteRegister(Cpu80186Constants.Ax);
                Dynarec.Value quotient = Binary(Dynarec.IrOp.DivideUnsigned32, value, Const(checked((uint)radix)));
                Dynarec.Value remainder = Sub(value, Binary(Dynarec.IrOp.Multiply, quotient, Const(checked((uint)radix))));
                ByteRegister(Cpu80186Constants.HighAccumulatorByte, quotient);
                ByteRegister(Cpu80186Constants.Ax, Apply(Cpu80186Ir.SetResult(_b, remainder, Load(Cpu80186JitConstants.Word.Flags), false)));
                return Cpu80186Timings.AsciiMultiplyAdjust;
            }

            private int AsciiDivideAdjust()
            {
                Dynarec.Value low = ByteRegister(Cpu80186Constants.Ax);
                Dynarec.Value high = ByteRegister(Cpu80186Constants.HighAccumulatorByte);
                Dynarec.Value radix = Fetch();
                Dynarec.Value value = Add(low, Binary(Dynarec.IrOp.Multiply, high, radix));
                Register(Cpu80186Constants.Ax, Apply(Cpu80186Ir.SetResult(_b, value, Load(Cpu80186JitConstants.Word.Flags), false)));
                return Cpu80186Timings.AsciiDivideAdjust;
            }
        }
    }
}
