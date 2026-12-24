namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private const int ChannelCount = 6;
    private const int OperatorsPerChannel = 4;
    private const int OperatorCount = ChannelCount * OperatorsPerChannel;
    private const int FeedbackHistoryCount = ChannelCount * 2;
    private const int EnvelopePipelineLength = 2;
    private const int TestRegisterBitCount = 8;
}
