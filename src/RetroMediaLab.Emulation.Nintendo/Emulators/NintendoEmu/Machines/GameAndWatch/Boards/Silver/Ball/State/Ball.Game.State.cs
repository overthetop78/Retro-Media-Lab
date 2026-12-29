using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
internal sealed partial class BallBoard
{
    private BallMode _mode;
    private readonly int[] _positions = new int[3];
    private readonly int[] _directions = new int[3];
    private int _pose, _score, _bestA, _bestB, _turn, _lastMoved = -1, _previousPlace;
    private bool _gameB, _stopped, _disposed, _dirty = true;
    private uint _pad, _panel, _previousPad, _previousPanel;
    private int _clockSeconds, _clockFrames, _settingRepeat, _idleSeconds;
    private long _stepSamples;
    private int _toneSamples, _toneFrequency, _tonePhase;
    private int _queuedToneSamples, _queuedToneFrequency;
    internal int Score => _score;
    internal int Pose => _pose;
    internal BallMode Mode => _mode;
    internal ReadOnlySpan<int> BallPositions => _positions;
    internal ReadOnlySpan<int> BallDirections => _directions;
    internal uint LastPad => _previousPad;
}
