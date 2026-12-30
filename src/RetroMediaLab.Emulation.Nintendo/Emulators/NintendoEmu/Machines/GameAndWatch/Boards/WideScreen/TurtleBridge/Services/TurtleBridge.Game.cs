using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge;

internal sealed partial class TurtleBridgeBoard
{
    private void ResetGame()
    {
        _random = 0x6d2b79f5; _lives = 3; _phaseFrames = _stepPhase = _tick = _bonusFrames = 0;
        _chance = 200;  ResetRound();
    }
    private void StartGame()
    {
        _score = 0; ResetGame(); _mode = TurtleBridgeMode.Playing; _stepPhase = StepMilliseconds() * 60; _dirty = true;
    }
    private void AddPoints(int points)
    {
        var total = _score + points;
        if (_gameB) _bestB = Math.Max(_bestB, Math.Min(999, total));
        else _bestA = Math.Max(_bestA, Math.Min(999, total));
        if (total >= _chance)
        {
            _bonusFrames = (20 + RandomChoice(5) * 5) * 60;
            _lives = 3;
            _chance += _chance % 1000 == 200 ? 300 : 700;
        }
        _score = total % 1000; if (total > 999) _chance = 200;
        Tone(4096, 40); _dirty = true;
    }
    private void Miss(int frames) { _lives = Math.Max(0, _lives - 1); BeginMiss(frames); }
    private void BeginMiss(int frames)
    {
        _mode = TurtleBridgeMode.Miss; _phaseFrames = frames; _bonusFrames = 0; Tone(1024, 360); _dirty = true;
    }
    private void AdvanceGame()
    {
        if (_mode == TurtleBridgeMode.Miss)
        {
            _dirty = true;
            if (--_phaseFrames > 0) return;
            if (_lives == 0) { _mode = TurtleBridgeMode.GameOver; _idleSeconds = 300; }
            else { _pose = 0; _baggage = true; _tripFrames = _jumpFrames = _centerFrames = 0; _mode = TurtleBridgeMode.Playing; _stepPhase = StepMilliseconds() * 60; }
            return;
        }
        if (_mode != TurtleBridgeMode.Playing) return;
        if (_bonusFrames > 0) _bonusFrames--;
        AnimateGame();
        if (_mode != TurtleBridgeMode.Playing) return;
        _stepPhase -= 1000;
        if (_stepPhase > 0) return;
        _tick++; TickGame();
        if (_mode == TurtleBridgeMode.Playing) _stepPhase += StepMilliseconds() * 60;
        _dirty = true;
    }
}
