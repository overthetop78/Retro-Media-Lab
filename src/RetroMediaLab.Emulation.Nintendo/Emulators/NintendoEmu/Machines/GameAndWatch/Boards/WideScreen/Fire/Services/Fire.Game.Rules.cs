using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Fire.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Fire;

internal sealed partial class FireBoard
{

    private void ResetRound()
    {
        Array.Clear(_jumpers); _pose = 1; _loop = 0; _gap = 22;
        _lowerCounter = _lowerDelay = _flameFrames = _flamePose = _deathPose = 0;
    }
    private int StepMilliseconds() => Math.Max(130, 200 - _score % 100 / 10 * 5);
    private void Catch(int index) { if (_jumpers[index] != 1) return; _jumpers[index] = 2; AddPoints(1); }
    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        if ((pressed & 1) != 0) _pose = Math.Max(1, _pose - 1);
        else if ((pressed & 2) != 0) _pose = Math.Min(3, _pose + 1);
        Catch(_pose == 1 ? 5 : _pose == 2 ? 13 : 19); _dirty |= _pose != previousPose;
    }
    private void AnimateGame() { if (++_flameFrames >= 36) { _flameFrames = 0; _flamePose = (_flamePose + 1) % 16; _dirty = true; } }
    private bool MoveSection(int first, int last, int catchPose, int previousPose)
    {
        if (first > 0 && _jumpers[first] == 1 && _pose != previousPose) { _jumpers[first] = 0; _deathPose = previousPose; Miss(84); return false; }
        for (var index = last; index > first; index--) _jumpers[index] = index > 1 ? _jumpers[index - 1] == 0 ? 0 : 1 : 0;
        if (_pose == catchPose && last is 5 or 13 or 19) Catch(last);
        if (first > 0) _jumpers[first] = 0;
        return true;
    }
    private void TickGame()
    {
        if (_loop == 0 && _jumpers[0] != 0 && _jumpers[2] == 0 && _jumpers[3] == 0 && _jumpers[4] == 0 && _jumpers[5] == 0 && _lowerCounter >= _lowerDelay) { _jumpers[0] = 0; _jumpers[3] = 1; }
        if (_loop == 0) { if (!MoveSection(0, 5, 1, 0) || !MoveSection(19, 23, 0, 3)) return; }
        else if (_loop == 1) { if (!MoveSection(13, 19, 3, 2)) return; }
        else if (!MoveSection(5, 13, 2, 1)) return;
        _loop = (_loop + 1) % 3;
        var count = 0; for (var index = 0; index < _jumpers.Length; index++) if (_jumpers[index] > 0) count++;
        ReadOnlySpan<int> limitsA = [0,10,20,40,60,70,85]; ReadOnlySpan<int> limitsB = [0,8,18,30,50,75,90];
        var limits = _gameB ? limitsB : limitsA; var range = 0;
        while (range + 1 < limits.Length && _score % 100 >= limits[range + 1]) range++;
        var maximum = Math.Max(1, range) + _score / 100;
        var spawn = count == 0 || _gap == 0 && count < maximum;
        if (_jumpers[9] != 0 || _jumpers[0] != 0) spawn = false;
        if (spawn)
        {
            var difficulty = Math.Max(0, _score / 100 - 4); var gapMaximum = Math.Max(1, 10 - (_gameB ? 2 : 1) - difficulty - _score % 100 / 35);
            _gap = !_gameB && _score % 100 < 5 && _score < 600 || _gameB && _score < 3 ? 22 : RandomChoice(gapMaximum) + 3;
            if (_gameB && (_score < 6 || RandomChoice(2) != 0)) { _jumpers[0] = 1; _lowerCounter = 0; _lowerDelay = _score < 5 ? 0 : RandomChoice(4) + 1; }
            else _jumpers[1] = 1;
        }
        if (_loop == 0) { _gap = Math.Max(0, _gap - 1); if (_jumpers[0] != 0) _lowerCounter++; }
        Tone(2048, 20);
    }
    private void DrawGame()
    {
        _display.Show("player" + _pose); _display.Show("ambulance");
        for (var index = 0; index < _jumpers.Length; index++) if (_jumpers[index] != 0) _display.Show("jumper" + index);
        ReadOnlySpan<int> flames = [0,1,3,6,12,8,0,1,2,4,9,2,5,10,4,8];
        for (var flame = 0; flame < 4; flame++) if ((flames[_flamePose] & (1 << flame)) != 0) _display.Show("flame" + (flame + 1));
        if (_mode is FireMode.Miss or FireMode.GameOver) _display.Show("death" + _deathPose);
    }
}
