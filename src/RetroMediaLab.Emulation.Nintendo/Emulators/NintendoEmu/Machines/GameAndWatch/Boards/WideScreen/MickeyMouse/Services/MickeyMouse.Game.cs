using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse;

internal sealed partial class MickeyMouseBoard
{
    private void ResetGame()
    {
        _random = 0x6d2b79f5; _lives = 3; _phaseFrames = _stepPhase = _tick = _bonusFrames = 0;
        _chance = 200;  ResetRound();
    }
    private void StartGame()
    {
        _score = 0; ResetGame(); _mode = MickeyMouseMode.Playing; _stepPhase = StepMilliseconds() * 60; _dirty = true;
    }
    private void AddPoints(int points)
    {
        var total = _score + points;
        if (_gameB) _bestB = Math.Max(_bestB, Math.Min(999, total));
        else _bestA = Math.Max(_bestA, Math.Min(999, total));
        if (total >= _chance)
        {

            _lives = 3; _halfMisses = 0;
            _chance += _chance % 1000 == 200 ? 300 : 700;
        }
        _score = total % 1000; if (total > 999) _chance = 200;
        Tone(4096, 40); _dirty = true;
    }
    private void Miss(int frames) { _lives = Math.Max(0, _lives - 1); BeginMiss(frames); }
    private void BeginMiss(int frames)
    {
        _mode = MickeyMouseMode.Miss; _phaseFrames = frames; _bonusFrames = 0; Tone(1024, 360); _dirty = true;
    }
    private void AdvanceGame()
    {
        if (_mode == MickeyMouseMode.Miss)
        {
            var previousFailPose = Math.Min(5, 1 + (135 - _phaseFrames) / 27);
            if (--_phaseFrames > 0)
            {
                _dirty |= previousFailPose != Math.Min(5, 1 + (135 - _phaseFrames) / 27);
                return;
            }
            if (_lives == 0) { _mode = MickeyMouseMode.GameOver; _idleSeconds = 300; }
            else {  _mode = MickeyMouseMode.Playing; _stepPhase = StepMilliseconds() * 60; }
            _dirty = true;
            return;
        }
        if (_mode != MickeyMouseMode.Playing) return;
        if (_bonusFrames > 0) _bonusFrames--;
        AnimateGame();
        if (_mode != MickeyMouseMode.Playing) return;
        _stepPhase -= 1000;
        if (_stepPhase > 0) return;
        _tick++; TickGame();
        if (_mode == MickeyMouseMode.Playing) _stepPhase += StepMilliseconds() * 60;
        _dirty = true;
    }
}
