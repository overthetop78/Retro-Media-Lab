using Aic300BufferConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300BufferConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] buffer { get; init; }
        public required int physicalMask { get; init; }
        public required int PointerMask { get; init; }
        public required bool clockedPeripheral { get; init; }
        public required bool peripheralReadPending { get; init; }
        public required bool peripheralWritePending { get; init; }
        public required bool peripheralReadReady { get; init; }
        public required bool peripheralWriteReady { get; init; }
        public required byte peripheralReadLatch { get; init; }
        public required byte peripheralWriteLatch { get; init; }
        public required uint PeripheralCycleEpoch { get; init; }
        public required byte dmaControl { get; init; }
        public required bool done { get; init; }
        public required ushort ReadPointer { get; init; }
        public required ushort WritePointer { get; init; }
        public required ushort StopPointer { get; init; }
        public required bool ResetAsserted { get; init; }
        public required byte hostInterfaceControl { get; init; }
        public required bool hostSelectInput { get; init; }
        public required bool hostBusyInput { get; init; }
        public required bool hostAcknowledgeInput { get; init; }
        public required bool hostAcknowledgementSeen { get; init; }
        public required uint hostArbitrationElapsed { get; init; }
        public required byte publishedHostOutputs { get; init; }
        public required bool HostArbitrationPending { get; init; }
        public required bool hostPending { get; init; }
        public required bool hostLast { get; init; }
        public required bool hostCycleRequested { get; init; }
        public required bool hostCycleReady { get; init; }
        public required bool hostCycleWriting { get; init; }
        public required byte hostCycleValue { get; init; }
        public required uint HostCycleEpoch { get; init; }
    }
}
