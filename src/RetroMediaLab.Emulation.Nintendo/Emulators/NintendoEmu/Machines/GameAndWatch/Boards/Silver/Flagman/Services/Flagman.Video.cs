using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
internal sealed partial class FlagmanBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Clear(); _display.Show("7.0.0");
        var clock = _mode is FlagmanMode.Clock or FlagmanMode.SettingClock;
        var value = clock ? (_clockSeconds / 3600 == 0 ? 12 : _clockSeconds / 3600) * 100 + _clockSeconds / 60 % 60
            : _mode == FlagmanMode.BestScore ? (_gameB ? _bestB : _bestA) : _lives * 100 + _score;
        for (var digit = 3; digit >= 0; digit--) { _display.Digit(digit, value % 10); value /= 10; }
        if (clock) _display.Show("7.1.1");
        for (var limb = 0; limb < 4; limb++)
        {
            _display.Show((_shownFlags & (1 << limb)) != 0 ? FlagmanGameTables.LimbUp[limb] : FlagmanGameTables.LimbDown[limb]);
            if (_gameB && !clock && _target == limb + 1) _display.Show(FlagmanGameTables.Boxes[limb]);
        }
        for (var bar = 0; bar < _bars; bar++) _display.Show(FlagmanGameTables.Bars[bar]);
        _display.Render(); _dirty = false;
    }
}
