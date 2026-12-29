using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire;
internal sealed partial class FireBoard
{
    private FireMode _mode;
    private int _score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _stepClock, _speedMs, _gap, _sequence, _missLane, _flashFrames;
    private uint _pad, _panel, _previousPad, _previousPanel, _random = 0x6d2b79f5;
    private long _elapsedSamples;
    private bool _gameB, _stopped, _disposed, _dirty = true;
    private string? _clockDirectory;
    private readonly bool[] _jumpers = new bool[24], _caught = new bool[3];
    internal int Score => _score;
    internal int Lives => _lives;
    internal int Pose => _pose;
    internal FireMode Mode => _mode;
    internal uint LastPad => _previousPad;
    internal int RandomChoice(int maximum)
    {
        _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
        return (int)(_random % (uint)maximum);
    }
}
