namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const int ContextBytes = 6219;
    public const uint ContextSignature = 0x70950005;
    public const int NmiInputOffset = 6216, NmiPendingOffset = 6217, DmaStatusReadOffset = 6218;
    public const int WatchdogInternalResetOffset = 6208;
    public const int DmaNextChannelOffset = 6144;
    public const int RefreshCompareReadOffset = 6145;
    public const int WatchdogOverflowReadOffset = 6146;
    public const int SignalPinsOffset = 6147, WatchdogReleaseOffset = 6194;
}
