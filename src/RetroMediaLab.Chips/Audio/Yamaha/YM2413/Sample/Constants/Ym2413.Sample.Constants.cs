namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int OperatorsPerChannel = 2;
        private const int FeedbackHistoryCount = 2;
        private const int SampleChannelCount = 9;
        private const int ChannelVolumeUnit = 100;
        private const int DefaultChannelVolume = ChannelVolumeUnit;
    }
}
