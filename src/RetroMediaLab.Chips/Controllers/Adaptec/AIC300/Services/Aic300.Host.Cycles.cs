using Aic300RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    private bool hostPending;
    private bool hostLast;

    private bool hostCycleRequested;
    private bool hostCycleReady;
    private bool hostCycleWriting;
    private byte hostCycleValue;

    /// <summary>Niveau de requête RAM B et identité ; aucune complétion n'est exécutée par la notification.</summary>
    public event Action<bool, uint>? HostCycleChanged;

    public bool HostCyclePending => hostCycleRequested;
    public uint HostCycleEpoch { get; private set; }

    public bool RequestHostRead() => RequestHostCycle(writing: false, incoming: 0);

    public bool RequestHostWrite(byte incoming) => RequestHostCycle(writing: true, incoming);

    private bool RequestHostCycle(bool writing, byte incoming)
    {
        if (!HostTransferEnabled || PeripheralReading == writing || hostCycleRequested || hostCycleReady)
            return false;
        hostCycleWriting = writing;
        hostCycleValue = incoming;
        hostCycleRequested = true;
        HostCycleChanged?.Invoke(true, HostCycleEpoch);
        return true;
    }

    public bool CompleteHostCycle()
    {
        if (!hostCycleRequested) return false;
        if (!(hostCycleWriting ? TryBeginHostWrite(hostCycleValue) : TryBeginHostRead(out hostCycleValue)))
            return false;
        hostCycleRequested = false;
        hostCycleReady = true;
        HostCycleChanged?.Invoke(false, HostCycleEpoch);
        return true;
    }

    public bool TryTakeHostCycle(out byte value)
    {
        value = hostCycleValue;
        if (!hostCycleReady) return false;
        hostCycleReady = false;
        return true;
    }

    private void CancelHostCycle()
    {
        HostCycleEpoch = unchecked(HostCycleEpoch + 1);
        hostCycleRequested = hostCycleReady = false;
        HostCycleChanged?.Invoke(false, HostCycleEpoch);
    }
    /// <summary>Cycle RAM de lecture vers l'hôte ; DONE attend l'acquittement complet.</summary>
    public bool TryBeginHostRead(out byte outgoing)
    {
        outgoing = 0;
        if (!PeripheralReading || !HostTransferEnabled) return false;
        hostLast = ReadPointer == StopPointer;
        outgoing = ReadBuffer();
        hostAcknowledgementSeen = false;
        hostPending = true;
        PublishHostOutputs();
        return true;
    }

    /// <summary>Cycle RAM après prélèvement de la donnée hôte à ACK ; DONE reste différé.</summary>
    public bool TryBeginHostWrite(byte incoming)
    {
        if (PeripheralReading || !HostTransferEnabled) return false;
        hostLast = WritePointer == StopPointer;
        WriteBuffer(incoming);
        hostAcknowledgementSeen = false;
        hostPending = true;
        PublishHostOutputs();
        return true;
    }

    public bool CompleteHostAcknowledgement()
    {
        if (!hostPending) return false;
        hostPending = false;
        done = hostLast;
        hostLast = false;
        PublishHostOutputs();
        return true;
    }

    /// <summary>Bus hôte libéré avant la fin du cycle ; aucune complétion DMA ni annulation des écritures RAM.</summary>
    public void CancelHostTransfer()
    {
        CancelHostCycle();
        hostPending = hostLast = done = false;
        dmaControl &= unchecked((byte)~(Aic300RegisterConstants.ReadLatch | Aic300RegisterConstants.WriteLatch));
        PublishHostOutputs();
    }

    /// <summary>Échange hôte complet, pour un propriétaire qui a déjà achevé REQ/ACK.</summary>
    public bool TryTransferHost(byte incoming, out byte outgoing)
    {
        outgoing = 0;
        if (!(PeripheralReading ? TryBeginHostRead(out outgoing) : TryBeginHostWrite(incoming))) return false;
        return CompleteHostAcknowledgement();
    }

}
