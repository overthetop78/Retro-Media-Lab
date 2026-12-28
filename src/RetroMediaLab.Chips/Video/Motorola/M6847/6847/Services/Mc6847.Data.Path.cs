using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

/// <summary>Octet et sélections chargés dans le chemin vidéo ; aucun accès mémoire par point.</summary>
internal sealed partial class Mc6847DataPath
{
    private readonly byte[] _characters;
    internal ulong Pixels { get; private set; }
    internal int PixelCount { get; private set; } = Mc6847Constants.ShortCellDots;
    internal int BytesPerLine { get; private set; } = Mc6847Constants.ShortBytesPerLine;
    internal int RowsPerMemoryLine { get; private set; } = Mc6847Constants.CharacterHeight;

    internal Mc6847DataPath(ReadOnlySpan<byte> characters)
    {
        _characters = Mc6847CharacterGenerator.Decode(characters);
    }

    internal void Load(byte data, int row, Mc6847Mode pins)
    {
        if ((uint)row >= Mc6847Constants.CharacterHeight) throw new ArgumentOutOfRangeException(nameof(row));
        var graphics = (pins & Mc6847Mode.Graphics) != 0;
        var mode = ((int)pins >> Mc6847Constants.GraphicsModeShift) & Mc6847Constants.GraphicsModeMask;
        PixelCount = GetPixelCount(pins);
        BytesPerLine = GetBytesPerLine(pins);
        RowsPerMemoryLine = GetRowsPerMemoryLine(pins);
        var colourSet = (pins & Mc6847Mode.ColourSet) != 0;
        ulong pixels = 0;
        if (graphics)
        {
            var bits = (mode & Mc6847Constants.ResolutionModeBit) == 0 ? Mc6847Constants.ColourPixelBits : 1;
            var width = PixelCount / (Mc6847Constants.DataBits / bits);
            for (var dot = 0; dot < PixelCount; dot++)
            {
                var value = (data >> (Mc6847Constants.DataBits - bits - dot / width * bits)) & ((1 << bits) - 1);
                var colour = bits == Mc6847Constants.ColourPixelBits
                    ? (Mc6847Colour)((int)Mc6847Colour.Green + value + (colourSet ? Mc6847Constants.ColourBankSize : 0))
                    : value == 0 ? Mc6847Colour.Black : colourSet ? Mc6847Colour.Buff : Mc6847Colour.Green;
                pixels |= (ulong)colour << (dot * Mc6847Constants.PackedColourBits);
            }
        }
        else if ((pins & Mc6847Mode.Semigraphics) != 0)
        {
            var six = (pins & Mc6847Mode.External) != 0;
            var blockHeight = six ? Mc6847Constants.SemigraphicsSixRows : Mc6847Constants.SemigraphicsFourRows;
            var colourIndex = six ? (data >> Mc6847Constants.SemigraphicsSixColourShift) + (colourSet ? Mc6847Constants.ColourBankSize : 0)
                : (data >> Mc6847Constants.SemigraphicsFourColourShift) & Mc6847Constants.SemigraphicsFourColourMask;
            var colour = (Mc6847Colour)((int)Mc6847Colour.Green + colourIndex);
            var shift = ((Mc6847Constants.CharacterHeight - 1 - row) / blockHeight) * Mc6847Constants.BlocksPerRow;
            for (var dot = 0; dot < PixelCount; dot++)
            {
                var lit = (data & (1 << (shift + 1 - dot / Mc6847Constants.SemigraphicsBlockWidth))) != 0;
                pixels |= (ulong)(lit ? colour : Mc6847Colour.Black) << (dot * Mc6847Constants.PackedColourBits);
            }
        }
        else
        {
            var pattern = (pins & Mc6847Mode.External) != 0 ? data : _characters[(data & Mc6847Constants.CharacterMask) * Mc6847Constants.CharacterHeight + row];
            if ((pins & Mc6847Mode.Inverse) != 0) pattern ^= byte.MaxValue;
            var foreground = colourSet ? Mc6847Colour.BrightOrange : Mc6847Colour.Green;
            var background = colourSet ? Mc6847Colour.DarkOrange : Mc6847Colour.DarkGreen;
            for (var dot = 0; dot < PixelCount; dot++)
                pixels |= (ulong)((pattern & (1 << (Mc6847Constants.DataHighBit - dot))) != 0 ? foreground : background) << (dot * Mc6847Constants.PackedColourBits);
        }
        Pixels = pixels;
    }

    internal static int GetPixelCount(Mc6847Mode pins)
    {
        var mode = ((int)pins >> Mc6847Constants.GraphicsModeShift) & Mc6847Constants.GraphicsModeMask;
        var longCell = (pins & Mc6847Mode.Graphics) != 0 && (mode == 0 || ((mode & Mc6847Constants.ResolutionModeBit) != 0 && mode != Mc6847Constants.GraphicsModeMask));
        return longCell ? Mc6847Constants.LongCellDots : Mc6847Constants.ShortCellDots;
    }

    internal static int GetBytesPerLine(Mc6847Mode pins) => GetPixelCount(pins) == Mc6847Constants.LongCellDots ? Mc6847Constants.LongBytesPerLine : Mc6847Constants.ShortBytesPerLine;

    internal static int GetRowsPerMemoryLine(Mc6847Mode pins) => (pins & Mc6847Mode.Graphics) != 0
        ? Mc6847Constants.GraphicsRowRepeats[((int)pins >> Mc6847Constants.GraphicsModeShift) & Mc6847Constants.GraphicsModeMask] : Mc6847Constants.CharacterHeight;

    internal Mc6847Colour GetPixel(int dot) => (Mc6847Colour)((Pixels >> (dot * Mc6847Constants.PackedColourBits)) & Mc6847Constants.PackedColourMask);
}
