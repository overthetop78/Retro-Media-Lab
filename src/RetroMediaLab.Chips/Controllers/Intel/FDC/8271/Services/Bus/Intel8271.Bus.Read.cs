
namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    /// <summary>Cycle CPU avec CS, ou cycle de données avec DACK indépendamment de CS ; null signifie haute impédance.</summary>
    public byte? ReadBus(bool selected, bool dmaAcknowledge, int register)
    {
        if (dmaAcknowledge) return Read(4);
        return selected ? Read(register & 3) : null;
    }
}
