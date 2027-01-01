using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong;

internal sealed partial class DonkeyKongBoard
{
    private void ResetGame()
    {
        Array.Clear(_barrels); Array.Clear(_barrelNext); _lives = 3; _column = _row = 0;
        _actorActive = _actorVisible = _doubleScore = false; _kongVisible = _kongArmsUp = true;
        _counter = _cycle = _girderPose = _leverPose = _cranePose = 1; _kongColumn = 3; _wireCount = 4;
        _totalScore = _gamePhase = _moveMask = _movePhase = _moveTick = _irons = _handFrames = 0;
        _hookPose = _craneTick = _cranePhase = _eventStep = _eventPhase = _liftStep = 0;
        _awardRemaining = _awardPhase = _awardKind = _heartPose = _chanceFrames = 0;
        _chanceThreshold = 300; _random = 0x6d2b79f5;
        _barrels[1 * 8 + 6] = 1; _barrels[3 * 8 + 4] = 1;
    }
    private int StepMilliseconds() => Math.Max(100, 500 - (_gameB ? _counter * 13 / 10 : _counter) - _totalScore / 3);
    private void StartGame() { ResetGame(); _score = 0; _mode = DonkeyKongMode.Playing; _gamePhase = StepMilliseconds() * 60; _dirty = true; }
    private bool At(int column, int row) => _actorActive && _column == column && _row == row;
    private bool BarrelAt(int column, int row) => column is >= 1 and <= 6 && row is >= 1 and <= 8 && _barrels[row * 8 + column] != 0;
    private static bool BarrelCell(int column, int row) => row is 1 or 3 or 5 ? column is >= 1 and <= 6 : row == 4 ? column == 1 : row is 6 or 7 or 8 && column is 2 or 4 or 6;
    private bool IronCollision() => At(1,4) && (_irons & 1) != 0 || At(3,4) && (_irons & 4) != 0 || At(4,4) && (_irons & 8) != 0;
    private bool BarrelCollision() => _actorActive && _row is 1 or 3 or 5 && BarrelAt(_column + (_row == 3 ? 0 : 1), _row);
    private void MoveBarrels()
    {
        Array.Clear(_barrelNext);
        for (var row = 1; row <= 8; row++) for (var column = 1; column <= 6; column++)
        {
            var count = _barrels[row * 8 + column]; if (count == 0) continue;
            var nextRow = row; var nextColumn = column;
            if (BarrelCell(column,row-1)) nextRow--;
            else if (row == 3) { if (column == 6) nextRow = 1; else nextColumn++; }
            else nextColumn--;
            if (nextColumn > 0) _barrelNext[nextRow * 8 + nextColumn] += count;
        }
        _barrelNext.CopyTo(_barrels,0); Tone(2048,25);
    }
    private void MovePlayer(uint pressed)
    {
        for (var mask = 1; mask <= 8; mask <<= 1) if ((pressed & mask) != 0)
        { _moveMask = mask; _movePhase = DonkeyKongConstants.MovePhase; _moveTick = 0; break; }
        if ((pressed & 16) != 0) Jump();
    }
    private void MoveMario(int mask)
    {
        if (!_actorActive) return;
        var previousHandVisible = _handFrames > 0;
        var previousLeverPose = _leverPose;
        var moved = false; var collision = false;
        switch(mask)
        {
            case 2:
                if (_column < 5 && _row is 1 or 3) { collision = BarrelAt(_column+1,_row); if (!collision) { _column++; moved = true; } }
                else if (_column < 5 && _row == 7) { collision = BarrelAt(_column+1,_row); if (!collision) { _column += 2; _handFrames = 0; moved = true; } }
                else if (At(5,7)) BeginFall(6000);
                break;
            case 1:
                if (_column > 1 && _row is 1 or 3) { collision = BarrelAt(_column,_row); if (!collision) { _column--; moved = true; } }
                else if (_column > 1 && _row == 7) { _column -= 2; _handFrames = 0; moved = true; collision = BarrelAt(_column+1,_row); }
                else if (At(1,3)) collision = BarrelAt(1,3);
                else if (At(1,7)) ActivateCrane();
                break;
            case 4:
                if (At(5,1)) { _row = 3; moved = true; }
                else if (At(1,3)) { _row = 4; moved = true; }
                else if (At(1,4)) { collision = IronCollision(); if (!collision) { _row = 5; moved = true; } }
                else if (At(1,5)) { _row = 7; moved = true; collision = BarrelAt(2,7); }
                break;
            case 8:
                if (At(5,3)) { _row = 1; moved = true; }
                else if (At(1,4)) { _row = 3; moved = true; }
                else if (At(1,5)) { _row = 4; moved = true; collision = IronCollision(); }
                else if (At(1,7)) { _row = 5; moved = true; collision = BarrelAt(2,6); }
                break;
        }
        if (collision) BeginMiss(); else if (moved) Tone(2048,25);
        _dirty |= moved || (_handFrames > 0) != previousHandVisible || _leverPose != previousLeverPose;
    }
    private void Jump()
    {
        var previousColumn = _column;
        var previousRow = _row;
        var previousMode = _mode;
        if (!_actorActive)
        {
            if (_lives == 0) return;
            _actorActive = _actorVisible = true; _column = _row = 1; _lives--; Tone(4096,40); _dirty = true; return;
        }
        if (At(5,7))
        {
            _column = 6; Tone(4096,40); _moveMask = 0;
            if (_hookPose == 1) { _mode = DonkeyKongMode.Lifting; _eventStep = _liftStep = 0; _eventPhase = 24000; }
            else BeginFall(24000);
        }
        else if (At(1,1) || At(4,1) || At(3,3) || At(4,3))
        { _row++; Tone(4096,40); if (IronCollision()) BeginMiss(); }
        _dirty |= _column != previousColumn || _row != previousRow || _mode != previousMode;
    }
    private void DropMario()
    {
        if (!(At(1,2) || At(4,2) || At(3,4) || At(4,4))) return;
        _row--;
        if (BarrelAt(_column,1) && (At(1,1) || At(4,1)) || BarrelAt(_column+1,3) && (At(3,3) || At(4,3))) AddPoints(_row == 1 ? 1 : 2);
    }
    private void ActivateCrane()
    {
        if (_handFrames == 0) _handFrames = 18;
        if (_leverPose == 2) return;
        _leverPose = _cranePose = 2; _hookPose = 1; _craneTick = 0; _cranePhase = DonkeyKongConstants.CraneStepPhase;
    }
    private void AdvanceCrane()
    {
        if (_leverPose != 2 || (_cranePhase -= 1000) > 0) return;
        _cranePhase += DonkeyKongConstants.CraneStepPhase;
        ReadOnlySpan<int> hooks = [1,1,2,3,4,5,5,4,3,2,1,1,2,3];
        if (++_craneTick == hooks.Length) { _leverPose = _cranePose = 1; _hookPose = 0; }
        else _hookPose = hooks[_craneTick];
        _dirty = true;
    }
    private void TickGame()
    {
        if (!_actorActive && _counter == 15) Jump();
        if (_cycle == 1)
        {
            if (_counter != 1 || _totalScore != 0) _kongColumn = Math.Clamp(_kongColumn + (_kongColumn == 1 ? RandomChoice(2) : _kongColumn == 2 ? RandomChoice(3)-1 : RandomChoice(2)-1),1,3);
            _irons >>= 1;
            if ((_irons & 8) == 0)
            {
                var denominator = _gameB ? _row == 4 ? 3 : _row == 3 ? 6 : 12 : _row == 4 ? 5 : _row == 3 ? 10 : 20;
                denominator = Math.Clamp(denominator - _totalScore / (_gameB ? 75 : 100),_gameB ? 3 : 5,_gameB ? 12 : 20);
                if (RandomChoice(denominator) == 0) _irons |= 16;
            }
            if (IronCollision()) BeginMiss();
        }
        else if (_cycle == 3)
        {
            if (_counter != 3 || _totalScore != 0)
            { var count = 0; foreach (var value in _barrels) count += value; _kongArmsUp = RandomChoice(Math.Max(1,9-_row)) == 0 || count < 2; }
        }
        else
        {
            if (BarrelCollision()) BeginMiss();
            else
            {
                MoveBarrels();
                if (_actorActive && _row == 7 && BarrelAt(_column+1,7)) BeginMiss();
                else
                {
                    if (_counter == 2 && _totalScore == 0) _kongColumn = 2;
                    else if (_kongArmsUp) { _barrels[8 * 8 + _kongColumn * 2]++; _kongArmsUp = false; }
                    DropMario();
                }
            }
        }
        if (_mode == DonkeyKongMode.Playing) _counter++;
        _cycle = _cycle % 4 + 1; _dirty = true;
    }
    private void AddPoints(int points, bool checkChance = true)
    {
        _totalScore = (int)Math.Min(int.MaxValue,_totalScore+(long)points*(_doubleScore?2:1)); _score = _totalScore % 1000;
        if (_gameB) _bestB = Math.Max(_bestB,Math.Min(999,_totalScore)); else _bestA = Math.Max(_bestA,Math.Min(999,_totalScore));
        if (checkChance && _totalScore >= _chanceThreshold) { _chanceThreshold = (int)Math.Min(int.MaxValue,_chanceThreshold+1000L); _chanceFrames = 54; }
        if (points > 0) Tone(4096,40); _dirty = true;
    }
    private void BeginMiss() { _mode = DonkeyKongMode.Miss; _moveMask = 0; _eventStep = 0; _eventPhase = 9000; _dirty = true; }
    private void BeginFall(int phase) { _mode = DonkeyKongMode.Falling; _moveMask = 0; _eventStep = 0; _eventPhase = phase; _dirty = true; }
    private void Die()
    {
        _actorActive = _actorVisible = _doubleScore = false; _moveMask = 0;
        if (_lives == 0) { _mode = DonkeyKongMode.GameOver; _idleSeconds = 3000; Tone(1024,500); }
        else { _mode = DonkeyKongMode.Playing; _counter = 1; }
        _dirty = true;
    }
    private void BeginAward(int points,int kind) { _awardRemaining = points; _awardKind = kind; _awardPhase = DonkeyKongConstants.AwardStepPhase; }
    private void ResumeLift() { _mode = DonkeyKongMode.Lifting; _eventStep = _liftStep = 3; _eventPhase = 30000; }
    private void AdvanceAward()
    {
        if ((_awardPhase -= 1000) > 0) return;
        _awardPhase += DonkeyKongConstants.AwardStepPhase; _awardRemaining--; AddPoints(1,_awardRemaining==0);
        if (_awardKind == 2) _heartPose = _awardRemaining % 6 < 3 ? 1 : 2;
        if (_awardRemaining != 0) return;
        if (_awardKind == 1)
        {
            if (_wireCount == 0) { _mode = DonkeyKongMode.KongFalling; _eventStep = 0; _eventPhase = 30000; }
            else ResumeLift();
        }
        else { _heartPose = 0; _mode = DonkeyKongMode.KongFalling; _eventStep = 8; _eventPhase = 9000; }
        _awardKind = 0;
    }
    private void AdvanceEvent()
    {
        if ((_eventPhase -= 1000) > 0) return;
        _eventStep++; _dirty = true;
        switch(_mode)
        {
            case DonkeyKongMode.Miss:
                if (_eventStep == 1) Tone(1024,300);
                if (_eventStep == 6) { Die(); break; }
                _actorVisible = _eventStep % 2 != 0;
                _eventPhase += _eventStep == 1 ? 9000 : _eventStep % 2 == 0 ? 13800 : 12600;
                break;
            case DonkeyKongMode.Falling:
                if (_eventStep == 1) { _column = _row = 6; Tone(1024,200); _eventPhase += 24000; }
                else if (_eventStep == 2) { _row = 5; _eventPhase += 48000; }
                else Die();
                break;
            case DonkeyKongMode.KongFalling:
                if (_eventStep <= 6) { _girderPose = _eventStep % 2 == 0 ? 1 : 0; _eventPhase += 30000; }
                else if (_eventStep == 7) { _girderPose = 2; _kongVisible = false; _eventPhase += 9000; Tone(1024,200); }
                else if (_eventStep == 8) { _girderPose = 0; BeginAward(20,2); }
                else ResumeLift();
                break;
            case DonkeyKongMode.Lifting:
                _liftStep = _eventStep;
                switch(_eventStep)
                {
                    case 1: _column = _row = 7; _actorVisible = true; _hookPose = 3; _cranePose = 2; _eventPhase += 24000; break;
                    case 2: _actorVisible = false; _hookPose = 0; _cranePose = 3; _wireCount--; _eventPhase += 5700; break;
                    case 3: BeginAward(Math.Max(5,19-(_counter<11?0:_counter/16)),1); break;
                    case 4: _column = _row = 7; _actorVisible = true; _hookPose = 3; _cranePose = 2; _eventPhase += 30000; break;
                    case 5: _column = 7; _row = 5; _hookPose = 0; _cranePose = _leverPose = 1; _eventPhase += 30000; break;
                    case 6: _actorVisible = false; _eventPhase += 90000; Tone(4096,40); break;
                    case 7:
                        if (_wireCount == 0) { _girderPose = 1; _wireCount = 4; _kongVisible = true; _kongColumn = 3; _kongArmsUp = false; _eventPhase += 30000; }
                        else _eventPhase += 60;
                        break;
                    case 8:
                        for (var column=1;column<=3;column++) _barrels[8+column]=0;
                        _column = _row = 1; _actorActive = _actorVisible = true; _mode = DonkeyKongMode.Playing; _eventStep = _liftStep = 0; Tone(4096,40); break;
                }
                break;
        }
    }
    private void AdvanceGame()
    {
        if (_mode is DonkeyKongMode.Clock or DonkeyKongMode.SettingClock or DonkeyKongMode.SettingAlarm or DonkeyKongMode.BestScore or DonkeyKongMode.GameOver) return;
        if (_handFrames > 0 && --_handFrames == 0) _dirty = true;
        if (_chanceFrames > 0)
        {
            if (--_chanceFrames % 18 == 0) Tone(4096,100);
            if (_chanceFrames == 0) { if (_lives == 2) _doubleScore = true; else _lives = Math.Min(3,_lives+1); _dirty = true; }
            return;
        }
        if (_awardRemaining > 0) { AdvanceAward(); return; }
        if (_mode != DonkeyKongMode.Playing) { if (_mode == DonkeyKongMode.Falling) AdvanceCrane(); AdvanceEvent(); return; }
        AdvanceCrane();
        if (_moveMask != 0 && (_movePhase -= 1000) <= 0)
        {
            _movePhase += DonkeyKongConstants.MovePhase; _moveTick++;
            if ((_pad & _moveMask) == 0 && _moveTick > 1) _moveMask = 0;
            else if (_moveTick % 3 == 1) MoveMario(_moveMask);
        }
        if (_mode != DonkeyKongMode.Playing) return;
        if ((_gamePhase -= 1000) <= 0) { _gamePhase += StepMilliseconds()*60; TickGame(); }
    }
}
