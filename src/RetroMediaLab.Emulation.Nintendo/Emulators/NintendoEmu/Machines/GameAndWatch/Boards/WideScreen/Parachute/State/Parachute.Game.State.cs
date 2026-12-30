using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Parachute.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Parachute;
internal sealed partial class ParachuteBoard
{
    private ParachuteMode _mode;
    internal ParachuteMode Mode => _mode;
    private int _missPose;
    private int _score, _bestA, _bestB, _lives, _pose, _phaseFrames, _settingRepeat, _clockSeconds, _clockFrames, _idleSeconds, _toneSamples, _toneFrequency, _tonePhase, _alarmSeconds, _alarmFrames, _stepPhase, _tick, _chance, _bonusFrames, _loop, _palmCounter, _sharkLoop, _sharkPose, _helicopter;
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
    private readonly int[] _paras = new int[28];
    private bool _spawnFlip;
}
