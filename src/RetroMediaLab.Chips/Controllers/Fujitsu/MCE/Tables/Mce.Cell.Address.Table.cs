namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private static readonly ushort[] CellAddressTable = CreateCellAddressTable();
    private static ushort[] CreateCellAddressTable()
    {
        var table = new ushort[CellAddressTableSize];
        for (int i = 0; i < table.Length; i++)
        {
            int offset = (i & CellColumnMask) << CellColumnAddressShift;
            if (i < CellFirstBoundary)
            {
                offset |= ((i >> CellLayout0ColumnIndexShift) & CellTileColumnMask) << CellTileColumnAddressShift;
                offset |= ((i >> CellTileRowIndexShift) & CellLayout0RowMask) << CellTileRowAddressShift;
            }
            else if (i < CellSecondBoundary)
            {
                offset |= ((i >> CellLayout1ColumnIndexShift) & CellTileColumnMask) << CellTileColumnAddressShift;
                offset |= ((i >> CellTileRowIndexShift) & CellLayout1RowMask) << CellTileRowAddressShift;
            }
            else if (i < CellThirdBoundary)
            {
                offset |= ((i >> CellLayout2ColumnIndexShift) & CellTileColumnMask) << CellTileColumnAddressShift;
                offset |= ((i >> CellTileRowIndexShift) & CellLayout2RowMask) << CellTileRowAddressShift;
                offset |= CellThirdBase;
            }
            else
            {
                offset |= ((i >> CellLayout3ColumnIndexShift) & CellTileColumnMask) << CellTileColumnAddressShift;
                offset |= ((i >> CellTileRowIndexShift) & CellLayout3RowMask) << CellTileRowAddressShift;
                offset |= i < CellFourthBoundary ? CellFourthBase : CellFifthBase;
            }

            table[i] = (ushort)offset;
        }

        return table;
    }
}
