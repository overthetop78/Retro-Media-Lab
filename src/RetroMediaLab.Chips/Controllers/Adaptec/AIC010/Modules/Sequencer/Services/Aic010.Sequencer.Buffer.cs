using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    internal void ConfigureClockedBufferTransfers(bool enabled)
    {
        bufferReadRequested = bufferReadReady = bufferWriteRequested = false;
        buffer.ConfigureClockedTransfers(enabled);
        clockedBufferTransfers = enabled;
    }

    private void CancelBufferTransfers()
    {
        buffer.CancelBufferTransfers();
        bufferReadRequested = bufferReadReady = bufferWriteRequested = false;
    }

    public void PollBufferTransfers()
    {
        if (bufferReadRequested && buffer.TryCompleteBufferRead(out bufferReadValue))
        {
            bufferReadRequested = false;
            bufferReadReady = true;
        }
        if (bufferWriteRequested && buffer.TryCompleteBufferWrite())
        {
            bufferWriteRequested = false;
            TransferByteCount++;
        }
    }

    private void RequestBufferRead()
    {
        if (bufferReadRequested || bufferReadReady) return;
        buffer.RequestBufferRead();
        bufferReadRequested = true;
        PollBufferTransfers();
    }

    private void PrepareFollowingBufferRead()
    {
        if (Suppressed || ((operation & Aic010SequencerConstants.Search) == 0 && !WriteGate && !writeGatePending)) return;
        if (TransferEnabled)
        {
            if (remaining > 1 || CarryInhibited) RequestBufferRead();
            return;
        }
        if (remaining != 1 || (currentNext & Aic010SequencerConstants.BranchMask) != 0) return;
        var next = currentNext & Aic010SequencerConstants.StateMask;
        if (next < Aic010SequencerConstants.StateCount && (program[Aic010SequencerConstants.StateCount * Aic010SequencerConstants.ControlColumn + next] & Aic010SequencerConstants.Transfer) != 0)
            RequestBufferRead();
    }
}
