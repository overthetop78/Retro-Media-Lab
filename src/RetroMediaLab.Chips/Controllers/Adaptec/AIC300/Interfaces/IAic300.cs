namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
public interface IAic300 : IAic300Memory
{
    ushort ReadPointer { get; }
    ushort WritePointer { get; }
    ushort StopPointer { get; }
    bool ResetAsserted { get; }
    bool PeripheralReading { get; }
    bool HostTransferPending { get; }
    bool HostTransferEnabled { get; }
    bool TryRead(byte register, out byte value);
    bool TryWrite(byte register, byte value);
    void ConfigureClockedTransfers(bool enabled);
    void RequestBufferRead();
    bool TryCompleteBufferRead(out byte value);
    void RequestBufferWrite(byte value);
    bool TryCompleteBufferWrite();
    void CancelBufferTransfers();
    bool TryTransferPeripheral(byte incoming, out byte outgoing);
    bool TryBeginHostRead(out byte outgoing);
    bool TryBeginHostWrite(byte incoming);
    bool CompleteHostAcknowledgement();
    void CancelHostTransfer();
    bool TryTransferHost(byte incoming, out byte outgoing);
    event Action<bool, uint>? PeripheralCycleChanged;
    bool PeripheralCyclePending { get; }
    uint PeripheralCycleEpoch { get; }
    bool CompletePeripheralCycle();
    event Action<bool, uint>? HostCycleChanged;
    bool HostCyclePending { get; }
    uint HostCycleEpoch { get; }
    bool RequestHostRead();
    bool RequestHostWrite(byte incoming);
    bool CompleteHostCycle();
    bool TryTakeHostCycle(out byte value);
    event Action? HostOutputsChanged;
    byte HostOutputState { get; }
    bool HostArbitrationPending { get; }
    bool HostInputEnabled { get; }
    void SetHostBusInputs(bool select, bool busy, bool acknowledge = false);
    void AdvanceHostInterfaceNanoseconds(uint nanoseconds);
}
