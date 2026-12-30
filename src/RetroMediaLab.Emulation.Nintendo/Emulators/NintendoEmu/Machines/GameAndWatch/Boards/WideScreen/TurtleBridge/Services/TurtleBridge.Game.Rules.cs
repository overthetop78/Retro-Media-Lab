using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge;

internal sealed partial class TurtleBridgeBoard
{

    private void ResetRound()
    {
        _pose = 0; _baggage = true; _jumpFrames = _jumpDirection = _tripFrames = _centerFrames = _porterTick = _porterPose = _bonusTick = 0;
        Array.Clear(_fish); Array.Clear(_turtles); Array.Clear(_turtleLoops); Array.Clear(_diveTicks);
        ReadOnlySpan<int> loops = [1,2,2,4,4,5]; for (var index = 0; index < 5; index++) _fishLoops[index] = loops[RandomChoice(6)];
    }
    private int StepMilliseconds() => 250 - (_gameB ? _score % 100 * 1000 / 1500 : 0);
    private void MovePlayer(uint pressed)
    {
        if (_jumpFrames > 0) return;
        if ((pressed & 2) != 0)
        {
            _jumpDirection = 1; _jumpFrames = Math.Max(1, StepMilliseconds() * 120 / 1000);
        }
        else if ((pressed & 1) != 0 && (_pose > 1 || _pose == 1 && !_baggage))
        {
            _pose--; _jumpDirection = -1; _jumpFrames = Math.Max(1, StepMilliseconds() * 96 / 1000);
        }
        else return;
        Tone(2048, 25); _dirty = true;
    }
    private void AnimateGame()
    {
        _tripFrames++; if (_pose == 3 && _jumpFrames == 0) _centerFrames++; else _centerFrames = 0;
        if (_tripFrames == 480 && _pose == 0) MovePlayer(2);
        if (_jumpFrames == 0 || --_jumpFrames != 0) return;
        if (_jumpDirection == 1)
        {
            if (_pose < 5) _pose++;
            else if (_baggage && _porterPose == 1) { _baggage = false; _porterPose = 2; AddPoints(3); }
        }
        if (_pose > 0 && _turtles[_pose - 1] == 2) { Miss(108); return; }
        if (_pose == 0 && !_baggage)
        {
            AddPoints(Math.Clamp(17 - _tripFrames / 60, 2, 10)); _baggage = true; _tripFrames = 0;
        }
        _dirty = true;
    }
    private void TickGame()
    {
        _porterTick++;
        if (_porterTick > 2 && (_porterTick - 3) % 14 == 0) _porterPose = _porterPose == 0 ? 1 : 0;
        for (var lane = 0; lane < 5; lane++)
        {
            if (_turtles[lane] == 1 && (_turtleLoops[lane] >= 4 || (_fish[lane] & 8) != 0)) _turtles[lane] = 0;
            else if (_turtles[lane] == 2 && ++_diveTicks[lane] == 5 || _turtles[lane] == 0 && RandomChoice(15) == 0 && (_fish[lane] & 8) == 0) { _turtles[lane] = 1; _turtleLoops[lane] = 0; }
            _turtleLoops[lane]++;
        }
        ReadOnlySpan<int> order = [1,5,2,4,3];
        for (var lane = 0; lane < 5; lane++)
        {
            if (_fishLoops[lane] == order[lane])
            {
                if ((_fish[lane] & 16) != 0)
                {
                    _turtles[lane] = 2; _diveTicks[lane] = 0;
                    if (_pose == lane + 1 && _jumpFrames == 0) { Miss(108); return; }
                }
                _fish[lane] = (_fish[lane] << 1) & 31;
                var total = 0; var spawning = false;
                for (var other = 0; other < 5; other++) { total += System.Numerics.BitOperations.PopCount((uint)_fish[other]); spawning |= (_fish[other] & 1) != 0; }
                var range = _score % 100 < 10 ? 0 : _score % 100 < 20 ? 1 : _score % 100 < 50 ? 2 : _score % 100 < 80 ? 3 : 4;
                ReadOnlySpan<int> maximums = [1,2,4,5,6]; ReadOnlySpan<int> minimums = [1,2,3,4,5];
                var spawn = RandomChoice(4) == 0;
                if (System.Numerics.BitOperations.PopCount((uint)_fish[lane]) >= 2 || spawning || total >= maximums[range]) spawn = false;
                if (total < minimums[range] && RandomChoice(3) == 0) spawn = true;
                if ((_fish[lane] & 6) != 0) spawn = false;
                if (lane == 2 && !_gameB) spawn = _centerFrames >= 7200 && _pose == 3 && _fish[lane] == 0;
                if (_bonusFrames > 0) spawn = false;
                if (spawn) _fish[lane] |= 1;
            }
            _fishLoops[lane] = _fishLoops[lane] % 5 + 1;
        }
        Tone(2048, 20);
    }
    private void DrawGame()
    {
        for (var lane = 0; lane < 5; lane++)
        {
            _display.Show("turtle" + (lane + 1) + (_turtles[lane] == 2 ? "4" : "1"));
            if (_turtles[lane] != 2) _display.Show("turtle" + (lane + 1) + (_turtles[lane] == 1 ? "2" : "3"));
            for (var row = 0; row < 5; row++) if ((_fish[lane] & (1 << row)) != 0) _display.Show("fish" + (lane + 1) + (row + 1));
        }
        var pose = _mode == TurtleBridgeMode.Miss ? 5 : _jumpFrames > 0 ? 3 : 1;
        _display.Show("player" + _pose + pose); if (_baggage) _display.Show("player" + _pose + (pose + 1));
        if (_porterPose > 0) { _display.Show("porter1"); _display.Show("porter" + (_porterPose + 1)); }
    }
}
