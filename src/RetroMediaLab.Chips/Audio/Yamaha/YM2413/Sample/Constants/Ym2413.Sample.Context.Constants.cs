namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        public const int ContextSize = 5984;
        private const int OperatorContextSize = 84;
        private const int ChannelContextSize = 184;
        private const int CanonicalFrequencyTableCount = 1024;
        private const int CanonicalFrequencyTableOffset = 1868;
        private const int CanonicalFrequencyFractionBits = 12;
    }
}
