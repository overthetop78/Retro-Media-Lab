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
}
