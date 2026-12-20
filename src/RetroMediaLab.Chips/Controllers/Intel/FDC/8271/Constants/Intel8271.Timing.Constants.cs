namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants;

internal static partial class Intel8271Constants
{
    public const int ChipCyclesPerHalfBit = 8;
    public const int WriteGateDelayMicroseconds = 2;
    public const int ChipCyclesPerBit = 16;
    public const int DirectionSetupMicroseconds = 10;
    public const int StepPulseMicroseconds = 10;
    public const int MicrosecondsPerSecond = 1_000_000;
    public const int FmBytesPerSecond = 15625;
    public const int DefaultOwnerClock = 2_000_000;
    public const int MiniClock = 2_000_000;
    public const int StandardClock = 4_000_000;
    public const int ChipCyclesPerByte = 128;
    public const int DmaDeadlineChipCycles = 124;
    public const int ChipCyclesPerMillisecond = 4000;
    public const int HeadLoadUnitMilliseconds = 4;
    public const int MillisecondsPerSecond = 1000;
    public const int UnloadForever = 15;
    public const int DefaultStepRate = 3;
    public const int DefaultSettleTime = 1;
    public const int DefaultLoadUnload = 0x3f;
    public const int PercentageScale = 100;
}
