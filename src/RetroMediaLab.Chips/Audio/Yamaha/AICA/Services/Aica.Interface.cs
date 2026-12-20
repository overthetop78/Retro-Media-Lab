using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaInterface
{
    private readonly Aica _aica;

    internal AicaInterface(Aica aica) => _aica = aica;

    public Action<bool>? MainInterruptChanged
    {
        get => _aica.MainInterruptChanged;
        set => _aica.MainInterruptChanged = value;
    }

    public void SynchronizeMainInterrupt() => _aica.ResynchronizeMainInterrupt();

    public readonly RamRegion RamRegion = new();

    public byte* Ram
    {
        get
        {
            fixed (byte* ram = &RamRegion[0])
                return ram;
        }
    }

    private uint _vreg;
    private uint _armReset;
}
