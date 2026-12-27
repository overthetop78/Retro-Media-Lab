using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Contracts;

/// <summary>Addressing of the externally programmable microcode RAM.</summary>
public static class Aic010MicroprogramLayout
{
    public const int StateCount = Aic010SequencerConstants.StateCount;
    public const int ColumnCount = Aic010SequencerConstants.ColumnCount;
    public const int ColumnStride = Aic010SequencerConstants.ColumnStride;
    public const byte AddressBase = Aic010SequencerConstants.RamBase;
    public const byte StopState = Aic010SequencerConstants.StopState;
    public const int CountColumn = Aic010SequencerConstants.CountColumn;
    public const int DataColumn = Aic010SequencerConstants.DataColumn;
}
