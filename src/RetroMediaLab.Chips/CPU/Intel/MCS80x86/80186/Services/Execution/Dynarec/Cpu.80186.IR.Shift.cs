using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

internal static partial class Cpu80186Ir
{
    private static J.Value ShiftLeft(J.Builder b, J.Value value, int bits)
        => Binary(b, J.IrOp.ShiftLeft, value, b.Constant(checked((uint)bits)));

    internal static Result Shift(J.Builder b, int operation, J.Value value,
        J.Value flags, int acquiredCount, bool word)
    {
        int count = acquiredCount & C.ShiftCountMask;
        if (count == 0) return new(value, flags);
        int bits = word ? N.WordBits : N.ByteBits;
        uint mask = word ? N.WordMask : N.ByteMask;
        uint sign = word ? N.WordSign : N.ByteSign;
        J.Value original = value;
        J.Value result;
        J.Value carry;
        switch (operation)
        {
            case 0:
            case 1:
            {
                int rotate = count % bits;
                if (rotate == 0) result = value;
                else if (operation == 0)
                    result = And(b, Or(b, ShiftLeft(b, value, rotate), ShiftRight(b, value, bits - rotate)), mask);
                else
                    result = And(b, Or(b, ShiftRight(b, value, rotate), ShiftLeft(b, value, bits - rotate)), mask);
                carry = NonZero(b, And(b, result, operation == 0 ? 1u : sign));
                break;
            }
            case 2:
            case 3:
            {
                int ringBits = bits + 1;
                int rotate = count % ringBits;
                J.Value ring = Or(b, value, ShiftLeft(b, Has(b, flags, C.Carry), bits));
                if (rotate != 0)
                {
                    ring = operation == 2
                        ? Or(b, ShiftLeft(b, ring, rotate), ShiftRight(b, ring, ringBits - rotate))
                        : Or(b, ShiftRight(b, ring, rotate), ShiftLeft(b, ring, ringBits - rotate));
                    ring = And(b, ring, (1u << ringBits) - 1);
                }
                result = And(b, ring, mask);
                carry = And(b, ShiftRight(b, ring, bits), 1);
                break;
            }
            case 4:
            case 6:
                result = count >= bits ? b.Constant(0u) : And(b, ShiftLeft(b, value, count), mask);
                carry = count > bits ? b.Constant(0u) : And(b, ShiftRight(b, value, bits - count), 1);
                break;
            case 5:
                result = count >= bits ? b.Constant(0u) : ShiftRight(b, value, count);
                carry = count > bits ? b.Constant(0u) : And(b, ShiftRight(b, value, count - 1), 1);
                break;
            case 7:
            {
                J.Value extended = Binary(b, J.IrOp.ShiftArithmetic,
                    ShiftLeft(b, value, N.StateBits - bits), b.Constant(checked((uint)(N.StateBits - bits))));
                result = And(b, Binary(b, J.IrOp.ShiftArithmetic, extended, b.Constant(checked((uint)count))), mask);
                carry = count >= bits
                    ? NonZero(b, And(b, value, sign))
                    : And(b, ShiftRight(b, value, count - 1), 1);
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(operation));
        }
        flags = Flag(b, flags, C.Carry, carry);
        if (operation >= 4) flags = SetResult(b, result, flags, word).Flags;
        if (count == 1)
        {
            J.Value high = NonZero(b, And(b, result, sign));
            J.Value overflow = operation switch
            {
                0 or 2 or 4 or 6 => Xor(b, high, carry),
                1 or 3 => Xor(b, high, NonZero(b, And(b, result, sign >> 1))),
                5 => NonZero(b, And(b, original, sign)),
                _ => b.Constant(0u)
            };
            flags = Flag(b, flags, C.Overflow, overflow);
        }
        return new(result, flags);
    }
}
