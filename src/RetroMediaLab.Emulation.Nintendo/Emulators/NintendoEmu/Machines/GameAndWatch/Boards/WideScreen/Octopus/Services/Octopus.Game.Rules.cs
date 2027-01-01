using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Octopus.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Octopus;

internal sealed partial class OctopusBoard
{

    private void ResetRound()
    {
        Array.Clear(_arms); _targets.AsSpan().Fill(0); _pose = 6; _treasure = false; _alternateArm = true;
        for (var arm = 0; arm < 4; arm++) _targets[arm] = arm + 3;
        _armTick = _idleTicks = _collectFrames = _collectStep = _depositFrames = _depositStep = 0;
    }
    private int StepMilliseconds() => (_gameB ? 200 : 250) - _score % 100 * 1000 / 1800;
    private bool InCollision()
    {
        if (_pose < 4) return _arms[_pose - 1] == _pose + 2;
        return _pose == 4 ? _arms[3] == 4 && !_alternateArm : _pose == 5 && _arms[3] == 6 && _alternateArm;
    }
    private void MovePlayer(uint pressed)
    {
        if (_depositFrames > 0 || _collectFrames > 0 && (pressed & 1) == 0) return;
        var previousPose = _pose; var previousCollectStep = _collectStep;
        if ((pressed & 1) != 0) { _collectFrames = 0; _collectStep = 0; }
        if ((pressed & 1) != 0 && (_pose < 5 || _pose == 5 && _treasure))
        {
            _pose++; if (InCollision()) Miss(222);
            else if (_pose == 6) { _depositStep = 0; _depositFrames = 20; }
        }
        else if ((pressed & 2) != 0)
        {
            if (InCollision()) Miss(222);
            else if (_pose > 1) _pose--;
            else { _collectStep = 0; _collectFrames = 11; }
        }
        _dirty |= _pose != previousPose || _collectStep != previousCollectStep;
    }
    private void AnimateGame()
    {
        if (_collectFrames > 0 && --_collectFrames == 0)
        {
            _collectStep++;
            if (_collectStep == 3) { _treasure = true; AddPoints(1); }
            if (_collectStep < 4) _collectFrames = 11;
            _dirty = true;
        }
        if (_depositFrames > 0 && --_depositFrames == 0)
        {
            _depositStep++; _treasure = _depositStep % 2 == 0; AddPoints(1);
            if (_depositStep < 3) _depositFrames = 19;
            _dirty = true;
        }
    }
    private void TickGame()
    {
        if (_depositFrames > 0) return;
        ReadOnlySpan<int> order = [0,3,1,2]; var arm = order[++_armTick % 4]; var size = arm + 3;
        if (arm == 3) size = _alternateArm ? 6 : 4;
        if (_arms[arm] == _targets[arm]) _targets[arm] = _targets[arm] == 0 ? size : 0;
        if (_targets[arm] > 0 && _arms[arm] < size) _arms[arm] += arm == 3 && _alternateArm && _arms[arm] == 1 ? 4 : 1;
        else if (_targets[arm] == 0 && _arms[arm] > 0) _arms[arm] -= arm == 3 && _alternateArm && _arms[arm] == 5 ? 4 : 1;
        if (arm == 3 && _arms[arm] == 0) _alternateArm = !_alternateArm;
        if (++_idleTicks == 36 && _pose == 6) _pose = 5;
        if (InCollision()) Miss(222); else Tone(2048, 20);
    }
    private void DrawGame()
    {
        _display.Show("octopus-body");
        for (var arm = 0; arm < 4; arm++) for (var part = 1; part <= _arms[arm]; part++)
            if (arm != 3 || !_alternateArm || part is 1 or 5 or 6) _display.Show("octopus" + (arm + 1) + part);
        for (var life = 1; life < _lives; life++) _display.Show("lives" + life);
        if (_mode is OctopusMode.Miss or OctopusMode.GameOver)
        { _display.Show("death1"); _display.Show(_phaseFrames % 48 < 24 ? "death2" : "death3"); return; }
        _display.Show("player" + _pose + "-body");
        if (_treasure) _display.Show("player" + _pose + "-bag");
        if (_pose == 1) _display.Show("player1-hand" + (_collectStep == 1 ? 2 : _collectStep == 3 ? 3 : 1));
        if (_pose == 6) _display.Show("player6-hand1");
    }
}
