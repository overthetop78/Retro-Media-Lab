
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private sealed class OperatorState
        {
            public uint ar;
            public uint dr;
            public uint rr;
            public byte KSR;
            public byte ksl;
            public byte ksr;
            public byte mul;
            public uint phase;
            public uint freq;
            public byte fb_shift;
            public readonly int[] FeedbackHistory = new int[FeedbackHistoryCount];
            public byte eg_type;
            public byte state;
            public uint TL;
            public int TLL;
            public int volume;
            public uint sl;
            public byte eg_sh_dp;
            public byte eg_sel_dp;
            public byte eg_sh_ar;
            public ushort eg_sel_ar;
            public byte eg_sh_dr;
            public byte eg_sel_dr;
            public byte eg_sh_rr;
            public byte eg_sel_rr;
            public byte eg_sh_rs;
            public byte eg_sel_rs;
            public uint key;
            public uint AMmask;
            public byte vib;
            public uint wavetable;
        }
    }
}
