using System.Numerics;
using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

public sealed partial class Mc6847
{
    /// <inheritdoc />
    public int TryAdvanceStableHalfClocks(int halfClocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(halfClocks);
        if (halfClocks == 0) return 0;
        var half = _timing.HalfClock;
        var count = Math.Min(halfClocks, Mc6847Constants.HalfClocksPerLine - half - 1);
        if (half >= Mc6847Constants.ActiveHalfClockStart && half < Mc6847Constants.ActiveHalfClockEnd)
            count = Math.Min(count, Mc6847Constants.ActiveHalfClockEnd - half - 1);
        else
        {
            // Frontières conservatives des sorties numériques et du composite nominal.
            var boundary = half < Mc6847Constants.EqualisingPulseHalfClocks ? Mc6847Constants.EqualisingPulseHalfClocks
                : half < Mc6847Constants.HorizontalSyncEnd ? Mc6847Constants.HorizontalSyncEnd
                : half < Mc6847Constants.BurstHalfClockStart ? Mc6847Constants.BurstHalfClockStart
                : half < Mc6847Constants.RowPresetStart ? Mc6847Constants.RowPresetStart
                : half < Mc6847Constants.RowPresetEnd ? Mc6847Constants.RowPresetEnd
                : half < Mc6847Constants.BurstHalfClockEnd ? Mc6847Constants.BurstHalfClockEnd
                : half < Mc6847Constants.BorderHalfClockStart ? Mc6847Constants.BorderHalfClockStart
                : half < Mc6847Constants.ActiveHalfClockStart ? Mc6847Constants.ActiveHalfClockStart
                : half < Mc6847Constants.ActiveHalfClockEnd ? Mc6847Constants.ActiveHalfClockEnd
                : half < Mc6847Constants.HalfClocksPerLine - Mc6847Constants.HorizontalSyncEnd
                    ? Mc6847Constants.HalfClocksPerLine - Mc6847Constants.HorizontalSyncEnd : Mc6847Constants.HalfClocksPerLine;
            count = Math.Min(count, boundary - half - 1);
        }
        if (count <= 0) return 0;
        if (_timing.ActiveLine && _nextFetchHalfClock > half)
            count = Math.Min(count, _nextFetchHalfClock - half - 1);
        if (count <= 0) return 0;
        if (Active && _displayValid && _cellDot < _pixels.PixelCount)
        {
            var remaining = _pixels.PixelCount - _cellDot - 1;
            if (remaining == 0) return 0;
            // Comparer les nibbles au niveau courant, sans nouvelle lecture mémoire.
            var next = _pixels.Pixels >> ((_cellDot + 1) * Mc6847Constants.PackedColourBits);
            var repeated = (ulong)Colour * 0x1111111111111111UL;
            var run = BitOperations.TrailingZeroCount(next ^ repeated) / Mc6847Constants.PackedColourBits;
            count = Math.Min(count, Math.Min(remaining, run));
        }
        if (count <= 0) return 0;
        _timing.AdvanceStableHalfClocks(count);
        if (_displayValid) _cellDot += count;
        return count;
    }
}
