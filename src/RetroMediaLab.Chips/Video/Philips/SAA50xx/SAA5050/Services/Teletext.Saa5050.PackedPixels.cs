using Saa5050Constants = RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Constants.Saa5050Constants;

namespace RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;

public sealed partial class TeletextSaa5050
{
    private static readonly byte[] ReversedBytes = CreateReversedBytes();

    internal static int ReverseSerialMask(int mask) =>
        ((ReversedBytes[mask & Saa5050Constants.ByteMask] << Saa5050Constants.ByteBits) | ReversedBytes[mask >> Saa5050Constants.ByteBits]) >> Saa5050Constants.ReversePaddingBits;

    /// <summary>Le bit de poids faible décrit le prochain point ; chaque point occupe un triplet RGB.</summary>
    internal static ulong PackSerialColours(int mask, int count, int foreground, int background)
    {
        ulong points = (uint)mask;
        points = (points | (points << Saa5050Constants.SpreadFirstShift)) & Saa5050Constants.SpreadFirstMask;
        points = (points | (points << Saa5050Constants.SpreadSecondShift)) & Saa5050Constants.SpreadSecondMask;
        points = (points | (points << Saa5050Constants.SpreadThirdShift)) & Saa5050Constants.SpreadThirdMask;
        points = (points | (points << Saa5050Constants.SpreadLastShift)) & Saa5050Constants.SpreadLastMask;
        var off = Saa5050Constants.RepeatedColour * (uint)background;
        var difference = Saa5050Constants.RepeatedColour * (uint)(foreground ^ background);
        return (off ^ (difference & (points * Saa5050Constants.ColourMask))) & ((1UL << (count * Saa5050Constants.ColourBits)) - 1);
    }

    private static byte[] CreateReversedBytes()
    {
        var values = new byte[Saa5050Constants.ByteMask + 1];
        for (var value = 0; value < values.Length; value++)
        {
            var reversed = 0;
            for (var bit = 0; bit < Saa5050Constants.ByteBits; bit++) reversed = (reversed << 1) | ((value >> bit) & 1);
            values[value] = (byte)reversed;
        }
        return values;
    }
}
