using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet;
internal sealed partial class HelmetBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        var clock = _mode is HelmetMode.Clock or HelmetMode.SettingClock or HelmetMode.SettingAlarm;
        var seconds = _mode == HelmetMode.SettingAlarm || clock && (_panel & 1) != 0 ? _alarmSeconds : _clockSeconds;
        var value = clock ? ((seconds / 3600 % 12 == 0 ? 12 : seconds / 3600 % 12) * 100 + seconds / 60 % 60)
            : _mode == HelmetMode.BestScore ? (_gameB ? _bestB : _bestA) : _score;
        var visible = new HelmetVideoState(clock, value, clock && seconds >= 43200, !clock && _gameB,
            3 - _lives, _alarmEnabled, _alarmFrames > 0 ? (_alarmFrames % 60 < 30 ? 2 : 3) : 0, _pose,
            _doorOpen, _tools[0], _tools[1], _tools[2], _tools[3], _tools[4]);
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
        _display.Show("player" + _pose); _display.Show("door0"); _display.Show(_doorOpen ? "door2" : "door1");
        for (var column = 0; column < 5; column++) for (var step = 1; step <= 5; step++)
            if ((_tools[column] & (1 << step)) != 0) _display.Show("item" + (column + 2) + step);
        _display.End(); _renderedVideo = visible; _hasRenderedVideo = true; _dirty = false;
    }
}
