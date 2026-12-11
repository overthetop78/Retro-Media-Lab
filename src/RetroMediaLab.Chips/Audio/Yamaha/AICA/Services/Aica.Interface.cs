using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

public static unsafe partial class AicaInterface
{
    public static Action<bool>? MainInterruptChanged
    {
        get => Aica.MainInterruptChanged;
        set => Aica.MainInterruptChanged = value;
    }

    public static void SynchronizeMainInterrupt() => Aica.ResynchronizeMainInterrupt();

    public static readonly RamRegion RamRegion = new();

    public static byte* Ram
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
