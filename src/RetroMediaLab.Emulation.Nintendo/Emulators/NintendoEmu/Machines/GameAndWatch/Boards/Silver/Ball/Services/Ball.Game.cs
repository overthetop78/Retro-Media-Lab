using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
internal sealed partial class BallBoard
{
    internal static int Period(int score, bool gameB)
    {
        var catches = gameB ? score / 10 : score;
        if (!gameB && catches < 10) return catches < 5 ? 30 : 25;
        var hundreds = catches / 100;
        var tens = catches / 10 % 10;
        return Math.Max(BallGameConstants.MinimumPeriod, (hundreds >= 4 ? 8 : 18 - 2 * hundreds) - tens);
    }
    private long StepSamples() => (long)BallConstants.SampleRate *
        (BallGameConstants.PassCycles * Period(_score, _gameB) + BallGameConstants.StepCycles) / BallGameConstants.ReferenceCyclesPerSecond;
    private void StartGame()
    {
        _mode = BallMode.Playing; _score = 0; _pose = 2; _turn = 0; _lastMoved = -1;
        _positions[0] = _gameB ? 1 : -1; _positions[1] = 10; _positions[2] = 1;
        _directions[0] = 1; _directions[1] = -1; _directions[2] = 1;
        _stepSamples = StepSamples(); _dirty = true;
    }
    private void StepGame()
    {
        var ball = _gameB ? _turn : _turn + 1;
        _turn = (_turn + 1) % (_gameB ? 3 : 2);
        _lastMoved = ball; _previousPlace = _positions[ball];
        _positions[ball] += _directions[ball];
        var end = BallGameTables.LastPlace[ball];
        if (_positions[ball] == 0 || _positions[ball] == end + 1)
        {
            _mode = BallMode.GameOver;
            if (_gameB) _bestB = Math.Max(_bestB, _score); else _bestA = Math.Max(_bestA, _score);
            _idleSeconds = BallGameConstants.IdleMinutes * 60 - _clockSeconds % 60;
            _toneSamples = _queuedToneSamples = 0;
            QueueTone(BallGameConstants.CrushFrequency, BallGameConstants.CrushMilliseconds);
        }
        else
        {
            QueueTone(BallGameTables.Frequencies[ball], BallGameConstants.StepToneMilliseconds);
            _stepSamples += StepSamples(); CheckCatches();
        }
        _dirty = true;
    }
    private void CheckCatches()
    {
        for (var ball = _gameB ? 0 : 1; ball < 3; ball++)
        {
            var left = _positions[ball] == 1 && _directions[ball] < 0 && _pose == ball;
            var right = _positions[ball] == BallGameTables.LastPlace[ball] && _directions[ball] > 0 && _pose == 2 - ball;
            if (!left && !right) continue;
            _directions[ball] = -_directions[ball];
            _score = (_score + (_gameB ? 10 : 1)) % BallGameConstants.MaximumScore;
            _stepSamples = Math.Max(1, _stepSamples - (long)BallConstants.SampleRate * BallGameConstants.PassCycles *
                BallGameConstants.CatchPasses / BallGameConstants.ReferenceCyclesPerSecond);
            QueueTone(BallGameConstants.CatchFrequency, BallGameConstants.CatchMilliseconds); _dirty = true;
        }
    }
    private void HandleButtons()
    {
        var panelPressed = _panel & ~_previousPanel;
        if ((panelPressed & 8) != 0)
        {
            var pad = _pad; var panel = _panel; Reset(false);
            _pad = _previousPad = pad; _panel = _previousPanel = panel; return;
        }
        if (_mode != BallMode.Playing)
        {
            if ((_panel & 6) != 0)
            {
                _gameB = (_panel & 4) == 0; _mode = BallMode.BestScore; _dirty = true;
            }
            else if (_mode == BallMode.BestScore) StartGame();
            else if ((panelPressed & 1) != 0) { ShowClock(); _clockFrames = 0; }
        }
        if (_mode == BallMode.SettingClock)
        {
            var pressed = _pad & ~_previousPad;
            if (_pad == 0) _settingRepeat = 0;
            else if (pressed != 0 || --_settingRepeat <= 0)
            {
                if ((_pad & 2) != 0) _clockSeconds = (_clockSeconds + 60) % BallClockConstants.SecondsPerCycle;
                else if ((_pad & 1) != 0) _clockSeconds = (_clockSeconds + 3600) % BallClockConstants.SecondsPerCycle;
                _clockFrames = 0; _settingRepeat = BallGameConstants.SettingRepeatFrames; _dirty = true;
            }
        }
        else if (_mode is BallMode.Playing or BallMode.GameOver)
        {
            var pressed = _pad & ~_previousPad;
            if (_pad == 1 && (pressed & 1) != 0) _pose = Math.Min(2, _pose + 1);
            if (_pad == 2 && (pressed & 2) != 0) _pose = Math.Max(0, _pose - 1);
            if (pressed != 0) { if (_mode == BallMode.Playing) CheckCatches(); _dirty = true; }
        }
        _previousPad = _pad; _previousPanel = _panel;
    }
    private void QueueTone(int frequency, int milliseconds)
    {
        var samples = BallConstants.SampleRate * milliseconds / 1000;
        if (_toneSamples > 0) { _queuedToneFrequency = frequency; _queuedToneSamples = samples; return; }
        _toneFrequency = frequency; _toneSamples = samples; _tonePhase = 0;
    }
    private short NextSample()
    {
        if (_toneSamples == 0)
        {
            if (_queuedToneSamples == 0) return 0;
            _toneFrequency = _queuedToneFrequency; _toneSamples = _queuedToneSamples; _queuedToneSamples = 0; _tonePhase = 0;
        }
        _tonePhase = (_tonePhase + _toneFrequency * 2) % (BallConstants.SampleRate * 2);
        _toneSamples--;
        return _tonePhase < BallConstants.SampleRate ? BallConstants.SpeakerLevel : (short)-BallConstants.SpeakerLevel;
    }
}
