using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Tables;
using GameConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants.M5881xConstants;
using ExtendedConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants.M5881xGamesConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

internal abstract partial class M5881xModel
{
    private void DrawFrame()
    {
        var colors = M5881xVideoTables.Palette((int)_switches.Game);
        Fill(0, 0, GameConstants.SceneWidth, GameConstants.SceneHeight, colors[1]);
        Fill(GameConstants.CourtLeft, GameConstants.CourtTop, GameConstants.CourtWidth, GameConstants.CourtHeight, colors[0]);
        if (_switches.Game != M5881xGame.PingPong)
            Fill(GameConstants.CourtLeft, GameConstants.CourtTop, GameConstants.CourtWidth, GameConstants.WallThickness, colors[9]);
        Fill(GameConstants.CourtLeft, GameConstants.CourtBottom - GameConstants.WallThickness, GameConstants.CourtWidth, GameConstants.WallThickness, colors[9]);
        if (_switches.Game is M5881xGame.Tennis or M5881xGame.TennisA or M5881xGame.HockeyA)
            for (var index = 0; index < GameConstants.NetCount; index++)
                if (NetVisible(index)) Fill(NetX(index), GameConstants.NetY + index * GameConstants.NetStep,
                    GameConstants.PaddleWidth, GameConstants.NetHeight, colors[2]);
        if (_switches.Game == M5881xGame.PingPong)
            for (var index = ExtendedConstants.PingFirstRow; index < ExtendedConstants.PingFirstRow + ExtendedConstants.PingNetCount; index++)
                Fill(GameConstants.NetX, GameConstants.NetY + index * GameConstants.NetStep,
                    GameConstants.PaddleWidth, GameConstants.NetHeight, colors[2]);
        if (IsHockey)
        {
            Fill(GameConstants.CourtLeft, GameConstants.CourtTop, GameConstants.GoalWidth, GameConstants.GoalTop - GameConstants.CourtTop, colors[9]);
            Fill(GameConstants.CourtLeft, GameConstants.GoalBottom, GameConstants.GoalWidth, GameConstants.CourtBottom - GameConstants.GoalBottom, colors[9]);
            Fill(GameConstants.GoalRight, GameConstants.CourtTop, GameConstants.GoalWidth, GameConstants.GoalTop - GameConstants.CourtTop, colors[9]);
            Fill(GameConstants.GoalRight, GameConstants.GoalBottom, GameConstants.GoalWidth, GameConstants.CourtBottom - GameConstants.GoalBottom, colors[9]);
        }
        if (_switches.Game is M5881xGame.Volleyball or M5881xGame.VolleyballA)
            for (var row = 0; row < GameConstants.VolleyRows; row++)
                for (var column = 0; column < 2; column++)
                {
                    Fill(GameConstants.VolleyRedX + column * GameConstants.VolleyColumnStep,
                        GameConstants.VolleyRedY + row * GameConstants.VolleyRowStep,
                        GameConstants.VolleyWidth, GameConstants.VolleyHeight, GameConstants.VolleyRed);
                    Fill(GameConstants.VolleyGreenX + column * GameConstants.VolleyColumnStep,
                        GameConstants.VolleyGreenY + row * GameConstants.VolleyRowStep,
                        GameConstants.VolleyWidth, GameConstants.VolleyHeight, GameConstants.VolleyGreen);
                }
        DrawPaddle(GameConstants.PaddleLeft, LeftY, LeftHeight, colors[6], colors[7]);
        if (_switches.Game != M5881xGame.Shooting || TargetVisible)
            DrawPaddle(GameConstants.PaddleRight, RightY, RightHeight, colors[6], colors[7]);
        if (_switches.Doubles)
        {
            var hockey = IsHockey;
            DrawPaddle(hockey ? GameConstants.PaddleRight - GameConstants.PaddleOffset
                : GameConstants.PaddleLeft + GameConstants.PaddleOffset, LeftY, LeftHeight, colors[6], colors[7]);
            DrawPaddle(hockey ? GameConstants.PaddleLeft + GameConstants.PaddleOffset
                : GameConstants.PaddleRight - GameConstants.PaddleOffset, RightY, RightHeight, colors[6], colors[7]);
        }
        if (_running || (_blinkFrames / GameConstants.ScoreBlinkFrames & 1) == 0)
        {
            DrawScore(_leftScore, GameConstants.LeftScoreX, colors[3]);
            DrawScore(_rightScore, GameConstants.RightScoreX, colors[3]);
        }
        if (_moving)
            Fill(_ballX, _ballY, GameConstants.BallWidth, GameConstants.BallHeight,
                _ballX < GameConstants.CourtLeft || _ballX + GameConstants.BallWidth > GameConstants.CourtRight ? colors[8] : colors[2]);
    }

    private void DrawPaddle(int x, int y, int height, uint color, uint overflow)
    {
        Fill(x, y, GameConstants.PaddleWidth, height, color);
        if (y < GameConstants.CourtTop)
            Fill(x, y, GameConstants.PaddleWidth, Math.Min(height, GameConstants.CourtTop - y), overflow);
        if (y + height > GameConstants.CourtBottom)
            Fill(x, Math.Max(y, GameConstants.CourtBottom), GameConstants.PaddleWidth,
                y + height - Math.Max(y, GameConstants.CourtBottom), overflow);
    }

    private void DrawScore(int score, int x, uint color)
    {
        if (score >= 10)
            DrawDigit(score / 10, x - GameConstants.DigitScale * GameConstants.DigitGap, color);
        DrawDigit(score % 10, x, color);
    }

    private void DrawDigit(int digit, int x, uint color)
    {
        var mask = M5881xVideoTables.Digits[digit];
        for (var row = 0; row < GameConstants.DigitHeight; row++)
            for (var column = 0; column < GameConstants.DigitWidth; column++)
                if ((mask & (1 << ((GameConstants.DigitHeight - 1 - row) * GameConstants.DigitWidth + GameConstants.DigitWidth - 1 - column))) != 0)
                    Fill(x + column * GameConstants.DigitScale, GameConstants.ScoreY + row * GameConstants.DigitScale,
                        GameConstants.DigitScale, GameConstants.DigitScale, color);
    }

    private void Fill(int x, int y, int width, int height, uint color)
    {
        var left = Math.Clamp(x / GameConstants.RenderScale, 0, GameConstants.Width);
        var top = Math.Clamp(y / GameConstants.RenderScale, 0, GameConstants.Height);
        var right = Math.Clamp((x + width + GameConstants.RenderScale - 1) / GameConstants.RenderScale, 0, GameConstants.Width);
        var bottom = Math.Clamp((y + height + GameConstants.RenderScale - 1) / GameConstants.RenderScale, 0, GameConstants.Height);
        if (right <= left || bottom <= top) return;
        // Le tampon public reste BGRA sur les hôtes des deux boutismes.
        var word = BitConverter.IsLittleEndian ? color : System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(color);
        var pixels = MemoryMarshal.Cast<byte, uint>(_video.AsSpan());
        for (var row = top; row < bottom; row++)
            pixels.Slice(row * GameConstants.Width + left, right - left).Fill(word);
    }
}
