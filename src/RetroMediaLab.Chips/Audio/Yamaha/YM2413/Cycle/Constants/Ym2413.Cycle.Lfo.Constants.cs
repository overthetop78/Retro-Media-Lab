namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private const int LfoVibratoStepBits = 10;
        private const int LfoVibratoStepMask = (1 << LfoVibratoStepBits) - 1;
        private const int LfoAmplitudeStepBits = 6;
        private const int LfoAmplitudeStepMask = (1 << LfoAmplitudeStepBits) - 1;
        private const byte LfoVibratoPhaseMask = 7;
        private const int LfoAmplitudeMagnitudeMask = 0x7F;
        private const int LfoAmplitudeTurnMask = 0x69;
        private const int LfoAmplitudeResetMask = 0xFF;
    }
}
