using Z80ArithmeticConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Constants.Z80ArithmeticConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services;

internal static class Z80FlagTables
{
    internal static readonly byte[] SZ = GC.AllocateArray<byte>(Z80ArithmeticConstants.ByteValueCount, pinned: true), SZ_BIT = GC.AllocateArray<byte>(Z80ArithmeticConstants.ByteValueCount, pinned: true), SZP = GC.AllocateArray<byte>(Z80ArithmeticConstants.ByteValueCount, pinned: true), SZHV_inc = GC.AllocateArray<byte>(Z80ArithmeticConstants.ByteValueCount, pinned: true), SZHV_dec = GC.AllocateArray<byte>(Z80ArithmeticConstants.ByteValueCount, pinned: true);
    internal static readonly byte[] SZHVC_add = GC.AllocateArray<byte>(2 * Z80ArithmeticConstants.ByteValueCount * Z80ArithmeticConstants.ByteValueCount, pinned: true), SZHVC_sub = GC.AllocateArray<byte>(2 * Z80ArithmeticConstants.ByteValueCount * Z80ArithmeticConstants.ByteValueCount, pinned: true);
    static Z80FlagTables()
    {
        for (int oldValue = 0; oldValue < Z80ArithmeticConstants.ByteValueCount; oldValue++)
            for (int newValue = 0; newValue < Z80ArithmeticConstants.ByteValueCount; newValue++)
            {
                int index = oldValue * Z80ArithmeticConstants.ByteValueCount + newValue;
                int basic = (newValue != 0 ? newValue & (int)Z80ArithmeticConstants.Sign : (int)Z80ArithmeticConstants.Zero) | (newValue & (int)Z80ArithmeticConstants.ResultBits);
                int value = newValue - oldValue;
                SZHVC_add[index] = (byte)(basic | ((newValue & 15) < (oldValue & 15) ? (int)Z80ArithmeticConstants.HalfCarry : 0)
                    | (newValue < oldValue ? (int)Z80ArithmeticConstants.Carry : 0) | (((value ^ oldValue ^ 0x80) & (value ^ newValue) & 0x80) != 0 ? (int)Z80ArithmeticConstants.ParityOverflow : 0));
                value = newValue - oldValue - 1;
                SZHVC_add[index + Z80ArithmeticConstants.CarryTableOffset] = (byte)(basic | ((newValue & 15) <= (oldValue & 15) ? (int)Z80ArithmeticConstants.HalfCarry : 0)
                    | (newValue <= oldValue ? (int)Z80ArithmeticConstants.Carry : 0) | (((value ^ oldValue ^ 0x80) & (value ^ newValue) & 0x80) != 0 ? (int)Z80ArithmeticConstants.ParityOverflow : 0));
                value = oldValue - newValue;
                SZHVC_sub[index] = (byte)((int)Z80ArithmeticConstants.Subtract | basic | ((newValue & 15) > (oldValue & 15) ? (int)Z80ArithmeticConstants.HalfCarry : 0)
                    | (newValue > oldValue ? (int)Z80ArithmeticConstants.Carry : 0) | (((value ^ oldValue) & (oldValue ^ newValue) & 0x80) != 0 ? (int)Z80ArithmeticConstants.ParityOverflow : 0));
                value = oldValue - newValue - 1;
                SZHVC_sub[index + Z80ArithmeticConstants.CarryTableOffset] = (byte)((int)Z80ArithmeticConstants.Subtract | basic | ((newValue & 15) >= (oldValue & 15) ? (int)Z80ArithmeticConstants.HalfCarry : 0)
                    | (newValue >= oldValue ? (int)Z80ArithmeticConstants.Carry : 0) | (((value ^ oldValue) & (oldValue ^ newValue) & 0x80) != 0 ? (int)Z80ArithmeticConstants.ParityOverflow : 0));
            }
        for (int i = 0; i < Z80ArithmeticConstants.ByteValueCount; i++)
        {
            int parity = System.Numerics.BitOperations.PopCount((uint)i) & 1;
            SZ[i] = (byte)((i != 0 ? i & (int)Z80ArithmeticConstants.Sign : (int)Z80ArithmeticConstants.Zero) | (i & (int)Z80ArithmeticConstants.ResultBits));
            SZ_BIT[i] = (byte)((i != 0 ? i & (int)Z80ArithmeticConstants.Sign : (int)Z80ArithmeticConstants.Zero | (int)Z80ArithmeticConstants.ParityOverflow) | (i & (int)Z80ArithmeticConstants.ResultBits));
            SZP[i] = (byte)(SZ[i] | (parity != 0 ? 0 : (int)Z80ArithmeticConstants.ParityOverflow));
            SZHV_inc[i] = (byte)(SZ[i] | (i == 0x80 ? (int)Z80ArithmeticConstants.ParityOverflow : 0) | ((i & 15) == 0 ? (int)Z80ArithmeticConstants.HalfCarry : 0));
            SZHV_dec[i] = (byte)(SZ[i] | (int)Z80ArithmeticConstants.Subtract | (i == 0x7f ? (int)Z80ArithmeticConstants.ParityOverflow : 0) | ((i & 15) == 15 ? (int)Z80ArithmeticConstants.HalfCarry : 0));
        }
    }
}
