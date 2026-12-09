
namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private long _inputClockCount;

    // Reference path for differential checks; clocks and bus transactions are unchanged.
    internal bool GroupSerialReadClocks { get; set; } = true;

    public int InputClockFrequency => _clock;
    public int ControllerClockFrequency => _chipClock;
    public long InputClockCount => _inputClockCount;
}
