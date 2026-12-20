using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;
using System.Runtime.InteropServices;
using AcornSystem4VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System4.Hardware.Video.Constants.AcornSystem4VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System4.Hardware.Video.Services;

internal sealed partial class AcornSystem4Video
{
    private int _teletextLineHalfDot;
    private int _teletextRasterParity = -1;

    private void ConfigureTeletextPins()
    {
        if (_teletext is null) return;
        // Configuration VDU autonome normale déjà proposée par ce propriétaire.
        // Les entrées de commande TV distantes du connecteur ne sont pas reliées à un récepteur.
        _teletext.DisplayEnabled = true;
        _teletext.PictureOn = false;
        _teletext.SuperimposeInputHigh = false;
        _teletext.BigCharacterSelectHigh = true;
        _teletext.RemoteData = true;
        _teletext.SetRemoteClock(true);
    }

    private void ResetTeletextWiring()
    {
        _teletextLineHalfDot = 0;
        _teletextRasterParity = -1;
        ConfigureTeletextPins();
        _teletext?.SetDataEntryWindow(_crtc.VSync);
        _teletext?.SetGeneralLineReset(!_crtc.HSync);
        if (_teletext is not null) SetTeletextRasterAddress(_crtc.RasterAddress);
    }

    private void SetTeletextRasterAddress(int address)
    {
        var parity = address & 1;
        if (_teletextRasterParity == parity) return;
        _teletextRasterParity = parity;
        _teletext!.CharacterRoundingSelect = parity == 0;
    }

    private void ClockTeletext()
    {
        var chip = _teletext!;
        chip.Data = _ram[_crtc.MemoryAddress & (_ram.Length - 1)];
        chip.SetLoadOutputShiftEnable(_crtc.DisplayEnabled);
        chip.SetCharacterClock(true);
        chip.SetCharacterClock(false);

        int line = _crtc.Scanline;
        int lineAddress = _crtc.MemoryAddress - _crtc.Column;
        var samples = chip.ClockHalfDots(AcornSystem4VideoConstants.TeletextHalfDotsPerCharacter);

        int firstX = _teletextLineHalfDot + 1 - AcornSystem4VideoConstants.TeletextViewportHalfDots;
        _teletextLineHalfDot += AcornSystem4VideoConstants.TeletextHalfDotsPerCharacter;
        if ((uint)line >= AcornSystem4VideoConstants.Height) return;

        int start = Math.Max(0, -firstX);
        int end = Math.Min(AcornSystem4VideoConstants.TeletextHalfDotsPerCharacter, AcornSystem4VideoConstants.Width - firstX);
        if (start >= end) return;

        Span<uint> row = MemoryMarshal.Cast<byte, uint>(_drawing.AsSpan())
            .Slice(line * AcornSystem4VideoConstants.Width, AcornSystem4VideoConstants.Width);
        ReadOnlySpan<uint> colours = AcornSystem4VideoConstants.TeletextColours;

        int halfDot = start;
        while (halfDot < end)
        {
            int x = firstX + halfDot;
            int cell = x / AcornSystem4VideoConstants.TeletextCellPixels;
            int groupEnd = Math.Min(end,
                halfDot + AcornSystem4VideoConstants.TeletextCellPixels - x % AcornSystem4VideoConstants.TeletextCellPixels);
            int colourMask = _crtc.CursorForCell(lineAddress + cell) ? AcornSystem4VideoConstants.White : 0;

            for (; halfDot < groupEnd; halfDot++, x++)
            {
                int rgb = (int)(samples >> (halfDot * TeletextSaa5050.OutputColourBits)) & TeletextSaa5050.OutputColourMask;
                row[x] = colours[rgb ^ colourMask];
            }
        }
    }
}
