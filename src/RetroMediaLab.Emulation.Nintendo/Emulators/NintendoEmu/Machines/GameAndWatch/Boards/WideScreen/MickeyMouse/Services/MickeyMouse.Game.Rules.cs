using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse;

internal sealed partial class MickeyMouseBoard
{

    private void ResetRound()
    {
        Array.Clear(_eggs); _pose = 4; _eggTick = _halfMisses = _failSide = _failPose = _gameFrames = 0; _excludedLane = 2;
    }
    private int StepMilliseconds() => (_gameB ? 200 : 240) - _score % 100 / 10 * 15 / 2;
    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        for (var lane = 0; lane < 4; lane++) if ((pressed & (1u << lane)) != 0) { _pose = lane + 1; break; }
        _dirty |= _pose != previousPose;
    }
    private void AnimateGame() { _gameFrames++; if (_gameFrames % 300 == 0) _dirty = true; }
    private void TickGame()
    {
        Span<int> lanes = stackalloc int[4]; var count = 0;
        for (var lane = 0; lane < 4; lane++) if (_gameB || lane != _excludedLane) lanes[count++] = lane;
        var current = lanes[++_eggTick % count]; var onScreen = 0;
        for (var lane = 0; lane < 4; lane++) onScreen += System.Numerics.BitOperations.PopCount((uint)_eggs[lane]);
        var units = _score % 100; var maximum = units < 5 ? 1 : units < 11 ? 2 : units < 50 ? 3 : units < 90 ? 4 : 5;
        var spawn = _eggTick == 1 || onScreen == 0 || RandomChoice(3) == 0;
        if (onScreen < maximum && RandomChoice(3) != 0) spawn = true;
        for (var lane = 0; lane < 4; lane++) if ((_eggs[lane] & 1) != 0) spawn = false;
        if ((_eggs[current] & 2) != 0) spawn = false;
        if (_score < count - 2) spawn = onScreen == 0 && current == lanes[(_score + 1) % count];
        var final = (_eggs[current] & 16) != 0; _eggs[current] = (_eggs[current] << 1) & 31;
        if (spawn && onScreen < maximum) _eggs[current] |= 1;
        if (final)
        {
            if (_pose == current + 1) AddPoints(1);
            else
            {
                var half = (_gameFrames / 300) % 2 != 0; _halfMisses += half ? 1 : 2; _failSide = (current + 1) % 2;
                _lives = Math.Max(0, 3 - _halfMisses / 2); Array.Clear(_eggs);
                if (!_gameB) _excludedLane = (_excludedLane + 1) % 4;
                BeginMiss(135); return;
            }
        }
        Tone(2048, 20);
    }
    private void DrawGame()
    {
        _display.Show(_pose % 2 != 0 ? "playerL" : "playerR"); _display.Show("player" + _pose);
        for (var lane = 0; lane < 4; lane++) for (var row = 0; row < 5; row++) if ((_eggs[lane] & (1 << row)) != 0) _display.Show("enemy" + (lane + 1) + (row + 1));
        if ((_gameFrames / 300) % 2 != 0) _display.Show("alarm1");
        if (_mode is MickeyMouseMode.Miss or MickeyMouseMode.GameOver)
        { _display.Show("fail" + _failSide + "0"); _display.Show("fail" + _failSide + Math.Min(5, 1 + (135 - _phaseFrames) / 27)); }
    }
}
