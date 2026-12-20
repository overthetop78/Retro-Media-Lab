using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private readonly byte[] _special = new byte[Intel8271Constants.SpecialRegisterMask + 1];
    private byte _data;
    private byte _mode;
    private int _offset;
    private byte[] _buffer = [];
}
