using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Popeye.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Popeye;

internal sealed partial class PopeyeBoard
{

    private void ResetRound()
    {
        Array.Clear(_food); _pose = 2; _seed = RandomChoice(3); _loop = _seed + 1;
        _halfMiss = _dropped = _blutoLoop = 0; _blutoSide = 3; _olivePose = 2; _previousRate = 197;
    }
    private int StepMilliseconds()
    {
        ReadOnlySpan<int> first = [590,590,590,590,590,590,580,580,580,570];
        ReadOnlySpan<int> middle = [580,580,580,570,570,550,540,530,530,540];
        ReadOnlySpan<int> last = [540,520,490,480,470,440,420,410,380,350];
        ReadOnlySpan<int> split = [74,58,52,45,42,40,38,32,26,20];
        var h = _score / 100; var n = _score % 100; var pivot = split[h];
        var rate = n <= pivot ? first[h] + (middle[h] - first[h]) * n / pivot : middle[h] + (last[h] - middle[h]) * (n - pivot) / (100 - pivot);
        _previousRate = Math.Max(100, (_previousRate * 3 + rate / 3 + 5) / 4); return _previousRate;
    }
    private bool CatchFood()
    {
        var index = (_pose - 1) * 8 + 7;
        if (_food[index] != 1 && _food[index] != 3) return false;
        _food[index] = 2; AddPoints(1); _stepPhase += 7200; return true;
    }
    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        if ((pressed & 1) != 0) _pose = Math.Min(3, _pose + 1);
        else if ((pressed & 2) != 0) _pose = Math.Max(1, _pose - 1);
        if (_blutoLoop == 6 && _pose == _blutoSide) Miss(116); else CatchFood();
        _dirty |= _pose != previousPose;
    }
    private void TickGame()
    {
        for (var lane = 0; lane < 3; lane++) if (_food[lane * 8 + 7] == 2) _food[lane * 8 + 7] = 0;
        var next = _loop % 3 + 1; var missed = (next - 1) * 8 + 7;
        if (_food[missed] == 1 && _pose != next)
        {
            _food[missed] = 0; _halfMiss ^= 1; _dropped |= 1 << (next - 1);
            if (_halfMiss == 0) { _dropped = 0; Miss(22); }
        }
        if (_mode != PopeyeMode.Playing) return;
        CatchFood();
        if (_blutoLoop == 0)
        {
            if (_gameB && RandomChoice(30) == 0) _blutoSide = 4 - _blutoSide;
            if (_score > 3 && RandomChoice(14) == 0) _blutoLoop = 1;
        }
        else if (_blutoLoop == 1) { if (_loop == 3) _blutoLoop = 2; }
        else { _blutoLoop++; if (_blutoLoop == 6 && _pose == _blutoSide) { Miss(116); return; } if (_blutoLoop == 7) _blutoLoop = 0; }
        var offset = (_loop - 1) * 8;
        if (_food[offset + 7] != 0) AddPoints(1);
        for (var row = 7; row > _loop; row--) _food[offset + row] = _food[offset + row - 1];
        _food[offset + _loop] = 0;
        var count = 0; foreach (var value in _food) if (value != 0) count++;
        var spawn = false; var maximum = _score < PopeyeFoodLimits.Maximum.Length ? PopeyeFoodLimits.Maximum[_score] : 2;
        if (count < maximum) spawn = _score <= 3 ? count == 0 && _loop == (4 - _score + _seed) % 3 + 1 : count == 0 || RandomChoice(6) < 2;
        if (_food[offset + _loop + 1] != 0) spawn = false;
        if (spawn) { _food[offset + _loop] = 1; _olivePose = _loop; } else _olivePose = 2;
        CatchFood(); _loop = _loop == 1 ? 3 : _loop - 1; Tone(2048, 20);
    }
    private void DrawGame()
    {
        _display.Show("popeye" + _pose); _display.Show("alarm1"); _display.Show("olive4"); _display.Show("olive" + _olivePose);
        for (var lane = 0; lane < 3; lane++)
        {
            for (var row = lane + 1; row <= 7; row++) if (_food[lane * 8 + row] != 0) _display.Show("enemy" + (lane + 1) + row);
            if ((_dropped & (1 << lane)) != 0) _display.Show("drop" + (lane + 1));
        }
        _display.Show("bluto" + _blutoSide + "1"); _display.Show("bluto" + _blutoSide + (_blutoLoop < 3 ? "2" : _blutoLoop < 6 ? "3" : "4"));
        if (_mode == PopeyeMode.Miss && _blutoLoop == 6) _display.Show("drown" + _blutoSide);
    }
}
