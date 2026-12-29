using GameConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants.M5881xConstants;
using ShootingConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants.M5881xGamesConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

internal abstract partial class M5881xModel
{
    private bool TargetVisible => (_blinkFrames / ShootingConstants.TargetBlinkFrames & 1) == 0;

    private void RunShooting(bool fire)
    {
        var bottom = GameConstants.CourtBottom - RightHeight;
        _targetPosition = Math.Clamp(_targetPosition + _targetDirection * ShootingConstants.TargetStep, GameConstants.CourtTop, bottom);
        if (_targetPosition == GameConstants.CourtTop || _targetPosition == bottom) _targetDirection = -_targetDirection;
        RightY = _targetPosition;
        if (!_running) return;
        if (fire && !_firePressed && !_moving && _rightScore < ShootingConstants.ShotMaximumAttempts)
        {
            _rightScore++;
            _ballX = GameConstants.PaddleLeft + GameConstants.PaddleWidth;
            _ballY = LeftY + LeftHeight / 2 - GameConstants.BallHeight / 2;
            _moving = true;
            _paddleAudio = 0;
        }
        if (!_moving) return;
        _ballX += (int)(_switches.FastBall ? GameConstants.FastBallSpeed : GameConstants.SlowBallSpeed);
        var target = TargetVisible && _ballX + GameConstants.BallWidth >= GameConstants.PaddleRight
            && _ballX <= GameConstants.PaddleRight + GameConstants.PaddleWidth
            && _ballY + GameConstants.BallHeight > RightY && _ballY < RightY + RightHeight;
        if (_switches.Doubles)
        {
            var secondX = GameConstants.PaddleRight - GameConstants.PaddleOffset;
            target |= _ballX + GameConstants.BallWidth >= secondX && _ballX <= secondX + GameConstants.PaddleWidth
                && _ballY + GameConstants.BallHeight > RightY && _ballY < RightY + RightHeight;
        }
        if (target)
        {
            _leftScore++;
            _scoreAudio = 0;
            _moving = false;
        }
        else if (_ballX > GameConstants.CourtRight) _moving = false;
        if (!_moving && _rightScore == ShootingConstants.ShotMaximumAttempts) _running = false;
    }
}
