using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion;
internal sealed partial class LionBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        var clock = _mode is LionMode.Clock or LionMode.SettingClock or LionMode.SettingAlarm;
        var seconds = _mode == LionMode.SettingAlarm || clock && (_panel & 1) != 0 ? _alarmSeconds : _clockSeconds;
        var value = clock ? ((seconds / 3600 % 12 == 0 ? 12 : seconds / 3600 % 12) * 100 + seconds / 60 % 60)
            : _mode == LionMode.BestScore ? (_gameB ? _bestB : _bestA) : _score;
        var visible = new LionVideoState(clock, value, clock && seconds >= 43200, !clock && _gameB,
            3 - _lives, _alarmEnabled, _alarmFrames > 0 ? (_alarmFrames % 60 < 30 ? 2 : 3) : 0, _pose,
            _rightPose, _lionRows[0] > 0 ? _lionRows[0] * 8 + _lionColumns[0] : 0,
            _lionRows[1] > 0 ? _lionRows[1] * 8 + _lionColumns[1] : 0,
            _gameB && _lionRows[2] > 0 ? _lionRows[2] * 8 + _lionColumns[2] : 0);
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
        _display.Show("player1" + _pose); _display.Show("player2" + _rightPose);
        for (var lion = 0; lion < (_gameB ? 3 : 2); lion++)
            if (_lionRows[lion] > 0) _display.Show("lion" + _lionRows[lion] + _lionColumns[lion]);
        _display.End(); _renderedVideo = visible; _hasRenderedVideo = true; _dirty = false;
    }
}
