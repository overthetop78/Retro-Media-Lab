using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole;

internal sealed partial class ManholeBoard
{
    private void ResetGame()
    {
        Array.Clear(_runners);
        _pose = 1; _lives = 3; _phaseFrames = _stepFrames = _row = 0;
        _activeRow = 0; _pendingHole = -1; _pendingFrames = 0; _random = 0x6d2b79f5;
    }

    private void StartGame()
    {
        ResetGame(); _score = 0; _mode = ManholeMode.Playing; _dirty = true;
    }

    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        for (var position = 0; position < 4; position++)
            if ((pressed & (1u << position)) != 0) { _pose = position; break; }
        if (_pendingHole == _pose) { AddPoint(); _pendingHole = -1; }
        _dirty |= _pose != previousPose;
    }

    private void AddPoint()
    {
        _score = (_score + 1) % 1000;
        if (_gameB) _bestB = Math.Max(_bestB, _score); else _bestA = Math.Max(_bestA, _score);
        if (_score is 200 or 500) _lives = 3;
        Tone(4096, 40); _dirty = true;
    }

    private void AdvanceGame()
    {
        if (_mode == ManholeMode.Miss)
        {
            if (--_phaseFrames > 0) return;
            _pendingHole = -1;
            if (_lives == 0) { _mode = ManholeMode.GameOver; _idleSeconds = 300; }
            else _mode = ManholeMode.Playing;
            _dirty = true; return;
        }
        if (_mode != ManholeMode.Playing) return;
        if (_pendingHole >= 0 && --_pendingFrames <= 0)
        {
            var missedRow = _pendingHole < 2 ? 1 : 0;
            var step = _pendingHole is 0 or 3 ? 3 : 6;
            _runners[missedRow] &= ~(1 << step);
            _lives--; _mode = ManholeMode.Miss; _phaseFrames = 30;
            Tone(1024, 250); _dirty = true; return;
        }
        if ((_stepFrames -= ManholeConstants.FramePhaseUnit) > 0) return;
        // La référence alterne les deux rangées toutes les 0,5 s en Game A.
        var period = _gameB ? Math.Max(ManholeConstants.FramePhaseUnit, ManholeConstants.GameStepPhase - _score * ManholeConstants.GameBSpeedPhasePerPoint) : ManholeConstants.GameStepPhase;
        _stepFrames += period;
        var row = _row; _row ^= 1;
        if ((_runners[row] & 512) != 0) _activeRow ^= 1;
        _runners[row] = (_runners[row] << 1) & 1023;
        var hole = (_runners[row] & 8) != 0 ? (row == 0 ? 3 : 0)
            : (_runners[row] & 64) != 0 ? (row == 0 ? 2 : 1) : -1;
        if (hole >= 0)
        {
            if (_pose == hole) AddPoint();
            else { _pendingHole = hole; _pendingFrames = Math.Max(1, period / (2 * ManholeConstants.FramePhaseUnit)); }
        }
        else if (_activeRow == row && (_runners[row] & 2) == 0)
        {
            var count = System.Numerics.BitOperations.PopCount((uint)_runners[row]);
            var allowed = Math.Min(4, _score % 100 / 9);
            if (count == 0 || count <= allowed && (allowed == 0 || RandomChoice(2) == 0))
                _runners[row] |= 1;
        }
        Tone(row == 0 ? 2048 : 3072, 20); _dirty = true;
    }
}
