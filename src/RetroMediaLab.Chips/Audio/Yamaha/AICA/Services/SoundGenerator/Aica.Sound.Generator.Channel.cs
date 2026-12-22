namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaSoundGenerator
{
    private enum PcmType
    {
        Pcm16 = 0,
        Pcm8 = 1,
        Adpcm = 2,
        AdpcmStream = 3,
        Noise = 4
    }

    private struct LoopState
    {
        internal uint Lsa;
        internal uint Lea;
        internal uint AlignedLea;
        internal byte Looped;
    }

    private sealed partial class Channel
    {
        private readonly AicaSoundGenerator _owner;
        internal Channel(AicaSoundGenerator owner, int channelNumber)
        {
            _owner = owner;
            ChannelNumber = channelNumber;
        }
        internal ChannelCommonData* Ccd;
        internal uint Sa;
        internal uint Ca;
        internal Fp22_10 StepPosition;
        internal uint UpdateRate;
        internal int S0;
        internal int S1;
        internal LoopState Loop;
        internal AdpcmState Adpcm;
        internal uint NoiseState;
        internal VolumeMix VolMix;
        private Action<Channel> _stepAeg = null!;
        private Action<Channel> _stepFeg = null!;
        private Action<Channel> _stepStream = null!;
        private Action<Channel> _stepStreamInitial = null!;
        internal AegEnvelope Aeg;
        internal FegEnvelope Feg;
        internal readonly Lfo Lfo = new();
        private bool _enabled;
        internal bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                ulong bit = 1UL << ChannelNumber;
                if (value) _owner._activeChannels |= bit;
                else
                {
                    _owner._activeChannels &= ~bit;
                }
            }
        }
        internal readonly int ChannelNumber;
        internal bool Quiet;

        internal static readonly Action<Channel>[,,] StreamStepLut = new Action<Channel>[5, 2, 2];
        internal static readonly Action<Channel>[] StreamInitialStepLut = new Action<Channel>[5];
        internal static readonly Action<Channel>[] AegStepLut = new Action<Channel>[4];
        internal static readonly Action<Channel>[] FegStepLut = new Action<Channel>[4];

        internal void Init(int channel, byte* registers)
        {
            Ccd = (ChannelCommonData*)(registers + channel * 0x80);
            Feg.CoefficientsValid = false;
            Quiet = true;
            for (uint offset = 0; offset < 0x80; offset += 2)
                RegWrite(offset, 2);
            Quiet = false;
            Disable();
        }

        internal static void InitAll(AicaSoundGenerator owner)
        {
            for (int index = 0; index < owner.Channels.Length; index++)
                owner.Channels[index].Init(index, owner._aica.Memory.Registers);
        }

    }
}
