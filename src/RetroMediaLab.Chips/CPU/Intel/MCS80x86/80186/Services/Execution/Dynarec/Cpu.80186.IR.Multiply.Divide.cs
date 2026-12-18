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
            private static int MultiplyDivideCycles(int operation, bool word, bool register)
            {
                int cycles = operation switch
                {
                    4 => word ? T.MultiplyWord : T.MultiplyByte,
                    5 => word ? T.SignedMultiplyWord : T.SignedMultiplyByte,
                    6 => word ? T.DivideWord : T.DivideByte,
                    _ => word ? T.SignedDivideWord : T.SignedDivideByte
                };
                return cycles + (register ? 0 : T.ArithmeticMemoryOperand);
            }

            private int MultiplyDivide(int operation, J.Value operand, bool word, bool register)
            {
                int cycles = MultiplyDivideCycles(operation, word, register);
                uint mask = word ? N.WordMask : N.ByteMask;
                if (operation is 4 or 5)
                {
                    J.Value left = ReadRegister(C.Ax, word);
                    J.Value right = operand;
                    if (operation == 5)
                    {
                        left = word ? SignedWord(left) : SignedByte(left);
                        right = word ? SignedWord(right) : SignedByte(right);
                    }
                    J.Value product = Binary(J.IrOp.Multiply, left, right);
                    if (word)
                    {
                        Register(C.Ax, product);
                        Register(C.Dx, ShiftRight(product, N.WordBits));
                    }
                    else Register(C.Ax, product);
                    J.Value overflow = operation == 4
                        ? Binary(J.IrOp.LessUnsigned, Const(mask), product)
                        : NotBool(Equal(product, word ? SignedWord(product) : SignedByte(product)));
                    Flag(C.Carry, overflow);
                    Flag(C.Overflow, overflow);
                    return cycles;
                }
                RaiseIf(Equal(operand, Const(0)), C.DivideVector, false, cycles);
                J.Value dividend = word
                    ? Or(ShiftLeft(Register(C.Dx), N.WordBits), Register(C.Ax))
                    : Register(C.Ax);
                J.Value divisor = operand;
                if (operation != 6)
                {
                    if (!word) dividend = SignedWord(dividend);
                    divisor = word ? SignedWord(operand) : SignedByte(operand);
                }
                J.Value quotient = Binary(operation == 6 ? J.IrOp.DivideUnsigned32 : J.IrOp.DivideSigned32,
                    dividend, divisor);
                J.Value invalid;
                if (operation == 6)
                    invalid = Binary(J.IrOp.LessUnsigned, Const(mask), quotient);
                else
                {
                    int bits = word ? N.WordBits : N.ByteBits;
                    uint negativeLimit = unchecked((uint)-(1 << (bits - 1)));
                    uint positiveLimit = (1u << (bits - 1)) - 1;
                    invalid = Or(Binary(J.IrOp.LessSigned, quotient, Const(negativeLimit)),
                        Binary(J.IrOp.LessSigned, Const(positiveLimit), quotient));
                }
                RaiseIf(invalid, C.DivideVector, false, cycles);
                J.Value remainder = Sub(dividend, Binary(J.IrOp.Multiply, quotient, divisor));
                if (word)
                {
                    Register(C.Ax, quotient);
                    Register(C.Dx, remainder);
                }
                else
                {
                    ByteRegister(C.Ax, quotient);
                    ByteRegister(C.HighAccumulatorByte, remainder);
                }
                return cycles;
            }

            private int ImmediateMultiply(byte opcode, byte modrm, OperandRef operand)
            {
                // Le mot mémoire est acquis avant l'immédiat dans l'implémentation actuelle.
                J.Value left = SignedWord(ReadOperand(operand, true));
                J.Value right = opcode == 0x69 ? SignedWord(FetchWord()) : SignedByte(Fetch());
                J.Value product = Binary(J.IrOp.Multiply, left, right);
                Register(modrm >> C.ModRmOperationShift & C.RegisterMask, product);
                J.Value overflow = NotBool(Equal(product, SignedWord(product)));
                Flag(C.Carry, overflow);
                Flag(C.Overflow, overflow);
                return (opcode == 0x69 ? T.ImmediateMultiplyWord : T.ImmediateMultiplyByte)
                    + (operand.IsRegister ? 0 : T.ImmediateMultiplyMemoryOperand);
            }
        }
    }
}
