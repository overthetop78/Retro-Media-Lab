using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.OilPanic;
internal sealed partial class OilPanicBoard
{
    private OilPanicMode _mode;
    internal OilPanicMode Mode => _mode;
    private int _score, _bestA, _bestB, _totalScore, _pose, _oilLevel, _helperPose, _helperDirection, _dropPhase, _helperPhase, _spawnLane, _pourFrames, _pourSide, _awardPhase, _awardRemaining, _bonusFrames, _chanceThreshold, _chanceFrames, _missKind, _missSide, _missStep, _missPhase, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _alarmSeconds, _alarmFrames;
    private uint _pad, _panel, _previousPad, _previousPanel, _random = 0x6d2b79f5;
    private long _elapsedSamples;
    private bool _gameB, _stopped, _alarmEnabled, _bucketDown, _disposed, _dirty = true;
    private string? _clockDirectory;
    private readonly int[] _drops = new int[3], _misses = new int[2];
    internal int Score => _score;
    internal int Pose => _pose;
    internal int OilLevel => _oilLevel;
    internal int HelperPose => _helperPose;
    internal ReadOnlySpan<int> Drops => _drops;
    internal ReadOnlySpan<int> Misses => _misses;
    private int RandomChoice(int maximum)
    {
        _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
        return (int)(_random % (uint)maximum);
    }
}
