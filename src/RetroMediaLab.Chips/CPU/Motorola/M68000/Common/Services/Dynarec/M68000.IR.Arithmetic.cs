using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Common;

internal static class M68000IrArithmetic
{
    internal readonly record struct Flags(J.Value Negative, J.Value NotZero,
        J.Value Overflow, J.Value Carry);
    internal readonly record struct Result(J.Value Value, Flags Flags, J.Value WideValue)
    {
        internal Result(J.Value value, Flags flags) : this(value, flags, value) { }
    }

    private static J.Value Const(J.Builder b, uint value) => b.Constant(value);
    private static J.Value Op(J.Builder b, J.IrOp op, J.Value x, J.Value y)
        => b.Binary(op, x, y, J.IrType.I32);
    private static J.Value And(J.Builder b, J.Value x, uint mask)
        => Op(b, J.IrOp.And, x, Const(b, mask));
    private static J.Value And(J.Builder b, J.Value x, J.Value y) => Op(b, J.IrOp.And, x, y);
    private static J.Value Or(J.Builder b, J.Value x, J.Value y) => Op(b, J.IrOp.Or, x, y);
    private static J.Value Xor(J.Builder b, J.Value x, J.Value y) => Op(b, J.IrOp.Xor, x, y);
    private static J.Value Add(J.Builder b, J.Value x, J.Value y) => Op(b, J.IrOp.Add, x, y);
    private static J.Value Sub(J.Builder b, J.Value x, J.Value y) => Op(b, J.IrOp.Subtract, x, y);
    private static J.Value Not(J.Builder b, J.Value value) => b.Unary(J.IrOp.Not, value, J.IrType.I32);
    private static J.Value Shr(J.Builder b, J.Value value, int count)
        => Op(b, J.IrOp.ShiftRight, value, Const(b, checked((uint)count)));
    private static J.Value Shl(J.Builder b, J.Value value, int count)
        => Op(b, J.IrOp.ShiftLeft, value, Const(b, checked((uint)count)));
    private static J.Value NonZero(J.Builder b, J.Value value)
        => Op(b, J.IrOp.LessUnsigned, Const(b, 0), value);
    private static J.Value Zero(J.Builder b, J.Value value)
        => Op(b, J.IrOp.Equal, value, Const(b, 0));

    internal static uint Mask(int bits) => bits switch
    {
        C.ByteBits => C.ByteMask,
        C.WordBits => C.WordMask,
        C.LongBits => C.LongMask,
        _ => throw new ArgumentOutOfRangeException(nameof(bits))
    };
    internal static J.Value Truncate(J.Builder b, J.Value value, int bits)
        => And(b, value, Mask(bits));
    internal static J.Value SignExtend(J.Builder b, J.Value value, int bits)
    {
        _ = Mask(bits);
        if (bits == C.LongBits) return value;
        int shift = C.LongBits - bits;
        return Op(b, J.IrOp.ShiftArithmetic, Shl(b, value, shift), Const(b, checked((uint)shift)));
    }
    internal static J.Value MergeRegister(J.Builder b, J.Value previous, J.Value value, int bits)
        => Or(b, And(b, previous, ~Mask(bits)), Truncate(b, value, bits));

    private static J.Value EncodedNegative(J.Builder b, J.Value value, int bits)
        => bits == C.ByteBits ? value : Shr(b, value, bits - C.ByteBits);

    internal static Result AddSubtract(J.Builder b, J.Value source, J.Value destination,
        int bits, bool subtract, bool extend, J.Value oldExtend,
        J.Value oldNotZero, bool c68kLongCarry)
    {
        source = Truncate(b, source, bits);
        destination = Truncate(b, destination, bits);
        J.Value carryIn = extend ? And(b, Shr(b, oldExtend, C.CarryShift), 1) : Const(b, 0);
        J.Value wide = subtract
            ? Sub(b, Sub(b, destination, source), carryIn)
            : Add(b, Add(b, destination, source), carryIn);
        J.Value result = Truncate(b, wide, bits);
        J.Value negative = EncodedNegative(b, wide, bits);
        J.Value overflow = subtract
            ? And(b, Xor(b, source, destination), Xor(b, wide, destination))
            : And(b, Xor(b, source, wide), Xor(b, destination, wide));
        if (bits != C.ByteBits) overflow = Shr(b, overflow, bits - C.ByteBits);
        J.Value carry;
        if (bits != C.LongBits)
            carry = bits == C.ByteBits ? wide : Shr(b, wide, C.ByteBits);
        else if (c68kLongCarry)
        {
            J.Value other = subtract ? wide : destination;
            J.Value half = Add(b, And(b, And(b, source, other), 1),
                Add(b, Shr(b, source, 1), Shr(b, other, 1)));
            carry = Shr(b, half, C.LongCarryShift);
        }
        else
        {
            J.Value carryBits = subtract
                ? Or(b, And(b, source, wide), And(b, Not(b, destination), Or(b, source, wide)))
                : Or(b, And(b, source, destination), And(b, Not(b, wide), Or(b, source, destination)));
            carry = Shr(b, carryBits, C.LongCarryShift);
        }
        J.Value notZero = extend ? Or(b, oldNotZero, result) : result;
        return new(result, new Flags(negative, notZero, overflow, carry), wide);
    }

    internal static Result Logical(J.Builder b, J.Value value, int bits)
    {
        J.Value result = Truncate(b, value, bits);
        return new(result, new Flags(EncodedNegative(b, result, bits), result, Const(b, 0), Const(b, 0)));
    }

    internal static J.Value Condition(J.Builder b, Flags flags, int condition)
    {
        J.Value carry = NonZero(b, And(b, flags.Carry, C.CarryFlag));
        J.Value overflow = NonZero(b, And(b, flags.Overflow, C.OverflowFlag));
        J.Value negative = NonZero(b, And(b, flags.Negative, C.NegativeFlag));
        J.Value nz = NonZero(b, flags.NotZero);
        J.Value less = Xor(b, negative, overflow);
        J.Value invert(J.Value value) => Xor(b, value, Const(b, 1));
        return condition switch
        {
            0 => Const(b, 1),
            1 => Const(b, 0),
            2 => And(b, invert(carry), nz),
            3 => Or(b, carry, invert(nz)),
            4 => invert(carry),
            5 => carry,
            6 => nz,
            7 => invert(nz),
            8 => invert(overflow),
            9 => overflow,
            10 => invert(negative),
            11 => negative,
            12 => invert(less),
            13 => less,
            14 => And(b, invert(less), nz),
            15 => Or(b, less, invert(nz)),
            _ => throw new ArgumentOutOfRangeException(nameof(condition))
        };
    }

    internal static J.Value ReadConditionCodes(J.Builder b, Flags flags, J.Value extend)
    {
        J.Value value = And(b, Shr(b, flags.Carry, C.CarryShift), C.CcrCarry);
        value = Or(b, value, And(b, Shr(b, flags.Overflow, C.SignShift - 1), C.CcrOverflow));
        value = Or(b, value, Shl(b, Zero(b, flags.NotZero), 2));
        value = Or(b, value, And(b, Shr(b, flags.Negative, C.SignShift - 3), C.CcrNegative));
        return Or(b, value, And(b, Shr(b, extend, C.CarryShift - 4), C.CcrExtend));
    }

    internal static J.Value Bit(J.Builder b, J.Value value, J.Value index, int bits)
    {
        _ = Mask(bits);
        J.Value bit = And(b, index, checked((uint)bits - 1));
        return And(b, value, Op(b, J.IrOp.ShiftLeft, Const(b, 1), bit));
    }
}
