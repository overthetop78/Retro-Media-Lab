using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Constants;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Enums;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Tables;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services;

public sealed partial class M58821P
{
    private void DrawFrame()
    {
        MemoryMarshal.Cast<byte, uint>(_video.AsSpan()).Fill(M58821PConstants.Black);
        Rectangle(29, M58821PConstants.FieldTop, 3, Height, M58821PConstants.White);
        Rectangle(M58821PConstants.FieldRight, M58821PConstants.FieldTop, 3, Height, M58821PConstants.White);
        Rectangle(29, 13, 262, 3, M58821PConstants.White);
        Number(_score, 48, 22, 3); Number(_previousScore, 150, 22, 3);
        if (!Timed) Number(_balls, 250, 22, 1);
        for (var row = 0; row < M58821PConstants.Rows; row++)
            for (var col = 0; col < M58821PConstants.Columns; col++)
            {
                var brick = _bricks[row * M58821PConstants.Columns + col];
                if (brick == 0) continue;
                var color = row < 2 ? M58821PConstants.Red : row < 4 ? M58821PConstants.Orange : M58821PConstants.Green;
                if (brick == 2) color = (_frames / 15 & 1) == 0 ? M58821PConstants.Cyan : M58821PConstants.Purple;
                var fall = _completion > 0 ? (M58821PConstants.CompletionFrames - _completion) * 3 : 0;
                Rectangle(M58821PConstants.BankLeft + col * M58821PConstants.ColumnPitch, RowY(row) + fall,
                    M58821PConstants.BrickWidth, M58821PConstants.BrickHeight, color);
            }
        for (var col = 0; col < _floor.Length; col++) if (_floor[col]) Rectangle(M58821PConstants.BankLeft + col * M58821PConstants.ColumnPitch,
            M58821PConstants.FloorY, M58821PConstants.BrickWidth, 2, M58821PConstants.Orange);
        Rectangle(_paddle, M58821PConstants.PaddleY, _paddleWidth, M58821PConstants.PaddleHeight, M58821PConstants.White);
        if (!_finished && !_serving && _completion == 0) Rectangle(_ballX, _ballY, M58821PConstants.BallWidth, M58821PConstants.BallHeight, M58821PConstants.White);
    }
    private void Rectangle(int x, int y, int width, int height, uint color)
    {
        var right = Math.Min(Width, x + width); var bottom = Math.Min(Height, y + height);
        x = Math.Max(0, x); y = Math.Max(0, y);
        if (right <= x || bottom <= y) return;
        var pixels = MemoryMarshal.Cast<byte, uint>(_video.AsSpan());
        for (; y < bottom; y++) pixels.Slice(y * Width + x, right - x).Fill(color);
    }
    private void Number(int value, int x, int y, int digits)
    {
        for (var digit = digits - 1; digit >= 0; digit--)
        {
            var shape = M58821PTables.Digits[value % 10]; value /= 10;
            for (var bit = 0; bit < 15; bit++) if ((shape & (1 << (14 - bit))) != 0)
                Rectangle(x + digit * 12 + bit % 3 * 3, y + bit / 3 * 3, 3, 3, M58821PConstants.White);
        }
    }
}
