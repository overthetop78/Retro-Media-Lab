using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic;

internal sealed partial class OilPanicBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Begin(); _display.Show("Inlay");
        var clock = _mode is OilPanicMode.Clock or OilPanicMode.SettingClock or OilPanicMode.SettingAlarm;
        var seconds = _mode == OilPanicMode.SettingAlarm || clock && (_panel & 1) != 0 ? _alarmSeconds : _clockSeconds;
        var value = clock ? ((seconds / 3600 % 12 == 0 ? 12 : seconds / 3600 % 12) * 100 + seconds / 60 % 60)
            : _mode == OilPanicMode.BestScore ? (_gameB ? _bestB : _bestA) : _score;
        var showScore = _bonusFrames == 0 || _clockFrames < 30 || clock;
        if (showScore)
        {
            for (var digit = 0; digit < 4; digit++)
            {
                if (clock || digit == 0 || value > 0) _display.Show("digit" + digit, (value % 10).ToString(System.Globalization.CultureInfo.InvariantCulture));
                value /= 10;
            }
        }
        if (clock) { _display.Show("colon"); _display.Show(seconds < 43200 ? "AM" : "PM"); }
        else
        {
            _display.Show(_gameB ? "GameB" : "GameA");
            if (_chanceFrames == 0 || _chanceFrames % 24 >= 12)
                for (var counter = 0; counter < 2; counter++) for (var miss = 1; miss <= _misses[counter]; miss++) _display.Show("miss" + (counter + 1) + miss);
        }
        if (_alarmEnabled) _display.Show("alarm1");
        if (_alarmFrames > 0) _display.Show(_alarmFrames % 60 < 30 ? "alarm2" : "alarm3");
        _display.Show("player" + _pose);
        if (_pose is 1 or 5)
        { _display.Show("player" + _pose + "-legs"); _display.Show("player" + _pose + (_bucketDown ? "-down" : "-up")); }
        else for (var level = 1; level <= _oilLevel; level++) _display.Show("bucket" + _pose + level);
        for (var lane = 0; lane < 3; lane++) if (_drops[lane] > 0) _display.Show("oil" + (lane + 2) + _drops[lane]);
        if (_bonusFrames > 0) { _display.Show("helper1"); _display.Show("helper4"); }
        else _display.Show("helper" + _helperPose);
        if (_pourFrames > 0) _display.Show("helper" + _pourSide + (_pourFrames > 48 ? "-oil1" : "-oil2"));
        DrawCustomers();
        if (_missKind == 1 && _mode is OilPanicMode.Miss or OilPanicMode.GameOver)
        {
            var step = _mode == OilPanicMode.GameOver ? _missStep : _missStep >= 6 ? _missStep - 6 : _missStep % 3;
            var parts = _mode == OilPanicMode.GameOver ? step == 1 ? 3 : step == 2 ? 1 : 2 : Math.Min(3, step + 1);
            for (var part = 1; part <= parts; part++) _display.Show("fire" + _missSide + part);
        }
        _display.End(); _dirty = false;
    }
    private void DrawCustomers()
    {
        var man = 1; var lady = 1;
        if (_missKind == 2 && _mode is OilPanicMode.Miss or OilPanicMode.GameOver)
        {
            if (_missStep == 0 && _mode == OilPanicMode.Miss) _display.Show("helper" + (_missSide == 1 ? 1 : 4) + "-oil1");
            if (_missSide == 1)
            {
                if (_mode == OilPanicMode.GameOver) man = (1 << 3) | (1 << 9) | (1 << (_missStep % 2 == 0 ? 4 : 5));
                else man = _missStep switch
                {
                    0 => 1, 1 => 3, 2 => 5,
                    3 => (1 << 3) | (1 << 4) | (1 << 7),
                    4 => (1 << 3) | (1 << 5) | (1 << 6) | (1 << 8),
                    5 => (1 << 3) | (1 << 4) | (1 << 6) | (1 << 9),
                    6 => (1 << 3) | (1 << 5) | (1 << 6) | (1 << 9),
                    7 => (1 << 3) | (1 << 4) | (1 << 6) | (1 << 7) | (1 << 9),
                    _ => (1 << 3) | (1 << 4) | (1 << 6) | (1 << 8) | (1 << 9)
                };
            }
            else lady = _mode == OilPanicMode.GameOver ? 1 << (_missStep % 2 == 0 ? 3 : 4)
                : _missStep switch { 0 => 1, 1 => 3, 2 => 5, _ => 1 << (_missStep % 2 != 0 ? 3 : 4) };
        }
        for (var part = 0; part <= 9; part++) if ((man & (1 << part)) != 0) _display.Show("man" + part);
        for (var part = 0; part <= 4; part++) if ((lady & (1 << part)) != 0) _display.Show("lady" + part);
    }
}
