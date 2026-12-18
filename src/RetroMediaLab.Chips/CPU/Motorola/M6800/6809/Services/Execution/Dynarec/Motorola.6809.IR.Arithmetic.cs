using C = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

internal static class Cpu6809Ir
{
    internal readonly record struct Result(J.Value Value, J.Value ConditionCode);

    private static J.Value Binary(J.Builder b, J.IrOp op, J.Value left, J.Value right)
        => b.Binary(op, left, right, J.IrType.I32);
    private static J.Value And(J.Builder b, J.Value value, uint mask)
        => Binary(b, J.IrOp.And, value, b.Constant(mask));
    private static J.Value Or(J.Builder b, J.Value left, J.Value right)
        => Binary(b, J.IrOp.Or, left, right);
    private static J.Value NotBool(J.Builder b, J.Value value)
        => Binary(b, J.IrOp.Xor, value, b.Constant(1u));
    private static J.Value NonZero(J.Builder b, J.Value value)
        => NotBool(b, Binary(b, J.IrOp.Equal, value, b.Constant(0u)));

    internal static J.Value Flag(J.Builder b, J.Value cc, byte flag, J.Value asserted)
        => Or(b, And(b, cc, unchecked((uint)~flag)),
            b.Choose(asserted, b.Constant((uint)flag), b.Constant(0u)));

    internal static J.Value Nz(J.Builder b, J.Value cc, J.Value value, bool word)
    {
        uint mask = word ? N.WordMask : N.ByteMask;
        uint sign = word ? (uint)C.WordSign : (uint)C.ByteSign;
        value = And(b, value, mask);
        J.Value zero = Binary(b, J.IrOp.Equal, value, b.Constant(0u));
        J.Value negative = NonZero(b, And(b, value, sign));
        J.Value kept = And(b, cc, unchecked((uint)~(C.Zero | C.Negative)));
        return Or(b, Or(b, kept,
            b.Choose(zero, b.Constant((uint)C.Zero), b.Constant(0u))),
            b.Choose(negative, b.Constant((uint)C.Negative), b.Constant(0u)));
    }

    internal static Result Load(J.Builder b, J.Value value, J.Value cc, bool word)
    {
        value = And(b, value, word ? N.WordMask : N.ByteMask);
        cc = And(b, cc, unchecked((uint)~C.Overflow));
        return new(value, Nz(b, cc, value, word));
    }

    internal static Result AddByte(J.Builder b, J.Value value,
        J.Value operand, J.Value carry, J.Value cc)
        => Add(b, value, operand, carry, cc, false);
    internal static Result AddWord(J.Builder b, J.Value value, J.Value operand, J.Value cc)
        => Add(b, value, operand, b.Constant(0u), cc, true);

