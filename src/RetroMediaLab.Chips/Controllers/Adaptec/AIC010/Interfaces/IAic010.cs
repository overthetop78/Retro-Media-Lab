using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
public interface IAic010
{
    const int SystemClockEdgesPerCycle = Constants.Aic010ClockConstants.EdgesPerCycle;
    Aic010Ecc Ecc { get; }
    Aic010Sequencer Sequencer { get; }
    Aic010Clocks Clocks { get; }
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
