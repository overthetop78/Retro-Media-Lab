namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private static readonly byte[] StampPixelTable = CreateStampPixelTable();
    private static byte[] CreateStampPixelTable()
    {
        var table = new byte[StampPixelTableSize];
        for (int i = 0; i < table.Length; i++)
        {
            int row = (i >> 6) & 7;
            int col = (i >> 3) & 7;
            if ((i & 4) != 0)
                col ^= 7;
            if ((i & 2) != 0)
            {
                col ^= 7;
                row ^= 7;
            }

            if ((i & 1) != 0)
                (col, row) = (row ^ 7, col);
            table[i] = (byte)(col + row * 8);
        }

        return table;
    }
}
