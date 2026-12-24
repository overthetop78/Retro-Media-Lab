
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {

        private readonly int[] _channelVolumes = [DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume];
        private readonly State _state = new();
        private int _melodyOutput;
        private int _rhythmOutput;
        private uint _lfoAmplitude;
        private int _lfoPhase;


        private sealed class State
        {
            public readonly ChannelState[] Channels = new ChannelState[SampleChannelCount];
            public readonly byte[] instvol_r = new byte[SampleChannelCount];
            public uint eg_cnt;
            public uint eg_timer;
            public uint eg_timer_add;
            public uint eg_timer_overflow;
            public byte rhythm;
            public uint lfo_am_cnt;
            public uint lfo_am_inc;
            public uint lfo_pm_cnt;
            public uint lfo_pm_inc;
            public uint noise_rng;
            public uint noise_p;
            public uint noise_f;
            public readonly byte[] inst_tab = new byte[InstrumentRom.Length];
            public byte address;

            public State()
            {
                for (int i = 0; i < SampleChannelCount; i++) Channels[i] = new();
            }
        }
    }
}
