namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants;

internal static class Mc6847CharacterConstants
{
    internal const int CharacterRomBytes = 280;
    internal const int CharacterCount = 64;
    internal const int CharacterHeight = Mc6847Constants.CharacterHeight;
    internal const int GlyphRows = 7;
    internal const int GlyphColumns = 5;
    internal const int GlyphTop = 3;
    internal const int RawFontBytesPerRow = 8;
    internal const int RawFontBottomRow = 28;
    internal const int RawFontColumnStride = RawFontBytesPerRow * GlyphRows;
    internal const int ForegroundGlyphBit = 5;
    internal const int ByteBits = Mc6847Constants.DataBits;
    internal const int ByteHighBit = Mc6847Constants.DataHighBit;
}
