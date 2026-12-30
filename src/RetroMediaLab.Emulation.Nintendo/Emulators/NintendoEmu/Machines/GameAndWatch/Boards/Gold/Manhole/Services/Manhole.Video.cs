using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole;
internal sealed partial class ManholeBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        var clock = _mode is ManholeMode.Clock or ManholeMode.SettingClock or ManholeMode.SettingAlarm;
        var seconds = _mode == ManholeMode.SettingAlarm || clock && (_panel & 1) != 0 ? _alarmSeconds : _clockSeconds;
        var value = clock ? ((seconds / 3600 % 12 == 0 ? 12 : seconds / 3600 % 12) * 100 + seconds / 60 % 60)
            : _mode == ManholeMode.BestScore ? (_gameB ? _bestB : _bestA) : _score;
        var visible = new ManholeVideoState(clock, value, clock && seconds >= 43200, !clock && _gameB,
            3 - _lives, _alarmEnabled, _alarmFrames > 0 ? (_alarmFrames % 60 < 30 ? 2 : 3) : 0, _pose,
            _runners[0], _runners[1], _mode == ManholeMode.Miss ? _pendingHole : -1);
        if (_hasRenderedVideo && visible == _renderedVideo) { _dirty = false; return; }
        _display.Begin(); _display.Show("Inlay");
        for (var digit = 0; digit < 4; digit++)
        {
            if (clock || digit == 0 || value > 0) _display.Show("digit" + digit, (value % 10).ToString(System.Globalization.CultureInfo.InvariantCulture));
            value /= 10;
        }
        if (clock) { _display.Show("colon"); _display.Show(seconds < 43200 ? "AM" : "PM"); }
        else _display.Show(_gameB ? "GameB" : "GameA");
        for (var miss = 1; miss <= 3 - _lives; miss++) _display.Show("miss" + miss);
        if (_alarmEnabled) _display.Show("alarm1");
        if (_alarmFrames > 0) _display.Show(_alarmFrames % 60 < 30 ? "alarm2" : "alarm3");
        _display.Show("player" + (_pose + 1));
        for (var row = 0; row < 2; row++) for (var step = 0; step < 10; step++)
            if ((_runners[row] & (1 << step)) != 0) _display.Show("man" + (row + 1) + step);
        if (_mode == ManholeMode.Miss && _pendingHole >= 0) _display.Show("man" + (_pendingHole + 1) + "fall");
        _display.End(); _renderedVideo = visible; _hasRenderedVideo = true; _dirty = false;
    }
}
