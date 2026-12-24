namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const uint RhythmPhaseQuarterCycle = (uint)WaveformLength / 4;
        private const uint RhythmPhaseHalfCycle = (uint)WaveformLength / 2;
        private const uint HiHatPhaseOffset = 0xD0u;
        private const int BassDrumChannel = 6;
        private const int HiHatSnareChannel = 7;
        private const int TomCymbalChannel = 8;
        private const int RhythmModeMask = 0x20;
    }
}
