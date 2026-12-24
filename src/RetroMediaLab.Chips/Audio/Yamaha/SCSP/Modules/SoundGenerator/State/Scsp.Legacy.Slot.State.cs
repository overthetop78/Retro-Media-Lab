namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly LegacySlot[] _legacySlots = new LegacySlot[SoundSlotCount];

    private struct LegacySlot
    {
        public byte Pcm8Bit;
        public byte SoundSourceControl;
        public byte LoopControl;
        public byte Key;
        public uint SampleByteBase;
        public uint SampleWordBase;
        public uint FrequencyCounter;
        public uint FrequencyIncrement;
        public uint UnadjustedFrequencyIncrement;
        public int EnvelopeCounter;
        public LegacyEnvelopeStep EnvelopeStep;
        public int AttackIncrement;
        public int DecayIncrement;
        public int SustainIncrement;
        public int ReleaseIncrement;
        public int EnvelopeCompare;
        public LegacyEnvelopePhase EnvelopePhase;
        public int Envelope;
        public LegacyEnvelopeEvent? NextEnvelopeEvent;
        public uint LfoCounter;
        public int LfoIncrement;
        public uint StartAddress;
        public uint LoopStart;
        public uint LoopEnd;
        public int TotalLevel;
        public int SustainLevel;
        public int AttackRate;
        public int DecayRate;
        public int SustainRate;
        public int ReleaseRate;
        public LegacyRatePointer AttackRatePointer;
        public LegacyRatePointer DecayRatePointer;
        public LegacyRatePointer SustainRatePointer;
        public LegacyRatePointer ReleaseRatePointer;
        public uint KeyRateScale;
        public int[]? LfoFrequencyWave;
        public int[]? LfoEnvelopeWave;
        public byte LfoFrequencySensitivity;
        public byte LfoEnvelopeSensitivity;
        public byte FrequencyShift;
        public byte DirectLevelLeft;
        public byte DirectLevelRight;
        public byte EffectLevelLeft;
        public byte EffectLevelRight;
    }
}
