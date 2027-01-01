using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis;

internal sealed partial class SnoopyTennisBoard
{

    private void ResetRound()
    {
        Array.Clear(_incoming); Array.Clear(_returningLeft); Array.Clear(_returningRight); Array.Clear(_lucy);
        _hitConnected = false; _pose = 2; _loop = _hitFrames = _missAnimation = _spawnPhase = 0; _racketPose = 4; _spawnLane = -1;
        _firstFrames = 220 * 6 * 11 * (_score < 15 ? 2 : 1) * 60 / 1000;
    }
    private int StepMilliseconds()
    {
        ReadOnlySpan<int> speeds = [220,210,200,190,180,170,165,160,155,150]; return _gameB ? speeds[_score % 10] : 220;
    }
    private void MovePlayer(uint pressed)
    {
        if (_hitFrames > 0 && !_hitConnected) return;
        var previousPose = _pose;
        var previousRacketPose = _racketPose;
        if ((pressed & 1) != 0) _pose = Math.Max(1, _pose - 1);
        else if ((pressed & 2) != 0) _pose = Math.Min(3, _pose + 1);
        if (_pose != previousPose) { _hitFrames = 0; _hitConnected = false; _racketPose = 4; }
        if ((pressed & 4) != 0 && _hitFrames == 0)
        {
            _hitFrames = 46; _racketPose = 2; _hitConnected = false; var lane = _pose - 1;
            if ((_incoming[lane] & 2) != 0) { _incoming[lane] &= ~2; _returningLeft[lane] |= 32; AddPoints(_bonusFrames > 0 ? 5 : 2); _hitConnected = true; }
            else if (((_returningLeft[lane] | _returningRight[lane]) & 32) != 0) { _returningRight[lane] &= ~32; _returningLeft[lane] |= 32; AddPoints(_bonusFrames > 0 ? 6 : 3); _hitConnected = true; }
        }
        _dirty |= _pose != previousPose || _racketPose != previousRacketPose;
    }
    private void AnimateGame()
    {
        if (_firstFrames > 0) _firstFrames--;
        if (_hitFrames > 0 && --_hitFrames % 23 == 0) { _racketPose = Math.Min(4, _racketPose + 1); _dirty = true; }
        if (_hitFrames == 0 && _racketPose != 4) { _hitConnected = false; _racketPose = 4; _dirty = true; }
    }
    private void TickGame()
    {
        var lane = _loop % 2 == 0 ? _loop / 2 : (_loop == 1 ? 2 : _loop == 3 ? 0 : 1);
        var incomingTurn = _loop % 2 == 0; _loop = (_loop + 1) % 6;
        if (incomingTurn)
        {
            _incoming[lane] >>= 1;
            if ((_incoming[lane] & 1) != 0) { _missAnimation = 1; Miss(360); return; }
        }
        _returningRight[lane] = (_returningRight[lane] << 1) & 127; _returningLeft[lane] >>= 1;
        if (((_returningRight[lane] | _returningLeft[lane]) & 64) != 0) { _missAnimation = 1; Miss(360); return; }
        if ((_returningLeft[lane] & 8) != 0 && _lucy[lane] == 0 && _firstFrames == 0 && RandomChoice(2) == 0 && (_incoming[lane] & 30) == 0 && ((_returningLeft[lane] | _returningRight[lane]) & 48) != 48) _lucy[lane] = 1;
        if (_lucy[lane] > 0)
        {
            if (_lucy[lane] == 3) { _returningLeft[lane] &= ~2; _returningRight[lane] |= 2; }
            _lucy[lane] = _lucy[lane] == 5 ? 0 : _lucy[lane] + 1;
        }
        if (incomingTurn)
        {
            var count = 0; for (var index = 0; index < 3; index++) count += System.Numerics.BitOperations.PopCount((uint)(_incoming[index] | _returningLeft[index] | _returningRight[index]));
            ReadOnlySpan<int> randomA = [11,10,9,8,8,8,7,7,7,9]; ReadOnlySpan<int> randomB = [11,11,9,9,7,7,6,6,5,4];
            var randomness = Math.Max(4, (_gameB ? randomB : randomA)[_score % 10] - _score / 100 % 10 - _score / 1000);
            if (_spawnLane < 0 && (count == 0 || _firstFrames == 0 && RandomChoice(randomness) == 0))
            {
                _spawnLane = RandomChoice(3);
                if ((_incoming[_spawnLane] & (1 << (6 - _spawnLane))) == 0) _spawnPhase = 1; else _spawnLane = -1;
            }
            if (_spawnLane >= 0)
            {
                if (_spawnPhase == 1 && lane == _spawnLane) { _incoming[_spawnLane] |= 1 << (8 - _spawnLane); _spawnPhase = 2; }
                else if (_spawnPhase == 2) { _incoming[_spawnLane] &= ~(1 << (8 - _spawnLane)); _incoming[_spawnLane] |= 1 << (7 - _spawnLane); _spawnPhase = 3; }
                else if (_spawnPhase == 3) _spawnPhase = 4;
                else if (_spawnPhase == 4) { _spawnLane = -1; _spawnPhase = 0; }
            }
        }
        Tone(2048, 20);
    }
    private void DrawGame()
    {
        _display.Show("snoopy" + _pose + "1"); _display.Show("snoopy" + _pose + _racketPose);
        _display.Show("charlie1"); _display.Show("charlie2"); _display.Show(_spawnPhase is 2 or 3 ? "charlie4" : "charlie3");
        for (var lane = 0; lane < 3; lane++)
        {
            for (var row = 0; row <= 7 - lane; row++) if ((_incoming[lane] & (1 << row)) != 0) _display.Show("ball" + (lane + 1) + row);
            var bits = _returningLeft[lane] | _returningRight[lane];
            for (var row = 1; row <= 4; row++) if ((bits & (1 << row)) != 0) _display.Show("ball" + (lane + 4) + row);
            if ((bits & 32) != 0) _display.Show("ball" + (lane + 1) + "1");
            if ((bits & 64) != 0) _display.Show("ball" + (lane + 1) + "0");
            if (_lucy[lane] > 0) { _display.Show("lucy0"); if (_lucy[lane] >= 2) _display.Show("lucy" + (lane + 1)); if (lane > 0) _display.Show("lucy4"); }
        }
        if ((_incoming[0] & 256) != 0 || (_incoming[1] & 128) != 0 || (_incoming[2] & 64) != 0) _display.Show("ball18");
        if (_mode is SnoopyTennisMode.Miss or SnoopyTennisMode.GameOver) for (var segment = 1; segment <= 8; segment++) if (segment <= 1 + (360 - _phaseFrames) / 45) _display.Show("fail" + segment);
    }
}
