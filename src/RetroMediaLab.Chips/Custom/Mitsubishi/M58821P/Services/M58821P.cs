using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Constants;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Enums;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Tables;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services;

/// <summary>Modèle fonctionnel autonome du circuit Mitsubishi M58821P, sans connaissance d’une machine hôte.</summary>
public sealed partial class M58821P
{
    public M58821P() { _input = new(M58821PGame.BlockOut, 3, 0, false, false); Reset(); }
    public static int NominalFrameRate => M58821PConstants.FrameRate;
    public static int NominalSampleRate => M58821PConstants.SampleRate;
    public int Width => M58821PConstants.Width;
    public int Height => M58821PConstants.Height;
    public ReadOnlyMemory<byte> Video => _video;
    public ReadOnlyMemory<short> Audio => _audio;
    public M58821PStatus Status => new(_score, _previousScore, _balls, _remaining, _targets, _banks,
        _serving, _finished, _ballX, _ballY, _paddle, _paddleWidth);
    private bool Timed => _input.Game is M58821PGame.BlockThrough or M58821PGame.BlockKiller;
    private bool TargetGame => _input.Game is M58821PGame.BlockLighter or M58821PGame.BlockKiller;

    public void SetInput(in M58821PInput input)
    {
        if ((uint)input.Game > (uint)M58821PGame.BlockKiller || input.Balls is not (3 or 5 or 7))
            throw new ArgumentOutOfRangeException(nameof(input));
        var changed = input.Game != _input.Game || input.Balls != _input.Balls;
        _input = input;
        if (changed) Reset();
    }

    public void Reset()
    {
        _previousScore = _score;
        _score = _banks = _frames = _timerPhase = _completion = 0;
        _balls = _input.Balls;
        _paddleWidth = M58821PConstants.PaddleWidth;
        _paddle = (M58821PConstants.FieldLeft + M58821PConstants.FieldRight - _paddleWidth) / 2;
        _serving = true; _finished = _previousServe = _previousReset = _rebuild = _feint = _timerStarted = false;
        _passingBank = true;
        _ballX = M58821PConstants.FieldRight - M58821PConstants.BallWidth;
        _ballY = M58821PConstants.FieldTop + 2;
        _velocityX = -2; _velocityY = 1;
        _toneSamples = _tonePhase = 0;
        Array.Clear(_audio);
        BuildBank();
        DrawFrame();
    }

    private void BuildBank()
    {
        _remaining = _targets = 0;
        Array.Clear(_bricks);
        Array.Fill(_floor, _input.Game == M58821PGame.BlockSave);
        for (var row = 0; row < M58821PConstants.Rows; row++)
            for (var column = 0; column < M58821PConstants.Columns; column++)
            {
                if (_input.Game == M58821PGame.BlockEasy && row == 3) continue;
                if (_input.Game == M58821PGame.BlockLighter
                    && (column < M58821PTables.LighterLeft[row] || column > M58821PTables.LighterRight[row])) continue;
                if (_input.Game == M58821PGame.BlockKiller
                    && (column < M58821PTables.KillerLeft[row] || column > M58821PTables.KillerRight[row])) continue;
                byte kind = 1;
                if (_input.Game == M58821PGame.BlockLighter && row == 0) kind = 2;
                if (_input.Game == M58821PGame.BlockKiller)
                {
                    if (row is 2 or 3 && column is 6 or 7) kind = 2;
                    else if (row is 2 or 3 && (column < 2 || column > 11)) kind = 3;
                }
                _bricks[row * M58821PConstants.Columns + column] = kind;
                if (kind != 3) _remaining++;
                if (kind == 2) _targets++;
            }
    }

    public void RunFrame()
    {
        var reset = _input.Reset && !_previousReset;
        if (reset) Reset();
        _previousReset = _input.Reset;
        var serve = _input.Serve && !_previousServe;
        _previousServe = _input.Serve;
        _frames++;
        var span = M58821PConstants.FieldRight - M58821PConstants.FieldLeft - _paddleWidth;
        _paddle = M58821PConstants.FieldLeft + (int)(((long)_input.Paddle - short.MinValue) * span / ushort.MaxValue);
        if (!_finished && _completion == 0)
        {
            if (_serving && serve) { _serving = false; _timerStarted = true; if (!Timed) _balls--; }
            else if (!_serving && serve) _feint = true;
            if (Timed && _timerStarted)
            {
                _timerPhase += M58821PConstants.TimerUnitsPerSecond;
                if (_timerPhase >= M58821PConstants.FrameRate)
                {
                    _timerPhase -= M58821PConstants.FrameRate;
                    if (_score < M58821PConstants.ScoreLimit) _score++;
                }
            }
            if (!_serving)
            {
                MoveBall();
            }
        }
        else if (_completion > 0 && --_completion == 0) _finished = true;
        DrawFrame();
        GenerateAudio();
    }
}
