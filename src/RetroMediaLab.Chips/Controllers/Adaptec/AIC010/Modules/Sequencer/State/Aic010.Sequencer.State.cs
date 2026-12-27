using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    private readonly Aic010Ecc ecc;
    private readonly IAic010SequencerBus buffer;
    private readonly byte[] program = new byte[Aic010SequencerConstants.StateCount * Aic010SequencerConstants.ColumnCount];
    private readonly byte[] stack = new byte[Aic010SequencerConstants.StackLength];
    private byte state = Aic010SequencerConstants.StopState;
    private byte branch;
    private byte operation;
    private byte events;
    private byte incoming;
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

    public bool ReadGate { get; private set; }
    public bool WriteGate { get; private set; }
    public bool NrzOutput { get; private set; }
    public int OutputBitRing { get; private set; }
    public bool AddressMarkOutputWindow { get; private set; }
    public bool ReadFieldCompleted { get; private set; }
    public bool ReadFieldEccValid { get; private set; }
    public ulong TransferByteCount { get; private set; }
    public uint FieldDataByteCount { get; private set; }
}
