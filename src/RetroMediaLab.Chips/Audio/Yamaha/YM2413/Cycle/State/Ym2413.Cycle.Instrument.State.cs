
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private sealed class Patch
        {
            public byte tl;
            public byte dc;
            public byte dm;
            public byte fb;
            public readonly byte[] am = new byte[2];
            public readonly byte[] vib = new byte[2];
            public readonly byte[] et = new byte[2];
            public readonly byte[] ksr = new byte[2];
            public readonly byte[] multi = new byte[2];
            public readonly byte[] ksl = new byte[2];
            public readonly byte[] ar = new byte[2];
            public readonly byte[] dr = new byte[2];
            public readonly byte[] sl = new byte[2];
            public readonly byte[] rr = new byte[2];
        }
    }
}
