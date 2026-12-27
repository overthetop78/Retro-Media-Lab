using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    /// <summary>Octet déjà présent dans le registre de décalage NRZ lors de la reconnaissance AMD.</summary>
    /// <remarks>La reconnaissance aligne le bit ring ; les octets suivants arrivent sur ClockBit.</remarks>
    public bool AcceptReadAddressMark(byte value)
    {
        if (!waitingForReadSync || !ReadGate || ecc.ResetAsserted) return false;
        waitingForReadSync = false;
        bit = 0;
        for (var index = Aic010SequencerConstants.LastBit; index >= 0; index--) ClockBit((value & (1 << index)) != 0);
        return true;
    }

    public void SetIndex(bool active)
    {
        index = active;
        if (active) events |= Aic010SequencerConstants.IndexPast;
        CheckImmediateBranch();
    }

    public void SetSector(bool active)
    {
        sector = active;
        if (active) events |= Aic010SequencerConstants.SectorPast;
        CheckImmediateBranch();
    }

    public void SetInput(bool active)
    {
        input = active;
        CheckImmediateBranch();
    }
}
