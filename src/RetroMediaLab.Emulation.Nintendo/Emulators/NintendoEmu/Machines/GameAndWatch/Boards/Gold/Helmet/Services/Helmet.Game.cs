using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet;

internal sealed partial class HelmetBoard
{
    private void ResetGame()
    {
        Array.Clear(_tools); _pose = 1; _lives = 3; _phaseFrames = _stepFrames = _stepCount = 0;
        _toolColumn = _passedTools = _doorFrames = _shelterFrames = 0; _doorOpen = false;
        _random = 0x6d2b79f5;
    }

    private void StartGame() { ResetGame(); _score = 0; _mode = HelmetMode.Playing; _dirty = true; }

    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        if (_shelterFrames > 0) return;
        if ((pressed & 1) != 0 && _pose > 2) _pose--;
        else if ((pressed & 2) != 0)
        {
            if (_pose == 6 && _doorOpen)
            {
                _pose = 7; _shelterFrames = 15; Tone(4096, 200);
            }
            else if (_pose < 6) _pose++;
        }
        CheckCollision(); _dirty |= _pose != previousPose;
    }

    private void CheckCollision()
    {
        if (_pose is >= 2 and <= 6 && (_tools[_pose - 2] & 32) != 0)
        {
            _lives--; _mode = HelmetMode.Miss; _phaseFrames = 106;
            _pose = 8; Tone(1024, 360); _dirty = true;
        }
    }

    private void AddPoints(int points)
    {
        for (var i = 0; i < points; i++)
        {
            _score = (_score + 1) % 1000;
            if (_score is 200 or 500) _lives = 3;
        }
        if (_gameB) _bestB = Math.Max(_bestB, _score); else _bestA = Math.Max(_bestA, _score);
        _dirty = true;
    }

    private void AdvanceGame()
    {
        if (_mode == HelmetMode.Miss)
        {
            if (--_phaseFrames > 0) return;
            if (_lives == 0) { _mode = HelmetMode.GameOver; _idleSeconds = 300; }
            else { _pose = 1; _stepCount = 0; _mode = HelmetMode.Playing; }
            _dirty = true; return;
        }
        if (_mode != HelmetMode.Playing) return;
        if (_shelterFrames > 0 && --_shelterFrames == 0) { AddPoints(5); _pose = 1; _stepCount = 0; }
        if (++_doorFrames >= (_gameB ? 156 : 600)) { _doorFrames = 0; _doorOpen = !_doorOpen; _dirty = true; }
        if ((_stepFrames -= HelmetConstants.FramePhaseUnit) > 0) return;
        _stepFrames += _gameB ? Math.Max(HelmetConstants.FramePhaseUnit, HelmetConstants.GameStepPhase - _score * HelmetConstants.GameBSpeedPhasePerPoint) : HelmetConstants.GameStepPhase;
        _stepCount = Math.Min(55, _stepCount + 1);
        if (_stepCount == 55 && _pose == 1) _pose = 2;
        if (_stepCount is not (1 or 6 or 10) && _stepCount <= 10) return;
        var column = _toolColumn; _toolColumn = (_toolColumn + 1) % 5;
        var passed = (_tools[column] & 32) != 0;
        _tools[column] = (_tools[column] << 1) & 62;
        CheckCollision(); if (_mode != HelmetMode.Playing) return;
        if (passed && ++_passedTools == 3) { _passedTools = 0; AddPoints(1); }
        var total = 0; foreach (var tools in _tools) total += System.Numerics.BitOperations.PopCount((uint)tools);
        var guaranteed = total < (_pose == 1 ? 2 : 3);
        if (total <= (_pose == 1 ? 2 : 10) && (_tools[column] & 4) == 0
            && System.Numerics.BitOperations.PopCount((uint)_tools[column]) < (RandomChoice(10) == 0 ? 3 : 2)
            && (guaranteed || RandomChoice(_pose == 1 ? 10 : 5) == 0)) _tools[column] |= 2;
        Tone(column % 2 == 0 ? 2048 : 3072, 20); _dirty = true;
    }
}
