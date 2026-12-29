using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet;
internal sealed partial class HelmetBoard
{
    private HelmetMode _mode;
    internal HelmetMode Mode => _mode;
    private int _score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _alarmSeconds, _alarmFrames;
    private uint _pad, _panel, _previousPad, _previousPanel, _random = 0x6d2b79f5;
    private long _elapsedSamples;
    private bool _gameB, _stopped, _disposed, _alarmEnabled, _dirty = true;
    private string? _clockDirectory;
    internal bool DoorOpen => _doorOpen;
    internal ReadOnlySpan<int> Tools => _tools;
    internal int Score => _score;
    internal int Lives => _lives;
    internal int Pose => _pose;
    internal int RandomChoice(int maximum)
    {
        _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
        return (int)(_random % (uint)maximum);
    }
    private readonly int[] _tools = new int[5];
    private int _stepFrames, _stepCount, _toolColumn, _passedTools, _doorFrames, _shelterFrames;
    private bool _doorOpen;
}
