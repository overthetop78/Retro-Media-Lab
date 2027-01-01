using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis;

internal sealed partial class SnoopyTennisBoard
{
    private void ResetGame()
    {
        _random = 0x6d2b79f5; _lives = 3; _phaseFrames = _stepPhase = _tick = _bonusFrames = 0;
        _chance = 200;  ResetRound();
    }
    private void StartGame()
    {
        _score = 0; ResetGame(); _mode = SnoopyTennisMode.Playing; _stepPhase = StepMilliseconds() * 60; _dirty = true;
    }
    private void AddPoints(int points)
    {
        var total = _score + points;
        if (_gameB) _bestB = Math.Max(_bestB, Math.Min(9999, total));
        else _bestA = Math.Max(_bestA, Math.Min(9999, total));
        if (total >= _chance)
        {
            _bonusFrames = _lives == 3 ? (50 + RandomChoice(20)) * 60 : 0;
            _lives = 3;
            _chance += _chance % 1000 == 200 ? 300 : 700;
        }
        _score = total % 10000; if (total > 9999) _chance = 200;
        Tone(4096, 40); _dirty = true;
    }
    private void Miss(int frames) { _lives = Math.Max(0, _lives - 1); BeginMiss(frames); }
    private void BeginMiss(int frames)
    {
        _mode = SnoopyTennisMode.Miss; _phaseFrames = frames; _bonusFrames = 0; Tone(1024, 360); _dirty = true;
    }
    private void AdvanceGame()
    {
        if (_mode == SnoopyTennisMode.Miss)
        {
            var previousFailSegments = Math.Min(8, 1 + (360 - _phaseFrames) / 45);
            if (--_phaseFrames > 0)
            {
                _dirty |= previousFailSegments != Math.Min(8, 1 + (360 - _phaseFrames) / 45);
                return;
            }
            if (_lives == 0) { _mode = SnoopyTennisMode.GameOver; _idleSeconds = 300; }
            else { ResetRound(); _mode = SnoopyTennisMode.Playing; _stepPhase = StepMilliseconds() * 60; }
            _dirty = true;
            return;
        }
        if (_mode != SnoopyTennisMode.Playing) return;
        if (_bonusFrames > 0) _bonusFrames--;
        AnimateGame();
        if (_mode != SnoopyTennisMode.Playing) return;
        _stepPhase -= 1000;
        if (_stepPhase > 0) return;
        _tick++; TickGame();
        if (_mode == SnoopyTennisMode.Playing) _stepPhase += StepMilliseconds() * 60;
        _dirty = true;
    }
}
