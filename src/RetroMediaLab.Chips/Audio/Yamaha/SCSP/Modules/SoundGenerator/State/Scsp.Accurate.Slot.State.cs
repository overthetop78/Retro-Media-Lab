namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private readonly Slot[] _slots = new Slot[SoundSlotCount];

        private sealed class Slot
        {
            public uint StartAddr;
            public ushort LoopStart, LoopEnd;
            public bool KeyBit, WF8Bit;
            public byte LoopMode, SourceControl;
            public ushort SBXOR;
            public readonly byte[] EnvRates = new byte[EnvelopePhaseCount];
            public bool AttackHold, AttackLoopLink;
            public byte DecayLevel, KRS, TotalLevel;
            public bool EGBypass, SoundDirect, StackWriteInhibit;
            public byte ModLevel, ModInputX, ModInputY, Octave;
            public ushort FreqNum;
            public byte ALFOModLevel;
            public LfoWaveform ALFOWaveform;
            public byte PLFOModLevel;
            public LfoWaveform PLFOWaveform;
            public byte LFOFreq;
            public bool LFOReset;
            public readonly short[] DirectVolume = new short[OutputChannelCount];
            public readonly short[] EffectVolume = new short[OutputChannelCount];
            public uint ShortWaveMask;
            public bool ShortWave;
            public ushort CurrentAddr;
            public uint PhaseWhacker;
            public bool InLoop, LoopSub, WFAllowAccess;
            public EnvelopePhase EnvPhase;
            public uint EnvLevel;
            public byte ToDSPSelect, ToDSPLevel;
            public byte LFOCounter;
            public ushort LFOTimeCounter;
        }
    }
}
