using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Contracts;

[Flags]
public enum Aic010OperationControl : byte
{
    Search = Aic010SequencerConstants.Search,
    SuppressTransfer = Aic010SequencerConstants.SuppressTransfer,
    InhibitCarry = Aic010SequencerConstants.InhibitCarry
}
