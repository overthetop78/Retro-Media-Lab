using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Constants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services;

public sealed partial class M58821P
{
    private readonly byte[] _video = new byte[M58821PConstants.Width * M58821PConstants.Height * 4];
    private readonly short[] _audio = new short[M58821PConstants.SamplesPerFrame];
    private readonly byte[] _bricks = new byte[M58821PConstants.BrickCount];
    private readonly bool[] _floor = new bool[M58821PConstants.Columns];
    private M58821PInput _input;
    private int _score, _previousScore, _balls, _remaining, _targets, _banks, _paddle, _paddleWidth;
    private int _ballX, _ballY, _velocityX, _velocityY, _frames, _timerPhase, _completion;
    private int _toneSamples, _toneFrequency, _tonePhase;
    private bool _serving, _finished, _passingBank, _previousServe, _previousReset, _rebuild, _feint, _timerStarted;
}
