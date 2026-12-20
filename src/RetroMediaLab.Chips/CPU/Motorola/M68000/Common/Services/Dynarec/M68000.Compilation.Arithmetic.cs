using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Common;

internal static partial class M68000CompilationArithmetic
{
    internal readonly record struct Flags(Dynarec.Value Negative, Dynarec.Value NotZero,
        Dynarec.Value Overflow, Dynarec.Value Carry);
    internal readonly record struct Result(Dynarec.Value Value, Flags Flags, Dynarec.Value WideValue)
    {
        internal Result(Dynarec.Value value, Flags flags) : this(value, flags, value) { }
    }

    private static Dynarec.Value Const(Dynarec.RegionBuilder b, uint value) => b.Constant(Dynarec.DataType.I32, value);
    private static Dynarec.Value Op(Dynarec.RegionBuilder b, Dynarec.IrOp op, Dynarec.Value x, Dynarec.Value y)
        => b.Emit(op, Dynarec.DataType.I32, x, y);
    private static Dynarec.Value And(Dynarec.RegionBuilder b, Dynarec.Value x, uint mask)
        => Op(b, Dynarec.IrOp.And, x, Const(b, mask));
    private static Dynarec.Value And(Dynarec.RegionBuilder b, Dynarec.Value x, Dynarec.Value y) => Op(b, Dynarec.IrOp.And, x, y);
    private static Dynarec.Value Or(Dynarec.RegionBuilder b, Dynarec.Value x, Dynarec.Value y) => Op(b, Dynarec.IrOp.Or, x, y);
    private static Dynarec.Value Xor(Dynarec.RegionBuilder b, Dynarec.Value x, Dynarec.Value y) => Op(b, Dynarec.IrOp.Xor, x, y);
    private static Dynarec.Value Add(Dynarec.RegionBuilder b, Dynarec.Value x, Dynarec.Value y) => Op(b, Dynarec.IrOp.Add, x, y);
    private static Dynarec.Value Sub(Dynarec.RegionBuilder b, Dynarec.Value x, Dynarec.Value y) => Op(b, Dynarec.IrOp.Subtract, x, y);
    private static Dynarec.Value Not(Dynarec.RegionBuilder b, Dynarec.Value value) => b.Emit(Dynarec.IrOp.Not, Dynarec.DataType.I32, value);
    private static Dynarec.Value Shr(Dynarec.RegionBuilder b, Dynarec.Value value, int count)
        => Op(b, Dynarec.IrOp.ShiftRight, value, Const(b, checked((uint)count)));
    private static Dynarec.Value Shl(Dynarec.RegionBuilder b, Dynarec.Value value, int count)
        => Op(b, Dynarec.IrOp.ShiftLeft, value, Const(b, checked((uint)count)));
    private static Dynarec.Value NonZero(Dynarec.RegionBuilder b, Dynarec.Value value)
        => Op(b, Dynarec.IrOp.LessUnsigned, Const(b, 0), value);
    private static Dynarec.Value Zero(Dynarec.RegionBuilder b, Dynarec.Value value)
        => Op(b, Dynarec.IrOp.Equal, value, Const(b, 0));

    internal static uint Mask(int bits) => bits switch
    {
        M68000Constants.ByteBits => M68000Constants.ByteMask,
        M68000Constants.WordBits => M68000Constants.WordMask,
        M68000Constants.LongBits => M68000Constants.LongMask,
        _ => throw new ArgumentOutOfRangeException(nameof(bits))
    };
    internal static Dynarec.Value Truncate(Dynarec.RegionBuilder b, Dynarec.Value value, int bits)
        => And(b, value, Mask(bits));
    internal static Dynarec.Value SignExtend(Dynarec.RegionBuilder b, Dynarec.Value value, int bits)
    {
        _ = Mask(bits);
        if (bits == M68000Constants.LongBits) return value;
        int shift = M68000Constants.LongBits - bits;
        return Op(b, Dynarec.IrOp.ShiftArithmetic, Shl(b, value, shift), Const(b, checked((uint)shift)));
    }
    internal static Dynarec.Value MergeRegister(Dynarec.RegionBuilder b, Dynarec.Value previous, Dynarec.Value value, int bits)
        => Or(b, And(b, previous, ~Mask(bits)), Truncate(b, value, bits));

    private static Dynarec.Value EncodedNegative(Dynarec.RegionBuilder b, Dynarec.Value value, int bits)
        => bits == M68000Constants.ByteBits ? value : Shr(b, value, bits - M68000Constants.ByteBits);

