using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using F = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80Flags;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

internal static class Z80BusIrArithmetic
{
    internal readonly record struct Result(J.Value Value, J.Value Flags);

    private static J.Value C(J.Builder b, uint value) => b.Constant(value);
    private static J.Value Op(J.Builder b, J.IrOp op, J.Value x, J.Value y)
        => b.Binary(op, x, y, J.IrType.I32);
    private static J.Value And(J.Builder b, J.Value x, uint mask)
        => Op(b, J.IrOp.And, x, C(b, mask));
    private static J.Value Or(J.Builder b, J.Value x, J.Value y)
        => Op(b, J.IrOp.Or, x, y);
    private static J.Value Xor(J.Builder b, J.Value x, J.Value y)
        => Op(b, J.IrOp.Xor, x, y);
    private static J.Value Add(J.Builder b, J.Value x, J.Value y)
        => Op(b, J.IrOp.Add, x, y);
    private static J.Value Sub(J.Builder b, J.Value x, J.Value y)
        => Op(b, J.IrOp.Subtract, x, y);
    private static J.Value Shl(J.Builder b, J.Value x, uint count)
        => Op(b, J.IrOp.ShiftLeft, x, C(b, count));
    private static J.Value Shr(J.Builder b, J.Value x, uint count)
        => Op(b, J.IrOp.ShiftRight, x, C(b, count));
    private static J.Value Not(J.Builder b, J.Value x)
        => b.Unary(J.IrOp.Not, x, J.IrType.I32);
    private static J.Value Eq(J.Builder b, J.Value x, uint value)
        => Op(b, J.IrOp.Equal, x, C(b, value));
    private static J.Value Select(J.Builder b, J.Value condition, uint yes, uint no)
        => b.Choose(condition, C(b, yes), C(b, no));
    private static J.Value Join(J.Builder b, params J.Value[] values)
    {
        J.Value value = C(b, 0);
        foreach (J.Value item in values) value = Or(b, value, item);
        return value;
    }

    internal static J.Value Byte(J.Builder b, J.Value value) => And(b, value, N.ByteMask);
    internal static J.Value Word(J.Builder b, J.Value value) => And(b, value, N.WordMask);

    private static J.Value SignZero(J.Builder b, J.Value value, bool word)
        => Or(b, And(b, word ? Shr(b, value, N.ByteBits) : value, F.Sign),
            Select(b, Eq(b, value, 0), F.Zero, 0));

    internal static J.Value Parity(J.Builder b, J.Value value)
    {
        J.Value x = Byte(b, value);
        x = Xor(b, x, Shr(b, x, 4));
        x = Xor(b, x, Shr(b, x, 2));
        x = Xor(b, x, Shr(b, x, 1));
        return Select(b, Eq(b, And(b, x, 1), 0), F.ParityOverflow, 0);
    }

    private static J.Value SignZeroParity(J.Builder b, J.Value value)
        => Or(b, SignZero(b, value, false), Parity(b, value));

    internal static Result AddSubtract8(J.Builder b, J.Value left, J.Value right,
        J.Value carry, bool subtract, bool compare = false)
    {
        left = Byte(b, left);
        right = Byte(b, right);
        carry = And(b, carry, F.Carry);
        J.Value withCarry = Add(b, right, carry);
        J.Value wide = subtract ? Sub(b, left, withCarry) : Add(b, left, withCarry);
        J.Value result = Byte(b, wide);
        J.Value overflow = Op(b, J.IrOp.And,
            subtract ? Xor(b, left, right) : Not(b, Xor(b, left, right)),
            Xor(b, left, result));
        J.Value carryOut = subtract
            ? Op(b, J.IrOp.LessUnsigned, left, withCarry)
            : And(b, Shr(b, wide, N.ByteBits), F.Carry);
        J.Value flags = Join(b,
            SignZero(b, result, false), C(b, subtract ? F.Subtract : 0u),
            And(b, Xor(b, Xor(b, left, right), wide), F.HalfCarry),
            Shr(b, And(b, overflow, F.Sign), 5), carryOut,
            And(b, compare ? right : result, F.ResultBits));
        return new(result, flags);
    }

    internal static Result IncrementDecrement8(J.Builder b, J.Value value,
        J.Value oldFlags, bool decrement)
    {
        value = Byte(b, value);
        J.Value result = Byte(b, decrement ? Sub(b, value, C(b, 1)) : Add(b, value, C(b, 1)));
        J.Value overflow = Eq(b, value, decrement ? F.Sign : F.Sign - 1u);
        J.Value flags = Join(b, SignZero(b, result, false),
            And(b, oldFlags, F.Carry), C(b, decrement ? F.Subtract : 0u),
            And(b, Xor(b, value, result), F.HalfCarry),
            Select(b, overflow, F.ParityOverflow, 0), And(b, result, F.ResultBits));
        return new(result, flags);
    }

