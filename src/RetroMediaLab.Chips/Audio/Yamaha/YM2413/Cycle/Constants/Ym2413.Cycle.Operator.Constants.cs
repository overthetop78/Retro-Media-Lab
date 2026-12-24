namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private const uint OperatorLogarithmMaximum = (1u << 12) - 1;
        private const uint OperatorTableMask = (1u << 8) - 1;
        private const uint WaveformPhaseMask = (1u << 10) - 1;
        private const uint WaveformMirrorBit = 1u << 8;
        private const int OperatorModulationMask = (1 << 9) - 1;
        private const byte FeedbackLevelMask = 7;
        private const ushort OperatorExponentShiftMask = 0x0F;
        private const int OperatorOutputChannelDelay = 7;
    }
}
