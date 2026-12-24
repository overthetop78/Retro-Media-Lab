namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int TotalLevelBandCount = 11;
        private const int TotalLevelSignCount = 2;
        private const int TotalLevelResolution = 256;
        private const int TotalLevelTableLength = TotalLevelBandCount * TotalLevelSignCount * TotalLevelResolution;
        private const int WaveformLength = 1 << 10;
        private const int WaveformCount = 2;
        private const int PhaseFractionBits = 16;
        private const uint PhaseIntegerMask = ~((1u << PhaseFractionBits) - 1);
        private const int PhaseModulationShift = PhaseFractionBits + 1;
        private const int EnvelopeAttenuationShift = 5;
        private const uint SilentEnvelopeLevel = (uint)TotalLevelTableLength >> EnvelopeAttenuationShift;
    }
}
