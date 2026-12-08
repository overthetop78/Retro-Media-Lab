namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const int ContextBytes = 6216;
    public const uint ContextSignature = 0x70950004;
    public const int WatchdogInternalResetOffset = 6208;
    public const int DmaNextChannelOffset = 6144;
    public const int RefreshCompareReadOffset = 6145;
    public const int WatchdogOverflowReadOffset = 6146;
    public const int SignalPinsOffset = 6147, WatchdogReleaseOffset = 6194;
}
