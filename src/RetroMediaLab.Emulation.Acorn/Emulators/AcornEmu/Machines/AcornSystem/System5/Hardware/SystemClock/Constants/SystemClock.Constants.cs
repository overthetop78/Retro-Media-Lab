namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Constants;

internal static class SystemClockConstants
{
    internal const int StateVersion = 1;
    internal const long OscillatorFrequency = 24_000_000;
    internal const byte DivideByThreeSeed = 2;
    internal const byte Clock12 = 1;
    internal const byte Clock8 = 2;
    internal const byte Clock6 = 4;
    internal const byte Clock4 = 8;
    internal const byte Clock3 = 16;
    internal const byte Clock2 = 32;
    internal const byte Clock1 = 64;
    internal const int OutputCount = 7;
    internal const int Clock2HalfPeriodSourceClocks = 6;
    internal const int Clock2PeriodSourceClocks = 2 * Clock2HalfPeriodSourceClocks;
    internal const byte StableReceiverMask = Clock12 | Clock4 | Clock2;
}
