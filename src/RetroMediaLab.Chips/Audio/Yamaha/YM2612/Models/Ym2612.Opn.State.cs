
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static partial class Opn
    {
        public sealed class State
        {

            public readonly Timer.State ST = new();
            public readonly Channel.Special.State SL3 = new();
            public readonly uint[] pan = new uint[12];
            public uint eg_cnt;
            public uint eg_timer;
            public byte lfo_cnt;
            public uint lfo_timer;
            public uint lfo_timer_overflow;
            public uint LFO_AM;
            public uint LFO_PM;

        }
    }

}
