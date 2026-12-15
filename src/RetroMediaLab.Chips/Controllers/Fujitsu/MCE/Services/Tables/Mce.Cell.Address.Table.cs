namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private static readonly ushort[] CellAddressTable = CreateCellAddressTable();
    private static ushort[] CreateCellAddressTable()
    {
        var table = new ushort[CellAddressTableSize];
        for (int i = 0; i < table.Length; i++)
        {
            int offset = (i & 7) << 8;
            if (i < CellFirstBoundary)
            {
                offset |= ((i >> 8) & 63) << 2;
                offset |= ((i >> 3) & 31) << 11;
            }
            else if (i < CellSecondBoundary)
            {
                offset |= ((i >> 7) & 63) << 2;
                offset |= ((i >> 3) & 15) << 11;
            }
            else if (i < CellThirdBoundary)
            {
                offset |= ((i >> 6) & 63) << 2;
                offset |= ((i >> 3) & 7) << 11;
                offset |= CellThirdBase;
            }
            else
            {
                offset |= ((i >> 5) & 63) << 2;
                offset |= ((i >> 3) & 3) << 11;
                offset |= i < CellFourthBoundary ? CellFourthBase : CellFifthBase;
            }

            table[i] = (ushort)offset;
        }

        return table;
    }
}
