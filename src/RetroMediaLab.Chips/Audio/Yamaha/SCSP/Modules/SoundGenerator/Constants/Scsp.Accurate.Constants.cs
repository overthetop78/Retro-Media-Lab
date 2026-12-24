namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private const int EnvelopePhaseCount = (int)EnvelopePhase.Release + 1;
        private const int SlotRegisterCount = 16;
        private const int SoundStackCount = 64;
        private const int SoundStackDelayCount = 4;
        private const int OutputChannelCount = 2;
        private const int EnvelopeMaximum = 0x3FF;
        private const uint EnvelopeRateMaximum = 31;
        private const uint EnvelopeRateCount = EnvelopeRateMaximum + 1;
        private const uint EnvelopeClockRateFloor = 24;
        private const uint EnvelopeRateStepCeiling = 30;
        private const int EnvelopeDecayIncrement = 16;
        private const ushort LfoInitialCounter = 1;
        private const uint NoiseInitialState = 1;
        private const uint ShortWaveLevelMask = 0x780;
        private const int LfoModulationMaximum = 7;
        private const int LfoPitchGainBase = 0x40;
        private const int LfoPitchGainShift = 6;
        private const int LfoPeriodBase = 8;
        private const int LfoPeriodShift = 7;
        private const int LfoPeriodOffset = 4;
    }
}
