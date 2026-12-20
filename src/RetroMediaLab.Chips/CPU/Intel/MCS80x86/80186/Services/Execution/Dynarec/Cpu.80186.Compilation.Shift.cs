using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

internal static partial class Cpu80186CompilationArithmetic
{
    private static Dynarec.Value ShiftLeft(Dynarec.RegionBuilder b, Dynarec.Value value, int bits)
        => Binary(b, Dynarec.IrOp.ShiftLeft, value, b.Constant(Dynarec.DataType.I32, checked((uint)bits)));

    internal static Result Shift(Dynarec.RegionBuilder b, int operation, Dynarec.Value value,
        Dynarec.Value flags, int acquiredCount, bool word)
    {
        int count = acquiredCount & Cpu80186Constants.ShiftCountMask;
        if (count == 0) return new(value, flags);
        int bits = word ? Cpu80186CompilationConstants.WordBits : Cpu80186CompilationConstants.ByteBits;
        uint mask = word ? Cpu80186CompilationConstants.WordMask : Cpu80186CompilationConstants.ByteMask;
        uint sign = word ? Cpu80186CompilationConstants.WordSign : Cpu80186CompilationConstants.ByteSign;
        Dynarec.Value original = value;
        Dynarec.Value result;
        Dynarec.Value carry;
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
                Dynarec.Value ring = Or(b, value, ShiftLeft(b, Has(b, flags, Cpu80186Constants.Carry), bits));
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
                result = count >= bits ? b.Constant(Dynarec.DataType.I32, 0u) : And(b, ShiftLeft(b, value, count), mask);
                carry = count > bits ? b.Constant(Dynarec.DataType.I32, 0u) : And(b, ShiftRight(b, value, bits - count), 1);
                break;
            case 5:
                result = count >= bits ? b.Constant(Dynarec.DataType.I32, 0u) : ShiftRight(b, value, count);
                carry = count > bits ? b.Constant(Dynarec.DataType.I32, 0u) : And(b, ShiftRight(b, value, count - 1), 1);
                break;
            case 7:
            {
                Dynarec.Value extended = Binary(b, Dynarec.IrOp.ShiftArithmetic,
                    ShiftLeft(b, value, Cpu80186CompilationConstants.StateBits - bits), b.Constant(Dynarec.DataType.I32, checked((uint)(Cpu80186CompilationConstants.StateBits - bits))));
                result = And(b, Binary(b, Dynarec.IrOp.ShiftArithmetic, extended, b.Constant(Dynarec.DataType.I32, checked((uint)count))), mask);
                carry = count >= bits
                    ? NonZero(b, And(b, value, sign))
                    : And(b, ShiftRight(b, value, count - 1), 1);
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(operation));
        }
        flags = Flag(b, flags, Cpu80186Constants.Carry, carry);
        if (operation >= 4) flags = SetResult(b, result, flags, word).Flags;
        if (count == 1)
        {
            Dynarec.Value high = NonZero(b, And(b, result, sign));
            Dynarec.Value overflow = operation switch
            {
                0 or 2 or 4 or 6 => Xor(b, high, carry),
                1 or 3 => Xor(b, high, NonZero(b, And(b, result, sign >> 1))),
                5 => NonZero(b, And(b, original, sign)),
                _ => b.Constant(Dynarec.DataType.I32, 0u)
            };
            flags = Flag(b, flags, Cpu80186Constants.Overflow, overflow);
        }
        return new(result, flags);
    }
}
