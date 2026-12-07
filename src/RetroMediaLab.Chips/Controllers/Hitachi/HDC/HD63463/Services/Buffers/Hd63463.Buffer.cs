using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly byte[][] _buffers = [new byte[C.SectorBytes], new byte[C.SectorBytes]];

    private int _buffer;

    private int _bufferOffset;
}
