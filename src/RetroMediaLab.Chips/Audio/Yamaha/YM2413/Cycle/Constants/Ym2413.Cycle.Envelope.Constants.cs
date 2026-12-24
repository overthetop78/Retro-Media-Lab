namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private const byte EnvelopeMaximum = (1 << 7) - 1;
        private const uint EnvelopeTestTimerMask = 0x2FFFF;
        private const int EnvelopeTestInputBit = 1 << 16;
    }
}
