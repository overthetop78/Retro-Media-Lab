using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse;
internal sealed partial class MickeyMouseBoard
{
    private MickeyMouseMode _mode;
    internal MickeyMouseMode Mode => _mode;
    private int _score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _alarmSeconds, _alarmFrames, _stepPhase, _tick, _chance, _bonusFrames, _eggTick, _excludedLane, _halfMisses, _failSide, _failPose, _gameFrames;
    private uint _pad, _panel, _previousPad, _previousPanel, _random = 0x6d2b79f5;
    private long _elapsedSamples;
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
    private readonly int[] _eggs = new int[4];
}
