namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
public interface IAic010
{
    const int SystemClockEdgesPerCycle = Constants.Aic010ClockConstants.EdgesPerCycle;
    byte SequencerState { get; }
    bool SequencerStopped { get; }
    bool SequencerReadGate { get; }
    bool SequencerWriteGate { get; }
    bool SequencerNrzOutput { get; }
    bool SequencerReadFieldCompleted { get; }
    bool SequencerReadFieldEccValid { get; }
    ulong SequencerTransferByteCount { get; }
    uint SequencerFieldDataByteCount { get; }
    bool SequencerTransferEnabled { get; }
    bool SequencerCarryInhibited { get; }
    byte SequencerReadOperation();
    void SequencerWriteOperation(byte value);
    void SequencerWriteBranch(byte value);
    void SequencerStart(byte address);
    void SequencerSetIndex(bool active);
    void SequencerClockBit(bool nrzInput);
    void SequencerPollBufferTransfers();
    bool SequencerTryWriteProgram(byte address, byte value);
    bool SequencerTryPop(out byte value);
    bool ClockTransferPending { get; }
    bool? ClockB { get; }
    event Action? BufferClockFell;
    void SelectReferenceClock(bool selected);
    void SetBufferClockRequired(bool required, bool peripheralStrobe);
    void AdvanceSystemHalfCycles(long count);
    bool EccShiftPending { get; }
    bool EccResetAsserted { get; }
    uint EccPolynomial { get; }
    event Action<bool>? EccResetChanged;
    bool TryClockEccReference(bool readGate, bool writeGate);
    void ConfigureErrorCheck(uint polynomial, byte control);
    byte WriteAddressMarkControl { get; }
    byte DetectAddressMarkControl { get; }
    byte ClockControl { get; }
    byte GpioOutputEnable { get; }
    byte GpioOutputLevels { get; }
    byte PinOutputEnable { get; }
    byte PinOutputLevels { get; }
    bool WriteAddressMarkOutput { get; }
    int CompareStartBit { get; }
    bool ClockOutputsEnabled { get; }
    int TransferClocksPerByte { get; }
    int NonTransferClockSelection { get; }
    bool HasStableNonTransferClock { get; }
    bool CanRead(byte register);
    bool CanWrite(byte register);
    bool TryRead(byte register, out byte value);
    bool TryWrite(byte register, byte value);
    void SetGpioInputs(byte levels);
    void SetBranchInput(bool level);
    bool TrySynchronizeRead(byte shiftedNrz, bool addressMarkDetected);
    void BeginExternalCycle(byte register, bool writing);
    void EndExternalCycle();
    byte DecodeExternalCycle(byte register, bool writing);
    void Reset();
    void ConfigureClockedBufferTransfers(bool enabled);
    void AdvanceSystemHalfCycles(int count);
    void AdvanceReferenceHalfCycles(int count);
}
