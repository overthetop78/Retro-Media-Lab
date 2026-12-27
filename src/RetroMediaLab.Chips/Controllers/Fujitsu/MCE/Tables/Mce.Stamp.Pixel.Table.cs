namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private static readonly byte[] StampPixelTable = CreateStampPixelTable();
    private static byte[] CreateStampPixelTable()
    {
        var table = new byte[StampPixelTableSize];
        for (int i = 0; i < table.Length; i++)
        {
            int row = (i >> StampPixelRowIndexShift) & StampPixelCoordinateMask;
            int col = (i >> StampPixelColumnIndexShift) & StampPixelCoordinateMask;
            if ((i & StampHorizontalFlipBit) != 0)
                col ^= StampPixelCoordinateMask;
            if ((i & StampHalfTurnBit) != 0)
            {
                col ^= StampPixelCoordinateMask;
                row ^= StampPixelCoordinateMask;
            }

            if ((i & StampQuarterTurnBit) != 0)
                (col, row) = (row ^ StampPixelCoordinateMask, col);
            table[i] = (byte)(col + row * StampCellPixelSide);
        }

        return table;
    }
}
