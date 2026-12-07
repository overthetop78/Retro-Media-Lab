using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions;

/// <summary>Polynômes série du HD63463 ; aucun syndrome n'est déduit d'un indicateur d'intégrité.</summary>
public static partial class Hd63463ErrorCodeFunctions
{
    public static uint Fire(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> data) =>
        AppendFire(AppendFire(0, prefix), data);

    private static readonly uint[] FireTable = BuildFireTable();

    private static uint[] BuildFireTable()
    {
        var table = new uint[256];

        for (var index = 0; index < table.Length; index++)
        {
            var state = (uint)index << E.FireByteShift;

            for (var bit = 0; bit < C.ByteBits; bit++)
            {
                state = (state << 1) ^
                    ((state & E.FireHighBit) != 0
                        ? E.FirePolynomial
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
                (state >> E.FireByteShift) ^ value);

            state = (state << C.ByteBits) ^ table[index];
        }

        return state;
    }
}
