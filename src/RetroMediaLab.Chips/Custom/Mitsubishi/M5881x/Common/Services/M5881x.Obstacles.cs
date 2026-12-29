using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using GameConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants.M5881xConstants;
using ExtendedConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants.M5881xGamesConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

internal abstract partial class M5881xModel
{
    private bool IsHockey => _switches.Game is M5881xGame.Hockey or M5881xGame.HockeyA;
    private int NetX(int row) => GameConstants.NetX + (_switches.Game == M5881xGame.TennisA
        ? ((row & 1) == 0 ? -GameConstants.PaddleWidth : GameConstants.PaddleWidth) : 0);

    private bool NetVisible(int row) => _switches.Game != M5881xGame.HockeyA
        || row is < ExtendedConstants.GateFirstRow or > ExtendedConstants.GateLastRow
        || (_blinkFrames / GameConstants.ScoreBlinkFrames & 1) == 0;

    private void CheckAdditionalObstacles()
    {
        var pingPong = _switches.Game == M5881xGame.PingPong;
        var start = pingPong ? ExtendedConstants.PingFirstRow : 0;
        var count = pingPong ? ExtendedConstants.PingNetCount : GameConstants.NetCount;
        for (var index = start; index < start + count; index++)
        {
            if (!NetVisible(index)) continue;
            var net = new M5881xRectangle(NetX(index), GameConstants.NetY + index * GameConstants.NetStep,
                GameConstants.PaddleWidth, GameConstants.NetHeight);
            if (!Ball.Intersects(net)) continue;
            if (_switches.Game == M5881xGame.TennisA)
            {
                // Déviation verticale du filet, sans renvoyer la balle vers son expéditeur.
                _ballY = _velocityY >= 0 ? net.Y - GameConstants.BallHeight : net.Bottom;
                _velocityY = -_velocityY;
                _wallAudio = 0;
            }
            else Bounce(net, _velocityX < 0, true);
            return;
        }
    }

    private void VolleyCollision(M5881xRectangle obstacle, bool left)
    {
        if (_switches.Game == M5881xGame.VolleyballA)
        {
            var horizontal = Math.Min(Ball.Right - obstacle.X, obstacle.Right - Ball.X);
            var vertical = Math.Min(Ball.Bottom - obstacle.Y, obstacle.Bottom - Ball.Y);
            if (vertical < horizontal)
            {
                _ballY = _velocityY >= 0 ? obstacle.Y - GameConstants.BallHeight : obstacle.Bottom;
                _velocityY = -_velocityY;
                _wallAudio = 0;
                return;
            }
        }
        Bounce(obstacle, left, true);
    }
}
