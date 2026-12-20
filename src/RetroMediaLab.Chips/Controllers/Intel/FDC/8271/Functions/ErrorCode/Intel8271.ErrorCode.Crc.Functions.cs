using System.Runtime.CompilerServices;
using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private static readonly ushort[] CrcTable = CreateCrcTable();

    private static ushort[] CreateCrcTable()
    {
        var table = new ushort[256];
        for (int i = 0; i < table.Length; i++)
        {
            int crc = i << 8;
            for (int bit = 0; bit < 8; bit++)
                crc = ((crc << 1) ^ ((crc & 0x8000) != 0 ? Intel8271Constants.CrcPolynomial : 0)) & Intel8271Constants.CrcInitial;
            table[i] = (ushort)crc;
        }
        return table;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CrcByte(int crc, byte value) =>
        ((crc << 8) & Intel8271Constants.CrcInitial) ^ CrcTable[((crc >> 8) ^ value) & 0xff];
}
