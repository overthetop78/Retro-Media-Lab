using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    public void Start(byte address)
    {
        if (ecc.ResetAsserted) return;
        Enter((byte)(address & Aic010SequencerConstants.StateMask));
    }

    private void Enter(byte address)
    {
        state = address;
        incoming = 0;
        carry = false;
        if (!ActiveState)
        {
            ReadGate = WriteGate = writeGatePending = resetWritePending = amActive = waitingForReadSync = false;
            remaining = 0;
            currentNext = currentControl = currentCount = currentData = 0;
            return;
        }
        currentNext = program[state];
        currentControl = program[Aic010SequencerConstants.StateCount * Aic010SequencerConstants.ControlColumn + state];
        currentCount = program[Aic010SequencerConstants.StateCount * Aic010SequencerConstants.CountColumn + state];
        currentData = program[Aic010SequencerConstants.StateCount * Aic010SequencerConstants.DataColumn + state];
        remaining = ((Control & Aic010SequencerConstants.Transfer) != 0 ? Count : Count & Aic010SequencerConstants.StateMask) + 1;
        if ((Control & Aic010SequencerConstants.SetReadGate) != 0 && !WriteGate)
        {
            if (!ReadGate)
            {
                ecc.BeginField(); eccEnabled = false; equal = true; low = false;
                ReadFieldCompleted = ReadFieldEccValid = false;
            }
            ReadGate = true;
        }
        if ((Control & Aic010SequencerConstants.SetWriteGate) != 0 && !ReadGate) writeGatePending = true;
        if (!TransferEnabled && (Count & Aic010SequencerConstants.EnableBitRing) != 0)
        {
            ecc.BeginField();
            eccEnabled = true;
            equal = true;
            low = false;
            waitingForReadSync = ReadGate;
            FieldDataByteCount = 0;
            ReadFieldCompleted = ReadFieldEccValid = false;
        }
        if (!TransferEnabled && (Count & (Aic010SequencerConstants.AddressMark | Aic010SequencerConstants.EnableBitRing)) != 0) amActive = true;
        if (clockedBufferTransfers && ReadsBuffer) RequestBufferRead();
    }

    public void Reset()
    {
        ecc.Reset();
        ResetEngine();
    }

    internal void ResetEngine()
    {
        state = Aic010SequencerConstants.StopState;
        branch = operation = events = incoming = reference = 0;
        currentNext = currentControl = currentCount = currentData = 0;
        bit = remaining = stackCount = 0;
        equal = low = eccError = branchActive = amActive = carry = eccEnabled = false;
        ReadGate = WriteGate = writeGatePending = resetWritePending = NrzOutput = false;
        waitingForReadSync = ReadFieldCompleted = ReadFieldEccValid = false;
        OutputBitRing = 0;
        AddressMarkOutputWindow = false;
        TransferByteCount = 0;
        FieldDataByteCount = 0;
        CancelBufferTransfers();
        bufferReadValue = lastBufferValue = 0;
    }
}
