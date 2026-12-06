
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static partial class Timer
    {
        public sealed class State
        {

            public ushort address;
            public byte status;
            public uint mode;
            public byte fn_h;
            public int TA;
            public int TAL;
            public int TAC;
            public int TB;
            public int TBL;
            public int TBC;

        }
    }

}
