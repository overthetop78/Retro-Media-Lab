namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int LfoCounterFractionBits = 24;
        private const int LfoAmplitudeStepCount = 210;
        private const uint LfoAmplitudePeriod = (uint)LfoAmplitudeStepCount << LfoCounterFractionBits;
        private const uint LfoAmplitudeIncrement = 1u << 18;
        private const uint LfoPhaseIncrement = 1u << 14;
        private const uint LfoPhaseMask = 7u;
    }
}
