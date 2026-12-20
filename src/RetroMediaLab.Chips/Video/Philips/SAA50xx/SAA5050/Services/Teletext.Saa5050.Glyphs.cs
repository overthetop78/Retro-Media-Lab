using Saa5050Constants = RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Constants.Saa5050Constants;

namespace RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;

public sealed partial class TeletextSaa5050
{
    private int Glyph(int data, int row, int raster)
    {
        if (data < Saa5050Constants.FirstCharacter || data >= Saa5050Constants.FirstCharacter + Saa5050Constants.CharacterCount || (uint)row >= Saa5050Constants.CharacterRows) return 0;
        return _glyphs[((data - Saa5050Constants.FirstCharacter) * Saa5050Constants.CharacterRows + row) * Saa5050Constants.RasterParities + (raster & 1)];
    }

    private int BuildGlyph(int data, int row, int raster)
    {
        if (data < Saa5050Constants.FirstCharacter || data > Saa5050Constants.CharacterDataMask || (uint)row >= Saa5050Constants.CharacterRows || _characters.Length == 0) return 0;
        var current = Expanded(_characters[(data - Saa5050Constants.FirstCharacter) * Saa5050Constants.CharacterRows + row]);
        var neighbour = row + ((raster & 1) == 0 ? -1 : 1);
        var adjacent = (uint)neighbour < Saa5050Constants.CharacterRows ? Expanded(_characters[(data - Saa5050Constants.FirstCharacter) * Saa5050Constants.CharacterRows + neighbour]) : 0;
        return current | ((current >> 1) & adjacent & ~(adjacent >> 1)) | ((current << 1) & adjacent & ~(adjacent << 1));
    }

    private static int Expanded(int value)
    {
        var result = 0;
        for (var bit = 0; bit < Saa5050Constants.GlyphColumns; bit++) if ((value & (1 << bit)) != 0) result |= 3 << (bit * 2);
        return result;
    }

    private static int Mosaic(int data, int row, bool separated)
    {
        if ((uint)row >= Saa5050Constants.CharacterRows || separated && row is Saa5050Constants.FirstSeparatorRow or Saa5050Constants.SecondSeparatorRow or Saa5050Constants.LastSeparatorRow) return 0;
        var block = row < Saa5050Constants.FirstMosaicBoundary ? 0 : row < Saa5050Constants.SecondMosaicBoundary ? 2 : 4;
        return ((data & (1 << block)) != 0 ? separated ? Saa5050Constants.SeparatedMosaicLeft : Saa5050Constants.MosaicLeft : 0) | ((data & (1 << (block == 4 ? Saa5050Constants.MosaicBottomRightBit : block + 1))) != 0 ? separated ? Saa5050Constants.SeparatedMosaicRight : Saa5050Constants.MosaicRight : 0);
    }
}
