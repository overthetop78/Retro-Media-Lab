using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private uint ShiftImmediate(uint operand, int type, int shift, bool carryIn, out bool carry)
    {
        if (shift == 0)
        {
            switch (type)
            {
                case 0:
                    carry = carryIn;
                    return operand;
                case 1:
                    carry = (int)operand < 0;
                    return 0;
                case 2:
                    carry = (int)operand < 0;
                    return carry ? uint.MaxValue : 0;
                default:
                    carry = (operand & 1) != 0;
                    return (operand >> 1) | (carryIn ? CompilationConstants.Negative : 0u);
            }
        }

        carry = ((operand >> (type == 0 ? 32 - shift : shift - 1)) & 1) != 0;
        return type switch
        {
            0 => operand << shift,
            1 => operand >> shift,
            2 => (uint)((int)operand >> shift),
            _ => BitOperations.RotateRight(operand, shift)
        };
    }

    private uint ShiftRegister(uint operand, int type, int shift, bool carryIn, out bool carry)
    {
        if (shift == 0)
        {
            carry = carryIn;
            return operand;
        }

        if (shift < 32)
            return ShiftImmediate(operand, type, shift, carryIn, out carry);

        switch (type)
        {
            case 0:
                carry = shift == 32 && (operand & 1) != 0;
                return 0;
            case 1:
                carry = shift == 32 && (int)operand < 0;
                return 0;
            case 2:
                carry = (int)operand < 0;
                return carry ? uint.MaxValue : 0;
            default:
                uint rotated = BitOperations.RotateRight(operand, shift);
                carry = (int)rotated < 0;
                return rotated;
        }
    }
}
