using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis;
internal sealed partial class SnoopyTennisBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Begin(); _display.Show("Inlay");
        var clock = _mode is SnoopyTennisMode.Clock or SnoopyTennisMode.SettingClock or SnoopyTennisMode.SettingAlarm;
        var seconds = _mode == SnoopyTennisMode.SettingAlarm || clock && (_panel & 1) != 0 ? _alarmSeconds : _clockSeconds;
        var value = clock ? ((seconds / 3600 % 12 == 0 ? 12 : seconds / 3600 % 12) * 100 + seconds / 60 % 60)
            : _mode == SnoopyTennisMode.BestScore ? (_gameB ? _bestB : _bestA) : _score;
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
        DrawGame();
        _display.End(); _dirty = false;
    }
}
