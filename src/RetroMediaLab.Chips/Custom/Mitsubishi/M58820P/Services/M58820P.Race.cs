using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Enums;
using ChipConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Constants.M58820PConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;

public sealed partial class M58820P
{
    private int Players => _input.Course == M58820PCourse.TwoPlayers ? 2 : 1;

    private void Bounds(int player, out int left, out int right)
    {
        left = player == 1 ? ChipConstants.Width / 2 : ChipConstants.Border;
        right = _input.Course == M58820PCourse.Wide ? ChipConstants.Width - ChipConstants.Border
            : _input.Course == M58820PCourse.Narrow ? ChipConstants.SingleNarrowRight
            : player == 0 ? ChipConstants.Width / 2 : ChipConstants.Width - ChipConstants.Border;
    }

    private void ConfigureTraffic()
    {
        for (var player = 0; player < Players; player++)
        {
            Bounds(player, out var left, out var right);
            _playerX[player] = (left + right - ChipConstants.CarWidth) / 2;
            for (var car = 0; car < 2; car++) Spawn(player, car, true);
        }
    }

    private void Spawn(int player, int car, bool initial)
    {
        Bounds(player, out var left, out var right);
        ref var traffic = ref _traffic[player * 2 + car];
        traffic.X = _random.Next(left + 4, right - ChipConstants.CarWidth - 3);
        traffic.Y = (-ChipConstants.CarHeight - (initial ? car * ChipConstants.EnemySpacing : 0)
            - _random.Next(16, 48)) * ChipConstants.FixedOne;
        traffic.Direction = _random.Next(2) == 0 ? -1 : 1;
    }

    private int DistanceStep => _input.Course != M58820PCourse.TwoPlayers && !_input.HighGear
        ? ChipConstants.SlowStep : _input.Speed switch
        {
            M58820PSpeed.Low => ChipConstants.SlowStep,
            M58820PSpeed.Medium => ChipConstants.MediumStep,
            _ => ChipConstants.FastStep
        };

    private void AdvanceRace()
    {
        var step = DistanceStep;
        _scroll = (_scroll + step) & ((32 * ChipConstants.FixedOne) - 1);
        for (var player = 0; player < Players; player++)
        {
            if (_crashFrames[player] > 0) { _crashFrames[player]--; continue; }
            Bounds(player, out var left, out var right);
            var steering = player == 0 ? _input.LeftSteering : _input.RightSteering;
            var x = left + (int)((long)(steering - short.MinValue) * (right - left - ChipConstants.CarWidth) / ushort.MaxValue);
            if (_input.BadRoad) x += ((_frame / 6) & 1) == 0 ? -2 : 2;
            _playerX[player] = Math.Clamp(x, left, right - ChipConstants.CarWidth);
            if (_input.GuardRailCollision && (x <= left || x >= right - ChipConstants.CarWidth)) Crash(player);
            for (var car = 0; car < (_input.DenseTraffic ? 2 : 1); car++)
            {
                ref var traffic = ref _traffic[player * 2 + car];
                traffic.Y += step;
                if (_input.Zigzag && _frame % 6 == 0)
                {
                    traffic.X += traffic.Direction * 2;
                    if (traffic.X <= left + 2 || traffic.X >= right - ChipConstants.CarWidth - 2) traffic.Direction = -traffic.Direction;
                    traffic.X = Math.Clamp(traffic.X, left + 2, right - ChipConstants.CarWidth - 2);
                }
                var y = traffic.Y >> ChipConstants.FixedShift;
                if (_crashFrames[player] == 0 && y + ChipConstants.CarHeight > ChipConstants.CarY
                    && y < ChipConstants.CarY + ChipConstants.CarHeight
                    && traffic.X + ChipConstants.CarWidth > _playerX[player]
                    && traffic.X < _playerX[player] + ChipConstants.CarWidth)
                {
                    Crash(player);
                    Spawn(player, car, false);
                }
                else if (y >= ChipConstants.Height)
                {
                    _scores[player] = (_scores[player] + 1) % ChipConstants.ScoreModulo;
                    Spawn(player, car, false);
                }
            }
        }
    }

    private void Crash(int player) => _crashFrames[player] = ChipConstants.CrashFrames;
}
