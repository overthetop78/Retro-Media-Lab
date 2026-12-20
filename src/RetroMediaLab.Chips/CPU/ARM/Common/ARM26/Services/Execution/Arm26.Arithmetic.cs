using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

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
                var result = (value >> 1) | (carry ? Arm26Constants.Negative : 0);
                carry = (value & 1) != 0;
                return result;
            }
            amount = Arm26Constants.WordBits;
        }
        switch (type)
        {
            case ArmShiftType.LogicalLeft:
                carry = amount <= Arm26Constants.WordBits && ((value >> (Arm26Constants.WordBits - amount)) & 1) != 0;
                return amount >= Arm26Constants.WordBits ? 0 : value << amount;
            case ArmShiftType.LogicalRight:
                carry = amount <= Arm26Constants.WordBits && ((value >> (amount - 1)) & 1) != 0;
                return amount >= Arm26Constants.WordBits ? 0 : value >> amount;
            case ArmShiftType.ArithmeticRight:
                if (amount >= Arm26Constants.WordBits)
                {
                    carry = (value & Arm26Constants.Negative) != 0;
                    return carry ? uint.MaxValue : 0;
                }
                carry = ((value >> (amount - 1)) & 1) != 0;
                return (uint)((int)value >> amount);
            default:
                var rotated = BitOperations.RotateRight(value, amount);
                carry = (rotated & Arm26Constants.Negative) != 0;
                return rotated;
        }
    }

    private static uint AddWithCarry(uint left, uint right, bool carryIn, out bool carry, out bool overflow)
    {
        var sum = (ulong)left + right + (carryIn ? 1UL : 0UL);
        var result = (uint)sum;
        carry = sum > uint.MaxValue;
        overflow = (~(left ^ right) & (left ^ result) & Arm26Constants.Negative) != 0;
        return result;
    }
}
