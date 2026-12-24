namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private const int InstrumentNibbleMask = 0x0F;
        private const int KeyScaleRateModeMask = 0x10;
        private const int EnvelopeTypeMask = 0x20;
        private const int VibratoModeMask = 0x40;
        private const int AmplitudeModeMask = 0x80;
        private const int KeyScaleLevelShift = 6;
        private const int KeyScaleLevelMaximum = 3;
        private const int DisabledKeyScaleShift = 31;
        private const int ModulatorTotalLevelMask = 0x3F;
        private const int TotalLevelScaleShift = 1;
        private const int ModulatorWaveformMask = 0x08;
        private const int CarrierWaveformMask = 0x10;
        private const int FeedbackMask = 7;
        private const int FeedbackShiftBase = 8;
        private const int RhythmInstrumentStart = 16;
        private const int InstrumentBytes = 8;
    }
}
