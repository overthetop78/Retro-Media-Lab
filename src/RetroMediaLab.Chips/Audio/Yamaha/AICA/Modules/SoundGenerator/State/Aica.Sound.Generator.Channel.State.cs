namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        private readonly AicaSoundGenerator _owner;
        internal ChannelRegisters* Ccd;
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
        internal readonly int ChannelNumber;
        internal bool Quiet;
    }
}
