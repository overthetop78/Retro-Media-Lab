namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private const uint ExtendedSignature = 0x32434443;
    private const byte ExtendedVersion = 2;
    private const int ContextVersionOffset = 4, ContextReservedOffset = 5, ContextProfileOffset = 6, ContextFeaturesOffset = 7;
    private const int ContextHostSizeOffset = 8, ContextSerialSizeOffset = 10, ContextTotalSizeOffset = 12;
    private const byte ContextHostFeature = 1, ContextSerialFeature = 2, ContextFeatureMask = 15;
    private const int HostCommandHeadOffset = 0, HostCommandCountOffset = 1, HostStatusHeadOffset = 2, HostStatusCountOffset = 3;
    private const int HostControlOffset = 4, HostOutputOffset = 5, HostFlagsOffset = 6, HostCommandsOffset = 8, HostStatusOffset = 16;
    private const int HostTriggeredFlag = 1, HostStopFlag = 2, HostEnableFlag = 4, HostReadFlag = 8, HostWriteFlag = 16;
    private const int HostSelectedFlag = 32, HostAcceptedFlag = 64, HostReadDataFlag = 128, HostLastFlag = 256, HostFlagsMask = 0x1ff;
    private const int SerialFlagsOffset = 0, SerialBitsOffset = 2, SerialSyncOffset = 3, SerialShiftOffset = 4, SerialErrorShiftOffset = 6;
    private const int SerialClocksOffset = 8, SerialPositionOffset = 10, SerialCountOffset = 12, SerialFrameOffset = 64;
    private const int SerialWordStatus0Offset = 16, SerialWordStatus3Offset = 17, SerialWordCycleOffset = 20;
    private const int SerialCselFlag = 1, SerialLmselFlag = 2, SerialBckFlag = 4, SerialLrckFlag = 8, SerialDataFlag = 16, SerialC2Flag = 32;
    private const int SerialSynchronizedFlag = 64, SerialWordCycleFlag = 128, SerialFlagsMask = 255, SerialReservedFormat = 3;
}