    private static Result Add(J.Builder b, J.Value value,
        J.Value operand, J.Value carry, J.Value cc, bool word)
    {
        J.Value sum = Binary(b, J.IrOp.Add,
            Binary(b, J.IrOp.Add, value, operand), carry);
        uint mask = word ? N.WordMask : N.ByteMask;
        uint sign = word ? (uint)C.WordSign : (uint)C.ByteSign;
        J.Value carryOut = Binary(b, J.IrOp.LessUnsigned, b.Constant(mask), sum);
        J.Value equalSigns = b.Unary(J.IrOp.Not,
            Binary(b, J.IrOp.Xor, value, operand), J.IrType.I32);
        J.Value overflow = NonZero(b, And(b,
            Binary(b, J.IrOp.And, equalSigns, Binary(b, J.IrOp.Xor, value, sum)), sign));
        cc = Flag(b, cc, C.Carry, carryOut);
        cc = Flag(b, cc, C.Overflow, overflow);
        if (!word)
        {
            J.Value low = Binary(b, J.IrOp.Add,
                Binary(b, J.IrOp.Add, And(b, value, C.NibbleMask),
                    And(b, operand, C.NibbleMask)), carry);
            cc = Flag(b, cc, C.HalfCarry,
                Binary(b, J.IrOp.LessUnsigned, b.Constant((uint)C.NibbleMask), low));
        }
        J.Value result = And(b, sum, mask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static Result SubtractByte(J.Builder b, J.Value value,
        J.Value operand, J.Value borrow, J.Value cc)
        => Subtract(b, value, operand, borrow, cc, false);
    internal static Result SubtractWord(J.Builder b, J.Value value, J.Value operand, J.Value cc)
        => Subtract(b, value, operand, b.Constant(0u), cc, true);

    private static Result Subtract(J.Builder b, J.Value value,
        J.Value operand, J.Value borrow, J.Value cc, bool word)
    {
        J.Value difference = Binary(b, J.IrOp.Subtract,
            Binary(b, J.IrOp.Subtract, value, operand), borrow);
        uint sign = word ? (uint)C.WordSign : (uint)C.ByteSign;
        J.Value carry = Binary(b, J.IrOp.LessSigned, difference, b.Constant(0u));
        J.Value overflow = NonZero(b, And(b,
            Binary(b, J.IrOp.And, Binary(b, J.IrOp.Xor, value, operand),
                Binary(b, J.IrOp.Xor, value, difference)), sign));
        cc = Flag(b, cc, C.Carry, carry);
        cc = Flag(b, cc, C.Overflow, overflow);
        J.Value result = And(b, difference, word ? N.WordMask : N.ByteMask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static J.Value Condition(J.Builder b, int condition, J.Value cc)
    {
        if ((uint)condition > C.NibbleMask)
            throw new ArgumentOutOfRangeException(nameof(condition));
        J.Value carry = NonZero(b, And(b, cc, C.Carry));
        J.Value zero = NonZero(b, And(b, cc, C.Zero));
        J.Value overflow = NonZero(b, And(b, cc, C.Overflow));
        J.Value negative = NonZero(b, And(b, cc, C.Negative));
        J.Value signed = Binary(b, J.IrOp.Xor, negative, overflow);
        return condition switch
        {
            0 => b.Constant(1u),
            1 => b.Constant(0u),
            2 => NotBool(b, Or(b, carry, zero)),
            3 => Or(b, carry, zero),
            4 => NotBool(b, carry),
            5 => carry,
            6 => NotBool(b, zero),
            7 => zero,
            8 => NotBool(b, overflow),
            9 => overflow,
            10 => NotBool(b, negative),
            11 => negative,
            12 => NotBool(b, signed),
            13 => signed,
            14 => NotBool(b, Or(b, signed, zero)),
            _ => Or(b, signed, zero)
        };
    }

    internal static Result DecimalAdjust(J.Builder b, J.Value accumulator, J.Value cc)
    {
        J.Value oldCarry = NonZero(b, And(b, cc, C.Carry));
        J.Value low = Or(b,
            Binary(b, J.IrOp.LessUnsigned, b.Constant(N.DecimalDigitMaximum),
                And(b, accumulator, C.NibbleMask)),
            NonZero(b, And(b, cc, C.HalfCarry)));
        J.Value high = Or(b, oldCarry,
            Binary(b, J.IrOp.LessUnsigned, b.Constant(N.DecimalHighThreshold), accumulator));
        J.Value correction = Or(b,
            b.Choose(low, b.Constant(N.DecimalLowCorrection), b.Constant(0u)),
            b.Choose(high, b.Constant(N.DecimalHighCorrection), b.Constant(0u)));
        J.Value sum = Binary(b, J.IrOp.Add, accumulator, correction);
        J.Value carry = Or(b, oldCarry,
            Binary(b, J.IrOp.LessUnsigned, b.Constant(N.ByteMask), sum));
        J.Value value = And(b, sum, N.ByteMask);
        cc = Flag(b, cc, C.Carry, carry);
        cc = Nz(b, cc, value, false);
        cc = Flag(b, cc, C.Overflow,
            Binary(b, J.IrOp.Xor, carry, NonZero(b, And(b, value, C.ByteSign))));
        return new(value, cc);
    }
}