    internal static Result Logic8(J.Builder b, J.Value left, J.Value right, int kind)
    {
        J.IrOp op = kind switch
        {
            4 => J.IrOp.And,
            5 => J.IrOp.Xor,
            6 => J.IrOp.Or,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        J.Value result = Byte(b, Op(b, op, left, right));
        return new(result, Join(b, SignZeroParity(b, result),
            C(b, kind == 4 ? F.HalfCarry : 0u), And(b, result, F.ResultBits)));
    }

    internal static Result Add16(J.Builder b, J.Value left, J.Value right, J.Value oldFlags)
    {
        left = Word(b, left);
        right = Word(b, right);
        J.Value wide = Add(b, left, right);
        J.Value result = Word(b, wide);
        J.Value flags = Join(b,
            And(b, oldFlags, F.Sign | F.Zero | F.ParityOverflow),
            And(b, Shr(b, Xor(b, Xor(b, left, right), wide), N.ByteBits), F.HalfCarry),
            And(b, Shr(b, wide, N.ByteBits * 2), F.Carry),
            And(b, Shr(b, result, N.ByteBits), F.ResultBits));
        return new(result, flags);
    }

    internal static Result Carry16(J.Builder b, J.Value left, J.Value right,
        J.Value oldFlags, bool subtract)
    {
        left = Word(b, left);
        right = Word(b, right);
        J.Value carry = And(b, oldFlags, F.Carry);
        J.Value withCarry = Add(b, right, carry);
        J.Value wide = subtract ? Sub(b, left, withCarry) : Add(b, left, withCarry);
        J.Value result = Word(b, wide);
        J.Value overflow = Op(b, J.IrOp.And,
            subtract ? Xor(b, left, right) : Not(b, Xor(b, left, right)),
            Xor(b, left, result));
        J.Value carryOut = subtract
            ? Op(b, J.IrOp.LessUnsigned, left, withCarry)
            : And(b, Shr(b, wide, N.ByteBits * 2), F.Carry);
        J.Value flags = Join(b,
            SignZero(b, result, true), C(b, subtract ? F.Subtract : 0u),
            And(b, Shr(b, Xor(b, Xor(b, left, right), wide), N.ByteBits), F.HalfCarry),
            Shr(b, And(b, overflow, (uint)F.Sign << N.ByteBits), 13),
            carryOut, And(b, Shr(b, result, N.ByteBits), F.ResultBits));
        return new(result, flags);
    }

    internal static Result Rotate(J.Builder b, J.Value value, J.Value oldFlags,
        int kind, bool accumulator)
    {
        value = Byte(b, value);
        J.Value oldCarry = And(b, oldFlags, F.Carry);
        bool right = kind is 1 or 3 or 5 or 7;
        J.Value carry = right ? And(b, value, F.Carry) : Shr(b, value, N.ByteBits - 1);
        J.Value result = kind switch
        {
            0 => Or(b, Shl(b, value, 1), carry),
            1 => Or(b, Shr(b, value, 1), Shl(b, carry, N.ByteBits - 1)),
            2 => Or(b, Shl(b, value, 1), oldCarry),
            3 => Or(b, Shr(b, value, 1), Shl(b, oldCarry, N.ByteBits - 1)),
            4 => Shl(b, value, 1),
            5 => Or(b, Shr(b, value, 1), And(b, value, F.Sign)),
            6 => Or(b, Shl(b, value, 1), C(b, 1)),
            7 => Shr(b, value, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        result = Byte(b, result);
        J.Value flags = Join(b,
            accumulator ? And(b, oldFlags, F.Sign | F.Zero | F.ParityOverflow)
                : SignZeroParity(b, result),
            And(b, result, F.ResultBits), carry);
        return new(result, flags);
    }

    internal static J.Value Bit(J.Builder b, J.Value value, J.Value xy,
        J.Value oldFlags, int bit)
    {
        if ((uint)bit >= N.ByteBits) throw new ArgumentOutOfRangeException(nameof(bit));
        J.Value tested = And(b, value, 1u << bit);
        return Join(b, And(b, oldFlags, F.Carry), C(b, F.HalfCarry),
            And(b, xy, F.ResultBits),
            b.Choose(Eq(b, tested, 0), C(b, F.Zero | F.ParityOverflow), And(b, tested, F.Sign)));
    }

    internal static Result DecimalAdjust(J.Builder b, J.Value value, J.Value oldFlags)
    {
        J.Value before = Byte(b, value);
        J.Value half = Op(b, J.IrOp.Or,
            Op(b, J.IrOp.LessUnsigned, C(b, 9), And(b, before, 15)),
            Xor(b, Eq(b, And(b, oldFlags, F.HalfCarry), 0), C(b, 1)));
        J.Value carry = Op(b, J.IrOp.Or,
            Op(b, J.IrOp.LessUnsigned, C(b, 0x99), before),
            And(b, oldFlags, F.Carry));
        J.Value correction = Or(b, Select(b, half, 6, 0), Select(b, carry, 0x60, 0));
        J.Value result = Byte(b, b.Choose(Eq(b, And(b, oldFlags, F.Subtract), 0),
            Add(b, before, correction), Sub(b, before, correction)));
        return new(result, Join(b, SignZeroParity(b, result),
            And(b, result, F.ResultBits), And(b, Xor(b, before, result), F.HalfCarry),
            And(b, oldFlags, F.Subtract), carry));
    }

    internal static J.Value ComplementCarry(J.Builder b, J.Value value,
        J.Value oldFlags, J.Value history, bool complement, bool withHistory)
    {
        J.Value xy = withHistory
            ? Or(b, value, Op(b, J.IrOp.And, oldFlags, Not(b, history))) : value;
        J.Value carry = complement ? And(b, Xor(b, oldFlags, C(b, F.Carry)), F.Carry)
            : C(b, F.Carry);
        return Join(b, And(b, oldFlags, F.Sign | F.Zero | F.ParityOverflow),
            And(b, xy, F.ResultBits), carry,
            complement ? Select(b, And(b, oldFlags, F.Carry), F.HalfCarry, 0) : C(b, 0));
    }
}
