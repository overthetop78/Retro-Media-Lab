using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Constants;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Enums;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Tables;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services;

public sealed partial class M58821P
{
    private int RowY(int row) => M58821PConstants.BankTop + row * M58821PConstants.RowPitch * (_input.Game == M58821PGame.BlockThrough ? 2 : 1);
    private static bool Overlap(int x, int y, int width, int height, int left, int top, int w, int h) => x < left + w && x + width > left && y < top + h && y + height > top;
    private bool HitBrick()
    {
        if (_passingBank) return false;
        for (var row = 0; row < M58821PConstants.Rows; row++)
        {
            if (_ballY + M58821PConstants.BallHeight <= RowY(row) || _ballY >= RowY(row) + M58821PConstants.BrickHeight) continue;
            for (var col = 0; col < M58821PConstants.Columns; col++)
            {
                var index = row * M58821PConstants.Columns + col;
                var brick = _bricks[index];
                if (brick == 0 || !Overlap(_ballX, _ballY, M58821PConstants.BallWidth, M58821PConstants.BallHeight,
                    M58821PConstants.BankLeft + col * M58821PConstants.ColumnPitch, RowY(row), M58821PConstants.BrickWidth, M58821PConstants.BrickHeight)) continue;
                if (brick == 3) return true;
                _bricks[index] = 0; _remaining--;
                if (brick == 2) _targets--;
                if (!Timed && !TargetGame) _score += M58821PTables.RowPoints[row];
                Tone(M58821PConstants.BrickTone);
                if (TargetGame ? _targets == 0 : _remaining == 0)
                {
                    _banks++;
                    if (TargetGame || Timed) { _completion = M58821PConstants.CompletionFrames; if (!Timed) _score = RemainingPoints(); }
                    else if (_banks == 1) _rebuild = true;
                    else _finished = true;
                }
                return !Timed;
            }
        }
        return false;
    }
    private int RemainingPoints()
    {
        var points = 0;
        for (var i = 0; i < _bricks.Length; i++) if (_bricks[i] is 1 or 2) points += M58821PTables.RowPoints[i / M58821PConstants.Columns];
        return points;
    }
    private void MoveBall()
    {
        var steps = Math.Max(Math.Abs(_velocityX), Math.Abs(_velocityY));
        var horizontal = 0; var vertical = 0;
        for (var step = 0; step < steps && !_finished && _completion == 0; step++)
        {
            horizontal += Math.Abs(_velocityX); vertical += Math.Abs(_velocityY);
            if (horizontal >= steps)
            {
                horizontal -= steps;
                var dx = Math.Sign(_velocityX); _ballX += dx;
                if (_ballX < M58821PConstants.FieldLeft || _ballX + M58821PConstants.BallWidth > M58821PConstants.FieldRight || HitBrick())
                { _ballX -= dx; _velocityX = -_velocityX; Tone(M58821PConstants.WallTone); }
            }
            if (vertical < steps) continue;
            vertical -= steps;
            var dy = Math.Sign(_velocityY);
            if (_feint && (_frames & 1) == 0) continue;
            _ballY += dy;
            if (_passingBank && _ballY > RowY(M58821PConstants.Rows - 1) + M58821PConstants.BrickHeight) _passingBank = false;
            var ceiling = _ballY < M58821PConstants.FieldTop;
            if (ceiling || HitBrick())
            {
                _ballY -= dy; _velocityY = -_velocityY;
                if (ceiling && !Timed) _paddleWidth = M58821PConstants.PaddleWidth / 2;
                Tone(M58821PConstants.WallTone);
            }
            else if (dy > 0 && Overlap(_ballX, _ballY, M58821PConstants.BallWidth, M58821PConstants.BallHeight,
                _paddle, M58821PConstants.PaddleY, _paddleWidth, M58821PConstants.PaddleHeight))
            {
                _ballY = M58821PConstants.PaddleY - M58821PConstants.BallHeight;
                var offset = _ballX + M58821PConstants.BallWidth / 2 - (_paddle + _paddleWidth / 2);
                _velocityX = offset < 0 ? -1 : 1; _velocityY = -2; _feint = false;
                Tone(M58821PConstants.PaddleTone);
                if (_rebuild) { _rebuild = false; BuildBank(); }
            }
            else if (dy > 0 && _input.Game == M58821PGame.BlockSave && _ballY + M58821PConstants.BallHeight >= M58821PConstants.FloorY && _ballY <= M58821PConstants.FloorY)
            {
                var col = Math.Clamp((_ballX - M58821PConstants.BankLeft) / M58821PConstants.ColumnPitch, 0, M58821PConstants.Columns - 1);
                if (_floor[col]) { _floor[col] = false; _ballY = M58821PConstants.FloorY - M58821PConstants.BallHeight; _velocityY = -_velocityY; Tone(M58821PConstants.BrickTone); }
            }
            if (_ballY >= M58821PConstants.Height)
            {
                _finished = !Timed && _balls == 0;
                _serving = !_finished;
                _ballX = M58821PConstants.FieldRight - M58821PConstants.BallWidth; _ballY = M58821PConstants.FieldTop + 2;
                _velocityX = -2; _velocityY = 1; _passingBank = true; _feint = false;
                _paddleWidth = M58821PConstants.PaddleWidth;
                Tone(M58821PConstants.LostTone);
                break;
            }
        }
    }
}
