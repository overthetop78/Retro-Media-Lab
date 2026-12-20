using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private readonly byte[][] _buffers = [new byte[Hd63463Constants.SectorBytes], new byte[Hd63463Constants.SectorBytes]];

    private int _buffer;

    private int _bufferOffset;
}
