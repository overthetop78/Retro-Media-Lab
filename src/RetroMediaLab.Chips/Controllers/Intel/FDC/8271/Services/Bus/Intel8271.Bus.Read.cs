using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    /// <summary>Cycle CPU avec CS, ou cycle de donn√©es avec DACK ind√©pendamment de CS ; null signifie haute imp√©dance.</summary>
    public byte? ReadBus(
        bool selected, bool dmaAcknowledge, int register)
    {
        if (dmaAcknowledge)
        {
            if (_resetAsserted)
                return null;

            // CS + DACK : accËs CPU au registre de donnÈes.
            if (selected)
                return Read(4);

            // DACK seul : acquittement DMA.
            if (!Drq || !CanReadTransfer)
                return null;

            return Read(4);
        }

        return selected
            ? Read(register & C.RegisterMask)
            : null;
    }
}
