using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

internal static class Cpu6809Ir
{
    internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value ConditionCode);

    private static Dynarec.Value Binary(Dynarec.RegionBuilder b, Dynarec.IrOp op, Dynarec.Value left, Dynarec.Value right)
        => b.Binary(op, left, right, Dynarec.DataType.I32);
    private static Dynarec.Value And(Dynarec.RegionBuilder b, Dynarec.Value value, uint mask)
        => Binary(b, Dynarec.IrOp.And, value, b.Constant(mask));
    private static Dynarec.Value Or(Dynarec.RegionBuilder b, Dynarec.Value left, Dynarec.Value right)
        => Binary(b, Dynarec.IrOp.Or, left, right);
    private static Dynarec.Value NotBool(Dynarec.RegionBuilder b, Dynarec.Value value)
        => Binary(b, Dynarec.IrOp.Xor, value, b.Constant(1u));
    private static Dynarec.Value NonZero(Dynarec.RegionBuilder b, Dynarec.Value value)
        => NotBool(b, Binary(b, Dynarec.IrOp.Equal, value, b.Constant(0u)));

    internal static Dynarec.Value Flag(Dynarec.RegionBuilder b, Dynarec.Value cc, byte flag, Dynarec.Value asserted)
        => Or(b, And(b, cc, unchecked((uint)~flag)),
            b.Choose(asserted, b.Constant((uint)flag), b.Constant(0u)));

    internal static Dynarec.Value Nz(Dynarec.RegionBuilder b, Dynarec.Value cc, Dynarec.Value value, bool word)
    {
        uint mask = word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask;
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        value = And(b, value, mask);
        Dynarec.Value zero = Binary(b, Dynarec.IrOp.Equal, value, b.Constant(0u));
        Dynarec.Value negative = NonZero(b, And(b, value, sign));
        Dynarec.Value kept = And(b, cc, unchecked((uint)~(Cpu6809Constants.Zero | Cpu6809Constants.Negative)));
        return Or(b, Or(b, kept,
            b.Choose(zero, b.Constant((uint)Cpu6809Constants.Zero), b.Constant(0u))),
            b.Choose(negative, b.Constant((uint)Cpu6809Constants.Negative), b.Constant(0u)));
    }

    internal static Result Load(Dynarec.RegionBuilder b, Dynarec.Value value, Dynarec.Value cc, bool word)
    {
        value = And(b, value, word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask);
        cc = And(b, cc, unchecked((uint)~Cpu6809Constants.Overflow));
        return new(value, Nz(b, cc, value, word));
    }

    internal static Result AddByte(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value carry, Dynarec.Value cc)
        => Add(b, value, operand, carry, cc, false);
    internal static Result AddWord(Dynarec.RegionBuilder b, Dynarec.Value value, Dynarec.Value operand, Dynarec.Value cc)
        => Add(b, value, operand, b.Constant(0u), cc, true);

    private static Result Add(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value carry, Dynarec.Value cc, bool word)
    {
        Dynarec.Value sum = Binary(b, Dynarec.IrOp.Add,
            Binary(b, Dynarec.IrOp.Add, value, operand), carry);
        uint mask = word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask;
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        Dynarec.Value carryOut = Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(mask), sum);
        Dynarec.Value equalSigns = b.Unary(Dynarec.IrOp.Not,
            Binary(b, Dynarec.IrOp.Xor, value, operand), Dynarec.DataType.I32);
        Dynarec.Value overflow = NonZero(b, And(b,
            Binary(b, Dynarec.IrOp.And, equalSigns, Binary(b, Dynarec.IrOp.Xor, value, sum)), sign));
        cc = Flag(b, cc, Cpu6809Constants.Carry, carryOut);
        cc = Flag(b, cc, Cpu6809Constants.Overflow, overflow);
        if (!word)
        {
            Dynarec.Value low = Binary(b, Dynarec.IrOp.Add,
                Binary(b, Dynarec.IrOp.Add, And(b, value, Cpu6809Constants.NibbleMask),
                    And(b, operand, Cpu6809Constants.NibbleMask)), carry);
            cc = Flag(b, cc, Cpu6809Constants.HalfCarry,
                Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant((uint)Cpu6809Constants.NibbleMask), low));
        }
        Dynarec.Value result = And(b, sum, mask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static Result SubtractByte(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value borrow, Dynarec.Value cc)
        => Subtract(b, value, operand, borrow, cc, false);
    internal static Result SubtractWord(Dynarec.RegionBuilder b, Dynarec.Value value, Dynarec.Value operand, Dynarec.Value cc)
        => Subtract(b, value, operand, b.Constant(0u), cc, true);

    private static Result Subtract(Dynarec.RegionBuilder b, Dynarec.Value value,
        Dynarec.Value operand, Dynarec.Value borrow, Dynarec.Value cc, bool word)
    {
        Dynarec.Value difference = Binary(b, Dynarec.IrOp.Subtract,
            Binary(b, Dynarec.IrOp.Subtract, value, operand), borrow);
        uint sign = word ? (uint)Cpu6809Constants.WordSign : (uint)Cpu6809Constants.ByteSign;
        Dynarec.Value carry = Binary(b, Dynarec.IrOp.LessSigned, difference, b.Constant(0u));
        Dynarec.Value overflow = NonZero(b, And(b,
            Binary(b, Dynarec.IrOp.And, Binary(b, Dynarec.IrOp.Xor, value, operand),
                Binary(b, Dynarec.IrOp.Xor, value, difference)), sign));
        cc = Flag(b, cc, Cpu6809Constants.Carry, carry);
        cc = Flag(b, cc, Cpu6809Constants.Overflow, overflow);
        Dynarec.Value result = And(b, difference, word ? Cpu6809NativeConstants.WordMask : Cpu6809NativeConstants.ByteMask);
        return new(result, Nz(b, cc, result, word));
    }

    internal static Dynarec.Value Condition(Dynarec.RegionBuilder b, int condition, Dynarec.Value cc)
    {
        if ((uint)condition > Cpu6809Constants.NibbleMask)
            throw new ArgumentOutOfRangeException(nameof(condition));
        Dynarec.Value carry = NonZero(b, And(b, cc, Cpu6809Constants.Carry));
        Dynarec.Value zero = NonZero(b, And(b, cc, Cpu6809Constants.Zero));
        Dynarec.Value overflow = NonZero(b, And(b, cc, Cpu6809Constants.Overflow));
        Dynarec.Value negative = NonZero(b, And(b, cc, Cpu6809Constants.Negative));
        Dynarec.Value signed = Binary(b, Dynarec.IrOp.Xor, negative, overflow);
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

    internal static Result DecimalAdjust(Dynarec.RegionBuilder b, Dynarec.Value accumulator, Dynarec.Value cc)
    {
        Dynarec.Value oldCarry = NonZero(b, And(b, cc, Cpu6809Constants.Carry));
        Dynarec.Value low = Or(b,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.DecimalDigitMaximum),
                And(b, accumulator, Cpu6809Constants.NibbleMask)),
            NonZero(b, And(b, cc, Cpu6809Constants.HalfCarry)));
        Dynarec.Value high = Or(b, oldCarry,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.DecimalHighThreshold), accumulator));
        Dynarec.Value correction = Or(b,
            b.Choose(low, b.Constant(Cpu6809NativeConstants.DecimalLowCorrection), b.Constant(0u)),
            b.Choose(high, b.Constant(Cpu6809NativeConstants.DecimalHighCorrection), b.Constant(0u)));
        Dynarec.Value sum = Binary(b, Dynarec.IrOp.Add, accumulator, correction);
        Dynarec.Value carry = Or(b, oldCarry,
            Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(Cpu6809NativeConstants.ByteMask), sum));
        Dynarec.Value value = And(b, sum, Cpu6809NativeConstants.ByteMask);
        cc = Flag(b, cc, Cpu6809Constants.Carry, carry);
        cc = Nz(b, cc, value, false);
        cc = Flag(b, cc, Cpu6809Constants.Overflow,
            Binary(b, Dynarec.IrOp.Xor, carry, NonZero(b, And(b, value, Cpu6809Constants.ByteSign))));
        return new(value, cc);
    }
}
