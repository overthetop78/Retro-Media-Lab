using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Sequencer
{
    internal void ConfigureClockedBufferTransfers(bool enabled)
    {
        CancelBufferTransfers();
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
        if (Suppressed || ((operation & C.Search) == 0 && !WriteGate && !writeGatePending)) return;
        if (TransferEnabled)
        {
            if (remaining > 1 || CarryInhibited) RequestBufferRead();
            return;
        }
        if (remaining != 1 || (currentNext & C.BranchMask) != 0) return;
        var next = currentNext & C.StateMask;
        if (next < C.StateCount && (program[C.StateCount * C.ControlColumn + next] & C.Transfer) != 0)
            RequestBufferRead();
    }
}
