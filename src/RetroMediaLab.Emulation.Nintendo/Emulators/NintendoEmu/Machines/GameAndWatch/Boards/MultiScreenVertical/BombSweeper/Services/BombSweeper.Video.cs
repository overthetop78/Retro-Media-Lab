namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper;

internal sealed partial class BombSweeperBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Begin();
        _display.Show("Inlay");
        if ((_backplate & 1) != 0 && !_bleeder)
        {
            foreach (var output in BombSweeperLcdPaths.Outputs)
            {
                var active = output.Bank is 0 or 1 or 3
                    ? (_visibleSegments[(output.Bank == 3 ? 0 : (output.Bank + 1) * 16) + output.Cell] & (1 << output.Bit)) != 0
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
