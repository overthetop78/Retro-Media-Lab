using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse;
internal sealed partial class MickeyMouseBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Begin(); _display.Show("Inlay");
        var clock = _mode is MickeyMouseMode.Clock or MickeyMouseMode.SettingClock or MickeyMouseMode.SettingAlarm;
        var seconds = _mode == MickeyMouseMode.SettingAlarm || clock && (_panel & 1) != 0 ? _alarmSeconds : _clockSeconds;
        var value = clock ? ((seconds / 3600 % 12 == 0 ? 12 : seconds / 3600 % 12) * 100 + seconds / 60 % 60)
            : _mode == MickeyMouseMode.BestScore ? (_gameB ? _bestB : _bestA) : _score;
        for (var digit = 0; digit < 4; digit++)
        {
            if (clock || digit == 0 || value > 0) _display.Show("digit" + digit, (value % 10).ToString(System.Globalization.CultureInfo.InvariantCulture));
            value /= 10;
        }
        if (clock) { _display.Show("colon"); _display.Show(seconds < 43200 ? "AM" : "PM"); }
        else _display.Show(_gameB ? "GameB" : "GameA");

        if (_alarmEnabled) _display.Show("alarm1");
        if (_alarmFrames > 0) _display.Show(_alarmFrames % 60 < 30 ? "alarm2" : "alarm3");
        for (var miss = 1; miss <= _halfMisses / 2; miss++) _display.Show("miss" + miss);
        if (_halfMisses % 2 != 0 && _clockFrames < 30) _display.Show("miss" + (_halfMisses / 2 + 1));
        DrawGame();
        _display.End(); _dirty = false;
    }
}
