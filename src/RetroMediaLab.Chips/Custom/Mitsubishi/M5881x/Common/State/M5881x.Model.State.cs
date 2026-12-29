using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

internal abstract partial class M5881xModel
{
    private readonly Random _random;
    private readonly byte[] _video = new byte[M5881xConstants.Width * M5881xConstants.Height * M5881xConstants.PixelBytes];
    private readonly short[] _audio = new short[M5881xConstants.SamplesPerFrame];
    private M5881xSwitches _switches;
    protected int LeftY = M5881xConstants.InitialPaddleY;
    protected int RightY = M5881xConstants.InitialPaddleY;
    private int _ballX, _ballY;
    private double _velocityX, _velocityY;
    private int _leftScore, _rightScore;
    private bool _running, _moving, _spawning, _serveFromLeft, _resetPressed, _goalEntered;
    private int _serveFrames, _blinkFrames, _obstacleBounces;
    private int _wallAudio = -1, _scoreAudio = -1, _paddleAudio = -1;
    private int _wallPhase, _scorePhase, _paddlePhase;
    private bool _firePressed, _shootingMode;
    private int _targetPosition, _targetDirection = 1;

    internal ReadOnlyMemory<byte> Video => _video;
    internal ReadOnlyMemory<short> Audio => _audio;
    protected int LeftHeight => _switches.SmallLeftPaddle ? M5881xConstants.SmallPaddleHeight : M5881xConstants.LargePaddleHeight;
    protected int RightHeight => _switches.SmallRightPaddle ? M5881xConstants.SmallPaddleHeight : M5881xConstants.LargePaddleHeight;
}
