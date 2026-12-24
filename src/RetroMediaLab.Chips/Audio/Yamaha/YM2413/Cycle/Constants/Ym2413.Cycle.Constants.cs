namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        public const uint Ym2413 = (uint)Variant.Ym2413, Ds1001 = (uint)Variant.Ds1001, Ym2413B = (uint)Variant.Ym2413B;
        private const int ClockOutputCount = 2;
        private const int FmChannelCount = 9;
        private const int OperatorPhaseCount = FmChannelCount * InstrumentOperatorCount;
        private const int EnvelopeRateCount = 3;
        private const int ChannelVolumeUnit = 100;
        private const int DefaultChannelVolume = ChannelVolumeUnit;
        private const ushort FrequencyNumberMask = 0x1FF;
        private const byte OctaveBlockMask = 7;
        private const byte KeyScaleLevelMask = 3;
    }
}
