using RetroMediaLab.Chips.Common.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

internal static partial class Arm26Ir
{
    internal readonly record struct ShiftResult(Jit.Value Result, Jit.Value Carry);

    private static Jit.Value Bit(Jit.Builder builder, Jit.Value value, uint bit)
        => Binary(builder, Jit.IrOp.And,
            Binary(builder, Jit.IrOp.ShiftRight, value, builder.Constant(bit)), builder.Constant(1u));

    internal static ShiftResult ShiftImmediate(Jit.Builder builder, Jit.Value value,
        ArmShiftType type, int amount, Jit.Value carryIn, bool flags)
    {
        if ((uint)amount >= C.WordBits)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount == 0)
        {
            if (type == ArmShiftType.LogicalLeft)
                return new(value, flags ? carryIn : Jit.Value.None);
            if (type == ArmShiftType.RotateRight)
            {
                Jit.Value high = builder.Choose(carryIn, builder.Constant(C.Negative), builder.Constant(0u));
                Jit.Value low = Binary(builder, Jit.IrOp.ShiftRight, value, builder.Constant(1u));
                return new(Binary(builder, Jit.IrOp.Or, high, low),
                    flags ? Bit(builder, value, 0) : Jit.Value.None);
            }
            amount = C.WordBits;
        }
        Jit.Value result;
        Jit.Value carry = Jit.Value.None;
        switch (type)
        {
            case ArmShiftType.LogicalLeft:
                result = Binary(builder, Jit.IrOp.ShiftLeft, value, builder.Constant((uint)amount));
                if (flags) carry = Bit(builder, value, checked((uint)(C.WordBits - amount)));
                break;
            case ArmShiftType.LogicalRight:
                result = amount == C.WordBits ? builder.Constant(0u)
                    : Binary(builder, Jit.IrOp.ShiftRight, value, builder.Constant((uint)amount));
                if (flags) carry = Bit(builder, value, checked((uint)(amount - 1)));
                break;
            case ArmShiftType.ArithmeticRight:
                result = Binary(builder, Jit.IrOp.ShiftArithmetic, value,
                    builder.Constant((uint)Math.Min(amount, C.WordBits - 1)));
                if (flags) carry = Bit(builder, value, checked((uint)(amount - 1)));
                break;
            case ArmShiftType.RotateRight:
                result = Binary(builder, Jit.IrOp.RotateRight, value, builder.Constant((uint)amount));
                if (flags) carry = Bit(builder, result, C.WordBits - 1);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
        return new(result, carry);
    }

    internal static ShiftResult ShiftRegister(Jit.Builder builder, Jit.Value value,
        ArmShiftType type, Jit.Value registerAmount, Jit.Value carryIn, bool flags)
    {
        Jit.Value amount = Binary(builder, Jit.IrOp.And, registerAmount, builder.Constant(C.ByteMask));
        Jit.Value wordBits = builder.Constant((uint)C.WordBits);
        Jit.Value small = Binary(builder, Jit.IrOp.LessUnsigned, amount, wordBits);
        Jit.Value result;
        Jit.Value carry = Jit.Value.None;
        switch (type)
        {
            case ArmShiftType.LogicalLeft:
                result = builder.Choose(small,
                    Binary(builder, Jit.IrOp.ShiftLeft, value, amount), builder.Constant(0u));
                if (flags)
                {
                    Jit.Value distance = Binary(builder, Jit.IrOp.Subtract, wordBits, amount);
                    carry = Binary(builder, Jit.IrOp.And,
                        Binary(builder, Jit.IrOp.ShiftRight, value, distance), builder.Constant(1u));
                }
                break;
            case ArmShiftType.LogicalRight:
                result = builder.Choose(small,
                    Binary(builder, Jit.IrOp.ShiftRight, value, amount), builder.Constant(0u));
                if (flags)
                {
                    Jit.Value distance = Binary(builder, Jit.IrOp.Subtract, amount, builder.Constant(1u));
                    carry = Binary(builder, Jit.IrOp.And,
                        Binary(builder, Jit.IrOp.ShiftRight, value, distance), builder.Constant(1u));
                }
                break;
            case ArmShiftType.ArithmeticRight:
                Jit.Value sign = Binary(builder, Jit.IrOp.ShiftArithmetic, value,
                    builder.Constant((uint)C.WordBits - 1));
                result = builder.Choose(small,
                    Binary(builder, Jit.IrOp.ShiftArithmetic, value, amount), sign);
                if (flags)
                {
                    Jit.Value distance = Binary(builder, Jit.IrOp.Subtract, amount, builder.Constant(1u));
                    Jit.Value shifted = Binary(builder, Jit.IrOp.And,
                        Binary(builder, Jit.IrOp.ShiftRight, value, distance), builder.Constant(1u));
                    carry = builder.Choose(small, shifted, Bit(builder, value, C.WordBits - 1));
                }
                break;
            case ArmShiftType.RotateRight:
                result = Binary(builder, Jit.IrOp.RotateRight, value, amount);
                if (flags) carry = Bit(builder, result, C.WordBits - 1);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
        if (flags)
        {
            if (type is ArmShiftType.LogicalLeft or ArmShiftType.LogicalRight)
            {
                Jit.Value inRange = Binary(builder, Jit.IrOp.Or, small,
                    Binary(builder, Jit.IrOp.Equal, amount, wordBits));
                carry = builder.Choose(inRange, carry, builder.Constant(0u));
            }
            Jit.Value zero = Binary(builder, Jit.IrOp.Equal, amount, builder.Constant(0u));
            carry = builder.Choose(zero, carryIn, carry);
        }
        return new(result, carry);
    }
}
