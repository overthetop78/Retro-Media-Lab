using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static uint CalculateEdc(ReadOnlySpan<byte> source)
    {
        uint result = 0;
        foreach (byte value in source)
            result = (result >> ByteBits) ^ EdcTables.Values[(result ^ value) & ByteBitMaskEdc];
        return result;
    }

    private static bool ValidateEdc(ReadOnlySpan<byte> sector, int start, int offset)
    {
        uint expected = BinaryPrimitives.ReadUInt32LittleEndian(sector.Slice(offset, EdcValueSize));
        return CalculateEdc(sector.Slice(start, offset - start)) == expected;
    }
}
