using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

internal static partial class Cpu80186Ir
{
    internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value Flags);
    private static Dynarec.Value Binary(Dynarec.Builder b, Dynarec.IrOp op, Dynarec.Value a, Dynarec.Value c)
        => b.Binary(op, a, c, Dynarec.IrType.I32);
    private static Dynarec.Value And(Dynarec.Builder b, Dynarec.Value value, uint mask)
        => Binary(b, Dynarec.IrOp.And, value, b.Constant(mask));
    private static Dynarec.Value Or(Dynarec.Builder b, Dynarec.Value a, Dynarec.Value c)
        => Binary(b, Dynarec.IrOp.Or, a, c);
    private static Dynarec.Value Xor(Dynarec.Builder b, Dynarec.Value a, Dynarec.Value c)
        => Binary(b, Dynarec.IrOp.Xor, a, c);
    private static Dynarec.Value NotBool(Dynarec.Builder b, Dynarec.Value value)
        => Xor(b, value, b.Constant(1u));
    private static Dynarec.Value NonZero(Dynarec.Builder b, Dynarec.Value value)
        => Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(0u), value);
    private static Dynarec.Value ShiftRight(Dynarec.Builder b, Dynarec.Value value, int bits)
        => Binary(b, Dynarec.IrOp.ShiftRight, value, b.Constant(checked((uint)bits)));

    internal static Dynarec.Value Flag(Dynarec.Builder b, Dynarec.Value flags, ushort flag, Dynarec.Value active)
        => Or(b, And(b, flags, unchecked((uint)~flag)),
            b.Choose(active, b.Constant((uint)flag), b.Constant(0u)));

    internal static Dynarec.Value Has(Dynarec.Builder b, Dynarec.Value flags, ushort flag)
        => NonZero(b, And(b, flags, flag));

    internal static Result SetResult(Dynarec.Builder b, Dynarec.Value value, Dynarec.Value flags, bool word)
    {
        value = And(b, value, word ? Cpu80186JitConstants.WordMask : Cpu80186JitConstants.ByteMask);
        flags = Flag(b, flags, Cpu80186Constants.Zero, Binary(b, Dynarec.IrOp.Equal, value, b.Constant(0u)));
        flags = Flag(b, flags, Cpu80186Constants.Sign, NonZero(b, And(b, value, word ? Cpu80186JitConstants.WordSign : Cpu80186JitConstants.ByteSign)));
        // Parité paire du seul octet bas ; aucun appel à PopCount dans le bloc invité.
        Dynarec.Value parity = And(b, value, Cpu80186JitConstants.ByteMask);
        parity = Xor(b, parity, ShiftRight(b, parity, Cpu80186JitConstants.NibbleBits));
        parity = Xor(b, parity, ShiftRight(b, parity, Cpu80186JitConstants.NibbleBits / 2));
        parity = Xor(b, parity, ShiftRight(b, parity, 1));
        flags = Flag(b, flags, Cpu80186Constants.Parity, NotBool(b, And(b, parity, 1)));
        return new(value, flags);
    }

    internal static Result Alu(Dynarec.Builder b, int operation, Dynarec.Value left,
        Dynarec.Value right, Dynarec.Value flags, bool word)
    {
        Dynarec.Value carry = operation is 2 or 3 ? Has(b, flags, Cpu80186Constants.Carry) : b.Constant(0u);
        uint mask = word ? Cpu80186JitConstants.WordMask : Cpu80186JitConstants.ByteMask;
        uint sign = word ? Cpu80186JitConstants.WordSign : Cpu80186JitConstants.ByteSign;
        Dynarec.Value result;
        if (operation is 0 or 2)
        {
            result = Binary(b, Dynarec.IrOp.Add, Binary(b, Dynarec.IrOp.Add, left, right), carry);
            flags = Flag(b, flags, Cpu80186Constants.Carry, Binary(b, Dynarec.IrOp.LessUnsigned, b.Constant(mask), result));
            Dynarec.Value sameSigns = b.Unary(Dynarec.IrOp.Not, Xor(b, left, right), Dynarec.IrType.I32);
            flags = Flag(b, flags, Cpu80186Constants.Overflow, NonZero(b,
                And(b, Binary(b, Dynarec.IrOp.And, sameSigns, Xor(b, left, result)), sign)));
            flags = Flag(b, flags, Cpu80186Constants.Auxiliary, NonZero(b, And(b, Xor(b, Xor(b, left, right), result), Cpu80186JitConstants.AuxiliaryCarryBit)));
        }
        else if (operation is 3 or 5 or 7)
        {
            result = Binary(b, Dynarec.IrOp.Subtract, Binary(b, Dynarec.IrOp.Subtract, left, right), carry);
            flags = Flag(b, flags, Cpu80186Constants.Carry, Binary(b, Dynarec.IrOp.LessSigned, result, b.Constant(0u)));
            flags = Flag(b, flags, Cpu80186Constants.Overflow, NonZero(b,
                And(b, Binary(b, Dynarec.IrOp.And, Xor(b, left, right), Xor(b, left, result)), sign)));
            flags = Flag(b, flags, Cpu80186Constants.Auxiliary, NonZero(b, And(b, Xor(b, Xor(b, left, right), result), Cpu80186JitConstants.AuxiliaryCarryBit)));
        }
        else
        {
            result = Binary(b, operation switch
            {
                1 => Dynarec.IrOp.Or,
                4 => Dynarec.IrOp.And,
                _ => Dynarec.IrOp.Xor
            }, left, right);
            flags = And(b, flags, unchecked((uint)~(Cpu80186Constants.Carry | Cpu80186Constants.Overflow | Cpu80186Constants.Auxiliary)));
        }
        return SetResult(b, result, flags, word);
    }

    internal static Result Increment(Dynarec.Builder b, Dynarec.Value value, Dynarec.Value flags, bool decrement, bool word)
    {
        Dynarec.Value oldCarry = Has(b, flags, Cpu80186Constants.Carry);
        Result result = Alu(b, decrement ? 5 : 0, value, b.Constant(1u), flags, word);
        return new(result.Value, Flag(b, result.Flags, Cpu80186Constants.Carry, oldCarry));
    }

    internal static Dynarec.Value Condition(Dynarec.Builder b, int condition, Dynarec.Value flags)
    {
        Dynarec.Value overflow = Has(b, flags, Cpu80186Constants.Overflow);
        Dynarec.Value carry = Has(b, flags, Cpu80186Constants.Carry);
        Dynarec.Value zero = Has(b, flags, Cpu80186Constants.Zero);
        Dynarec.Value sign = Has(b, flags, Cpu80186Constants.Sign);
        Dynarec.Value parity = Has(b, flags, Cpu80186Constants.Parity);
        Dynarec.Value signed = Xor(b, sign, overflow);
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
