namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private const int RhythmNoiseRegisterBits = 23;
        private const int RhythmNoiseFeedbackTap = 14;
        private const int DelayedRhythmEnableMask = 0x40;
        private const int RhythmEnableMask = 0x80;
    }
}
