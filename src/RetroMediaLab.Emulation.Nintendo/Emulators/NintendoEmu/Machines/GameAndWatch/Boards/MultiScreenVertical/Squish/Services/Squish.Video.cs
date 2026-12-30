using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish;

internal sealed partial class SquishBoard
{
    private bool SampleCharge(int index, bool active)
    {
        var charge = _lcdCharge[index];
        if (active) { if (charge < SquishConstants.LcdMaximumCharge) charge++; }
        else if (charge != 0) charge--;
        _lcdCharge[index] = charge;
        return charge >= SquishConstants.LcdThreshold;
    }

    private void SampleLcd()
    {
        var enabled = (_backplate & 1) != 0 && !_bleeder;
        for (var cell = 0; cell < 32; cell++)
        {
            var data = enabled ? _memory[96 + cell] : 0;
            var mask = 0;
            for (var bit = 0; bit < 4; bit++)
                if (SampleCharge(cell * 4 + bit, (data & (1 << bit)) != 0)) mask |= 1 << bit;
            if (_frameSegments[cell] != mask) _dirty = true;
            _frameSegments[cell] = (byte)mask;
        }
        var lcdL = EffectiveLcdL();
        var lcdX = enabled ? _lcdX : 0;
        var filteredL = 0; var filteredX = 0;
        for (var bit = 0; bit < 4; bit++)
        {
            if (SampleCharge(128 + bit, (lcdL & (1 << bit)) != 0)) filteredL |= 1 << bit;
            if (SampleCharge(132 + bit, (lcdX & (1 << bit)) != 0)) filteredX |= 1 << bit;
        }
        if (_frameL != filteredL || _frameX != filteredX) _dirty = true;
        _frameL = filteredL; _frameX = filteredX;
    }

    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Begin();
        _display.Show("Inlay");
        {
            foreach (var output in SquishLcdPaths.Outputs)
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
