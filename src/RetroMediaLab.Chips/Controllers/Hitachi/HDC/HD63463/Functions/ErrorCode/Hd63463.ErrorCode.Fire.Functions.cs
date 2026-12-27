using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Hd63463ErrorCodeConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions;

/// <summary>Polynômes série du HD63463 ; aucun syndrome n'est déduit d'un indicateur d'intégrité.</summary>
internal static partial class Hd63463ErrorCodeFunctions
{
    public static uint Fire(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> data) =>
        AppendFire(AppendFire(0, prefix), data);

    private static readonly uint[] FireTable = BuildFireTable();

    private static uint[] BuildFireTable()
    {
        var table = new uint[Hd63463ErrorCodeConstants.ByteTableSize];

        for (var index = 0; index < table.Length; index++)
        {
            var state = (uint)index << Hd63463ErrorCodeConstants.FireByteShift;

            for (var bit = 0; bit < Hd63463Constants.ByteBits; bit++)
            {
                state = (state << 1) ^
                    ((state & Hd63463ErrorCodeConstants.FireHighBit) != 0
                        ? Hd63463ErrorCodeConstants.FirePolynomial
                        : 0u);
            }

            table[index] = state;
        }

        return table;
    }

    private static uint AppendFire(
        uint state,
        ReadOnlySpan<byte> data)
    {
        var table = FireTable;

        foreach (var value in data)
        {
            var index = (byte)(
                (state >> Hd63463ErrorCodeConstants.FireByteShift) ^ value);

            state = (state << Hd63463Constants.ByteBits) ^ table[index];
        }

        return state;
    }
}
