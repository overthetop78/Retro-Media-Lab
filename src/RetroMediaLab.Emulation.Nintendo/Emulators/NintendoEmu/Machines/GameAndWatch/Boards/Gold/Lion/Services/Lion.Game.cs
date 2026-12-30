using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion;

internal sealed partial class LionBoard
{
    private void ResetGame()
    {
        Array.Clear(_lionRows); Array.Clear(_lionColumns); Array.Clear(_lionPhases);
        _pose = _rightPose = 2; _lives = 3; _phaseFrames = _stepFrames = _activeLion = 0;
        _escapeLion = -1; _escapeFrames = 0; _committedEscape = false; _random = 0x6d2b79f5;
    }

    private void PlaceLions()
    {
        Array.Clear(_lionPhases);
        _lionRows[0] = _gameB ? 3 : 2; _lionColumns[0] = _gameB ? 4 : 3;
        _lionRows[1] = 2; _lionColumns[1] = _gameB ? 3 : 4;
        _lionRows[2] = _gameB ? 1 : 0; _lionColumns[2] = _gameB ? 4 : 0;
        _escapeLion = -1; _activeLion = 0;
    }

    private void StartGame()
    {
        ResetGame(); PlaceLions(); _score = 0; _stepFrames = 36;
        _mode = LionMode.Playing; _dirty = true;
    }

    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose; var previousRightPose = _rightPose;
        if ((pressed & 1) != 0) _pose = Math.Min(3, _pose + 1);
        else if ((pressed & 2) != 0) _pose = Math.Max(1, _pose - 1);
        else if ((pressed & 4) != 0) _rightPose = Math.Min(3, _rightPose + 1);
        else if ((pressed & 8) != 0) _rightPose = Math.Max(1, _rightPose - 1);
        _dirty |= _pose != previousPose || _rightPose != previousRightPose;
    }

    private bool MoveLion(int lion, int depth = 0)
    {
        if (depth >= 3) return false;
        var row = _lionRows[lion]; var column = _lionColumns[lion];
        if (column == 3 && row > 1) row--;
        else if (column == 3) column++;
        else if (column == 4 && row < 3) row++;
        else if (column == 4) column--;
        else return false;
        for (var other = 0; other < (_gameB ? 3 : 2); other++)
            if (other != lion && _lionRows[other] == row && _lionColumns[other] == column
                && !MoveLion(other, depth + 1)) return false;
        _lionRows[lion] = row; _lionColumns[lion] = column; Tone(3072, 20); return true;
    }

    private void AdvanceGame()
    {
        if (_mode == LionMode.Miss)
        {
            if (--_phaseFrames > 0) return;
            if (_lives == 0) { _mode = LionMode.GameOver; _idleSeconds = 300; }
            else { _pose = _rightPose = 2; PlaceLions(); _mode = LionMode.Playing; }
            _dirty = true; return;
        }
        if (_mode != LionMode.Playing) return;
        if (_escapeLion >= 0)
        {
            if ((_escapeFrames -= LionConstants.FramePhaseUnit) > 0) return;
            _escapeFrames += LionConstants.EscapeStepPhase;
            var lion = _escapeLion; var column = _lionColumns[lion];
            if (_lionPhases[lion] > 0)
            {
                _lionColumns[lion] += column < 3 ? 1 : -1;
                if (--_lionPhases[lion] == 0) _escapeLion = -1;
            }
            else if (column is 1 or 6)
            {
                if ((column == 1 ? _pose : _rightPose) == _lionRows[lion])
                {
                    _score = (_score + 2) % 1000;
                    if (_gameB) _bestB = Math.Max(_bestB, _score); else _bestA = Math.Max(_bestA, _score);
                    if (_score is 200 or 500) _lives = 3;
                    _lionPhases[lion] = 2; Tone(4096, 40);
                }
                else
                {
                    _lives--; _lionColumns[lion] = column == 1 ? 0 : 7; _lionRows[lion] = 1;
                    if (column == 1) _pose = 4; else _rightPose = 4;
                    _mode = LionMode.Miss; _phaseFrames = 100; Tone(1024, 360);
                }
            }
            else if (!_committedEscape && column is 2 or 5)
            {
                _lionColumns[lion] += column == 2 ? 1 : -1; _escapeLion = -1;
            }
            else _lionColumns[lion] += column <= 3 ? -1 : 1;
            _dirty = true; return;
        }
        if (--_stepFrames > 0) return;
        _stepFrames = 36;
        var active = _activeLion; _activeLion = (_activeLion + 1) % (_gameB ? 3 : 2);
        if (RandomChoice(3) != 0) MoveLion(active);
        else { _escapeLion = active; _escapeFrames = LionConstants.EscapeStepPhase; _committedEscape = RandomChoice(2) == 0; Tone(2048, 60); }
        _dirty = true;
    }
}
