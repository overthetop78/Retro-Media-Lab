using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

/// <summary>Microprogramme 24×4 de l'AIC-010 ; une horloge par bit et cycles parallèles de tampon empruntés.</summary>
/// <remarks>Les horloges sont fournies par le propriétaire. Les adresses 18h–1Eh ne possèdent
/// pas de RAM documentée : StateIsDocumented les signale, aucun état de secours n'est inventé.</remarks>
public sealed partial class Aic010Sequencer
{
    private readonly Aic010Ecc ecc;
    private readonly IAic010SequencerBus buffer;
    private readonly byte[] program = new byte[C.StateCount * C.ColumnCount];
    private readonly byte[] stack = new byte[C.StackLength];
    private byte state = C.StopState;
    private byte branch;
    private byte operation;
    private byte events;
    private byte incoming;
    private byte outgoing;
    private byte reference;
    private byte currentNext;
    private byte currentControl;
    private byte currentCount;
    private byte currentData;
    private int bit;
    private int remaining;
    private int stackCount;
    private bool index;
    private bool sector;
    private bool input;
    private bool equal;
    private bool low;
    private bool eccError;
    private bool branchActive;
    private bool amActive;
    private bool carry;
    private bool eccEnabled;
    private bool writeGatePending;
    private bool resetWritePending;
    private bool waitingForReadSync;
    private bool clockedBufferTransfers;
    private bool bufferReadRequested;
    private bool bufferReadReady;
    private bool bufferWriteRequested;
    private byte bufferReadValue;
    private byte lastBufferValue;

    public Aic010Sequencer(Aic010Ecc ecc, IAic010SequencerBus buffer)
    {
        ArgumentNullException.ThrowIfNull(ecc);
        ArgumentNullException.ThrowIfNull(buffer);
        this.ecc = ecc;
        this.buffer = buffer;
    }

    public byte State => state;
    public bool StateIsDocumented => state < C.StateCount || state == C.StopState;
    public bool Stopped => state == C.StopState;
    public int RemainingBytes => remaining;
    public int BitRing => bit;
    public bool ReadGate { get; private set; }
    public bool WriteGate { get; private set; }
    public bool NrzOutput { get; private set; }
    public int OutputBitRing { get; private set; }
    public bool AddressMarkOutputWindow { get; private set; }
    public bool Output => !Stopped && StateIsDocumented && (Control & C.Output) != 0;
    public bool TransferEnabled => !Stopped && StateIsDocumented && (Control & C.Transfer) != 0;
    public bool WaitingForReadSync => waitingForReadSync;
    public bool ReadFieldCompleted { get; private set; }
    public bool ReadFieldEccValid { get; private set; }
    public ulong TransferByteCount { get; private set; }
    public uint FieldDataByteCount { get; private set; }
    public bool CarryInhibited => (operation & C.InhibitCarry) != 0;
    internal bool StackHasData => stackCount != 0;
    private byte Control => currentControl;
    private byte Count => currentCount;
    private byte Data => currentData;
    private bool Suppressed => (operation & C.SuppressTransfer) != 0;
    private bool EccField => !TransferEnabled && (Count & C.Ecc) != 0;
    private bool ReadsBuffer => TransferEnabled && !Suppressed
        && ((operation & C.Search) != 0 || WriteGate || writeGatePending);

}
