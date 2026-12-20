using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private static class NativeArithmetic
    {
        internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value Status);

        private static Dynarec.Value Choose(Dynarec.RegionBuilder builder, Dynarec.Value condition,
            Dynarec.Value taken, Dynarec.Value other)
            => builder.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);

        private static Dynarec.Value Op(Dynarec.RegionBuilder b, Dynarec.IrOp op, Dynarec.Value left, Dynarec.Value right)
            => b.Emit(op, Dynarec.DataType.I32, left, right);
        private static Dynarec.Value Add(Dynarec.RegionBuilder b, Dynarec.Value left, Dynarec.Value right)
            => Op(b, Dynarec.IrOp.Add, left, right);
        private static Dynarec.Value Sub(Dynarec.RegionBuilder b, Dynarec.Value left, Dynarec.Value right)
            => Op(b, Dynarec.IrOp.Subtract, left, right);
        private static Dynarec.Value And(Dynarec.RegionBuilder b, Dynarec.Value value, uint mask)
            => Op(b, Dynarec.IrOp.And, value, b.Constant(Dynarec.DataType.I32, mask));
        private static Dynarec.Value InvertBool(Dynarec.RegionBuilder b, Dynarec.Value value)
            => Op(b, Dynarec.IrOp.Xor, value, b.Constant(Dynarec.DataType.I32, 1u));
        private static Dynarec.Value NonZero(Dynarec.RegionBuilder b, Dynarec.Value value)
            => InvertBool(b, Op(b, Dynarec.IrOp.Equal, value, b.Constant(Dynarec.DataType.I32, 0u)));
        private static Dynarec.Value NegativeValue(Dynarec.RegionBuilder b, Dynarec.Value value)
            => Op(b, Dynarec.IrOp.LessSigned, value, b.Constant(Dynarec.DataType.I32, 0u));

        internal static Dynarec.Value Nz(Dynarec.RegionBuilder b, Dynarec.Value status, Dynarec.Value value)
        {
            Dynarec.Value octet = And(b, value, Cpu6502CompilationConstants.ByteMask);
            Dynarec.Value zero = Choose(b, Op(b, Dynarec.IrOp.Equal, octet, b.Constant(Dynarec.DataType.I32, 0u)),
                b.Constant(Dynarec.DataType.I32, (uint)Zero), b.Constant(Dynarec.DataType.I32, 0u));
            return Op(b, Dynarec.IrOp.Or,
                Op(b, Dynarec.IrOp.Or, And(b, status, unchecked((uint)~(Zero | Negative))),
                    And(b, octet, Negative)), zero);
        }

        private static Dynarec.Value Flags(Dynarec.RegionBuilder b, Dynarec.Value status,
            Dynarec.Value nzValue, Dynarec.Value carry, Dynarec.Value overflow)
        {
            Dynarec.Value clean = And(b, status, unchecked((uint)~(Carry | Overflow)));
            clean = Op(b, Dynarec.IrOp.Or, clean,
                Choose(b, carry, b.Constant(Dynarec.DataType.I32, (uint)Carry), b.Constant(Dynarec.DataType.I32, 0u)));
            clean = Op(b, Dynarec.IrOp.Or, clean,
                Choose(b, overflow, b.Constant(Dynarec.DataType.I32, (uint)Overflow), b.Constant(Dynarec.DataType.I32, 0u)));
            return Nz(b, clean, nzValue);
        }

        internal static Result Adc(Dynarec.RegionBuilder b, Dynarec.Value accumulator,
            Dynarec.Value operand, Dynarec.Value status, bool decimalMode, bool cmos)
        {
            Dynarec.Value carryIn = And(b, status, Carry);
            Dynarec.Value binary = Add(b, Add(b, accumulator, operand), carryIn);
            Dynarec.Value intermediate = binary;
            if (decimalMode)
            {
                Dynarec.Value low = Add(b, Add(b, And(b, accumulator, Cpu6502CompilationConstants.NibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.NibbleMask)), carryIn);
                low = Choose(b, Op(b, Dynarec.IrOp.LessUnsigned,
                    b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalDigitMaximum), low),
                    Add(b, low, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalLowCorrection)), low);
                Dynarec.Value lowCarry = Choose(b, Op(b, Dynarec.IrOp.LessUnsigned,
                    b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.NibbleMask), low), b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalLowCarry), b.Constant(Dynarec.DataType.I32, 0u));
                intermediate = Add(b, Add(b, And(b, accumulator, Cpu6502CompilationConstants.UpperNibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.UpperNibbleMask)), Add(b, And(b, low, Cpu6502CompilationConstants.NibbleMask), lowCarry));
            }
            Dynarec.Value signs = b.Emit(Dynarec.IrOp.Not, Dynarec.DataType.I32,
                Op(b, Dynarec.IrOp.Xor, accumulator, operand));
            Dynarec.Value overflow = NonZero(b, And(b, Op(b, Dynarec.IrOp.And, signs,
                Op(b, Dynarec.IrOp.Xor, accumulator, intermediate)), Negative));
            Dynarec.Value corrected = intermediate;
            if (decimalMode)
                corrected = Choose(b, InvertBool(b, Op(b, Dynarec.IrOp.LessUnsigned,
                    intermediate, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalHighThreshold))),
                    Add(b, intermediate, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalHighCorrection)), intermediate);
            Dynarec.Value carryOut = Op(b, Dynarec.IrOp.LessUnsigned, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.ByteMask), corrected);
            Dynarec.Value nz = decimalMode && !cmos ? intermediate : corrected;
            Dynarec.Value resultStatus = Flags(b, status, nz, carryOut, overflow);
            if (decimalMode && !cmos)
            {
                // NMOS : Z suit le résultat binaire, N le résultat avant correction haute.
                Dynarec.Value binaryZero = Choose(b, Op(b, Dynarec.IrOp.Equal,
                    And(b, binary, Cpu6502CompilationConstants.ByteMask), b.Constant(Dynarec.DataType.I32, 0u)),
                    b.Constant(Dynarec.DataType.I32, (uint)Zero), b.Constant(Dynarec.DataType.I32, 0u));
                resultStatus = Op(b, Dynarec.IrOp.Or,
                    And(b, resultStatus, unchecked((uint)~Zero)), binaryZero);
            }
            return new(And(b, corrected, Cpu6502CompilationConstants.ByteMask), resultStatus);
        }

        internal static Result Sbc(Dynarec.RegionBuilder b, Dynarec.Value accumulator,
            Dynarec.Value operand, Dynarec.Value status, bool decimalMode, bool cmos)
        {
            Dynarec.Value borrow = InvertBool(b, And(b, status, Carry));
            Dynarec.Value binary = Sub(b, Sub(b, accumulator, operand), borrow);
            Dynarec.Value overflow = NonZero(b, And(b,
                Op(b, Dynarec.IrOp.And, Op(b, Dynarec.IrOp.Xor, accumulator, operand),
                    Op(b, Dynarec.IrOp.Xor, accumulator, binary)), Negative));
            Dynarec.Value carry = InvertBool(b, NegativeValue(b, binary));
            Dynarec.Value corrected = binary;
            if (decimalMode)
            {
                Dynarec.Value low = Sub(b, Sub(b, And(b, accumulator, Cpu6502CompilationConstants.NibbleMask),
                    And(b, operand, Cpu6502CompilationConstants.NibbleMask)), borrow);
                Dynarec.Value lowBorrow = NegativeValue(b, low);
                if (cmos)
                {
                    corrected = Choose(b, NegativeValue(b, corrected),
                        Sub(b, corrected, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalHighCorrection)), corrected);
                    corrected = Choose(b, lowBorrow,
                        Sub(b, corrected, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalLowCorrection)), corrected);
                }
                else
                {
                    Dynarec.Value high = Sub(b,
                        Op(b, Dynarec.IrOp.ShiftRight, accumulator, b.Constant(Dynarec.DataType.I32, (uint)Cpu6502CompilationConstants.NibbleBits)),
                        Op(b, Dynarec.IrOp.ShiftRight, operand, b.Constant(Dynarec.DataType.I32, (uint)Cpu6502CompilationConstants.NibbleBits)));
                    low = Choose(b, lowBorrow,
                        Sub(b, low, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalLowCorrection)), low);
                    high = Sub(b, high, lowBorrow);
                    high = Choose(b, NegativeValue(b, high),
                        Sub(b, high, b.Constant(Dynarec.DataType.I32, Cpu6502CompilationConstants.DecimalLowCorrection)), high);
                    corrected = Op(b, Dynarec.IrOp.Or,
                        Op(b, Dynarec.IrOp.ShiftLeft, high, b.Constant(Dynarec.DataType.I32, (uint)Cpu6502CompilationConstants.NibbleBits)),
                        And(b, low, Cpu6502CompilationConstants.NibbleMask));
                }
            }
            Dynarec.Value nz = decimalMode && cmos ? corrected : binary;
            return new(And(b, corrected, Cpu6502CompilationConstants.ByteMask), Flags(b, status, nz, carry, overflow));
        }

        internal static Dynarec.Value Compare(Dynarec.RegionBuilder b, Dynarec.Value left,
            Dynarec.Value right, Dynarec.Value status)
        {
            Dynarec.Value carry = InvertBool(b, Op(b, Dynarec.IrOp.LessUnsigned, left, right));
            Dynarec.Value next = Op(b, Dynarec.IrOp.Or,
                And(b, status, unchecked((uint)~Carry)),
                Choose(b, carry, b.Constant(Dynarec.DataType.I32, (uint)Carry), b.Constant(Dynarec.DataType.I32, 0u)));
            return Nz(b, next, Sub(b, left, right));
        }
    }
}
