using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

/// <summary>Microprogramme 24×4 de l'AIC-010 ; une horloge par bit et cycles parallèles de tampon empruntés.</summary>
/// <remarks>Les horloges sont fournies par le propriétaire. Les adresses 18h–1Eh ne possèdent
/// pas de RAM documentée : StateIsDocumented les signale, aucun état de secours n'est inventé.</remarks>
internal sealed partial class Aic010Sequencer
{
    public Aic010Sequencer(Aic010Ecc ecc, IAic010SequencerBus buffer)
    {
        ArgumentNullException.ThrowIfNull(ecc);
        ArgumentNullException.ThrowIfNull(buffer);
        this.ecc = ecc;
        this.buffer = buffer;
    }

    private bool ActiveState => state < Aic010SequencerConstants.StateCount;

    public byte State => state;
    public bool StateIsDocumented => state < Aic010SequencerConstants.StateCount || state == Aic010SequencerConstants.StopState;
    public bool Stopped => state == Aic010SequencerConstants.StopState;
    public int RemainingBytes => remaining;
    public int BitRing => bit;
    public bool Output => ActiveState && (Control & Aic010SequencerConstants.Output) != 0;
    public bool TransferEnabled => ActiveState && (Control & Aic010SequencerConstants.Transfer) != 0;
    public bool WaitingForReadSync => waitingForReadSync;
    public bool CarryInhibited => (operation & Aic010SequencerConstants.InhibitCarry) != 0;
    internal bool StackHasData => stackCount != 0;
    private byte Control => currentControl;
    private byte Count => currentCount;
    private byte Data => currentData;
    private bool Suppressed => (operation & Aic010SequencerConstants.SuppressTransfer) != 0;
    private bool EccField => !TransferEnabled && (Count & Aic010SequencerConstants.Ecc) != 0;
    private bool ReadsBuffer => TransferEnabled && !Suppressed
        && ((operation & Aic010SequencerConstants.Search) != 0 || WriteGate || writeGatePending);

}
