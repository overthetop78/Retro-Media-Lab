using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack;

internal sealed partial class FireAttackBoard
{

    private void ResetRound()
    {
        Array.Clear(_enemies); Array.Clear(_hitAnimations); _pose = 4; _loop = _hitFrames = _hitPose = _missLane = 0;
        _excludedLane = _gameB ? -1 : RandomChoice(2);
    }
    private int StepMilliseconds()
    {
        var units = _score % 100; var range = units < (_gameB ? 30 : 20) ? 0 : units < (_gameB ? 50 : 40) ? 1 : units < (_gameB ? 70 : 60) ? 2 : units < (_gameB ? 90 : 80) ? 3 : 4;
        return (_gameB ? 220 : 240) - range * 10;
    }
    private void MovePlayer(uint pressed)
    {
        if (_hitFrames > 0) return;
        var previousPose = _pose;
        var previousHitFrames = _hitFrames;
        for (var lane = 0; lane < 4; lane++) if ((pressed & (1u << lane)) != 0)
        {
            if (_pose == lane + 1) { _hitFrames = 15; _hitPose = lane; }
            else _pose = lane + 1;
            break;
        }
        _dirty |= _pose != previousPose || _hitFrames != previousHitFrames;
    }
    private void Hit(int lane)
    {
        if ((_enemies[lane] & 16) == 0 || _hitAnimations[lane] > 0) return;
        _enemies[lane] &= ~48; _hitAnimations[lane] = lane < 2 ? 4 : 2; AddPoints(2); Tone(4096, 40);
    }
    private void AnimateGame()
    {
        if (_hitFrames > 0 && --_hitFrames == 0) { Hit(_hitPose); _dirty = true; }
    }
    private void TickGame()
    {
        ReadOnlySpan<int> order = [2,1,3,0]; var lane = order[_loop]; _loop = (_loop + 1) % 4;
        if (_hitAnimations[lane] > 0) { _hitAnimations[lane]--; return; }
        if ((_enemies[lane] & 16) != 0 && _pose == lane + 1 && _hitFrames > 0) Hit(lane);
        if (lane < 2 && (_enemies[lane] & 16) != 0) { _missLane = lane; _excludedLane = _gameB ? -1 : RandomChoice(4); Miss(360); return; }
        _enemies[lane] = (_enemies[lane] << 1) & 63;
        var total = 0; var spawned = false;
        foreach (var bits in _enemies) { total += System.Numerics.BitOperations.PopCount((uint)bits); spawned |= (bits & 1) != 0; }
        var spawn = false;
        if (lane >= 2)
        {
            if (total == 0) spawn = true;
            if (!spawned)
            {
                if (total < (_score < 100 ? 1 : 2) || RandomChoice(3) == 0) spawn = true;
                if (total >= (_score <= 2 ? 1 : 3) || System.Numerics.BitOperations.PopCount((uint)_enemies[lane]) == 2 || (_enemies[lane] & 2) != 0) spawn = false;
            }
        }
        else if (!spawned && _score >= (_gameB ? 2 : 4))
        {
            if (total == 0 || total < (_score < 100 ? 4 : 5) && RandomChoice(3) == 0) spawn = true;
            if (_enemies[lane] != 0) spawn = false;
        }
        if (lane == _excludedLane) spawn = false;
        if (spawn) _enemies[lane] |= 1;
        if (lane >= 2 && (_enemies[lane] & 32) != 0) { _missLane = lane; Miss(360); return; }
        Tone(2048, 20);
    }
    private void DrawGame()
    {
        var playerRow = _pose <= 2 ? 2 : 1; var playerColumn = (_pose - 1) % 2 + 1;
        _display.Show("player" + playerRow + playerColumn + "1"); _display.Show("player" + playerRow + playerColumn + (_hitFrames > 0 ? "3" : "2"));
        for (var lane = 0; lane < 4; lane++)
        {
            var prefix = lane < 2 ? "chief" : "brave"; var column = lane % 2 + 1;
            for (var row = 0; row < (lane < 2 ? 5 : 6); row++) if ((_enemies[lane] & (1 << row)) != 0) _display.Show(prefix + column + (row + 1));
            if (lane >= 2 && (_enemies[lane] & 48) != 0) _display.Show(prefix + column + "7");
            if (lane < 2 && (_enemies[lane] & 3) != 0) _display.Show(prefix + column + "6");
            if (_hitAnimations[lane] > 0) _display.Show(prefix + column + (lane < 2 ? 10 - _hitAnimations[lane] : 8));
        }
        if (_mode is FireAttackMode.Miss or FireAttackMode.GameOver) for (var flame = 1; flame <= 12; flame++) if (flame <= 1 + (360 - _phaseFrames) / 30) _display.Show("flame" + flame);
    }
}
