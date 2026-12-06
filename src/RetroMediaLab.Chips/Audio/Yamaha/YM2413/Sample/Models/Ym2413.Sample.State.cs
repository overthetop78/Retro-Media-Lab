
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {


        private sealed class State
        {
            public readonly ChannelState[] P_CH = new ChannelState[9];
            public readonly byte[] instvol_r = new byte[9];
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
            public readonly byte[] inst_tab = new byte[152];
            public byte address;

            public double clock;
            public int rate;
            public State()
            {
                for (int i = 0; i < 9; i++) P_CH[i] = new();
            }
        }
    }
}
