using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

internal sealed partial class Aic010Sequencer
{
    /// <summary>Front de l'horloge de bit sélectionnée ; les horloges système/référence ne sont pas des délais muraux.</summary>
    public void ClockBit(bool nrzInput)
    {
        AddressMarkOutputWindow = false;
        if (ecc.ResetAsserted) return;
        if (clockedBufferTransfers) PollBufferTransfers();
        CheckImmediateBranch();
        if (ReadGate && nrzInput) events |= Aic010SequencerConstants.NrzPast;
        if (waitingForReadSync) { NrzOutput = false; return; }
        if (bit == Aic010SequencerConstants.GateBit)
        {
            if (resetWritePending) { WriteGate = false; resetWritePending = false; }
            if (writeGatePending) { if (!ReadGate) WriteGate = true; writeGatePending = false; }
        }
        if (!Stopped && StateIsDocumented)
        {
            if (bit == 0)
            {
                if (ReadsBuffer)
                {
                    if (!clockedBufferTransfers) { reference = buffer.ReadBuffer(); TransferByteCount++; }
                    else
                    {
                        if (bufferReadReady)
                        {
                            lastBufferValue = bufferReadValue;
                            bufferReadReady = false;
                            TransferByteCount++;
                        }
                        reference = lastBufferValue;
                    }
                }
                else reference = Data;
                if (clockedBufferTransfers) PrepareFollowingBufferRead();
                outgoing = reference;
                incoming = 0;
            }
            NrzOutput = WriteGate && (EccField ? ecc.SerialOutput : (outgoing & (1 << (Aic010SequencerConstants.LastBit - bit))) != 0);
            OutputBitRing = bit;
            AddressMarkOutputWindow = WriteGate && !TransferEnabled
                && (Count & (Aic010SequencerConstants.AddressMark | Aic010SequencerConstants.EnableBitRing)) != 0;
            if (ReadGate)
            {
                incoming = (byte)((incoming << 1) | (nrzInput && (Control & Aic010SequencerConstants.InvalidNrz) == 0 ? 1 : 0));
            }
            if (eccEnabled && (Control & Aic010SequencerConstants.InvalidNrz) == 0 && (ReadGate || WriteGate))
                ecc.TryClockDataBit(ReadGate ? nrzInput : NrzOutput);
            if (bit == Aic010SequencerConstants.LastBit) FinishByte();
        }
        else NrzOutput = false;
        bit = (bit + 1) & Aic010SequencerConstants.LastBit;
    }

    private void FinishByte()
    {
        if (TransferEnabled) FieldDataByteCount++;
        if (ReadGate)
        {
            if ((Control & Aic010SequencerConstants.Compare) != 0 && equal && incoming != reference)
            {
                equal = false;
                low = incoming < reference;
            }
            if ((Control & Aic010SequencerConstants.Stack) != 0) Push(incoming);
            if (TransferEnabled && !Suppressed && (operation & Aic010SequencerConstants.Search) == 0)
            {
                if (!clockedBufferTransfers) { buffer.WriteBuffer(incoming); TransferByteCount++; }
                else
                {
                    buffer.RequestBufferWrite(incoming);
                    bufferWriteRequested = true;
                    PollBufferTransfers();
                }
            }
        }
        carry = --remaining == 0;
        if (!carry) return;
        if (TransferEnabled && (operation & Aic010SequencerConstants.InhibitCarry) != 0)
        {
            operation &= unchecked((byte)~Aic010SequencerConstants.InhibitCarry);
            remaining = byte.MaxValue + 1;
            return;
        }
        var readEcc = ReadGate && EccField;
        if (EccField)
        {
            eccError = !ecc.CheckPassed;
            if (readEcc)
            {
                ReadFieldCompleted = true;
                ReadFieldEccValid = !eccError;
            }
            eccEnabled = false;
            ReadGate = false;
            waitingForReadSync = false;
            amActive = false;
            if ((Control & Aic010SequencerConstants.InvalidNrz) == 0) resetWritePending = true;
        }
        if ((Control & Aic010SequencerConstants.ResetWriteGate) != 0) resetWritePending = true;
        if (!TryBranch(readEcc)) Enter((byte)(currentNext & Aic010SequencerConstants.StateMask));
    }
}
