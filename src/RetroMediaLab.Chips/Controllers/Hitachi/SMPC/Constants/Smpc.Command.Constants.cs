namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
public sealed partial class Smpc
{
    private const int CommandOutputIndex = 31;
    private const int StatusOutputIndex = 0;
    private const int ReservedOutputIndex = 8;
    private const int CdStatusOutputIndex = 11;
    private const int MasterNmiShift = 3;
    private const int SystemResetShift = 1;
    private const int RtcOutputOffset = 1;
    private const int RegionOutputIndex = 9;
    private const int SystemStatusOutputIndex = 10;
    private const int SmemOutputOffset = 12;
    private const byte IntbackBreakMask = 0x40;
    private const byte IntbackContinueMask = 0x80;
    private const byte ResetDebounceFrames = 3;
    private const byte RtcInitializedMask = 0x80;
    private const int ResetDisabledShift = 6;
    private const int DotClockShift = 6;
    private const byte SystemStatusFixedBits = 0x24;
    private const byte SecondaryRunningMask = 0x10;
    private const byte CdRunningMask = 0x40;
    private const int IntbackStatusInputIndex = 0;
    private const int IntbackPeripheralInputIndex = 1;
    private const byte IntbackStatusRequestMask = 1;
}
