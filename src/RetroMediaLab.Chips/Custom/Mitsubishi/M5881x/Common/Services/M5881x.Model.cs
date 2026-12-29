using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using GameConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants.M5881xConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

/// <summary>Logique fonctionnelle réutilisée par les modèles ; tous les champs appartiennent à l'instance.</summary>
internal abstract partial class M5881xModel
{
    protected M5881xModel(int randomSeed) => _random = new M5881xRandom(randomSeed);

    protected abstract void UpdatePaddles(in M5881xInput input);

    internal void Reset(in M5881xInput input)
    {
        _switches = input.Switches;
        LeftY = RightY = GameConstants.InitialPaddleY;
        _resetPressed = input.ResetPressed;
        _wallAudio = _scoreAudio = _paddleAudio = -1;
        _firePressed = false;
        _shootingMode = input.Switches.Game == M5881xGame.Shooting;
        _targetPosition = GameConstants.InitialPaddleY;
        _targetDirection = 1;
        _audio.AsSpan().Clear();
        StartGame();
        _running = false;
        DrawFrame();
    }

    private void StartGame()
    {
        _leftScore = _rightScore = _blinkFrames = _obstacleBounces = 0;
        _serveFrames = GameConstants.ServeFrames;
        _running = true;
        _moving = _spawning = _goalEntered = false;
        _serveFromLeft = _random.Next(2) != 0;
    }

    internal void RunFrame(in M5881xInput input)
    {
        _switches = input.Switches;
        UpdatePaddles(input);
        if (input.ResetPressed && !_resetPressed) StartGame();
        _resetPressed = input.ResetPressed;
        _blinkFrames++;
        var shooting = _switches.Game == M5881xGame.Shooting;
        if (shooting != _shootingMode)
        {
            _moving = _spawning = _goalEntered = false;
            _serveFrames = GameConstants.ServeFrames;
            _shootingMode = shooting;
        }
        if (shooting)
        {
            RunShooting(input.FirePressed);
            _firePressed = input.FirePressed;
            DrawFrame();
            RenderAudio();
            return;
        }
        _firePressed = input.FirePressed;
        if (_running && !input.ResetPressed)
        {
            if (!_moving && --_serveFrames <= 0) Serve();
            if (_moving)
            {
                var speed = _switches.FastBall ? GameConstants.FastBallSpeed : GameConstants.SlowBallSpeed;
                var scale = speed / Math.Abs(_velocityX);
                _velocityX *= scale;
                _velocityY *= scale;
                MoveBall();
                if (_moving && !_spawning) CheckCollisions();
            }
        }
        DrawFrame();
        RenderAudio();
    }

    private void Serve()
    {
        _moving = _spawning = true;
        _goalEntered = false;
        _ballY = _random.Next(GameConstants.ServeMinY, GameConstants.ServeMaxY + 1);
        _ballX = _serveFromLeft ? GameConstants.PaddleLeft : GameConstants.PaddleRight;
        int angle = _serveFromLeft
            ? (_random.Next(2) == 0 ? _random.Next(0, 46) : _random.Next(315, 355))
            : (_random.Next(2) == 0 ? _random.Next(125, 181) : _random.Next(186, 226));
        var speed = _switches.FastBall ? GameConstants.FastBallSpeed : GameConstants.SlowBallSpeed;
        _velocityX = _serveFromLeft ? speed : -speed;
        _velocityY = Math.Tan(angle * Math.PI / 180) * _velocityX;
    }

    private void MoveBall()
    {
        if (_ballX + GameConstants.BallWidth >= GameConstants.SceneWidth)
        {
            Score(true);
            return;
        }
        if (_ballX <= 0)
        {
            Score(false);
            return;
        }
        var center = _ballX + GameConstants.BallWidth / 2;
        if (_spawning && center >= GameConstants.ServeCenterLeft && center <= GameConstants.ServeCenterRight)
            _spawning = false;

        if (!_goalEntered)
        {
            if (_ballY <= GameConstants.BallTop)
            {
                _ballY = GameConstants.BallTop;
                _velocityY = Math.Abs(_velocityY);
                _wallAudio = 0;
            }
            else if (_ballY + GameConstants.BallHeight >= GameConstants.BallBottom)
            {
                _ballY = GameConstants.BallBottom - GameConstants.BallHeight;
                _velocityY = -Math.Abs(_velocityY);
                _wallAudio = 0;
            }
            if (IsHockey
                && !(_ballY >= GameConstants.GoalTop && _ballY <= GameConstants.GoalBottom - GameConstants.BallHeight))
            {
                if (_ballX <= GameConstants.GoalLeft && _velocityX < 0)
                {
                    _ballX = GameConstants.GoalLeft;
                    _velocityX = -_velocityX;
                    _wallAudio = 0;
                }
                else if (_ballX + GameConstants.BallWidth >= GameConstants.GoalRight && _velocityX > 0)
                {
                    _ballX = GameConstants.GoalRight - GameConstants.BallWidth;
                    _velocityX = -_velocityX;
                    _wallAudio = 0;
                }
            }
            if (_ballX + GameConstants.BallWidth >= GameConstants.CourtRight || _ballX <= GameConstants.CourtLeft)
            {
                _goalEntered = true;
                _scoreAudio = 0;
            }
        }
        _ballX = (int)(_ballX + _velocityX);
        _ballY = (int)(_ballY + _velocityY);
    }

