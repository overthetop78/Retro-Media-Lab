using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaInterface
{
    private readonly Aica _aica;

    public readonly RamRegion RamRegion = new();

    internal uint RamSize { get; private set; }
    internal uint RamMask { get; private set; }

    private uint _vreg;
    private uint _armReset;
}
