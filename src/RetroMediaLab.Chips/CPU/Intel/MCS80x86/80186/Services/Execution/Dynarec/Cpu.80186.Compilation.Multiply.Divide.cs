using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private static int MultiplyDivideCycles(int operation, bool word, bool register)
            {
                int cycles = operation switch
                {
                    4 => word ? Cpu80186Timings.MultiplyWord : Cpu80186Timings.MultiplyByte,
                    5 => word ? Cpu80186Timings.SignedMultiplyWord : Cpu80186Timings.SignedMultiplyByte,
                    6 => word ? Cpu80186Timings.DivideWord : Cpu80186Timings.DivideByte,
                    _ => word ? Cpu80186Timings.SignedDivideWord : Cpu80186Timings.SignedDivideByte
                };
                return cycles + (register ? 0 : Cpu80186Timings.ArithmeticMemoryOperand);
            }

            private int MultiplyDivide(int operation, Dynarec.Value operand, bool word, bool register)
            {
                int cycles = MultiplyDivideCycles(operation, word, register);
                uint mask = word ? Cpu80186CompilationConstants.WordMask : Cpu80186CompilationConstants.ByteMask;
                if (operation is 4 or 5)
                {
                    Dynarec.Value left = ReadRegister(Cpu80186Constants.Ax, word);
                    Dynarec.Value right = operand;
                    if (operation == 5)
                    {
                        left = word ? SignedWord(left) : SignedByte(left);
                        right = word ? SignedWord(right) : SignedByte(right);
                    }
                    Dynarec.Value product = Binary(Dynarec.IrOp.Multiply, left, right);
                    if (word)
                    {
                        Register(Cpu80186Constants.Ax, product);
                        Register(Cpu80186Constants.Dx, ShiftRight(product, Cpu80186CompilationConstants.WordBits));
                    }
                    else Register(Cpu80186Constants.Ax, product);
                    Dynarec.Value overflow = operation == 4
                        ? Binary(Dynarec.IrOp.LessUnsigned, Const(mask), product)
                        : NotBool(Equal(product, word ? SignedWord(product) : SignedByte(product)));
                    Flag(Cpu80186Constants.Carry, overflow);
                    Flag(Cpu80186Constants.Overflow, overflow);
                    return cycles;
                }
                RaiseIf(Equal(operand, Const(0)), Cpu80186Constants.DivideVector, false, cycles);
                Dynarec.Value dividend = word
                    ? Or(ShiftLeft(Register(Cpu80186Constants.Dx), Cpu80186CompilationConstants.WordBits), Register(Cpu80186Constants.Ax))
                    : Register(Cpu80186Constants.Ax);
                Dynarec.Value divisor = operand;
                if (operation != 6)
                {
                    if (!word) dividend = SignedWord(dividend);
                    divisor = word ? SignedWord(operand) : SignedByte(operand);
                }
                Dynarec.Value quotient = operation == 6
                    ? DivideUnsigned(dividend, divisor) : DivideSigned(dividend, divisor);
                Dynarec.Value invalid;
                if (operation == 6)
                    invalid = Binary(Dynarec.IrOp.LessUnsigned, Const(mask), quotient);
                else
                {
                    int bits = word ? Cpu80186CompilationConstants.WordBits : Cpu80186CompilationConstants.ByteBits;
                    uint negativeLimit = unchecked((uint)-(1 << (bits - 1)));
                    uint positiveLimit = (1u << (bits - 1)) - 1;
                    invalid = Or(Binary(Dynarec.IrOp.LessSigned, quotient, Const(negativeLimit)),
                        Binary(Dynarec.IrOp.LessSigned, Const(positiveLimit), quotient));
                }
                RaiseIf(invalid, Cpu80186Constants.DivideVector, false, cycles);
                Dynarec.Value remainder = Sub(dividend, Binary(Dynarec.IrOp.Multiply, quotient, divisor));
                if (word)
                {
                    Register(Cpu80186Constants.Ax, quotient);
                    Register(Cpu80186Constants.Dx, remainder);
                }
                else
                {
                    ByteRegister(Cpu80186Constants.Ax, quotient);
                    ByteRegister(Cpu80186Constants.HighAccumulatorByte, remainder);
                }
                return cycles;
            }

            private int ImmediateMultiply(byte opcode, byte modrm, OperandRef operand)
            {
                // Le mot mémoire est acquis avant l'immédiat dans l'implémentation actuelle.
                Dynarec.Value left = SignedWord(ReadOperand(operand, true));
                Dynarec.Value right = opcode == 0x69 ? SignedWord(FetchWord()) : SignedByte(Fetch());
                Dynarec.Value product = Binary(Dynarec.IrOp.Multiply, left, right);
                Register(modrm >> Cpu80186Constants.ModRmOperationShift & Cpu80186Constants.RegisterMask, product);
                Dynarec.Value overflow = NotBool(Equal(product, SignedWord(product)));
                Flag(Cpu80186Constants.Carry, overflow);
                Flag(Cpu80186Constants.Overflow, overflow);
                return (opcode == 0x69 ? Cpu80186Timings.ImmediateMultiplyWord : Cpu80186Timings.ImmediateMultiplyByte)
                    + (operand.IsRegister ? 0 : Cpu80186Timings.ImmediateMultiplyMemoryOperand);
            }
        }
    }
}
