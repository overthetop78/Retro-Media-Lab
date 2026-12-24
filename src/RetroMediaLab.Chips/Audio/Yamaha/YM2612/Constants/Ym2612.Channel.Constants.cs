namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const int ChannelCount = 6;
    private const int OperatorsPerChannel = 4;
    private const int FeedbackHistoryCount = 2;
    private const int SpecialChannelIndex = 2;
    private const int SpecialFrequencyCount = 3;
    private const byte AlgorithmMask = 7;
    private const int PhaseModulationSensitivityMask = 0xE0;
    private const byte KeyCodeMask = 0x1F;
    private const byte FrequencyHighLatchMask = 0x3F;
}
