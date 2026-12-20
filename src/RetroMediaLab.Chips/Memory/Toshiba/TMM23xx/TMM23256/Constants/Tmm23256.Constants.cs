namespace RetroMediaLab.Chips.Memory.Toshiba.TMM23xx.TMM23256.Constants;

internal static class Tmm23256Constants
{
    internal const int Capacity = 32768, StateVersion = 4;
    internal const long AddressHold = 30, CePulse = 150, CeOff = 70, Cycle = 230, Startup = 100_000;
    internal const long MaximumAccess = 150, MaximumOutputEnable = 70, MaximumOutputDisable = 70;
}
