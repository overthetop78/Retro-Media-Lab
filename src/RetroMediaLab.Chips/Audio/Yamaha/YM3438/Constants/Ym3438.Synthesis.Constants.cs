namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private const uint ChannelAccumulateDelay = 18u;
    private const uint FmPreviousOperatorDelay = 18u;
    private const uint FmGenerateDelay = 19u;
    private const int AlgorithmCount = 8;
    private const int RoutingInputCount = 6;
    private const int RoutingOperatorStride = AlgorithmCount * RoutingInputCount;
    private const int RoutingFeedbackCurrentOffset = 0;
    private const int RoutingFeedbackPreviousOffset = 8;
    private const int RoutingOperator2Offset = 16;
    private const int RoutingPreviousToSecondOffset = 24;
    private const int RoutingPreviousToFirstOffset = 32;
    private const int RoutingCarrierOutputOffset = 40;
    private const int ChannelOperatorShift = 5;
    private const int ChannelAccumulatorMaximum = 255;
    private const int ChannelAccumulatorMinimum = -256;
    private const int DacBypassTestBit = 5;
    private const int FeedbackShiftBase = 10;
    private const uint Operator2PipelineGroup = 2u;
    private const int WaveformPhaseShift = 10;
    private const uint WaveformPhaseMask = 1023u;
    private const int WaveformMirrorMask = 256;
    private const int RomIndexMask = 255;
    private const int WaveformNegativeMask = 512;
    private const int OperatorEnvelopeShift = 2;
    private const int OperatorLevelMaximum = 8191;
    private const int ExponentialHiddenBit = 1024;
    private const int ExponentialOutputShift = 2;
    private const int ExponentialFractionBits = 8;
    private const int OperatorSignShift = 13;
    private const uint OperatorSignMask = 1u << OperatorSignShift;
    private const uint OperatorMagnitudeMask = OperatorSignMask - 1;
    private const int FmSignTestBit = 4;
    private const uint OutputHalfPeriod = 12u;
    private const uint OutputPhaseMask = OutputTicksPerChannel - 1;
    private const int OutputGroupShift = 2;
    private const uint DacOutputGroup = 1u;
    private const int DacSignShift = 8;
    private const uint DacSignMask = 1u << DacSignShift;
    private const uint DacMagnitudeMask = DacSignMask - 1;
    private const short Ym2612OutputScale = 3;
}
