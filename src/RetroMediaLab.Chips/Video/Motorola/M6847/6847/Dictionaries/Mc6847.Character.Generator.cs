using CharacterConstants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847CharacterConstants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Dictionaries;

/// <summary>Décode les cinq plans de bits de la ROM interne MC6847, extraite du silicium.</summary>
internal static class Mc6847CharacterGenerator
{
    public static byte[] Decode(ReadOnlySpan<byte> rom)
    {
        if (rom.Length != CharacterConstants.CharacterRomBytes) throw new ArgumentException(nameof(rom));
        var glyphs = new byte[CharacterConstants.CharacterCount * CharacterConstants.CharacterHeight];
        for (var character = 0; character < CharacterConstants.CharacterCount; character++)
        {
            var byteColumn = character / CharacterConstants.ByteBits;
            var bit = CharacterConstants.ByteHighBit - character % CharacterConstants.ByteBits;
            for (var row = 0; row < CharacterConstants.GlyphRows; row++)
                for (var column = 0; column < CharacterConstants.GlyphColumns; column++)
                {
                    var address = (CharacterConstants.RawFontBottomRow + row) * CharacterConstants.RawFontBytesPerRow
                        + byteColumn - column * CharacterConstants.RawFontColumnStride;
                    if ((rom[address] & (1 << bit)) != 0)
                        glyphs[character * CharacterConstants.CharacterHeight + CharacterConstants.GlyphTop + row] |= (byte)(1 << (CharacterConstants.ForegroundGlyphBit - column));
                }
        }
        return glyphs;
    }
}
