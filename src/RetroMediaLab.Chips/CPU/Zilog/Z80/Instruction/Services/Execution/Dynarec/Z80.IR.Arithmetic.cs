using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private static class PortableArithmetic
    {
        internal readonly record struct Result(J.Value Value, J.Value Flags);
        private static J.Value Bin(J.Builder b, J.IrOp op, J.Value a, J.Value c)
            => b.Binary(op, a, c, J.IrType.I32);
        private static J.Value And(J.Builder b, J.Value value, uint mask)
            => Bin(b, J.IrOp.And, value, b.Constant(mask));
        private static J.Value Or(J.Builder b, J.Value a, J.Value c) => Bin(b, J.IrOp.Or, a, c);
        private static J.Value Xor(J.Builder b, J.Value a, J.Value c) => Bin(b, J.IrOp.Xor, a, c);
        private static J.Value Byte(J.Builder b, J.Value value) => And(b, value, N.ByteMask);
        private static J.Value Shl(J.Builder b, J.Value value, int bits)
            => Bin(b, J.IrOp.ShiftLeft, value, b.Constant(checked((uint)bits)));
        private static J.Value Shr(J.Builder b, J.Value value, int bits)
            => Bin(b, J.IrOp.ShiftRight, value, b.Constant(checked((uint)bits)));
        private static J.Value NonZero(J.Builder b, J.Value value)
            => Bin(b, J.IrOp.LessUnsigned, b.Constant(0u), value);
        private static J.Value Equal(J.Builder b, J.Value a, J.Value c) => Bin(b, J.IrOp.Equal, a, c);
        private static J.Value Read(J.Builder b, N.FlagsTable table, J.Value index)
            => PortableFlags.Read(b, table, index);

        internal static Result Increment(J.Builder b, J.Value value, J.Value flags, bool decrement)
        {
            J.Value result = Byte(b, Bin(b, decrement ? J.IrOp.Subtract : J.IrOp.Add, value, b.Constant(1u)));
            J.Value computed = Read(b, decrement ? N.FlagsTable.Decrement : N.FlagsTable.Increment, result);
            return new(result, Or(b, And(b, flags, CF), computed));
        }

        internal static Result Arithmetic(J.Builder b, J.Value accumulator, J.Value operand,
            J.Value flags, bool subtract, bool withCarry, bool compare = false)
        {
            J.Value carry = withCarry ? And(b, flags, CF) : b.Constant(0u);
            J.Value result = subtract
                ? Bin(b, J.IrOp.Subtract, Bin(b, J.IrOp.Subtract, accumulator, operand), carry)
                : Bin(b, J.IrOp.Add, Bin(b, J.IrOp.Add, accumulator, operand), carry);
            result = Byte(b, result);
            J.Value index = Or(b, Shl(b, carry, N.WordBits), Or(b, Shl(b, accumulator, N.ByteBits), result));
            J.Value computed = Read(b, subtract ? N.FlagsTable.Subtract : N.FlagsTable.Add, index);
            if (compare)
                computed = Or(b, And(b, computed, unchecked((uint)~(YF | XF))), And(b, operand, YF | XF));
            return new(result, computed);
        }

        internal static Result Logic(J.Builder b, int operation, J.Value accumulator, J.Value operand)
        {
            J.Value result = Byte(b, Bin(b, operation switch
            {
                4 => J.IrOp.And,
                5 => J.IrOp.Xor,
                6 => J.IrOp.Or,
                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            }, accumulator, operand));
            J.Value flags = Read(b, N.FlagsTable.Parity, result);
            if (operation == 4) flags = Or(b, flags, b.Constant((uint)HF));
            return new(result, flags);
        }

        internal static Result Rotate(J.Builder b, int operation, J.Value value, J.Value flags,
            bool accumulator = false)
        {
            J.Value carry = operation is 0 or 2 or 4 or 6
                ? Shr(b, And(b, value, SF), N.ByteBits - 1) : And(b, value, CF);
            J.Value result = operation switch
            {
                0 => Or(b, Shl(b, value, 1), Shr(b, value, N.ByteBits - 1)),
                1 => Or(b, Shr(b, value, 1), Shl(b, value, N.ByteBits - 1)),
                2 => Or(b, Shl(b, value, 1), And(b, flags, CF)),
                3 => Or(b, Shr(b, value, 1), Shl(b, flags, N.ByteBits - 1)),
                4 => Shl(b, value, 1),
                5 => Or(b, Shr(b, value, 1), And(b, value, SF)),
                6 => Or(b, Shl(b, value, 1), b.Constant(1u)),
                7 => Shr(b, value, 1),
                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            };
            result = Byte(b, result);
            J.Value computed = accumulator
                ? Or(b, And(b, flags, SF | ZF | PF), And(b, result, YF | XF))
                : Read(b, N.FlagsTable.Parity, result);
            return new(result, Or(b, computed, carry));
        }

        internal static J.Value Bit(J.Builder b, int bit, J.Value value, J.Value flags, J.Value undocumented)
        {
            J.Value result = Read(b, N.FlagsTable.Bit, And(b, value, 1u << bit));
            return Or(b, Or(b, And(b, flags, CF), b.Constant((uint)HF)),
                Or(b, And(b, result, unchecked((uint)~(YF | XF))), And(b, undocumented, YF | XF)));
        }

        internal static Result DecimalAdjust(J.Builder b, J.Value accumulator, J.Value flags)
        {
            J.Value subtract = NonZero(b, And(b, flags, NF));
            J.Value low = Or(b, NonZero(b, And(b, flags, HF)),
                Bin(b, J.IrOp.LessUnsigned, b.Constant((uint)N.DecimalDigitMaximum), And(b, accumulator, N.NibbleMask)));
            J.Value excessive = Bin(b, J.IrOp.LessUnsigned, b.Constant((uint)N.DecimalMaximum), accumulator);
            J.Value high = Or(b, NonZero(b, And(b, flags, CF)), excessive);
            J.Value lowAmount = b.Choose(subtract,
                b.Constant(unchecked((uint)-N.DecimalLowCorrection)), b.Constant((uint)N.DecimalLowCorrection));
            J.Value highAmount = b.Choose(subtract,
                b.Constant(unchecked((uint)-N.DecimalHighCorrection)), b.Constant((uint)N.DecimalHighCorrection));
            J.Value value = Byte(b, Bin(b, J.IrOp.Add, accumulator, b.Choose(low, lowAmount, b.Constant(0u))));
            value = Byte(b, Bin(b, J.IrOp.Add, value, b.Choose(high, highAmount, b.Constant(0u))));
            J.Value computed = Or(b, Or(b, And(b, flags, CF | NF), excessive),
                Or(b, And(b, Xor(b, accumulator, value), HF), Read(b, N.FlagsTable.Parity, value)));
            return new(value, computed);
        }

        internal static Result Add16(J.Builder b, J.Value destination, J.Value source, J.Value flags)
        {
            J.Value result = Bin(b, J.IrOp.Add, destination, source);
            J.Value half = And(b, Shr(b, Xor(b, Xor(b, destination, result), source), N.ByteBits), HF);
            J.Value carry = And(b, Shr(b, result, N.WordBits), CF);
            J.Value xy = And(b, Shr(b, result, N.ByteBits), YF | XF);
            return new(result, Or(b, And(b, flags, SF | ZF | VF), Or(b, half, Or(b, carry, xy))));
        }

        internal static Result Carry16(J.Builder b, J.Value destination, J.Value source,
            J.Value flags, bool subtract)
        {
            J.Value carryIn = And(b, flags, CF);
            J.Value result = subtract
                ? Bin(b, J.IrOp.Subtract, Bin(b, J.IrOp.Subtract, destination, source), carryIn)
                : Bin(b, J.IrOp.Add, Bin(b, J.IrOp.Add, destination, source), carryIn);
            J.Value half = And(b, Shr(b, Xor(b, Xor(b, destination, result), source), N.ByteBits), HF);
            J.Value carry = And(b, Shr(b, result, N.WordBits), CF);
            J.Value szxy = Or(b, And(b, Shr(b, result, N.ByteBits), SF | YF | XF),
                b.Choose(Equal(b, And(b, result, N.WordMask), b.Constant(0u)), b.Constant((uint)ZF), b.Constant(0u)));
            J.Value overflow = subtract
                ? Bin(b, J.IrOp.And, Xor(b, source, destination), Xor(b, destination, result))
                : Bin(b, J.IrOp.And, Xor(b, Xor(b, source, destination), b.Constant(N.WordSign)), Xor(b, source, result));
            overflow = Shr(b, And(b, overflow, N.WordSign), N.WordOverflowFlagShift);
            J.Value computed = Or(b, Or(b, half, carry), Or(b, szxy, overflow));
            if (subtract) computed = Or(b, computed, b.Constant((uint)NF));
            return new(result, computed);
        }

    }
}
