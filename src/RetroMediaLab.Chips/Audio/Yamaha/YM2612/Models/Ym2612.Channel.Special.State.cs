
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static partial class Channel
    {
        public static partial class Special
        {
            public sealed class State
            {

                public readonly uint[] fc = new uint[3];
                public byte fn_h;
                public readonly byte[] kcode = new byte[3];
                public readonly uint[] block_fnum = new uint[3];
                public byte key_csm;

            }
        }
    }

}
