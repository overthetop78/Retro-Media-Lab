using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private static class NativeArithmetic
    {
        internal readonly record struct Result(J.Value Value, J.Value Status);

        private static J.Value Op(J.Builder b, J.IrOp op, J.Value left, J.Value right)
            => b.Binary(op, left, right, J.IrType.I32);
        private static J.Value Add(J.Builder b, J.Value left, J.Value right)
            => Op(b, J.IrOp.Add, left, right);
        private static J.Value Sub(J.Builder b, J.Value left, J.Value right)
            => Op(b, J.IrOp.Subtract, left, right);
        private static J.Value And(J.Builder b, J.Value value, uint mask)
            => Op(b, J.IrOp.And, value, b.Constant(mask));
        private static J.Value InvertBool(J.Builder b, J.Value value)
            => Op(b, J.IrOp.Xor, value, b.Constant(1u));
        private static J.Value NonZero(J.Builder b, J.Value value)
            => InvertBool(b, Op(b, J.IrOp.Equal, value, b.Constant(0u)));
        private static J.Value NegativeValue(J.Builder b, J.Value value)
            => Op(b, J.IrOp.LessSigned, value, b.Constant(0u));

        internal static J.Value Nz(J.Builder b, J.Value status, J.Value value)
        {
            J.Value octet = And(b, value, N.ByteMask);
            J.Value zero = b.Choose(Op(b, J.IrOp.Equal, octet, b.Constant(0u)),
                b.Constant((uint)Zero), b.Constant(0u));
            return Op(b, J.IrOp.Or,
                Op(b, J.IrOp.Or, And(b, status, unchecked((uint)~(Zero | Negative))),
                    And(b, octet, Negative)), zero);
        }

        private static J.Value Flags(J.Builder b, J.Value status,
            J.Value nzValue, J.Value carry, J.Value overflow)
        {
            J.Value clean = And(b, status, unchecked((uint)~(Carry | Overflow)));
            clean = Op(b, J.IrOp.Or, clean,
                b.Choose(carry, b.Constant((uint)Carry), b.Constant(0u)));
            clean = Op(b, J.IrOp.Or, clean,
                b.Choose(overflow, b.Constant((uint)Overflow), b.Constant(0u)));
            return Nz(b, clean, nzValue);
        }

        internal static Result Adc(J.Builder b, J.Value accumulator,
            J.Value operand, J.Value status, bool decimalMode, bool cmos)
        {
            J.Value carryIn = And(b, status, Carry);
            J.Value binary = Add(b, Add(b, accumulator, operand), carryIn);
            J.Value intermediate = binary;
            if (decimalMode)
            {
                J.Value low = Add(b, Add(b, And(b, accumulator, N.NibbleMask),
                    And(b, operand, N.NibbleMask)), carryIn);
                low = b.Choose(Op(b, J.IrOp.LessUnsigned,
                    b.Constant(N.DecimalDigitMaximum), low),
                    Add(b, low, b.Constant(N.DecimalLowCorrection)), low);
                J.Value lowCarry = b.Choose(Op(b, J.IrOp.LessUnsigned,
                    b.Constant(N.NibbleMask), low), b.Constant(N.DecimalLowCarry), b.Constant(0u));
                intermediate = Add(b, Add(b, And(b, accumulator, N.UpperNibbleMask),
                    And(b, operand, N.UpperNibbleMask)), Add(b, And(b, low, N.NibbleMask), lowCarry));
            }
            J.Value signs = b.Unary(J.IrOp.Not,
                Op(b, J.IrOp.Xor, accumulator, operand), J.IrType.I32);
            J.Value overflow = NonZero(b, And(b, Op(b, J.IrOp.And, signs,
                Op(b, J.IrOp.Xor, accumulator, intermediate)), Negative));
            J.Value corrected = intermediate;
            if (decimalMode)
                corrected = b.Choose(InvertBool(b, Op(b, J.IrOp.LessUnsigned,
                    intermediate, b.Constant(N.DecimalHighThreshold))),
                    Add(b, intermediate, b.Constant(N.DecimalHighCorrection)), intermediate);
            J.Value carryOut = Op(b, J.IrOp.LessUnsigned, b.Constant(N.ByteMask), corrected);
            J.Value nz = decimalMode && !cmos ? intermediate : corrected;
            J.Value resultStatus = Flags(b, status, nz, carryOut, overflow);
            if (decimalMode && !cmos)
            {
                // NMOS : Z suit le résultat binaire, N le résultat avant correction haute.
                J.Value binaryZero = b.Choose(Op(b, J.IrOp.Equal,
                    And(b, binary, N.ByteMask), b.Constant(0u)),
                    b.Constant((uint)Zero), b.Constant(0u));
                resultStatus = Op(b, J.IrOp.Or,
                    And(b, resultStatus, unchecked((uint)~Zero)), binaryZero);
            }
            return new(And(b, corrected, N.ByteMask), resultStatus);
        }

        internal static Result Sbc(J.Builder b, J.Value accumulator,
            J.Value operand, J.Value status, bool decimalMode, bool cmos)
        {
            J.Value borrow = InvertBool(b, And(b, status, Carry));
            J.Value binary = Sub(b, Sub(b, accumulator, operand), borrow);
            J.Value overflow = NonZero(b, And(b,
                Op(b, J.IrOp.And, Op(b, J.IrOp.Xor, accumulator, operand),
                    Op(b, J.IrOp.Xor, accumulator, binary)), Negative));
            J.Value carry = InvertBool(b, NegativeValue(b, binary));
            J.Value corrected = binary;
            if (decimalMode)
            {
                J.Value low = Sub(b, Sub(b, And(b, accumulator, N.NibbleMask),
                    And(b, operand, N.NibbleMask)), borrow);
                J.Value lowBorrow = NegativeValue(b, low);
                if (cmos)
                {
                    corrected = b.Choose(NegativeValue(b, corrected),
                        Sub(b, corrected, b.Constant(N.DecimalHighCorrection)), corrected);
                    corrected = b.Choose(lowBorrow,
                        Sub(b, corrected, b.Constant(N.DecimalLowCorrection)), corrected);
                }
                else
                {
                    J.Value high = Sub(b,
                        Op(b, J.IrOp.ShiftRight, accumulator, b.Constant((uint)N.NibbleBits)),
                        Op(b, J.IrOp.ShiftRight, operand, b.Constant((uint)N.NibbleBits)));
                    low = b.Choose(lowBorrow,
                        Sub(b, low, b.Constant(N.DecimalLowCorrection)), low);
                    high = Sub(b, high, lowBorrow);
                    high = b.Choose(NegativeValue(b, high),
                        Sub(b, high, b.Constant(N.DecimalLowCorrection)), high);
                    corrected = Op(b, J.IrOp.Or,
                        Op(b, J.IrOp.ShiftLeft, high, b.Constant((uint)N.NibbleBits)),
                        And(b, low, N.NibbleMask));
                }
            }
            J.Value nz = decimalMode && cmos ? corrected : binary;
            return new(And(b, corrected, N.ByteMask), Flags(b, status, nz, carry, overflow));
        }

        internal static J.Value Compare(J.Builder b, J.Value left,
            J.Value right, J.Value status)
        {
            J.Value carry = InvertBool(b, Op(b, J.IrOp.LessUnsigned, left, right));
            J.Value next = Op(b, J.IrOp.Or,
                And(b, status, unchecked((uint)~Carry)),
                b.Choose(carry, b.Constant((uint)Carry), b.Constant(0u)));
            return Nz(b, next, Sub(b, left, right));
        }
    }
}
