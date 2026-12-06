using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Sequencer
{
    /// <summary>Octet déjà présent dans le registre de décalage NRZ lors de la reconnaissance AMD.</summary>
    /// <remarks>La reconnaissance aligne le bit ring ; les octets suivants arrivent sur ClockBit.</remarks>
    public bool AcceptReadAddressMark(byte value)
    {
        if (!waitingForReadSync || !ReadGate || ecc.ResetAsserted) return false;
        waitingForReadSync = false;
        bit = 0;
        for (var index = C.LastBit; index >= 0; index--) ClockBit((value & (1 << index)) != 0);
        return true;
    }

    public void SetIndex(bool active)
    {
        index = active;
        if (active) events |= C.IndexPast;
        CheckImmediateBranch();
    }

    public void SetSector(bool active)
    {
        sector = active;
        if (active) events |= C.SectorPast;
        CheckImmediateBranch();
    }

    public void SetInput(bool active)
    {
        input = active;
        CheckImmediateBranch();
    }
}
