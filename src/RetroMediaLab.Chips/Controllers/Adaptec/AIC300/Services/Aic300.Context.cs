using System.IO;
using System.Text.Json;
using Aic300BufferConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300BufferConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic300BufferConstants.StateVersion,
        buffer = buffer,
        physicalMask = physicalMask,
        PointerMask = _pointerMask,
        clockedPeripheral = clockedPeripheral,
        peripheralReadPending = peripheralReadPending,
        peripheralWritePending = peripheralWritePending,
        peripheralReadReady = peripheralReadReady,
        peripheralWriteReady = peripheralWriteReady,
        peripheralReadLatch = peripheralReadLatch,
        peripheralWriteLatch = peripheralWriteLatch,
        PeripheralCycleEpoch = PeripheralCycleEpoch,
        dmaControl = dmaControl,
        done = done,
        ReadPointer = ReadPointer,
        WritePointer = WritePointer,
        StopPointer = StopPointer,
        ResetAsserted = ResetAsserted,
        hostInterfaceControl = hostInterfaceControl,
        hostSelectInput = hostSelectInput,
        hostBusyInput = hostBusyInput,
        hostAcknowledgeInput = hostAcknowledgeInput,
        hostAcknowledgementSeen = hostAcknowledgementSeen,
        hostArbitrationElapsed = hostArbitrationElapsed,
        publishedHostOutputs = publishedHostOutputs,
        HostArbitrationPending = HostArbitrationPending,
        hostPending = hostPending,
        hostLast = hostLast,
        hostCycleRequested = hostCycleRequested,
        hostCycleReady = hostCycleReady,
        hostCycleWriting = hostCycleWriting,
        hostCycleValue = hostCycleValue,
        HostCycleEpoch = HostCycleEpoch,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic300BufferConstants.StateVersion ||
            s.buffer is null || s.buffer.Length != buffer.Length ||
            s.physicalMask != physicalMask) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.buffer.CopyTo(buffer, 0);
        _pointerMask = s.PointerMask;
        clockedPeripheral = s.clockedPeripheral;
        peripheralReadPending = s.peripheralReadPending;
        peripheralWritePending = s.peripheralWritePending;
        peripheralReadReady = s.peripheralReadReady;
        peripheralWriteReady = s.peripheralWriteReady;
        peripheralReadLatch = s.peripheralReadLatch;
        peripheralWriteLatch = s.peripheralWriteLatch;
        PeripheralCycleEpoch = s.PeripheralCycleEpoch;
        dmaControl = s.dmaControl;
        done = s.done;
        ReadPointer = s.ReadPointer;
        WritePointer = s.WritePointer;
        StopPointer = s.StopPointer;
        ResetAsserted = s.ResetAsserted;
        hostInterfaceControl = s.hostInterfaceControl;
        hostSelectInput = s.hostSelectInput;
        hostBusyInput = s.hostBusyInput;
        hostAcknowledgeInput = s.hostAcknowledgeInput;
        hostAcknowledgementSeen = s.hostAcknowledgementSeen;
        hostArbitrationElapsed = s.hostArbitrationElapsed;
        publishedHostOutputs = s.publishedHostOutputs;
        HostArbitrationPending = s.HostArbitrationPending;
        hostPending = s.hostPending;
        hostLast = s.hostLast;
        hostCycleRequested = s.hostCycleRequested;
        hostCycleReady = s.hostCycleReady;
        hostCycleWriting = s.hostCycleWriting;
        hostCycleValue = s.hostCycleValue;
        HostCycleEpoch = s.HostCycleEpoch;
    }
}
