using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack;

internal sealed partial class FireAttackBoard
{
    private void ResetGame()
    {
        _random = 0x6d2b79f5; _lives = 3; _phaseFrames = _stepPhase = _tick = _bonusFrames = 0;
        _chance = 200;  ResetRound();
    }
    private void StartGame()
    {
        _score = 0; ResetGame(); _mode = FireAttackMode.Playing; _stepPhase = StepMilliseconds() * 60; _dirty = true;
    }
    private void AddPoints(int points)
    {
        var total = _score + points * (_bonusFrames > 0 ? 2 : 1);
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
        _mode = FireAttackMode.Miss; _phaseFrames = frames; _bonusFrames = 0; Tone(1024, 360); _dirty = true;
    }
    private void AdvanceGame()
    {
        if (_mode == FireAttackMode.Miss)
        {
            var previousFlames = Math.Min(12, 1 + (360 - _phaseFrames) / 30);
            if (--_phaseFrames > 0)
            {
                _dirty |= previousFlames != Math.Min(12, 1 + (360 - _phaseFrames) / 30);
                return;
            }
            if (_lives == 0) { _mode = FireAttackMode.GameOver; _idleSeconds = 300; }
            else {  _mode = FireAttackMode.Playing; _stepPhase = StepMilliseconds() * 60; }
            _dirty = true;
            return;
        }
        if (_mode != FireAttackMode.Playing) return;
        if (_bonusFrames > 0) _bonusFrames--;
        AnimateGame();
        if (_mode != FireAttackMode.Playing) return;
        _stepPhase -= 1000;
        if (_stepPhase > 0) return;
        _tick++; TickGame();
        if (_mode == FireAttackMode.Playing) _stepPhase += StepMilliseconds() * 60;
        _dirty = true;
    }
}
