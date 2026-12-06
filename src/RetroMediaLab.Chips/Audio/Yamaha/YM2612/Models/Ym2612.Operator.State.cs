
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static partial class Operator
    {
        public sealed class State
        {

            public int DetuneIndex;

            public byte KSR;
            public uint ar;
            public uint d1r;
            public uint d2r;
            public uint rr;
            public byte ksr;
            public uint mul;
            public uint phase;
            public int Incr;
            public byte state;
            public uint tl;
            public int volume;
            public uint sl;
            public uint vol_out;
            public byte eg_sh_ar;
            public byte eg_sel_ar;
            public byte eg_sh_d1r;
            public byte eg_sel_d1r;
            public byte eg_sh_d2r;
            public byte eg_sel_d2r;
            public byte eg_sh_rr;
            public byte eg_sel_rr;
            public byte ssg;
            public byte ssgn;
            public byte key;
            public uint AMmask;


        }
    }

}
