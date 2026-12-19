using System.Runtime.InteropServices;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemVideoConstants;
using S = RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Constants.Saa5050Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;

internal sealed partial class SystemVideo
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
        var samples = chip.ClockHalfDots(C.TeletextHalfDotsPerCharacter);

        int firstX = _teletextLineHalfDot + 1 - C.TeletextViewportHalfDots;
        _teletextLineHalfDot += C.TeletextHalfDotsPerCharacter;
        if ((uint)line >= C.Height) return;

        int start = Math.Max(0, -firstX);
        int end = Math.Min(C.TeletextHalfDotsPerCharacter, C.Width - firstX);
        if (start >= end) return;

        Span<uint> row = MemoryMarshal.Cast<byte, uint>(_drawing.AsSpan())
            .Slice(line * C.Width, C.Width);
        ReadOnlySpan<uint> colours = C.TeletextColours;

        int halfDot = start;
        while (halfDot < end)
        {
            int x = firstX + halfDot;
            int cell = x / C.TeletextCellPixels;
            int groupEnd = Math.Min(end,
                halfDot + C.TeletextCellPixels - x % C.TeletextCellPixels);
            int colourMask = _crtc.CursorForCell(lineAddress + cell) ? C.White : 0;

            for (; halfDot < groupEnd; halfDot++, x++)
            {
                int rgb = (int)(samples >> (halfDot * S.ColourBits)) & S.ColourMask;
                row[x] = colours[rgb ^ colourMask];
            }
        }
    }
}
