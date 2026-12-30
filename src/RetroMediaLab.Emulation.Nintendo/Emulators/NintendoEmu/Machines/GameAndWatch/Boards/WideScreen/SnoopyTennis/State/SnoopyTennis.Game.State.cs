using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis;
internal sealed partial class SnoopyTennisBoard
{
    private SnoopyTennisMode _mode;
    internal SnoopyTennisMode Mode => _mode;
    private int _score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _alarmSeconds, _alarmFrames, _stepPhase, _tick, _chance, _bonusFrames, _loop, _hitFrames, _racketPose, _firstFrames, _spawnLane, _spawnPhase, _missAnimation;
    private uint _pad, _panel, _previousPad, _previousPanel, _random = 0x6d2b79f5;
    private long _elapsedSamples;
    private bool _hitConnected;
    private bool _gameB, _stopped, _disposed, _alarmEnabled, _dirty = true;
    private string? _clockDirectory;
    internal int Score => _score;
    internal int Lives => _lives;
    internal int Pose => _pose;
    private int RandomChoice(int maximum)
    {
        _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
        return (int)(_random % (uint)maximum);
    }
    private readonly int[] _incoming = new int[3];
    private readonly int[] _returningLeft = new int[3];
    private readonly int[] _returningRight = new int[3];
    private readonly int[] _lucy = new int[3];
}
