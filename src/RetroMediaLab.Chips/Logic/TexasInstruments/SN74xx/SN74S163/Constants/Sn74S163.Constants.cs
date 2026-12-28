namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Constants;

internal static class Sn74S163Constants
{
    internal const int StateVersion = 1;
    internal const byte CounterMask = 0x0f;
    internal const byte CarryMask = 0x10;
    internal const byte ClearHigh = 1;
    internal const byte LoadHigh = 2;
    internal const byte EnableP = 4;
    internal const byte EnableT = 8;
    internal const int DataShift = 4;
    internal const int PeriodicCountShift = 4;
    internal const int PeriodicInputShift = 8;
}
