using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static unsafe partial class Sh4MemoryWatch
{
    public sealed class Page
    {
        public readonly byte[] Data = new byte[(int)PageSize];
    }

}
