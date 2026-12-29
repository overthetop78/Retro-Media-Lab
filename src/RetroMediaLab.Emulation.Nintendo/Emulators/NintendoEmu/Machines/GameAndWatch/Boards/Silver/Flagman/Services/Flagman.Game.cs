using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
internal sealed partial class FlagmanBoard
{
    private int FlagAt(int position)
    {
        if (position < FlagmanConstants.StoredFlags) return _sequence[position];
        var tens = position / 10;
        var index = (tens < 8 ? 0 : 20) + (tens % 2 == 0 ? 0 : 10) + FlagmanGameTables.ReusedColumns[position % 10];
        return _sequence[index];
    }
    private int ChooseFlag() => 1 + (int)((_elapsedSamples * 32768 / FlagmanConstants.SampleRate >> 11) & 3);
    internal static int GameBBarSamples(int score) => FlagmanGameTables.GameBBarMilliseconds[Math.Min(6, score / 10)] * FlagmanConstants.SampleRate / 1000;
    private void StartGame()
    {
        _score = 0; _lives = FlagmanConstants.InitialLives; _position = _shownFlags = _bars = 0;
        Array.Clear(_sequence); _replayRound = false; PauseRound();
    }
    private void PauseRound() { _mode = FlagmanMode.RoundPause; _phaseFrames = FlagmanConstants.RoundPauseFrames; _shownFlags = _bars = 0; _dirty = true; }
    private void BeginRound()
    {
        _position = 0;
        if (_gameB)
        {
            _target = ChooseFlag(); _shownFlags = 0; _mode = FlagmanMode.AwaitInput;
            _responseSamples = (long)GameBBarSamples(_score) * 5; _bars = 5; Tone(_target);
        }
        else
        {
            if (!_replayRound && _score < FlagmanConstants.StoredFlags) _sequence[_score] = (byte)ChooseFlag();
            _replayRound = false; _mode = FlagmanMode.Sequence; _phaseFrames = 0; _shownFlags = _bars = 0;
        }
        _dirty = true;
    }
    private void GainPoint()
    {
        _score++;
        if (_score < FlagmanConstants.MaximumScore) return;
        if (_gameB) _bestB = 99; else _bestA = 99;
        _score = 0; _mode = FlagmanMode.Celebration; _phaseFrames = 180 - _clockFrames; _dirty = true;
    }
    private void Miss()
    {
        _responseSamples = 0; _lives--; _mode = FlagmanMode.Miss; _phaseFrames = 120 - _clockFrames;
        _shownFlags = 15; _bars = 0; _replayRound = true; Tone(3); _dirty = true;
    }
    private void EndGame()
    {
        if (_gameB) _bestB = Math.Max(_bestB, _score); else _bestA = Math.Max(_bestA, _score);
        _mode = FlagmanMode.GameOver; _idleSeconds = 360 - _clockSeconds % 60; _shownFlags = _bars = 0; _dirty = true;
    }
    private void HandleButtons()
    {
        var pressed = _panel & ~_previousPanel;
        if ((pressed & 8) != 0)
        {
            var pad = _pad; var panel = _panel; Reset(false); _pad = _previousPad = pad; _panel = _previousPanel = panel; return;
        }
        if (_mode is FlagmanMode.Clock or FlagmanMode.SettingClock or FlagmanMode.GameOver or FlagmanMode.BestScore)
        {
            if ((_panel & 6) != 0) { _gameB = (_panel & 4) == 0; _mode = FlagmanMode.BestScore; _dirty = true; }
            else if (_mode == FlagmanMode.BestScore && _panel == 0) StartGame();
            else if ((pressed & 1) != 0) { ShowClock(); _clockFrames = 0; }
        }
        if (_mode == FlagmanMode.SettingClock)
        {
            if (_pad == 0) _settingRepeat = 0;
            else if ((_pad & ~_previousPad) != 0 || --_settingRepeat <= 0)
            {
                if ((_pad & 1) != 0) _clockSeconds = (_clockSeconds + 3600) % 43200;
                else if ((_pad & 2) != 0) _clockSeconds = (_clockSeconds + 60) % 43200;
                _clockFrames = 0; _settingRepeat = FlagmanConstants.SettingRepeatFrames; _dirty = true;
            }
        }
        else if (_mode == FlagmanMode.GameOver) { _shownFlags = (int)_pad; _dirty |= _pad != _previousPad; }
        _previousPad = _pad; _previousPanel = _panel;
    }
    private void AdvanceGame()
    {
        switch (_mode)
        {
            case FlagmanMode.RoundPause: if (--_phaseFrames <= 0) BeginRound(); break;
            case FlagmanMode.Sequence:
                var phase = _phaseFrames++ % FlagmanConstants.CueFrames;
                if (phase == FlagmanConstants.CueLeadFrames) { _shownFlags = 1 << (FlagAt(_position) - 1); Tone(FlagAt(_position)); _dirty = true; }
                if (phase == FlagmanConstants.CueEndFrames) { _shownFlags = 0; _dirty = true; }
                if (phase == FlagmanConstants.CueFrames - 1 && ++_position > _score)
                {
                    _position = 0; _mode = FlagmanMode.AwaitInput; _responseSamples = FlagmanConstants.GameAResponseSamples; _bars = 5; _dirty = true;
                }
                break;
            case FlagmanMode.AwaitInput:
                if (_toneSamples > 0) break;
                if (_pad != 0)
                {
                    if ((_pad & (_pad - 1)) != 0) { Miss(); break; }
                    var flag = System.Numerics.BitOperations.TrailingZeroCount(_pad) + 1;
                    if (flag != ExpectedFlag) { Miss(); break; }
                    _shownFlags = (int)_pad; _mode = FlagmanMode.HeldInput;
                    Tone(_gameB ? Math.Min(4, flag == 1 ? 2 : flag == 2 ? 3 : 4) : flag);
                    if (_gameB) GainPoint(); _dirty = true;
                }
                else
                {
                    _responseSamples -= FlagmanConstants.SamplesPerFrame;
                    if (_responseSamples <= 0) { Miss(); break; }
                    var bars = (int)Math.Min(5, (_responseSamples + (_gameB ? GameBBarSamples(_score) : FlagmanConstants.GameAResponseSamples / 5) - 1)
                        / (_gameB ? GameBBarSamples(_score) : FlagmanConstants.GameAResponseSamples / 5));
                    if (bars != _bars) { _bars = bars; _dirty = true; }
                }
                break;
            case FlagmanMode.HeldInput:
                if (_pad != 0 || _toneSamples > 0) break;
                _shownFlags = 0; _dirty = true;
                if (_gameB) BeginRound();
                else if (++_position > _score) { GainPoint(); if (_mode != FlagmanMode.Celebration) PauseRound(); }
                else { _mode = FlagmanMode.AwaitInput; _bars = 5; _responseSamples = FlagmanConstants.GameAResponseSamples; }
                break;
            case FlagmanMode.Miss:
                if (--_phaseFrames <= 0) { if (_lives == 0) EndGame(); else PauseRound(); }
                else if (_toneSamples == 0) Tone((_phaseFrames / 6 & 1) == 0 ? 3 : 1);
                break;
            case FlagmanMode.Celebration:
                if (--_phaseFrames <= 0) PauseRound();
                else if (_toneSamples == 0) Tone(1 + _phaseFrames / 6 % 4);
                break;
        }
    }
    private void Tone(int flag)
    {
        _toneFrequency = FlagmanGameTables.Frequencies[flag - 1];
        _toneSamples = FlagmanConstants.SampleRate * FlagmanGameTables.ToneMilliseconds[flag - 1] / 1000; _tonePhase = 0;
    }
    private short NextSample()
    {
        if (_toneSamples == 0) return 0;
        _toneSamples--; _tonePhase = (_tonePhase + _toneFrequency * 2) % (FlagmanConstants.SampleRate * 2);
        return _tonePhase < FlagmanConstants.SampleRate ? FlagmanConstants.SpeakerLevel : (short)-FlagmanConstants.SpeakerLevel;
    }
}
