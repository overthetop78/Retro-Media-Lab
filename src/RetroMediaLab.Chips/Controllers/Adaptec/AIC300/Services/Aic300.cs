using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using Aic300RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

/// <summary>Pointeurs et cycles numériques du tampon de carte ; la RAM est empruntée, jamais copiée.</summary>
/// <remarks>Un appel de transfert représente un cycle RAM achevé. L'arbitrage et les fronts REQ/ACK
/// restent à fournir par le propriétaire ; cette classe ne leur substitue pas des délais muraux.</remarks>
public sealed partial class Aic300 : IAic300
{
    private byte dmaControl;
    private bool done;

    public ushort ReadPointer { get; private set; }
    public ushort WritePointer { get; private set; }
    public ushort StopPointer { get; private set; }
    public bool ResetAsserted { get; private set; } = true;
    public bool PeripheralReading => (dmaControl & Aic300RegisterConstants.ReadPeripheral) != 0;
    public bool HostTransferPending => hostPending;
    public bool HostTransferEnabled => !ResetAsserted && !done && !hostPending && (dmaControl &
        (PeripheralReading ? Aic300RegisterConstants.ReadLatch : Aic300RegisterConstants.WriteLatch)) != 0;
    private ushort CpuPointer => PeripheralReading ? WritePointer : ReadPointer;

    public Aic300(byte[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(buffer.Length);
        if ((buffer.Length & (buffer.Length - 1)) != 0) throw new ArgumentException(nameof(buffer));
        this.buffer = buffer;
        physicalMask = buffer.Length - 1;
    }

}
