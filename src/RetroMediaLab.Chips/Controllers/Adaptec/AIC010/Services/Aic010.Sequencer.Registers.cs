using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Sequencer
{
    public byte ReadBranch()
    {
        var next = !Stopped && StateIsDocumented ? currentNext & C.StateMask : C.StopState;
        return (byte)(next | (carry ? C.AddressMark : 0) | (eccError ? C.Ecc : 0)
            | (bit == C.LastBit ? C.EnableBitRing : 0));
    }

    public void WriteBranch(byte value) => branch = (byte)(value & C.StateMask);

    public byte ReadStatus()
    {
        var result = ecc.ResetAsserted ? (byte)0 : (byte)(
            (equal ? C.StatusEqual : 0) | (low ? C.StatusLow : 0) | (eccError ? C.StatusEccError : 0)
            | (Stopped ? C.StatusStopped : 0) | (branchActive ? C.StatusBranch : 0)
            | (TransferEnabled ? C.StatusTransfer : 0) | (amActive ? C.StatusAddressMark : 0));
        branchActive = false;
        return result;
    }

    public byte ReadOperation()
    {
        var result = (byte)(operation | events | C.OperationUnusedHigh
            | (index ? C.IndexPast : 0) | (sector ? C.SectorPast : 0));
        events = (byte)((index ? C.IndexPast : 0) | (sector ? C.SectorPast : 0));
        return result;
    }

    public void WriteOperation(byte value)
    {
        operation = (byte)(value & C.OperationWritable);
        events = (byte)((events & (C.IndexPast | C.SectorPast))
            | (index ? C.IndexPast : 0) | (sector ? C.SectorPast : 0));
    }
}
