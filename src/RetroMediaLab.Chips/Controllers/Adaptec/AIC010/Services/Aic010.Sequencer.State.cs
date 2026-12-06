using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Sequencer
{
    public void Start(byte address)
    {
        if (ecc.ResetAsserted) return;
        Enter((byte)(address & C.StateMask));
    }

    private void Enter(byte address)
    {
        state = address;
        incoming = 0;
        carry = false;
        if (Stopped || !StateIsDocumented)
        {
            ReadGate = WriteGate = writeGatePending = resetWritePending = amActive = waitingForReadSync = false;
            remaining = 0;
            currentNext = currentControl = currentCount = currentData = 0;
            return;
        }
        currentNext = program[state];
        currentControl = program[C.StateCount * C.ControlColumn + state];
        currentCount = program[C.StateCount * C.CountColumn + state];
        currentData = program[C.StateCount * C.DataColumn + state];
        remaining = ((Control & C.Transfer) != 0 ? Count : Count & C.StateMask) + 1;
        if ((Control & C.SetReadGate) != 0 && !WriteGate)
        {
            if (!ReadGate)
            {
                ecc.BeginField(); eccEnabled = false; equal = true; low = false;
                ReadFieldCompleted = ReadFieldEccValid = false;
            }
            ReadGate = true;
        }
        if ((Control & C.SetWriteGate) != 0 && !ReadGate) writeGatePending = true;
        if (!TransferEnabled && (Count & C.EnableBitRing) != 0)
        {
            ecc.BeginField();
            eccEnabled = true;
            equal = true;
            low = false;
            waitingForReadSync = ReadGate;
            FieldDataByteCount = 0;
            ReadFieldCompleted = ReadFieldEccValid = false;
        }
        if (!TransferEnabled && (Count & (C.AddressMark | C.EnableBitRing)) != 0) amActive = true;
        if (clockedBufferTransfers && ReadsBuffer) RequestBufferRead();
    }

    public void Reset()
    {
        ecc.Reset();
        ResetEngine();
    }

    internal void ResetEngine()
    {
        state = C.StopState;
        branch = operation = events = incoming = outgoing = reference = 0;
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
