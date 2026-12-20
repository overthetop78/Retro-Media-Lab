using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private Dynarec.Value DivideUnsigned(Dynarec.Value dividend, Dynarec.Value divisor)
            {
                Dynarec.Value remainder = Const(0), quotient = Const(0);
                for (int bit = Cpu80186CompilationConstants.StateBits - 1; bit >= 0; bit--)
                {
                    Dynarec.Value carry = ShiftRight(remainder, Cpu80186CompilationConstants.StateBits - 1);
                    Dynarec.Value shifted = Or(ShiftLeft(remainder, 1), And(ShiftRight(dividend, bit), 1));
                    Dynarec.Value subtract = Or(carry,
                        NotBool(Binary(Dynarec.IrOp.LessUnsigned, shifted, divisor)));
                    remainder = Choose(subtract, Sub(shifted, divisor), shifted);
                    quotient = Or(ShiftLeft(quotient, 1), subtract);
                }
                return Choose(NonZero(divisor), quotient, Const(0));
            }

            private Dynarec.Value DivideSigned(Dynarec.Value dividend, Dynarec.Value divisor)
            {
                Dynarec.Value negativeDividend = Binary(Dynarec.IrOp.LessSigned, dividend, Const(0));
                Dynarec.Value negativeDivisor = Binary(Dynarec.IrOp.LessSigned, divisor, Const(0));
                Dynarec.Value quotient = DivideUnsigned(
                    Choose(negativeDividend, Sub(Const(0), dividend), dividend),
                    Choose(negativeDivisor, Sub(Const(0), divisor), divisor));
                return Choose(Xor(negativeDividend, negativeDivisor), Sub(Const(0), quotient), quotient);
            }
        }
    }
}
