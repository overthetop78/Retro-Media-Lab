namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private const int ErasureRamSize = BufferCapacity / ByteBits;
    private const int DecoderStateSize = 32;
    private const int DecoderContextSize = DecoderStateSize + RawSectorSize + ErasureRamSize;
    private const int DecoderContextOffset = ExtendedHeaderSize + HostContextSize + SerialContextSize;
    private const int DecoderFlagsOffset = 0, DecoderModeOffset = 1, DecoderFormatOffset = 2, DecoderPhaseOffset = 3;
    private const int DecoderControl0Offset = 4, DecoderControl1Offset = 5, DecoderSyncOffset = 6;
    private const int DecoderRawModeOffset = 7, DecoderRawFormOffset = 8, DecoderWordStatusOffset = 9;
    private const int DecoderPointerOffset = 10, DecoderCorrectedOffset = 12, DecoderReservedWordOffset = 14;
    private const int DecoderDeadlineOffset = 16, DecoderBlockCycleOffset = 20, DecoderRemainderOffset = 24, DecoderReservedTailOffset = 28;
    private const int DecoderActiveFlag = 1, DecoderBlockFlag = 2, DecoderNoCorrectionFlag = 4;
    private const int DecoderCrcFlag = 8, DecoderMissingEdcFlag = 16, DecoderEdcEnabledFlag = 32, DecoderFlagsMask = 63;
    private const byte ContextDecoderSectorFeature = 4, ContextErasureRamFeature = 8;
    private const int DecoderCompletedPhase = EccPhaseCount + 1;
    private const int DecoderMaximumCorrections = RawSectorSize * EccPhaseCount;
}
