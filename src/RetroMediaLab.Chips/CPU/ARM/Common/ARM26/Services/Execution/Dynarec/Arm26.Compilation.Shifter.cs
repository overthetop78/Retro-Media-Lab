using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

internal static partial class Arm26Compilation
{
    internal readonly record struct ShiftResult(Dynarec.Value Result, Dynarec.Value Carry);

    private static Dynarec.Value Bit(Dynarec.RegionBuilder builder, Dynarec.Value value, uint bit)
        => Binary(builder, Dynarec.IrOp.And,
            Binary(builder, Dynarec.IrOp.ShiftRight, value, Constant(builder, bit)), Constant(builder, 1u));

    internal static ShiftResult ShiftImmediate(Dynarec.RegionBuilder builder, Dynarec.Value value,
        ArmShiftType type, int amount, Dynarec.Value carryIn, bool flags)
    {
        if ((uint)amount >= Arm26Constants.WordBits)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount == 0)
        {
            if (type == ArmShiftType.LogicalLeft)
                return new(value, flags ? carryIn : Dynarec.Value.None);
            if (type == ArmShiftType.RotateRight)
            {
                Dynarec.Value high = Select(builder, carryIn, Constant(builder, Arm26Constants.Negative), Constant(builder, 0u));
                Dynarec.Value low = Binary(builder, Dynarec.IrOp.ShiftRight, value, Constant(builder, 1u));
                return new(Binary(builder, Dynarec.IrOp.Or, high, low),
                    flags ? Bit(builder, value, 0) : Dynarec.Value.None);
            }
            amount = Arm26Constants.WordBits;
        }
        Dynarec.Value result;
        Dynarec.Value carry = Dynarec.Value.None;
        switch (type)
        {
            case ArmShiftType.LogicalLeft:
                result = Binary(builder, Dynarec.IrOp.ShiftLeft, value, Constant(builder, (uint)amount));
                if (flags) carry = Bit(builder, value, checked((uint)(Arm26Constants.WordBits - amount)));
                break;
            case ArmShiftType.LogicalRight:
                result = amount == Arm26Constants.WordBits ? Constant(builder, 0u)
                    : Binary(builder, Dynarec.IrOp.ShiftRight, value, Constant(builder, (uint)amount));
                if (flags) carry = Bit(builder, value, checked((uint)(amount - 1)));
                break;
            case ArmShiftType.ArithmeticRight:
                result = Binary(builder, Dynarec.IrOp.ShiftArithmetic, value,
                    Constant(builder, (uint)Math.Min(amount, Arm26Constants.WordBits - 1)));
                if (flags) carry = Bit(builder, value, checked((uint)(amount - 1)));
                break;
            case ArmShiftType.RotateRight:
                result = Binary(builder, Dynarec.IrOp.RotateRight, value, Constant(builder, (uint)amount));
                if (flags) carry = Bit(builder, result, Arm26Constants.WordBits - 1);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
        return new(result, carry);
    }

    internal static ShiftResult ShiftRegister(Dynarec.RegionBuilder builder, Dynarec.Value value,
        ArmShiftType type, Dynarec.Value registerAmount, Dynarec.Value carryIn, bool flags)
    {
        Dynarec.Value amount = Binary(builder, Dynarec.IrOp.And, registerAmount, Constant(builder, Arm26Constants.ByteMask));
        Dynarec.Value wordBits = Constant(builder, (uint)Arm26Constants.WordBits);
        Dynarec.Value small = Binary(builder, Dynarec.IrOp.LessUnsigned, amount, wordBits);
        Dynarec.Value result;
        Dynarec.Value carry = Dynarec.Value.None;
        switch (type)
        {
            case ArmShiftType.LogicalLeft:
                result = Select(builder, small,
                    Binary(builder, Dynarec.IrOp.ShiftLeft, value, amount), Constant(builder, 0u));
                if (flags)
                {
                    Dynarec.Value distance = Binary(builder, Dynarec.IrOp.Subtract, wordBits, amount);
                    carry = Binary(builder, Dynarec.IrOp.And,
                        Binary(builder, Dynarec.IrOp.ShiftRight, value, distance), Constant(builder, 1u));
                }
                break;
            case ArmShiftType.LogicalRight:
                result = Select(builder, small,
                    Binary(builder, Dynarec.IrOp.ShiftRight, value, amount), Constant(builder, 0u));
                if (flags)
                {
                    Dynarec.Value distance = Binary(builder, Dynarec.IrOp.Subtract, amount, Constant(builder, 1u));
                    carry = Binary(builder, Dynarec.IrOp.And,
                        Binary(builder, Dynarec.IrOp.ShiftRight, value, distance), Constant(builder, 1u));
                }
                break;
            case ArmShiftType.ArithmeticRight:
                Dynarec.Value sign = Binary(builder, Dynarec.IrOp.ShiftArithmetic, value,
                    Constant(builder, (uint)Arm26Constants.WordBits - 1));
                result = Select(builder, small,
                    Binary(builder, Dynarec.IrOp.ShiftArithmetic, value, amount), sign);
                if (flags)
                {
                    Dynarec.Value distance = Binary(builder, Dynarec.IrOp.Subtract, amount, Constant(builder, 1u));
                    Dynarec.Value shifted = Binary(builder, Dynarec.IrOp.And,
                        Binary(builder, Dynarec.IrOp.ShiftRight, value, distance), Constant(builder, 1u));
                    carry = Select(builder, small, shifted, Bit(builder, value, Arm26Constants.WordBits - 1));
                }
                break;
            case ArmShiftType.RotateRight:
                result = Binary(builder, Dynarec.IrOp.RotateRight, value, amount);
                if (flags) carry = Bit(builder, result, Arm26Constants.WordBits - 1);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
        if (flags)
        {
            if (type is ArmShiftType.LogicalLeft or ArmShiftType.LogicalRight)
            {
                Dynarec.Value inRange = Binary(builder, Dynarec.IrOp.Or, small,
                    Binary(builder, Dynarec.IrOp.Equal, amount, wordBits));
                carry = Select(builder, inRange, carry, Constant(builder, 0u));
            }
            Dynarec.Value zero = Binary(builder, Dynarec.IrOp.Equal, amount, Constant(builder, 0u));
            carry = Select(builder, zero, carryIn, carry);
        }
        return new(result, carry);
    }
}
