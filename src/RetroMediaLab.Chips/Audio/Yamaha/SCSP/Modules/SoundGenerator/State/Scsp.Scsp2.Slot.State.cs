namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly Scsp2Slot[] _scsp2Slots = new Scsp2Slot[SoundSlotCount];

    private struct Scsp2Slot
    {
        public Scsp2AudioGenerator Generate;
        public bool Key, Pcm8;
        public uint Source, LoopControl, Start, LoopStart, LoopEnd;
        public uint SampleBase, Address, Step, ShiftedLoopStart, ShiftedLoopEnd, ShiftedLoopLength;
        public int OctaveShift, KeyRateShift, Attack, Decay, Sustain, Release;
        public int AttackStep, DecayStep, SustainStep, ReleaseStep, SustainTarget;
        public Scsp2EnvelopePhase Phase;
        public int Envelope, EnvelopeStep, EnvelopeTarget, LastEnvelope, Volume;
        public int LfoStep, FrequencyWave, AmplitudeWave, FrequencyShift, AmplitudeShift;
        public uint LfoCounter;
        public int LeftShift, RightShift;
    }
}
