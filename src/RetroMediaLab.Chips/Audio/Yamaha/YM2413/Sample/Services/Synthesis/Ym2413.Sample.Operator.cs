namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private static int CalculateOperatorOutput(uint phase, uint envelope, int phaseModulation, uint waveformOffset)
        {
            unchecked
            {
                uint integerPhase = (phase & PhaseIntegerMask) + (uint)phaseModulation;
                uint waveformIndex = waveformOffset + (uint)(((int)integerPhase >> PhaseFractionBits) & (WaveformLength - 1));
                uint levelIndex = (envelope << EnvelopeAttenuationShift) + SineWaveformTable[(int)waveformIndex];
                if (levelIndex >= (uint)TotalLevelTableLength) return 0;
                return TotalLevelTable[(int)levelIndex];
            }
        }
    }
}
