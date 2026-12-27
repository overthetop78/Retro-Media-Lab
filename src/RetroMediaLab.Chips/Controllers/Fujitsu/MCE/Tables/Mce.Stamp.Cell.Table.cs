namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private static readonly byte[] StampCellTable = CreateStampCellTable();
    private static byte[] CreateStampCellTable()
    {
        var table = new byte[StampCellTableSize];
        for (int i = 0; i < table.Length; i++)
        {
            int mask = (i & StampLargeCellLayoutBit) != 0 ? StampLargeCellCoordinateMask : StampSmallCellCoordinateMask;
            int row = (i >> StampCellRowIndexShift) & mask;
            int col = (i >> StampCellColumnIndexShift) & mask;
            if ((i & StampHorizontalFlipBit) != 0)
                col ^= mask;
            if ((i & StampHalfTurnBit) != 0)
            {
                col ^= mask;
                row ^= mask;
            }

            if ((i & StampQuarterTurnBit) != 0)
                (col, row) = (row ^ mask, col);
            table[i] = (byte)(row + col * (mask + 1));
        }

        return table;
    }
}
