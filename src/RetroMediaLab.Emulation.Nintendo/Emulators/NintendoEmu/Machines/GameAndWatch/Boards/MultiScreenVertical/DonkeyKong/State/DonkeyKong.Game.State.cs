using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong;
internal sealed partial class DonkeyKongBoard
{
    private DonkeyKongMode _mode;
    internal DonkeyKongMode Mode => _mode;
    private int _score, _bestA, _bestB, _totalScore, _column, _row, _lives, _counter, _cycle, _gamePhase, _moveMask, _movePhase, _moveTick, _irons, _kongColumn, _handFrames, _girderPose, _wireCount, _leverPose, _hookPose, _cranePose, _craneTick, _cranePhase, _eventStep, _eventPhase, _liftStep, _awardRemaining, _awardPhase, _awardKind, _heartPose, _chanceThreshold, _chanceFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _alarmSeconds, _alarmFrames;
    private bool _gameB, _stopped, _alarmEnabled, _actorActive, _actorVisible, _kongArmsUp, _kongVisible, _doubleScore, _disposed, _dirty = true;
    private uint _pad, _panel, _previousPad, _previousPanel, _random = 0x6d2b79f5;
    private long _elapsedSamples;
    private string? _clockDirectory;
    private readonly int[] _barrels = new int[72], _barrelNext = new int[72];
    internal int Score => _score;
    internal int Column => _column;
    internal int Row => _row;
    internal int Reserves => _lives;
    internal int Wires => _wireCount;
    internal bool ActorActive => _actorActive;
    private int RandomChoice(int maximum)
    {
        _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
        return (int)(_random % (uint)maximum);
    }
}
