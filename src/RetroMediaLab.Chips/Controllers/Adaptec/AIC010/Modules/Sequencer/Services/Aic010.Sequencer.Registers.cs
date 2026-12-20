using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

internal sealed partial class Aic010Sequencer
{
    public byte ReadBranch()
    {
        var next = !Stopped && StateIsDocumented ? currentNext & Aic010SequencerConstants.StateMask : Aic010SequencerConstants.StopState;
        return (byte)(next | (carry ? Aic010SequencerConstants.AddressMark : 0) | (eccError ? Aic010SequencerConstants.Ecc : 0)
            | (bit == Aic010SequencerConstants.LastBit ? Aic010SequencerConstants.EnableBitRing : 0));
    }

    public void WriteBranch(byte value) => branch = (byte)(value & Aic010SequencerConstants.StateMask);

    public byte ReadStatus()
    {
        var result = ecc.ResetAsserted ? (byte)0 : (byte)(
            (equal ? Aic010SequencerConstants.StatusEqual : 0) | (low ? Aic010SequencerConstants.StatusLow : 0) | (eccError ? Aic010SequencerConstants.StatusEccError : 0)
            | (Stopped ? Aic010SequencerConstants.StatusStopped : 0) | (branchActive ? Aic010SequencerConstants.StatusBranch : 0)
            | (TransferEnabled ? Aic010SequencerConstants.StatusTransfer : 0) | (amActive ? Aic010SequencerConstants.StatusAddressMark : 0));
        branchActive = false;
        return result;
    }

    public byte ReadOperation()
    {
        var result = (byte)(operation | events | Aic010SequencerConstants.OperationUnusedHigh
            | (index ? Aic010SequencerConstants.IndexPast : 0) | (sector ? Aic010SequencerConstants.SectorPast : 0));
        events = (byte)((index ? Aic010SequencerConstants.IndexPast : 0) | (sector ? Aic010SequencerConstants.SectorPast : 0));
        return result;
    }

    public void WriteOperation(byte value)
    {
        operation = (byte)(value & Aic010SequencerConstants.OperationWritable);
        events = (byte)((events & (Aic010SequencerConstants.IndexPast | Aic010SequencerConstants.SectorPast))
            | (index ? Aic010SequencerConstants.IndexPast : 0) | (sector ? Aic010SequencerConstants.SectorPast : 0));
    }
}
