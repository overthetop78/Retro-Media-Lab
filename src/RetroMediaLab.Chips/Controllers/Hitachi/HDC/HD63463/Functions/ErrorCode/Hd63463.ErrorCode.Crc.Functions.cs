using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Hd63463ErrorCodeConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions;

internal static partial class Hd63463ErrorCodeFunctions
{
    private static readonly ushort[] CcittTable =
        BuildCrcTable(Hd63463ErrorCodeConstants.CcittPolynomial);

    private static readonly ushort[] AlternateTable =
        BuildCrcTable(Hd63463ErrorCodeConstants.AlternateCrcPolynomial);

    private static ushort[] BuildCrcTable(ushort polynomial)
    {
        var table = new ushort[Hd63463ErrorCodeConstants.ByteTableSize];

        for (var index = 0; index < table.Length; index++)
        {
            var state = (ushort)(index << Hd63463Constants.ByteBits);

            for (var bit = 0; bit < Hd63463Constants.ByteBits; bit++)
            {
                state = unchecked((ushort)(
                    (state << 1) ^
                    ((state & Hd63463ErrorCodeConstants.CrcHighBit) != 0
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
            Hd63463ErrorCodeConstants.CcittPolynomial => CcittTable,
            Hd63463ErrorCodeConstants.AlternateCrcPolynomial => AlternateTable,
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
                (state >> Hd63463Constants.ByteBits) ^ value);

            state = unchecked((ushort)(
                (state << Hd63463Constants.ByteBits) ^ table[index]));
        }

        return state;
    }

    private static ushort AppendCrc(ushort state, ReadOnlySpan<byte> data, ushort polynomial)
    {
        foreach (var value in data)
        {
            state ^= (ushort)(value << Hd63463Constants.ByteBits);
            for (var bit = 0; bit < Hd63463Constants.ByteBits; bit++)
                state = unchecked((ushort)((state << 1) ^ ((state & Hd63463ErrorCodeConstants.CrcHighBit) != 0 ? polynomial : 0)));
        }
        return state;
    }
}
