using Aic300BufferConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300BufferConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    private readonly byte[] buffer;
    private readonly int physicalMask;
    private int _pointerMask = Aic300BufferConstants.PointerLowMask;

    private bool clockedPeripheral;
    private bool peripheralReadPending;
    private bool peripheralWritePending;
    private bool peripheralReadReady;
    private bool peripheralWriteReady;
    private byte peripheralReadLatch;
    private byte peripheralWriteLatch;
    public uint PeripheralCycleEpoch { get; private set; }

    private byte dmaControl;
    private bool done;

    public ushort ReadPointer { get; private set; }
    public ushort WritePointer { get; private set; }
    public ushort StopPointer { get; private set; }
    public bool ResetAsserted { get; private set; } = true;

    private byte hostInterfaceControl;
    private bool hostSelectInput;
    private bool hostBusyInput;
    private bool hostAcknowledgeInput;
    private bool hostAcknowledgementSeen;
    private uint hostArbitrationElapsed;
    private byte publishedHostOutputs;
    public bool HostArbitrationPending { get; private set; }

    private bool hostPending;
    private bool hostLast;

    private bool hostCycleRequested;
    private bool hostCycleReady;
    private bool hostCycleWriting;
    private byte hostCycleValue;

    public uint HostCycleEpoch { get; private set; }
}
