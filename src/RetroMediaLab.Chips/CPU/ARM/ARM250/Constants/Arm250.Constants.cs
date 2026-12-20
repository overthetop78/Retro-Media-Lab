namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Constants;

internal static class Arm250Constants
{
    internal const int CpuClockHz = 12_000_000;
    internal const int ReferenceClockHz = 24_000_000;
    internal const int IocClockHz = 2_000_000;
    internal const int MaximumRamBytes = 4 * 1024 * 1024;
    internal const int VgaClockHz = 25_175_000;
    internal const int HighVideoClockHz = 36_000_000;
    internal const byte SoundInterrupt = 0x02;
}
