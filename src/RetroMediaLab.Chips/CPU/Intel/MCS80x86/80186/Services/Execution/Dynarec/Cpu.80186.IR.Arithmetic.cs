using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

internal static partial class Cpu80186Ir
{
    internal readonly record struct Result(J.Value Value, J.Value Flags);
    private static J.Value Binary(J.Builder b, J.IrOp op, J.Value a, J.Value c)
        => b.Binary(op, a, c, J.IrType.I32);
    private static J.Value And(J.Builder b, J.Value value, uint mask)
        => Binary(b, J.IrOp.And, value, b.Constant(mask));
    private static J.Value Or(J.Builder b, J.Value a, J.Value c)
        => Binary(b, J.IrOp.Or, a, c);
    private static J.Value Xor(J.Builder b, J.Value a, J.Value c)
        => Binary(b, J.IrOp.Xor, a, c);
    private static J.Value NotBool(J.Builder b, J.Value value)
        => Xor(b, value, b.Constant(1u));
    private static J.Value NonZero(J.Builder b, J.Value value)
        => Binary(b, J.IrOp.LessUnsigned, b.Constant(0u), value);
    private static J.Value ShiftRight(J.Builder b, J.Value value, int bits)
        => Binary(b, J.IrOp.ShiftRight, value, b.Constant(checked((uint)bits)));

    internal static J.Value Flag(J.Builder b, J.Value flags, ushort flag, J.Value active)
        => Or(b, And(b, flags, unchecked((uint)~flag)),
            b.Choose(active, b.Constant((uint)flag), b.Constant(0u)));

    internal static J.Value Has(J.Builder b, J.Value flags, ushort flag)
        => NonZero(b, And(b, flags, flag));

    internal static Result SetResult(J.Builder b, J.Value value, J.Value flags, bool word)
    {
        value = And(b, value, word ? N.WordMask : N.ByteMask);
        flags = Flag(b, flags, C.Zero, Binary(b, J.IrOp.Equal, value, b.Constant(0u)));
        flags = Flag(b, flags, C.Sign, NonZero(b, And(b, value, word ? N.WordSign : N.ByteSign)));
        // Parité paire du seul octet bas ; aucun appel à PopCount dans le bloc invité.
        J.Value parity = And(b, value, N.ByteMask);
        parity = Xor(b, parity, ShiftRight(b, parity, N.NibbleBits));
        parity = Xor(b, parity, ShiftRight(b, parity, N.NibbleBits / 2));
        parity = Xor(b, parity, ShiftRight(b, parity, 1));
        flags = Flag(b, flags, C.Parity, NotBool(b, And(b, parity, 1)));
        return new(value, flags);
    }

    internal static Result Alu(J.Builder b, int operation, J.Value left,
        J.Value right, J.Value flags, bool word)
    {
        J.Value carry = operation is 2 or 3 ? Has(b, flags, C.Carry) : b.Constant(0u);
        uint mask = word ? N.WordMask : N.ByteMask;
        uint sign = word ? N.WordSign : N.ByteSign;
        J.Value result;
        if (operation is 0 or 2)
        {
            result = Binary(b, J.IrOp.Add, Binary(b, J.IrOp.Add, left, right), carry);
            flags = Flag(b, flags, C.Carry, Binary(b, J.IrOp.LessUnsigned, b.Constant(mask), result));
            J.Value sameSigns = b.Unary(J.IrOp.Not, Xor(b, left, right), J.IrType.I32);
            flags = Flag(b, flags, C.Overflow, NonZero(b,
                And(b, Binary(b, J.IrOp.And, sameSigns, Xor(b, left, result)), sign)));
            flags = Flag(b, flags, C.Auxiliary, NonZero(b, And(b, Xor(b, Xor(b, left, right), result), N.AuxiliaryCarryBit)));
        }
        else if (operation is 3 or 5 or 7)
        {
            result = Binary(b, J.IrOp.Subtract, Binary(b, J.IrOp.Subtract, left, right), carry);
            flags = Flag(b, flags, C.Carry, Binary(b, J.IrOp.LessSigned, result, b.Constant(0u)));
            flags = Flag(b, flags, C.Overflow, NonZero(b,
                And(b, Binary(b, J.IrOp.And, Xor(b, left, right), Xor(b, left, result)), sign)));
            flags = Flag(b, flags, C.Auxiliary, NonZero(b, And(b, Xor(b, Xor(b, left, right), result), N.AuxiliaryCarryBit)));
        }
        else
        {
            result = Binary(b, operation switch
            {
                1 => J.IrOp.Or,
                4 => J.IrOp.And,
                _ => J.IrOp.Xor
            }, left, right);
            flags = And(b, flags, unchecked((uint)~(C.Carry | C.Overflow | C.Auxiliary)));
        }
        return SetResult(b, result, flags, word);
    }

    internal static Result Increment(J.Builder b, J.Value value, J.Value flags, bool decrement, bool word)
    {
        J.Value oldCarry = Has(b, flags, C.Carry);
        Result result = Alu(b, decrement ? 5 : 0, value, b.Constant(1u), flags, word);
        return new(result.Value, Flag(b, result.Flags, C.Carry, oldCarry));
    }

    internal static J.Value Condition(J.Builder b, int condition, J.Value flags)
    {
        J.Value overflow = Has(b, flags, C.Overflow);
        J.Value carry = Has(b, flags, C.Carry);
        J.Value zero = Has(b, flags, C.Zero);
        J.Value sign = Has(b, flags, C.Sign);
        J.Value parity = Has(b, flags, C.Parity);
        J.Value signed = Xor(b, sign, overflow);
        return condition switch
        {
            0 => overflow,
            1 => NotBool(b, overflow),
            2 => carry,
            3 => NotBool(b, carry),
            4 => zero,
            5 => NotBool(b, zero),
            6 => Or(b, carry, zero),
            7 => NotBool(b, Or(b, carry, zero)),
            8 => sign,
            9 => NotBool(b, sign),
            10 => parity,
            11 => NotBool(b, parity),
            12 => signed,
            13 => NotBool(b, signed),
            14 => Or(b, zero, signed),
            _ => NotBool(b, Or(b, zero, signed))
        };
    }
}
