using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic;

internal sealed partial class OilPanicBoard
{
    private void ResetGame()
    {
        Array.Clear(_drops); Array.Clear(_misses);
        _pose = 3; _oilLevel = 0; _helperPose = 4; _helperDirection = -1; _spawnLane = 1;
        _totalScore = _dropPhase = _helperPhase = _pourFrames = _pourSide = _awardPhase = _awardRemaining = 0;
        _bonusFrames = _chanceFrames = _missKind = _missSide = _missStep = _missPhase = 0;
        _chanceThreshold = 300; _bucketDown = false; _random = 0x6d2b79f5;
    }
    private int StepMilliseconds() => Math.Max(500, (_gameB ? 675 : 750) - (int)(_totalScore * 1000L / 1700));
    private void StartGame()
    {
        ResetGame(); _score = 0; _mode = OilPanicMode.Playing;
        _dropPhase = StepMilliseconds() * 60; _helperPhase = StepMilliseconds() * 57; _dirty = true;
    }
    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        var previousBucketDown = _bucketDown;
        var previousOilLevel = _oilLevel;
        if ((pressed & 1) != 0)
        {
            if (_pose > 1) { if (_pose == 5 && _bucketDown) _bucketDown = false; else { _pose--; _bucketDown = false; } }
            else if (!_bucketDown) Pour(1);
        }
        else if ((pressed & 2) != 0)
        {
            if (_pose < 5) { if (_pose == 1 && _bucketDown) _bucketDown = false; else { _pose++; _bucketDown = false; } }
            else if (!_bucketDown) Pour(5);
        }
        _dirty |= _pose != previousPose || _bucketDown != previousBucketDown || _oilLevel != previousOilLevel;
    }
    private void Pour(int side)
    {
        _bucketDown = true;
        if (_oilLevel == 0) return;
        var helper = side == 1 ? 1 : 4;
        if (_bonusFrames > 0 || _helperPose == helper)
        {
            ReadOnlySpan<int> awards = [0,1,2,5]; _awardRemaining = awards[_oilLevel]; _awardPhase = OilPanicConstants.AwardStepPhase;
            _pourSide = helper; _pourFrames = OilPanicConstants.PourFrames; _oilLevel = 0;
        }
        else StartMiss(2, side);
    }
    private void AddPoints(int points, bool checkChance = true)
    {
        _totalScore = (int)Math.Min(int.MaxValue, _totalScore + (long)points * (_bonusFrames > 0 ? 2 : 1));
        _score = _totalScore % 1000;
        if (_gameB) _bestB = Math.Max(_bestB, Math.Min(999, _totalScore)); else _bestA = Math.Max(_bestA, Math.Min(999, _totalScore));
        if (points > 0) Tone(4096, 40);
        if (checkChance && _totalScore >= _chanceThreshold)
        {
            _chanceThreshold = (int)Math.Min(int.MaxValue, _chanceThreshold + 1000L);
            if (_misses[0] + _misses[1] == 0)
            {
                _bonusFrames = (20 + RandomChoice(10)) * 60; _chanceFrames = 132;
                _chanceThreshold = (int)Math.Min(int.MaxValue, _chanceThreshold + 1000L);
            }
            else { Array.Clear(_misses); _chanceFrames = 96; }
            Tone(4096, 200);
        }
        _dirty = true;
    }
    private void StepDrops()
    {
        var active = 0;
        for (var lane = 0; lane < _drops.Length; lane++)
        {
            if (_drops[lane] > 0)
            {
                if (_drops[lane] < 4) { _drops[lane]++; Tone(2048 + lane * 512, 30); }
                else
                {
                    _drops[lane] = 0;
                    if (_pose == lane + 2 && _oilLevel < 3) { _oilLevel++; AddPoints(1); }
                    else { StartMiss(1, lane + 2); return; }
                }
            }
            if (_drops[lane] > 0) active++;
        }
        if (active == 0 || _totalScore > 15 && _drops[_spawnLane] == 4 && RandomChoice(_totalScore > 300 || _gameB ? 2 : 3) == 0)
        {
            _spawnLane = (_spawnLane + 2) % 3; _drops[_spawnLane] = 1;
        }
        _dirty = true;
    }
    private void StepHelper()
    {
        var previousHelperPose = _helperPose;
        if (_helperDirection < 0) { if (_helperPose > 1) _helperPose--; else _helperDirection = 1; }
        else { if (_helperPose < 4) _helperPose++; else _helperDirection = -1; }
        _dirty |= _helperPose != previousHelperPose;
    }
    private void StartMiss(int kind, int side)
    {
        _missKind = kind; _missSide = side; _missStep = 0; _missPhase = OilPanicConstants.MissStepPhase;
        _mode = OilPanicMode.Miss; _awardRemaining = _pourFrames = 0; Tone(1024, 360); _dirty = true;
    }
    private void AdvanceMiss()
    {
        _missPhase -= OilPanicConstants.FramePhaseUnit;
        if (_missPhase > 0) return;
        _missStep++; Tone(1024, 180);
        if (_missStep == (_missKind == 1 ? 5 : 6))
        {
            _misses[_missKind - 1] = Math.Min(3, _misses[_missKind - 1] + 1);
            Array.Clear(_drops); _oilLevel = _bonusFrames = 0;
        }
        var end = _missKind == 2 && _missSide == 1 ? 9 : 8;
        if (_missStep >= end)
        {
            if (_misses[_missKind - 1] == 3)
            { _mode = OilPanicMode.GameOver; _idleSeconds = 300; _missStep = 0; _missPhase = 36000; }
            else { _mode = OilPanicMode.Playing; _missKind = _missSide = _missStep = _missPhase = 0; }
        }
        else _missPhase += _missKind == 1 && _missStep >= 6 ? 24000 : _missKind == 2 && _missSide == 1 && _missStep >= 3 ? 21600 : OilPanicConstants.MissStepPhase;
        _dirty = true;
    }
    private void AdvanceGame()
    {
        if (_mode == OilPanicMode.GameOver)
        {
            if ((_missPhase -= OilPanicConstants.FramePhaseUnit) <= 0) { _missPhase += 36000; _missStep = (_missStep + 1) % (_missKind == 1 ? 3 : 2); _dirty = true; }
            return;
        }
        if (_mode == OilPanicMode.Miss) { AdvanceMiss(); return; }
        if (_mode != OilPanicMode.Playing) return;
        if (_chanceFrames > 0) { _chanceFrames--; if (_chanceFrames % 12 == 0) _dirty = true; return; }
        if (_bonusFrames > 0 && --_bonusFrames == 0) _dirty = true;
        if (_awardRemaining > 0 && (_awardPhase -= OilPanicConstants.FramePhaseUnit) <= 0)
        {
            _awardPhase += OilPanicConstants.AwardStepPhase; _awardRemaining--; AddPoints(1, _awardRemaining == 0);
        }
        if (_pourFrames > 0) { _pourFrames--; if (_pourFrames is 48 or 30 or 0) _dirty = true; return; }
        if (_bonusFrames == 0 && (_helperPhase -= OilPanicConstants.FramePhaseUnit) <= 0)
        { _helperPhase += StepMilliseconds() * 57; StepHelper(); }
        if ((_dropPhase -= OilPanicConstants.FramePhaseUnit) <= 0)
        {
            _dropPhase += StepMilliseconds() * 60; StepDrops();
        }
    }
}
