using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private static uint Shift(uint value, ArmShiftType type, int amount, bool immediate, ref bool carry)
    {
        if (amount == 0)
        {
            if (!immediate || type == ArmShiftType.LogicalLeft) return value;
            if (type == ArmShiftType.RotateRight)
            {
                var result = (value >> 1) | (carry ? C.Negative : 0);
                carry = (value & 1) != 0;
                return result;
            }
            amount = C.WordBits;
        }
        switch (type)
        {
            case ArmShiftType.LogicalLeft:
                carry = amount <= C.WordBits && ((value >> (C.WordBits - amount)) & 1) != 0;
                return amount >= C.WordBits ? 0 : value << amount;
            case ArmShiftType.LogicalRight:
                carry = amount <= C.WordBits && ((value >> (amount - 1)) & 1) != 0;
                return amount >= C.WordBits ? 0 : value >> amount;
            case ArmShiftType.ArithmeticRight:
                if (amount >= C.WordBits)
                {
                    carry = (value & C.Negative) != 0;
                    return carry ? uint.MaxValue : 0;
                }
                carry = ((value >> (amount - 1)) & 1) != 0;
                return (uint)((int)value >> amount);
            default:
                var rotated = BitOperations.RotateRight(value, amount);
                carry = (rotated & C.Negative) != 0;
                return rotated;
        }
    }

    private static uint AddWithCarry(uint left, uint right, bool carryIn, out bool carry, out bool overflow)
    {
        var sum = (ulong)left + right + (carryIn ? 1UL : 0UL);
        var result = (uint)sum;
        carry = sum > uint.MaxValue;
        overflow = (~(left ^ right) & (left ^ result) & C.Negative) != 0;
        return result;
    }
}
