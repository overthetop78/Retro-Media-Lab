using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Constants;
using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Tables;

namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Services;

public sealed partial class M58710S
{
    private void Arithmetic(int operation, byte value)
    {
        var before = _a;
        var carry = _flags & M58710SConstants.Carry;
        int result;
        switch (operation)
        {
            case 0: case 1:
                result = before + value + (operation == 1 ? carry : 0);
                _a = (byte)result;
                _flags = (byte)(M58710STables.Flags[_a] | ((result >> 8) & M58710SConstants.Carry)
                    | ((before ^ value ^ result) & M58710SConstants.AuxiliaryCarry));
                break;
            case 2: case 3: case 7:
                result = before - value - (operation == 3 ? carry : 0);
                _flags = (byte)(M58710STables.Flags[(byte)result] | ((result >> 8) & M58710SConstants.Carry)
                    | (~(before ^ value ^ result) & M58710SConstants.AuxiliaryCarry));
                if (operation != 7) _a = (byte)result;
                break;
            case 4:
                _a &= value;
                _flags = (byte)(M58710STables.Flags[_a] | (((before | value) << 1) & M58710SConstants.AuxiliaryCarry));
                break;
            case 5: _a ^= value; _flags = M58710STables.Flags[_a]; break;
            case 6: _a |= value; _flags = M58710STables.Flags[_a]; break;
        }
    }
    private byte Increment(byte value, bool decrement)
    {
        var auxiliary = decrement ? (value & 15) != 0 : (value & 15) == 15;
        var result = (byte)(value + (decrement ? -1 : 1));
        _flags = (byte)((_flags & M58710SConstants.Carry) | M58710STables.Flags[result]
            | (auxiliary ? M58710SConstants.AuxiliaryCarry : 0));
        return result;
    }
    private void DecimalAdjust()
    {
        var before = _a;
        var correction = (before & 15) > 9 || (_flags & M58710SConstants.AuxiliaryCarry) != 0 ? 6 : 0;
        var carry = before > 0x99 || (_flags & M58710SConstants.Carry) != 0;
        if (carry) correction += 0x60;
        _a = (byte)(before + correction);
        _flags = (byte)(M58710STables.Flags[_a] | (carry ? M58710SConstants.Carry : 0)
            | ((before ^ _a ^ correction) & M58710SConstants.AuxiliaryCarry));
    }
}
