namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly Slot[] _slots = new Slot[SoundSlotCount];

    private struct SlotState
    {
        public ushort Wave;
        public int Backwards;
        public EnvelopeState Envelope;
        public short Output;
        public ushort Attenuation;
        public int StepCount;
        public uint SampleCounter;
        public uint EnvelopeStepsTaken;
        public int WaveformPhaseValue;
        public int SampleOffset;
        public uint AddressPointer;
        public uint LfoCounter;
        public uint LfoPos;
        public int Num;
    }

    private sealed class Slot
    {
        public SlotRegs Regs;
        public SlotState State;
    }
}
