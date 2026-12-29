using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion;
internal sealed partial class LionBoard
{
    private LionMode _mode;
    internal LionMode Mode => _mode;
    private int _score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _alarmSeconds, _alarmFrames;
    private uint _pad, _panel, _previousPad, _previousPanel, _random = 0x6d2b79f5;
    private long _elapsedSamples;
    private bool _gameB, _stopped, _disposed, _alarmEnabled, _dirty = true;
    private string? _clockDirectory;
    internal int EscapeLion => _escapeLion;
    internal int RightPose => _rightPose;
    internal ReadOnlySpan<int> LionRows => _lionRows;
    internal ReadOnlySpan<int> LionColumns => _lionColumns;
    internal int Score => _score;
    internal int Lives => _lives;
    internal int Pose => _pose;
    internal int RandomChoice(int maximum)
    {
        _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
        return (int)(_random % (uint)maximum);
    }
    private readonly int[] _lionRows = new int[3], _lionColumns = new int[3], _lionPhases = new int[3];
    private int _rightPose, _stepFrames, _activeLion, _escapeLion, _escapeFrames;
    private bool _committedEscape;
}
