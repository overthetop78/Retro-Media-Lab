namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private static readonly byte[] PixelPriorityTable = CreatePixelPriorityTable();
    private static byte[] CreatePixelPriorityTable()
    {
        var table = new byte[PixelPriorityTableSize];
        for (int i = 0; i < PackedPixelValues; i++)
        {
            for (int j = 0; j < PackedPixelValues; j++)
            {
                int index = (i << PreviousPixelTableShift) | j;
                int il = i & PixelMask;
                int ih = i & HighPixelMask;
                int jl = j & PixelMask;
                int jh = j & HighPixelMask;
                table[index] = (byte)j;
                table[PriorityUnderwriteOffset | index] = (byte)((il != 0 ? il : jl) | (ih != 0 ? ih : jh));
                table[PriorityOverwriteOffset | index] = (byte)((jl != 0 ? jl : il) | (jh != 0 ? jh : ih));
                table[PriorityKeepOffset | index] = (byte)i;
            }
        }

        return table;
    }
}
