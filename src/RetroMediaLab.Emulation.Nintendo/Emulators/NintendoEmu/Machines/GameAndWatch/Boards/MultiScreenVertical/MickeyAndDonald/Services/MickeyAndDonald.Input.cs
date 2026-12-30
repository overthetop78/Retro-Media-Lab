using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald;
internal sealed partial class MickeyAndDonaldBoard
{
    private void HandleButtons()
    {
        var pressed = _panel & ~_previousPanel;
        if ((pressed & 8) != 0)
        {
            var pad = _pad; var panel = _panel; Reset(false);
            _pad = _previousPad = pad; _panel = _previousPanel = panel; return;
        }
        if ((pressed & 16) != 0)
        {
            _alarmEnabled = !_alarmEnabled; _alarmFrames = 0;
            _mode = MickeyAndDonaldMode.SettingAlarm; _dirty = true;
        }
        else if ((pressed & 1) != 0) { _alarmFrames = 0; ShowClock(); }
        else if (_mode is MickeyAndDonaldMode.Clock or MickeyAndDonaldMode.SettingClock or MickeyAndDonaldMode.GameOver or MickeyAndDonaldMode.BestScore)
        {
            if ((_panel & 6) != 0) { _gameB = (_panel & 4) == 0; _mode = MickeyAndDonaldMode.BestScore; _dirty = true; }
            else if (_mode == MickeyAndDonaldMode.BestScore) StartGame();
        }
        var moved = _pad & ~_previousPad;
        if (_mode is MickeyAndDonaldMode.SettingClock or MickeyAndDonaldMode.SettingAlarm)
        {
            if (_pad == 0) _settingRepeat = 0;
            else if (moved != 0 || --_settingRepeat <= 0)
            {
                var seconds = _mode == MickeyAndDonaldMode.SettingAlarm ? _alarmSeconds : _clockSeconds;
                if ((_pad & 1) != 0) seconds = (seconds + 3600) % 86400;
                else if ((_pad & 2) != 0) seconds = (seconds + 60) % 86400;
                if (_mode == MickeyAndDonaldMode.SettingAlarm) _alarmSeconds = seconds; else _clockSeconds = seconds;
                if (_mode == MickeyAndDonaldMode.SettingClock) _clockFrames = 0; _settingRepeat = 15; _dirty = true;
            }
        }
        else if (_mode == MickeyAndDonaldMode.Playing && _chanceFrames == 0 && moved != 0) MovePlayer(moved);
        if ((_panel & 1) != (_previousPanel & 1)) _dirty = true;
        _previousPad = _pad; _previousPanel = _panel;
    }
}
