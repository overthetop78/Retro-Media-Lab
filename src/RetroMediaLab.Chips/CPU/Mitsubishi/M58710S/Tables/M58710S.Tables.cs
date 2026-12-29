using System.Numerics;
using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Constants;

namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Tables;

internal static class M58710STables
{
    internal static readonly byte[] Flags = CreateFlags();
    internal static readonly byte[] Cycles = CreateCycles();
    private static byte[] CreateFlags()
    {
        var result = new byte[256];
        for (var value = 0; value < result.Length; value++)
            result[value] = (byte)(M58710SConstants.Reserved | (value & M58710SConstants.Sign)
                | (value == 0 ? M58710SConstants.Zero : 0)
                | ((BitOperations.PopCount((uint)value) & 1) == 0 ? M58710SConstants.Parity : 0));
        return result;
    }
    private static byte[] CreateCycles()
    {
        var result = new byte[256]; Array.Fill(result, (byte)4);
        for (var op = 0x40; op < 0x80; op++) result[op] = (byte)(((op & 7) == 6 || (op >> 3 & 7) == 6) ? 7 : 5);
        for (var op = 0x80; op < 0xc0; op++) result[op] = (byte)((op & 7) == 6 ? 7 : 4);
        for (var register = 0; register < 8; register++)
        {
            result[register * 8 + 4] = result[register * 8 + 5] = (byte)(register == 6 ? 10 : 5);
            result[register * 8 + 6] = (byte)(register == 6 ? 10 : 7);
            result[0xc0 + register * 8] = 5; result[0xc2 + register * 8] = 10;
            result[0xc4 + register * 8] = 11; result[0xc6 + register * 8] = 7; result[0xc7 + register * 8] = 11;
        }
        for (var pair = 0; pair < 4; pair++)
        {
            result[pair * 16 + 1] = 10; result[pair * 16 + 3] = result[pair * 16 + 11] = 5;
            result[pair * 16 + 9] = 10; result[0xc1 + pair * 16] = 10; result[0xc5 + pair * 16] = 11;
        }
        result[0x02] = result[0x12] = result[0x0a] = result[0x1a] = 7;
        result[0x22] = result[0x2a] = 16; result[0x32] = result[0x3a] = 13;
        result[0x76] = 7; result[0xc3] = result[0xcb] = result[0xc9] = result[0xd9] = 10;
        result[0xcd] = result[0xdd] = result[0xed] = result[0xfd] = 17;
        result[0xd3] = result[0xdb] = 10; result[0xe3] = 18;
        result[0xe9] = result[0xeb] = result[0xf9] = 5;
        return result;
    }
}
