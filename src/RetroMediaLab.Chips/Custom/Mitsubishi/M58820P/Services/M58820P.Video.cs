using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Enums;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Tables;
using ChipConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Constants.M58820PConstants;
using VideoConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Constants.M58820PVideoConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;

public sealed partial class M58820P
{
    private void DrawFrame()
    {
        MemoryMarshal.Cast<byte, uint>(_video.AsSpan()).Fill(VideoConstants.Border);
        for (var player = 0; player < Players; player++)
        {
            Bounds(player, out var left, out var right);
            var road = _input.Course == M58820PCourse.TwoPlayers ? VideoConstants.DoubleRoad : VideoConstants.SoloRoad;
            Rectangle(left, 0, right - left, ChipConstants.Height, road);
            for (var y = 0; y < ChipConstants.Height; y++)
                if ((y + (_scroll >> ChipConstants.FixedShift)) % VideoConstants.StripePeriod >= VideoConstants.StripeGap)
                {
                    Rectangle(left, y, 2, 1, VideoConstants.Line);
                    Rectangle(right - 2, y, 2, 1, VideoConstants.Line);
                }
            DrawDigit(_scores[player] / 10, left + 12, 14);
            DrawDigit(_scores[player] % 10, left + 24, 14);
            var color = Players == 2 ? VideoConstants.PlayerDouble : VideoConstants.PlayerSolo;
            if (_crashFrames[player] == 0 || (_frame & 4) == 0) DrawCar(_playerX[player], ChipConstants.CarY, color);
            for (var car = 0; car < (_input.DenseTraffic ? 2 : 1); car++)
            {
                var traffic = _traffic[player * 2 + car];
                DrawCar(traffic.X, traffic.Y >> ChipConstants.FixedShift, VideoConstants.Opponent);
            }
        }
        if (Players == 2)
            for (var y = 0; y < ChipConstants.Height; y++)
                if ((y + (_scroll >> ChipConstants.FixedShift)) % VideoConstants.StripePeriod >= VideoConstants.StripeGap)
                    Rectangle(ChipConstants.Width / 2 - 1, y, 2, 1, VideoConstants.Line);
    }

    private void DrawDigit(int digit, int x, int y)
    {
        var bits = M58820PVideoTables.Digits[digit];
        for (var row = 0; row < 5; row++)
            for (var column = 0; column < 3; column++)
                if ((bits & (1 << (14 - row * 3 - column))) != 0)
                    Rectangle(x + column * VideoConstants.DigitScale, y + row * VideoConstants.DigitScale,
                        VideoConstants.DigitScale, VideoConstants.DigitScale, VideoConstants.Line);
    }

    private void DrawCar(int x, int y, uint color)
    {
        var rows = M58820PVideoTables.Car;
        for (var row = 0; row < rows.Length; row++)
            for (var column = 0; column < 5; column++)
                if ((rows[row] & (1 << (4 - column))) != 0)
                    Rectangle(x + column * VideoConstants.SpriteScale, y + row * VideoConstants.SpriteScale,
                        VideoConstants.SpriteScale, VideoConstants.SpriteScale,
                        column is 0 or 4 ? VideoConstants.Line : color);
    }

    private void Rectangle(int x, int y, int width, int height, uint color)
    {
        var right = Math.Min(x + width, ChipConstants.Width);
        var bottom = Math.Min(y + height, ChipConstants.Height);
        x = Math.Max(0, x);
        y = Math.Max(0, y);
        if (right <= x || bottom <= y) return;
        var pixels = MemoryMarshal.Cast<byte, uint>(_video.AsSpan());
        for (var row = y; row < bottom; row++) pixels.Slice(row * ChipConstants.Width + x, right - x).Fill(color);
    }
}
