using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions;

public static partial class Hd63463ErrorCodeFunctions
{
    public static ushort Crc(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> data, ushort polynomial, ushort initial) =>
        AppendCrc(AppendCrc(initial, prefix, polynomial), data, polynomial);

    private static ushort AppendCrc(ushort state, ReadOnlySpan<byte> data, ushort polynomial)
    {
        foreach (var value in data)
        {
            state ^= (ushort)(value << C.ByteBits);
            for (var bit = 0; bit < C.ByteBits; bit++)
                state = unchecked((ushort)((state << 1) ^ ((state & E.CrcHighBit) != 0 ? polynomial : 0)));
        }
        return state;
    }
}
