namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    public const int ContextSize = 96;
    private const int PwmTimeUnitsPerMasterClock = 3;
    private const int PwmRegisterOffsetMask = 0x0e;
    private const int PwmControlOffset = 0;
    private const int PwmCycleOffset = 2;
    private const int PwmLeftPulseOffset = 4;
    private const int PwmRightPulseOffset = 6;
    private const int PwmMonoPulseOffset = 8;
    private const int PwmFifoEmptyStatus = 0x4000;
    private const int PwmFifoFullStatus = 0x8000;
    private const int PwmControlMask = 0x0f9f;
    private const int PwmTimerMask = 0x0f00;
    private const int PwmTimerShift = 8;
    private const int PwmTimerValueMask = PwmTimerMask >> PwmTimerShift;
    private const int PwmTimerMaximumInterval = 16;
    private const int PwmChannelModeMask = 3;
    private const int PwmRightChannelModeShift = 2;
    private const int PwmOutputModeMask = 0x0f;
    private const int PwmDmaEnableMask = 0x80;

    private const int PwmChannelCount = 2;
    private const int PwmFifoDepth = 3;
    private const int PwmOutputScale = 16384;
    private const int PwmSampleMask = 0x0fff;
    private const int PwmPeriodTimeUnits = 7;
    private const long PwmMaximumTime = (long)uint.MaxValue * PwmTimeUnitsPerMasterClock + PwmTimeUnitsPerMasterClock - 1;
    private const long PwmMaximumNextTick = PwmMaximumTime + (long)PwmSampleMask * PwmPeriodTimeUnits;
    private const int PwmPulseRegisterCount = 3;
    private const int PwmContextSignature = 0x032a0002;
    private const int PwmContextHeaderWordCount = 13;
    private const int PwmContextRequestFlagPresent = 0x80;
    private const int PwmContextRequestFlagAsserted = 0x01;
    private const int PwmContextRequestFlagsActive = PwmContextRequestFlagPresent | PwmContextRequestFlagAsserted;
    private const int PwmContextControlOffset = 4;
    private const int PwmContextCycleOffset = 8;
    private const int PwmContextLeftHeadOffset = 12;
    private const int PwmContextRightHeadOffset = 16;
    private const int PwmContextLeftCountOffset = 20;
    private const int PwmContextRightCountOffset = 24;
    private const int PwmContextLeftSampleOffset = 28;
    private const int PwmContextRightSampleOffset = 32;
    private const int PwmContextPeriodsOffset = 36;
    private const int PwmContextLeftOutputOffset = 40;
    private const int PwmContextRightOutputOffset = 44;
    private const int PwmContextInterruptOffset = 48;
    private const int PwmContextFifoOffset = 52;
    private const int PwmContextNextTickOffset = 64;
    private const int PwmContextTickOffset = 72;
    private const int PwmContextRequestFlagsOffset = 76;
    private const int PwmContextWriteLatchesOffset = 78;
    private const int PwmContextLastTimeOffset = 88;
}
