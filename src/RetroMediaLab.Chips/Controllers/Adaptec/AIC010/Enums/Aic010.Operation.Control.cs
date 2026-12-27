using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;

[Flags]
public enum Aic010OperationControl : byte
{
    Search = Aic010SequencerConstants.Search,
    SuppressTransfer = Aic010SequencerConstants.SuppressTransfer,
    InhibitCarry = Aic010SequencerConstants.InhibitCarry
}
