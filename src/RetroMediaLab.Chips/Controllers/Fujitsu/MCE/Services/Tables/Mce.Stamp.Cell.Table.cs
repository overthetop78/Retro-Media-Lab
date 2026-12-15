namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private static readonly byte[] StampCellTable = CreateStampCellTable();
    private static byte[] CreateStampCellTable()
    {
        var table = new byte[StampCellTableSize];
        for (int i = 0; i < table.Length; i++)
        {
            int mask = (i & 8) != 0 ? 3 : 1;
            int row = (i >> 6) & mask;
            int col = (i >> 4) & mask;
            if ((i & 4) != 0)
                col ^= mask;
            if ((i & 2) != 0)
            {
                col ^= mask;
                row ^= mask;
            }

            if ((i & 1) != 0)
                (col, row) = (row ^ mask, col);
            table[i] = (byte)(row + col * (mask + 1));
        }

        return table;
    }
}
