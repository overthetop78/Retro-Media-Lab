using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions;

public static partial class Hd63463ErrorCodeFunctions
{
    private static readonly ushort[] CcittTable =
        BuildCrcTable(E.CcittPolynomial);

    private static readonly ushort[] AlternateTable =
        BuildCrcTable(E.AlternateCrcPolynomial);

    private static ushort[] BuildCrcTable(ushort polynomial)
    {
        var table = new ushort[256];

        for (var index = 0; index < table.Length; index++)
        {
            var state = (ushort)(index << C.ByteBits);

            for (var bit = 0; bit < C.ByteBits; bit++)
            {
                state = unchecked((ushort)(
                    (state << 1) ^
                    ((state & E.CrcHighBit) != 0
                        ? polynomial
                        : 0)));
            }

            table[index] = state;
        }

        return table;
    }

    public static ushort Crc(
        ReadOnlySpan<byte> prefix,
        ReadOnlySpan<byte> data,
        ushort polynomial,
        ushort initial)
    {
        var table = polynomial switch
        {
            E.CcittPolynomial => CcittTable,
            E.AlternateCrcPolynomial => AlternateTable,
            _ => null
        };

        if (table is null)
        {
            return AppendCrc(
                AppendCrc(initial, prefix, polynomial),
                data, polynomial);
        }

        return AppendCrc(
            AppendCrc(initial, prefix, table),
            data, table);
    }

    private static ushort AppendCrc(
        ushort state,
        ReadOnlySpan<byte> data,
        ushort[] table)
    {
        foreach (var value in data)
        {
            var index = (byte)(
                (state >> C.ByteBits) ^ value);

            state = unchecked((ushort)(
                (state << C.ByteBits) ^ table[index]));
        }

        return state;
    }

    private static ushort AppendCrc(ushort state, ReadOnlySpan<byte> data, ushort polynomial)
    {
        foreach (var value in data)
        {
            state ^= (ushort)(value << C.ByteBits);
            for (var bit = 0; bit < C.ByteBits; bit++)
                state = unchecked((ushort)((state << 1) ^ ((state & E.CrcHighBit) != 0 ? polynomial : 0)));
        }
        return state;
    }
}
