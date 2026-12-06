using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    private bool clockedPeripheral;
    private bool peripheralReadPending;
    private bool peripheralWritePending;
    private bool peripheralReadReady;
    private bool peripheralWriteReady;
    private byte peripheralReadLatch;
    private byte peripheralWriteLatch;
    public event Action<bool, uint>? PeripheralCycleChanged;
    public bool PeripheralCyclePending => peripheralReadPending || peripheralWritePending;
    public uint PeripheralCycleEpoch { get; private set; }

    public void ConfigureClockedTransfers(bool enabled)
    {
        CancelBufferTransfers();
        clockedPeripheral = enabled;
    }

    public void RequestBufferRead()
    {
        if (!clockedPeripheral || ResetAsserted) return;
        var wasPending = PeripheralCyclePending;
        peripheralReadPending = true;
        peripheralReadReady = false;
        if (!wasPending) PeripheralCycleChanged?.Invoke(true, PeripheralCycleEpoch);
    }

    public bool TryCompleteBufferRead(out byte value)
    {
        value = peripheralReadLatch;
        if (!clockedPeripheral) { value = ReadBuffer(); return true; }
        if (!peripheralReadReady) return false;
        peripheralReadReady = false;
        return true;
    }

    public void RequestBufferWrite(byte value)
    {
        if (!clockedPeripheral) { WriteBuffer(value); return; }
        if (ResetAsserted) return;
        var wasPending = PeripheralCyclePending;
        peripheralWriteLatch = value;
        peripheralWritePending = true;
        peripheralWriteReady = false;
        if (!wasPending) PeripheralCycleChanged?.Invoke(true, PeripheralCycleEpoch);
    }

    public bool TryCompleteBufferWrite()
    {
        if (!clockedPeripheral) return true;
        if (!peripheralWriteReady) return false;
        peripheralWriteReady = false;
        return true;
    }

    public bool CompletePeripheralCycle()
    {
        if (ResetAsserted) return false;
        if (peripheralReadPending)
        {
            peripheralReadLatch = ReadBuffer();
            peripheralReadPending = false;
            peripheralReadReady = true;
            if (!PeripheralCyclePending) PeripheralCycleChanged?.Invoke(false, PeripheralCycleEpoch);
            return true;
        }
        if (!peripheralWritePending) return false;
        WriteBuffer(peripheralWriteLatch);
        peripheralWritePending = false;
        peripheralWriteReady = true;
        if (!PeripheralCyclePending) PeripheralCycleChanged?.Invoke(false, PeripheralCycleEpoch);
        return true;
    }

    public void CancelBufferTransfers()
    {
        PeripheralCycleEpoch = unchecked(PeripheralCycleEpoch + 1);
        peripheralReadPending = peripheralWritePending = false;
        peripheralReadReady = peripheralWriteReady = false;
        PeripheralCycleChanged?.Invoke(false, PeripheralCycleEpoch);
    }

    public bool TryTransferPeripheral(byte incoming, out byte outgoing)
    {
        outgoing = 0;
        if (ResetAsserted) return false;
        if (PeripheralReading) WriteBuffer(incoming);
        else outgoing = ReadBuffer();
        return true;
    }

}
