using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private static readonly ushort[] FmInterleaveTable =
        CreateFmInterleaveTable();

    private static ushort[] CreateFmInterleaveTable()
    {
        var table = new ushort[256];

        for (int i = 0; i < table.Length; i++)
        {
            uint value = (uint)i;

            value = (value | (value << 4)) & 0x0F0F;
            value = (value | (value << 2)) & 0x3333;
            value = (value | (value << 1)) & 0x5555;

            table[i] = (ushort)value;
        }

        return table;
    }

    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions
            .AggressiveInlining)]
    private static ushort EncodeFmWord(
        byte value, byte clocks)
    {
        return (ushort)(
            FmInterleaveTable[value] |
            (FmInterleaveTable[clocks] << 1));
    }
}
