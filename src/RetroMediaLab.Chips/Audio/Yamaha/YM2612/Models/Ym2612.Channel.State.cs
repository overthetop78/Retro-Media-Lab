
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static partial class Channel
    {
        public sealed class State
        {

            public readonly Operator.State[] SLOT = new Operator.State[4];
            public byte ALGO;
            public byte FB;
            public readonly int[] op1_out = new int[2];
            public int connect1Index;

            public int connect3Index;

            public int connect2Index;

            public int connect4Index;

            public int mem_connectIndex;

            public int mem_value;
            public int pms;
            public byte ams;
            public uint fc;
            public byte kcode;
            public uint block_fnum;
            public State() { for (int i = 0; i < 4; i++) SLOT[i] = new Operator.State(); }

        }
    }

}