    private void Score(bool left)
    {
        if (left) _leftScore++;
        else _rightScore++;
        _serveFromLeft = !left;
        _moving = _spawning = _goalEntered = false;
        _obstacleBounces = 0;
        _serveFrames = GameConstants.ServeFrames;
        // Le résultat final reste affiché jusqu'à la remise à zéro.
        if (_leftScore == GameConstants.WinningScore || _rightScore == GameConstants.WinningScore)
        {
            _running = false;
            _blinkFrames = 0;
        }
    }

    private M5881xRectangle Ball => new(_ballX, _ballY, GameConstants.BallWidth, GameConstants.BallHeight);

    private void CheckCollisions()
    {
        if (!PaddleCollision(GameConstants.PaddleLeft, LeftY, LeftHeight, true)
            && !PaddleCollision(GameConstants.PaddleRight, RightY, RightHeight, false)
            && _switches.Doubles)
        {
            var hockey = IsHockey;
            if (!PaddleCollision(hockey ? GameConstants.PaddleRight - GameConstants.PaddleOffset
                    : GameConstants.PaddleLeft + GameConstants.PaddleOffset, LeftY, LeftHeight, true))
                PaddleCollision(hockey ? GameConstants.PaddleLeft + GameConstants.PaddleOffset
                    : GameConstants.PaddleRight - GameConstants.PaddleOffset, RightY, RightHeight, false);
        }
        if (_switches.Game is M5881xGame.TennisA or M5881xGame.HockeyA or M5881xGame.PingPong)
        {
            CheckAdditionalObstacles();
            return;
        }
        if (_switches.Game is not (M5881xGame.Volleyball or M5881xGame.VolleyballA)) return;
        for (var row = 0; row < GameConstants.VolleyRows; row++)
            for (var column = 0; column < 2; column++)
            {
                var red = new M5881xRectangle(GameConstants.VolleyRedX + column * GameConstants.VolleyColumnStep,
                    GameConstants.VolleyRedY + row * GameConstants.VolleyRowStep, GameConstants.VolleyWidth, GameConstants.VolleyHeight);
                var green = new M5881xRectangle(GameConstants.VolleyGreenX + column * GameConstants.VolleyColumnStep,
                    GameConstants.VolleyGreenY + row * GameConstants.VolleyRowStep, GameConstants.VolleyWidth, GameConstants.VolleyHeight);
                if (Ball.Intersects(red)) { VolleyCollision(red, true); return; }
                if (Ball.Intersects(green)) { VolleyCollision(green, false); return; }
            }
    }

    private bool PaddleCollision(int x, int y, int height, bool left)
    {
        var paddle = new M5881xRectangle(x, y, GameConstants.PaddleWidth, height);
        if (!Ball.Intersects(paddle)) return false;
        Bounce(paddle, left, false);
        return true;
    }

    private void Bounce(M5881xRectangle rectangle, bool left, bool obstacle)
    {
        var contact = Math.Clamp((_ballY + GameConstants.BallHeight / 2.0 - rectangle.Y - rectangle.Height / 2.0)
            / (GameConstants.LargePaddleHeight / 2.0), -1, 1);
        _ballX = left ? rectangle.Right : rectangle.X - GameConstants.BallWidth;
        var speed = Math.Abs(_velocityX);
        var angle = contact * GameConstants.MaximumBounceAngle;
        if (obstacle && (_obstacleBounces >= GameConstants.MaximumObstacleBounces || (left ? _velocityX >= 0 : _velocityX <= 0)))
            angle = _random.Next(3) switch { 0 => -45, 1 => 0, _ => 45 };
        _velocityX = left ? speed : -speed;
        _velocityY = Math.Tan(angle * Math.PI / 180) * speed;
        _obstacleBounces = obstacle ? _obstacleBounces + 1 : 0;
        _paddleAudio = 0;
    }
}
