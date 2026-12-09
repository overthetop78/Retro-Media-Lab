namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const int ClockStateOffset = 6520, ContextBytes = 6524;
    public const int DivisionStateOffset = 6503;
    public const int UbcStateOffset = 6501, UbcAfterOffset = 6502, ExternalIrlModeOffset = 6500;
    public const uint ContextSignature = 0x70950010;
    public const int DmaTransactionOffset = 6436, DmaTransactionBytes = 64;
    public const int PhysicalBusOffset = 6236, PhysicalBusStateBytes = 200;
    public const int PowerStateOffset = 6219, StandbyWakeOffset = 6220, StandbyNmiOffset = 6228;
    public const int NmiInputOffset = 6216, NmiPendingOffset = 6217, DmaStatusReadOffset = 6218;
    public const int WatchdogInternalResetOffset = 6208;
    public const int DmaNextChannelOffset = 6144;
    public const int RefreshCompareReadOffset = 6145;
    public const int WatchdogOverflowReadOffset = 6146;
    public const int SignalPinsOffset = 6147, WatchdogReleaseOffset = 6194;
}