    internal static Result AddSubtract(Dynarec.RegionBuilder b, Dynarec.Value source, Dynarec.Value destination,
        int bits, bool subtract, bool extend, Dynarec.Value oldExtend,
        Dynarec.Value oldNotZero, bool c68kLongCarry)
    {
        source = Truncate(b, source, bits);
        destination = Truncate(b, destination, bits);
        Dynarec.Value carryIn = extend ? And(b, Shr(b, oldExtend, M68000Constants.CarryShift), 1) : Const(b, 0);
        Dynarec.Value wide = subtract
            ? Sub(b, Sub(b, destination, source), carryIn)
            : Add(b, Add(b, destination, source), carryIn);
        Dynarec.Value result = Truncate(b, wide, bits);
        Dynarec.Value negative = EncodedNegative(b, wide, bits);
        Dynarec.Value overflow = subtract
            ? And(b, Xor(b, source, destination), Xor(b, wide, destination))
            : And(b, Xor(b, source, wide), Xor(b, destination, wide));
        if (bits != M68000Constants.ByteBits) overflow = Shr(b, overflow, bits - M68000Constants.ByteBits);
        Dynarec.Value carry;
        if (bits != M68000Constants.LongBits)
            carry = bits == M68000Constants.ByteBits ? wide : Shr(b, wide, M68000Constants.ByteBits);
        else if (c68kLongCarry)
        {
            Dynarec.Value other = subtract ? wide : destination;
            Dynarec.Value half = Add(b, And(b, And(b, source, other), 1),
                Add(b, Shr(b, source, 1), Shr(b, other, 1)));
            carry = Shr(b, half, M68000Constants.LongCarryShift);
        }
        else
        {
            Dynarec.Value carryBits = subtract
                ? Or(b, And(b, source, wide), And(b, Not(b, destination), Or(b, source, wide)))
                : Or(b, And(b, source, destination), And(b, Not(b, wide), Or(b, source, destination)));
            carry = Shr(b, carryBits, M68000Constants.LongCarryShift);
        }
        Dynarec.Value notZero = extend ? Or(b, oldNotZero, result) : result;
        return new(result, new Flags(negative, notZero, overflow, carry), wide);
    }

    internal static Result Logical(Dynarec.RegionBuilder b, Dynarec.Value value, int bits)
    {
        Dynarec.Value result = Truncate(b, value, bits);
        return new(result, new Flags(EncodedNegative(b, result, bits), result, Const(b, 0), Const(b, 0)));
    }

    internal static Dynarec.Value Condition(Dynarec.RegionBuilder b, Flags flags, int condition)
    {
        Dynarec.Value carry = NonZero(b, And(b, flags.Carry, M68000Constants.CarryFlag));
        Dynarec.Value overflow = NonZero(b, And(b, flags.Overflow, M68000Constants.OverflowFlag));
        Dynarec.Value negative = NonZero(b, And(b, flags.Negative, M68000Constants.NegativeFlag));
        Dynarec.Value nz = NonZero(b, flags.NotZero);
        Dynarec.Value less = Xor(b, negative, overflow);
        Dynarec.Value invert(Dynarec.Value value) => Xor(b, value, Const(b, 1));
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

    internal static Dynarec.Value ReadConditionCodes(Dynarec.RegionBuilder b, Flags flags, Dynarec.Value extend)
    {
        Dynarec.Value value = And(b, Shr(b, flags.Carry, M68000Constants.CarryShift), M68000Constants.CcrCarry);
        value = Or(b, value, And(b, Shr(b, flags.Overflow, M68000Constants.SignShift - 1), M68000Constants.CcrOverflow));
        value = Or(b, value, Shl(b, Zero(b, flags.NotZero), 2));
        value = Or(b, value, And(b, Shr(b, flags.Negative, M68000Constants.SignShift - 3), M68000Constants.CcrNegative));
        return Or(b, value, And(b, Shr(b, extend, M68000Constants.CarryShift - 4), M68000Constants.CcrExtend));
    }

    internal static Dynarec.Value Bit(Dynarec.RegionBuilder b, Dynarec.Value value, Dynarec.Value index, int bits)
    {
        _ = Mask(bits);
        Dynarec.Value bit = And(b, index, checked((uint)bits - 1));
        return And(b, value, Op(b, Dynarec.IrOp.ShiftLeft, Const(b, 1), bit));
    }
}
