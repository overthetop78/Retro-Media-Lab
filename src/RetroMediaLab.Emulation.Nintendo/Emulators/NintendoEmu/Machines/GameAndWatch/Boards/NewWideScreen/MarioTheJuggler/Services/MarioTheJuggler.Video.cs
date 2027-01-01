using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MarioTheJuggler.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MarioTheJuggler;

internal sealed partial class MarioTheJugglerBoard
{
    private bool SampleCharge(int index, bool active)
    {
        var charge = _lcdCharge[index];
        if (active) { if (charge < MarioTheJugglerConstants.LcdMaximumCharge) charge++; }
        else if (charge != 0) charge--;
        _lcdCharge[index] = charge;
        return charge >= MarioTheJugglerConstants.LcdThreshold;
    }

    void ISm51xPins.WriteLcd(int bank, int cell, byte commons)
    {
        var offset = bank < 2 ? (bank * 16 + cell) * 4 : 128 + cell * 4;
        var mask = 0;
        for (var bit = 0; bit < 4; bit++)
            if (SampleCharge(offset + bit, (commons & (1 << bit)) != 0)) mask |= 1 << bit;
        if (bank < 2) _frameSegments[bank * 16 + cell] = (byte)mask;
        else if (cell == 0) _frameL = mask;
        else _frameX = mask;
    }

    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Begin();
        _display.Show("Inlay");
        {
            foreach (var output in MarioTheJugglerLcdPaths.Outputs)
            {
                var active = output.Bank < 2
                    ? (_visibleSegments[output.Bank * 16 + output.Cell] & (1 << output.Bit)) != 0
                    : (((output.Cell == 0 ? _visibleL : _visibleX) >> output.Bit) & 1) != 0;
                if (active) _display.Show(output.Binding);
            }
        }
        _display.End();
        _dirty = false;
    }

    /// <summary>Image de contrôle : tous les segments, avec le décor réellement utilisé par la board.</summary>
    internal byte[] CaptureAllLcd()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _display.Begin();
        _display.Show("Inlay");
        _display.Show("AllLcd");
        _display.End();
        _dirty = true;
        return _display.Video.ToArray();
    }
}
