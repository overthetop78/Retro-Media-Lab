using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Hd63463ErrorCodeConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using System.Numerics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions;

internal static partial class Hd63463ErrorCodeFunctions
{
    public static bool Locate(uint syndrome, int dataBytes, out int address, out uint pattern)
    {
        address = 0;
        pattern = 0;
        if (syndrome == 0 || dataBytes < Hd63463ErrorCodeConstants.PatternBytes) return false;
        var candidate = syndrome;
        for (var index = 0; index < Hd63463ErrorCodeConstants.FireBytes; index++)
            candidate = ReverseFireByte(candidate);
        var found = false;
        // Undo the zero suffix following each possible three-byte error window.
        // A Fire burst is at most eleven bits; equivalent overlapping windows
        // are normalized to the same physical bytes before checking uniqueness.
        for (var offset = dataBytes - Hd63463ErrorCodeConstants.PatternBytes; offset >= 0; offset--)
        {
            if ((candidate & Hd63463ErrorCodeConstants.PatternOverflowMask) == 0 && candidate != 0
                && Hd63463ErrorCodeConstants.FireBits - BitOperations.LeadingZeroCount(candidate) - BitOperations.TrailingZeroCount(candidate) <= Hd63463ErrorCodeConstants.MaximumBurstBits)
            {
                var leadingBytes = (candidate & Hd63463ErrorCodeConstants.PatternHighByteMask) != 0 ? 0
                    : (candidate & Hd63463ErrorCodeConstants.PatternMiddleByteMask) != 0 ? 1 : Hd63463ErrorCodeConstants.PatternBytes - 1;
                var normalizedAddress = Math.Min(offset + leadingBytes, dataBytes - Hd63463ErrorCodeConstants.PatternBytes);
                var normalizedPattern = (candidate << ((normalizedAddress - offset) * Hd63463Constants.ByteBits)) & Hd63463ErrorCodeConstants.PatternMask;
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
            state = (state & 1) != 0 ? ((state ^ Hd63463ErrorCodeConstants.FirePolynomial) >> 1) | Hd63463ErrorCodeConstants.FireHighBit : state >> 1;
        return state;
    }

    private static readonly uint[] ReverseFireTable =
        BuildReverseFireTable();

    private static uint[] BuildReverseFireTable()
    {
        var table = new uint[Hd63463ErrorCodeConstants.ByteTableSize];

        for (var index = 0; index < table.Length; index++)
        {
            table[index] = ReverseZeros(
                (uint)index, Hd63463Constants.ByteBits);
        }

        return table;
    }

    private static uint ReverseFireByte(uint state)
    {
        return (state >> Hd63463Constants.ByteBits) ^
            ReverseFireTable[(byte)state];
    }
}
