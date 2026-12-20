using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

public sealed partial class Mc6847
{
    public Mc6847Colour Colour { get; private set; }
    public int LuminanceMillivolts { get; private set; }
    public int ChromaAMillivolts { get; private set; }
    public int ChromaBMillivolts { get; private set; }
    public int ChromaBiasMillivolts => Mc6847Constants.ChromaBiasMillivolts;

    private void UpdateOutput()
    {
        var graphics = (_mode & Mc6847Mode.Graphics) != 0;
        var colourSet = (_mode & Mc6847Mode.ColourSet) != 0;
        Colour = Active && _displayValid && _cellDot < _pixels.PixelCount
            ? _pixels.GetPixel(_cellDot)
            : graphics ? colourSet ? Mc6847Colour.Buff : Mc6847Colour.Green : Mc6847Colour.Black;
        var verticalBlank = _timing.Scanline < Mc6847Constants.VerticalBlankLines || _timing.Scanline >= Mc6847Constants.RetraceLineStart;
        var horizontalBlank = _timing.HalfClock < Mc6847Constants.BorderHalfClockStart;
        var serration = _timing.Scanline >= Mc6847Constants.VerticalSyncLineStart;
        var equalising = _timing.Scanline < Mc6847Constants.EqualisingLines || (_timing.Scanline >= Mc6847Constants.RetraceLineStart && !serration);
        var sync = serration ? _timing.HalfClock < Mc6847Constants.HalfClocksPerLine - Mc6847Constants.HorizontalSyncEnd
            : equalising ? _timing.HalfClock < Mc6847Constants.EqualisingPulseHalfClocks : !HorizontalSync;
        if (verticalBlank || horizontalBlank)
        {
            LuminanceMillivolts = sync ? Mc6847Constants.LuminanceSyncMillivolts : Mc6847Constants.LuminanceBlankMillivolts;
            ChromaAMillivolts = ChromaBMillivolts = Mc6847Constants.ChromaBiasMillivolts;
        }
        else SetColourLevels(Colour);
        var burstSuppressed = graphics && colourSet && (_mode & Mc6847Mode.GraphicsMode0) != 0;
        if (!verticalBlank && !burstSuppressed && _timing.HalfClock >= Mc6847Constants.BurstHalfClockStart && _timing.HalfClock < Mc6847Constants.BurstHalfClockEnd)
            ChromaBMillivolts = Mc6847Constants.ChromaBurstMillivolts;
    }

    private void SetColourLevels(Mc6847Colour colour)
    {
        LuminanceMillivolts = colour switch
        {
            Mc6847Colour.Black or Mc6847Colour.DarkGreen or Mc6847Colour.DarkOrange => Mc6847Constants.LuminanceBlackMillivolts,
            Mc6847Colour.Yellow or Mc6847Colour.Buff => Mc6847Constants.LuminanceHighMillivolts,
            Mc6847Colour.Blue or Mc6847Colour.Red => Mc6847Constants.LuminanceLowMillivolts,
            _ => Mc6847Constants.LuminanceMediumMillivolts
        };
        ChromaAMillivolts = colour switch
        {
            Mc6847Colour.Green or Mc6847Colour.DarkGreen or Mc6847Colour.Cyan => Mc6847Constants.ChromaLowMillivolts,
            Mc6847Colour.Red or Mc6847Colour.Magenta or Mc6847Colour.Orange or Mc6847Colour.BrightOrange or Mc6847Colour.DarkOrange => Mc6847Constants.ChromaHighMillivolts,
            _ => Mc6847Constants.ChromaBiasMillivolts
        };
        ChromaBMillivolts = colour switch
        {
            Mc6847Colour.Green or Mc6847Colour.DarkGreen or Mc6847Colour.Yellow or Mc6847Colour.Orange or Mc6847Colour.BrightOrange or Mc6847Colour.DarkOrange => Mc6847Constants.ChromaLowMillivolts,
            Mc6847Colour.Blue or Mc6847Colour.Magenta => Mc6847Constants.ChromaHighMillivolts,
            _ => Mc6847Constants.ChromaBiasMillivolts
        };
    }
}
