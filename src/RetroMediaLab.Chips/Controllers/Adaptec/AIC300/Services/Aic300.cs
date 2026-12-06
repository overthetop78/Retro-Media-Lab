using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

/// <summary>Pointeurs et cycles numériques du tampon de carte ; la RAM est empruntée, jamais copiée.</summary>
/// <remarks>Un appel de transfert représente un cycle RAM achevé. L'arbitrage et les fronts REQ/ACK
/// restent à fournir par le propriétaire ; cette classe ne leur substitue pas des délais muraux.</remarks>
public sealed partial class Aic300 : IAic300
{
    private byte dmaControl;
    private byte size;
    private bool done;

    /// <summary>Niveau de requête RAM A et identité, publiés après mutation des latches.</summary>

    public ushort ReadPointer { get; private set; }
    public ushort WritePointer { get; private set; }
    public ushort StopPointer { get; private set; }
    public bool ResetAsserted { get; private set; } = true;
    public bool PeripheralReading => (dmaControl & C.ReadPeripheral) != 0;
    public bool HostTransferPending => hostPending;
    public bool HostTransferEnabled => !ResetAsserted && !done && !hostPending && (dmaControl &
        (PeripheralReading ? C.ReadLatch : C.WriteLatch)) != 0;
    private ushort CpuPointer => PeripheralReading ? WritePointer : ReadPointer;

    public Aic300(byte[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(buffer.Length);
        if ((buffer.Length & (buffer.Length - 1)) != 0) throw new ArgumentException(nameof(buffer));
        this.buffer = buffer;
        physicalMask = buffer.Length - 1;
    }

    /// <summary>Cycle RAM périphérique effectivement accordé par le propriétaire des horloges.</summary>

    /// <summary>Cycle périphérique achevé ; son sens vient de ROP/WOP, sans limite STOP.</summary>

    /// <summary>Cycle RAM de lecture vers l'hôte ; DONE attend l'acquittement complet.</summary>

    /// <summary>Cycle RAM après prélèvement de la donnée hôte à ACK ; DONE reste différé.</summary>

    /// <summary>Bus hôte libéré avant la fin du cycle ; aucune complétion DMA ni annulation des écritures RAM.</summary>

    /// <summary>Échange hôte complet, pour un propriétaire qui a déjà achevé REQ/ACK.</summary>

}
