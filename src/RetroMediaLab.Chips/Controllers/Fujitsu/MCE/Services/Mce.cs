using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private readonly IMceBus _bus;
    private readonly MceGraphicsState _graphicsState;
    private readonly BytePageMap _wordRam;
    private ref Register16 CdcDataAddress => ref _bus.CdcDataAddress;
    private ArrayPointer<byte> CdcRam => new(_bus.CdcRam);
    private int SubCycles { get => _bus.SubCycles; set => _bus.SubCycles = value; }
    private uint SubStopped { get => _bus.SubStopped; set => _bus.SubStopped = value; }
    public uint Cycles { get => _graphicsState.Cycles; set => _graphicsState.Cycles = value; }

    public MceRevision Revision { get; }

    public Mce(IMceBus bus, MceRevision revision)
    {
        if (revision is not (MceRevision.Mce1 or MceRevision.Mce2 or MceRevision.Mce3))
        {
            throw new ArgumentOutOfRangeException(nameof(revision));
        }

        Revision = revision;
        _bus = bus;
        WordRam = [_wordRam1M.AsMemory(0, WordRamBankSize), _wordRam1M.AsMemory(WordRamBankSize, WordRamBankSize)];
        _wordRam = new(WordRam);
        _graphicsState = new(_wordRam2M);
    }

    private void UpdateSubIrq(uint mask) => _bus.UpdateSubIrq(mask);
}
