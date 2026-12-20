namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    public byte SequencerState => Sequencer.State;
    public bool SequencerStopped => Sequencer.Stopped;
    public bool SequencerReadGate => Sequencer.ReadGate;
    public bool SequencerWriteGate => Sequencer.WriteGate;
    public bool SequencerNrzOutput => Sequencer.NrzOutput;
    public bool SequencerReadFieldCompleted => Sequencer.ReadFieldCompleted;
    public bool SequencerReadFieldEccValid => Sequencer.ReadFieldEccValid;
    public ulong SequencerTransferByteCount => Sequencer.TransferByteCount;
    public uint SequencerFieldDataByteCount => Sequencer.FieldDataByteCount;
    public bool SequencerTransferEnabled => Sequencer.TransferEnabled;
    public bool SequencerCarryInhibited => Sequencer.CarryInhibited;

    public byte SequencerReadOperation() => Sequencer.ReadOperation();
    public void SequencerWriteOperation(byte value) => Sequencer.WriteOperation(value);
    public void SequencerWriteBranch(byte value) => Sequencer.WriteBranch(value);
    public void SequencerStart(byte address) => Sequencer.Start(address);
    public void SequencerSetIndex(bool active) => Sequencer.SetIndex(active);
    public void SequencerClockBit(bool nrzInput) => Sequencer.ClockBit(nrzInput);
    public void SequencerPollBufferTransfers() => Sequencer.PollBufferTransfers();
    public bool SequencerTryWriteProgram(byte address, byte value) => Sequencer.TryWriteProgram(address, value);
    public bool SequencerTryPop(out byte value) => Sequencer.TryPop(out value);
}
