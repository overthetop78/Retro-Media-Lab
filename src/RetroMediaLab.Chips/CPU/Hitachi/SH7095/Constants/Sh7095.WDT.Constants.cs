namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const int WatchdogControlRegister = 0x80;
    public const int WatchdogResetControlRegister = 0x83;
    public const byte WatchdogResetEnable = 0x40;
    public const byte WatchdogResetSelect = 0x20;
    public const byte WatchdogResetOverflow = 0x80;
    public const int WatchdogInternalResetCycles = 512;
    public const int WatchdogOutputPulseCycles = 128;
}
