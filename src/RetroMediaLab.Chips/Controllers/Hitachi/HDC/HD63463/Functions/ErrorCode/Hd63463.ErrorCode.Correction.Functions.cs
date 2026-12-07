using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using System.Numerics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions;

public static partial class Hd63463ErrorCodeFunctions
{
    public static bool Locate(uint syndrome, int dataBytes, out int address, out uint pattern)
    {
        address = 0;
        pattern = 0;
        if (syndrome == 0 || dataBytes < E.PatternBytes) return false;
        var candidate = syndrome;
        for (var index = 0; index < E.FireBytes; index++)
            candidate = ReverseFireByte(candidate);
        var found = false;
        // Undo the zero suffix following each possible three-byte error window.
        // A Fire burst is at most eleven bits; equivalent overlapping windows
        // are normalized to the same physical bytes before checking uniqueness.
        for (var offset = dataBytes - E.PatternBytes; offset >= 0; offset--)
        {
            if ((candidate & E.PatternOverflowMask) == 0 && candidate != 0
                && E.FireBits - BitOperations.LeadingZeroCount(candidate) - BitOperations.TrailingZeroCount(candidate) <= E.MaximumBurstBits)
            {
                var leadingBytes = (candidate & E.PatternHighByteMask) != 0 ? 0
                    : (candidate & E.PatternMiddleByteMask) != 0 ? 1 : E.PatternBytes - 1;
                var normalizedAddress = Math.Min(offset + leadingBytes, dataBytes - E.PatternBytes);
                var normalizedPattern = (candidate << ((normalizedAddress - offset) * C.ByteBits)) & E.PatternMask;
                if (found && (address != normalizedAddress || pattern != normalizedPattern)) return false;
                found = true;
                address = normalizedAddress;
                pattern = normalizedPattern;
            }
            candidate = ReverseFireByte(candidate);
        }
        return found;
    }

    private static uint ReverseZeros(uint state, int bits)
    {
        for (var bit = 0; bit < bits; bit++)
            state = (state & 1) != 0 ? ((state ^ E.FirePolynomial) >> 1) | E.FireHighBit : state >> 1;
        return state;
    }

    private static readonly uint[] ReverseFireTable =
        BuildReverseFireTable();

    private static uint[] BuildReverseFireTable()
    {
        var table = new uint[256];

        for (var index = 0; index < table.Length; index++)
        {
            table[index] = ReverseZeros(
                (uint)index, C.ByteBits);
        }

        return table;
    }

    private static uint ReverseFireByte(uint state)
    {
        return (state >> C.ByteBits) ^
            ReverseFireTable[(byte)state];
    }
}
