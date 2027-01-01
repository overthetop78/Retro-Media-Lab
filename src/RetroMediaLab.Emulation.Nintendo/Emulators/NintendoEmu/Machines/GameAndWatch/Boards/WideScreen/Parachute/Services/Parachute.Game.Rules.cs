using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Parachute.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Parachute;

internal sealed partial class ParachuteBoard
{

    private void ResetRound()
    {
        Array.Clear(_paras); _pose = 2; _loop = 1; _palmCounter = 0;
        _sharkLoop = 1; _sharkPose = 0; _helicopter = 4; _spawnFlip = false;
    }
    private int StepMilliseconds() => Math.Max(165, (200 - _score / 100 * 5) * 11 / 10);
    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        if ((pressed & 1) != 0) _pose = Math.Max(1, _pose - 1);
        else if ((pressed & 2) != 0) _pose = Math.Min(3, _pose + 1);
        Rescue(); _dirty |= _pose != previousPose;
    }
    private bool Rescue()
    {
        var index = (_pose - 1) * 7 + 6;
        if (_paras[index] != 1) return false;
        _paras[index] = 2; AddPoints(1); _stepPhase += 120 * 60; return true;
    }
    private void TickGame()
    {
        for (var lane = 0; lane < 3; lane++)
            if (_paras[lane * 7 + 6] == 1 && _pose != lane + 1)
            { _paras[lane * 7 + 6] = 0; _missPose = 3 - lane; Miss(167); return; }
        if (_loop == 1)
        {
            if (_sharkLoop == 10) _sharkPose = 2;
            else if (_sharkPose is >= 2 and < 6) _sharkPose++; else _sharkPose = 0;
            _sharkLoop = _sharkLoop % 15 + 1;
        }
        _helicopter = _helicopter == 4 ? 2 : _helicopter + 1;
        for (var lane = 0; lane < 3; lane++) if (_paras[lane * 7 + 6] == 2) _paras[lane * 7 + 6] = 0;
        Rescue();
        if (_loop == 3 && _gameB)
        {
            if (_paras[21] == 1)
            {
                _paras[21] = 0; _palmCounter++;
                if (RandomChoice(3) == 0 && _paras[17] == 0 && _paras[18] == 0 && _paras[19] == 0 && _palmCounter >= 2) _paras[18] = 1;
                else _paras[22] = 1;
            }
            else if (_paras[22] == 1) { _paras[22] = 0; _paras[21] = 1; }
            else if (_paras[18] == 1 && RandomChoice(2) == 0) { _paras[18] = 0; _paras[21] = 1; _palmCounter = 0; }
        }
        var column = _loop - 1; var offset = column * 7;
        for (var row = 6; row > column; row--) _paras[offset + row] = _paras[offset + row - 1];
        _paras[offset + column] = 0; _spawnFlip = !_spawnFlip;
        if (_spawnFlip)
        {
            ReadOnlySpan<int> thresholds = [0,4,8,10,14,18,20,24,28,44,47,56,66,68,75,77,85,88,94,100];
            ReadOnlySpan<int> counts = [0,1,2,1,2,3,2,3,4,3,4,5,4,5,4,5,4,5,4,5];
            var range = 0; while (range + 1 < thresholds.Length && _score % 100 >= thresholds[range + 1]) range++;
            ReadOnlySpan<int> extra = [0,1,1,1,1,2,2,2,3,3];
            var maximum = Math.Min(6, counts[range] + extra[_score / 100]); var count = 0;
            for (var index = 0; index < 21; index++) if (_paras[index] != 0) count++;
            if (count == 0 || count < maximum && RandomChoice(5) < 2) _paras[offset + column] = 1;
            if (_paras[offset + column + 1] > 0) _paras[offset + column] = 0;
            for (var lane = 0; lane < 3; lane++) if (lane != column && _paras[lane * 7 + lane] > 0) _paras[offset + column] = 0;
            if (column == 2 && _gameB && (_paras[21] == 1 || _paras[22] == 1) && RandomChoice(5) < 2) _paras[16] = 0;
        }
        Rescue(); _loop = _loop % 3 + 1; Tone(2048, 20);
    }
    private void DrawGame()
    {
        _display.Show("player" + _pose); _display.Show("helicopter0");
        if (_helicopter is 3 or 4) _display.Show("helicopter1");
        if (_helicopter is 2 or 4) _display.Show("helicopter2");
        for (var lane = 0; lane < 4; lane++) for (var row = 0; row < 7; row++)
            if (_paras[lane * 7 + row] != 0) _display.Show("para" + (lane + 1) + (row + 1));
        if (_sharkPose > 0) _display.Show("shark" + _sharkPose);
        if (_mode is ParachuteMode.Miss or ParachuteMode.GameOver) _display.Show("drown" + _missPose);
    }
}
