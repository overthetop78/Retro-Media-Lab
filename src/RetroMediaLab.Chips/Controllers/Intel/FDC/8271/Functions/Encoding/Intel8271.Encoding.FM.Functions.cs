using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private static ushort EncodeFmWord(byte value, byte clocks)
    {
        ushort word = 0;
        for (var bit = C.BitsPerByte - 1; bit >= 0; bit--)
            word = (ushort)((word << 2) | (((clocks >> bit) & 1) << 1) | ((value >> bit) & 1));
        return word;
    }
}
