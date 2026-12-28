namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Constants;

/// <summary>Divisions numériques de 7Fh et phase des sorties CLKA/CLKB.</summary>
internal static class Aic010ClockConstants
{
    internal const int StateVersion = 1;
    internal const int BitsPerByte = 8;
    internal const int EdgesPerCycle = 2;
    internal const int SystemQuarterDivider = 4;
    internal const int SystemHalfDivider = 2;
    internal const int SystemDirectDivider = 1;
    internal const int SystemQuarterSelection = 0;
    internal const int SystemHalfSelection = 1;
    internal const int SetupHalfCycles = 1;
    internal const int HoldHalfCycles = 1;
    internal const byte CompareStartMask = 0x07;
    internal const byte ClocksHighImpedance = 0x08;
    internal const byte FourTransferClocks = 0x10;
    internal const int NonTransferClockShift = 6;
    internal const byte NonTransferClockMask = 0x03;
    internal const byte UnstableNonTransferClock = 0x03;
    internal const int TwoCyclesPerByte = 2;
    internal const int FourCyclesPerByte = 4;
}
