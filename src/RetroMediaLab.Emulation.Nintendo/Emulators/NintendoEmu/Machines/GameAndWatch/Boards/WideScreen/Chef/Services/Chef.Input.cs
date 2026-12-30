using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Chef.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Chef;
internal sealed partial class ChefBoard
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
            _mode = ChefMode.SettingAlarm; _dirty = true;
        }
        else if ((pressed & 1) != 0) { _alarmFrames = 0; ShowClock(); }
        else if (_mode is ChefMode.Clock or ChefMode.SettingClock or ChefMode.GameOver or ChefMode.BestScore)
        {
            if ((_panel & 6) != 0) { _gameB = (_panel & 4) == 0; _mode = ChefMode.BestScore; _dirty = true; }
            else if (_mode == ChefMode.BestScore) StartGame();
        }
        var moved = _pad & ~_previousPad;
        if (_mode is ChefMode.SettingClock or ChefMode.SettingAlarm)
        {
            if (_pad == 0) _settingRepeat = 0;
            else if (moved != 0 || --_settingRepeat <= 0)
            {
                var seconds = _mode == ChefMode.SettingAlarm ? _alarmSeconds : _clockSeconds;
                if ((_pad & 1) != 0) seconds = (seconds + 3600) % 86400;
                else if ((_pad & 2) != 0) seconds = (seconds + 60) % 86400;
                if (_mode == ChefMode.SettingAlarm) _alarmSeconds = seconds; else _clockSeconds = seconds;
                if (_mode == ChefMode.SettingClock) _clockFrames = 0; _settingRepeat = 15; _dirty = true;
            }
        }
        else if (_mode == ChefMode.Playing && moved != 0) MovePlayer(moved);
        if ((_panel & 1) != (_previousPanel & 1)) _dirty = true;
        _previousPad = _pad; _previousPanel = _panel;
    }
}
