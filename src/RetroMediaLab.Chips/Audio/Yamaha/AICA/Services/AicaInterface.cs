using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaInterface
{
    internal static readonly RamRegion RamRegion = new();

    internal static byte* Ram
    {
        get
        {
            fixed (byte* ram = &RamRegion[0])
                return ram;
        }
    }

    private static uint _vreg;
    private static uint _armReset;
}
