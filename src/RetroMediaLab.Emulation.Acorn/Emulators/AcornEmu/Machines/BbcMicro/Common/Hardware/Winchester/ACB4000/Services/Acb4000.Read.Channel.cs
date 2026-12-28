using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Aic250MfmFormat = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Contracts.Aic250MfmFormat;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Acb4000ReadSequencerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Détection et assemblage sériel des champs ; le propriétaire fournit chaque cellule de lecture.</summary>
public sealed partial class Acb4000ReadChannel
{
    private readonly Aic010 aic;
    private readonly Aic250 aic250;
    private readonly Action clockReferenceCell;
    private readonly byte[] buffer = new byte[Acb4000ErrorCheckConstants.MaximumRecordLength];
    private ushort shift;
    private int fieldCells;
    private int count;
    private int expectedLength;
    private int completedLength;
    private bool active;
    private bool previousData;
    private bool clocksValid;
    private int blockSize;
    private Acb4000FieldKind kind;
    private bool nativeDataCell;
    private bool nativeAccepted;
    private bool nativeEnabled;
    private ulong nativeTransferStart;
    private bool nativeAddressMarkDetected;

    internal Acb4000ReadChannel(Aic010 aic, Aic250 aic250, Action clockReferenceCell,
        int blockSize = Acb4000ParameterConstants.MinimumBlockSize)
    {
        ArgumentNullException.ThrowIfNull(aic);
        ArgumentNullException.ThrowIfNull(aic250);
        ArgumentNullException.ThrowIfNull(clockReferenceCell);
        if (blockSize is not (Acb4000ParameterConstants.MinimumBlockSize or Acb4000ParameterConstants.MediumBlockSize or Acb4000ParameterConstants.MaximumBlockSize))
            throw new ArgumentOutOfRangeException(nameof(blockSize));
        this.aic = aic;
        this.aic250 = aic250;
        this.clockReferenceCell = clockReferenceCell;
        this.blockSize = blockSize;
    }

    public bool IntegrityValid => completedLength != 0 && (nativeAccepted && aic.SequencerReadFieldCompleted && aic.SequencerReadFieldEccValid);
    public ReadOnlySpan<byte> Field => buffer.AsSpan(0, completedLength);
    internal ulong TransferredBytes => unchecked(aic.SequencerTransferByteCount - nativeTransferStart);
    public bool FieldClockValid { get; private set; }
    /// <summary>Compteur des synchronisations, y compris les champs interrompus ou de marque inconnue.</summary>
    public uint FieldSequence { get; private set; }

    public void Configure(int size)
    {
        if (size is not (Acb4000ParameterConstants.MinimumBlockSize or Acb4000ParameterConstants.MediumBlockSize or Acb4000ParameterConstants.MaximumBlockSize))
            throw new ArgumentOutOfRangeException(nameof(size));
        blockSize = size;
        Reset();
        BeginIdRead();
    }

    public void Reset()
    {
        StopRead();
        shift = 0;
        fieldCells = count = expectedLength = completedLength = 0;
        active = previousData = clocksValid = false;
        FieldClockValid = false;
        FieldSequence = 0;
        kind = Acb4000FieldKind.None;
        nativeDataCell = nativeAccepted = false;
        nativeTransferStart = 0;
    }

    internal void BeginIdRead()
    {
        aic250.ResetReadSynchronization();
        nativeAccepted = nativeAddressMarkDetected = false;
        nativeEnabled = true;
        aic.TryWrite((byte)(Aic010MicroprogramLayout.AddressBase + Acb4000ReadSequencerConstants.IdCompletionState), Aic010MicroprogramLayout.StopState);
        aic.TryWrite((byte)(Aic010MicroprogramLayout.AddressBase + Acb4000ReadSequencerConstants.IdEccState), Acb4000ReadSequencerConstants.CheckedIdNext);
        aic.TryWrite((byte)Aic010Register.Branch, Acb4000ReadSequencerConstants.RetryBranch);
        aic.TryWrite((byte)Aic010Register.StartStatus, Acb4000ReadSequencerConstants.ReadIdStart);
    }

    internal void BeginDataRead()
    {
        aic250.ResetReadSynchronization();
        nativeAccepted = nativeAddressMarkDetected = false;
        nativeEnabled = true;
        aic.TryWrite((byte)Aic010Register.Branch, Acb4000ReadSequencerConstants.RetryBranch);
        aic.TryWrite((byte)Aic010Register.StartStatus, Acb4000ReadSequencerConstants.ReadDataStart);
    }

    internal void StopRead()
    {
        aic250.SetReadGate(aic.SequencerReadGate);
        nativeAccepted = nativeAddressMarkDetected = false;
        nativeEnabled = false;
        aic.TryWrite((byte)Aic010Register.StartStatus, Aic010MicroprogramLayout.StopState);
        aic250.SetReadGate(aic.SequencerReadGate);
        active = false;
    }

    internal bool TryReadId(out Acb4000IdField id) => ReadIdFromStack(parameterOnly: false, out id);
    internal bool TryReadParameterId(out Acb4000IdField id) => ReadIdFromStack(parameterOnly: true, out id);

    private bool ReadIdFromStack(bool parameterOnly, out Acb4000IdField id)
    {
        id = default;
        if (completedLength != Acb4000FieldConstants.IdRecordLength || !nativeAccepted) return false;
        Span<byte> record = stackalloc byte[Acb4000FieldConstants.IdRecordLength];
        Field.CopyTo(record);
        var first = parameterOnly ? Acb4000FieldConstants.FlagsOffset : Acb4000FieldConstants.MarkOffset;
        for (var index = Acb4000FieldConstants.FlagsOffset; index >= first; index--)
        {
            if (!aic.SequencerTryPop(out var value)) return false;
            record[index] = value;
        }
        return Acb4000FieldCodec.TryDecodeId(record, out id);
    }

    public Acb4000FieldKind Feed(bool cell)
    {
        if (nativeEnabled && !active && aic.SequencerStopped) BeginIdRead();
        clockReferenceCell();
        var physicalSynchronization = aic250.ClockReadSynchronization(cell, nativeEnabled && aic.SequencerReadGate);
        cell = aic250.ClockReadPipeline(cell);
        shift = (ushort)((shift << 1) | (cell ? 1 : 0));
        var synchronization = false;
        var syncByte = Acb4000FieldConstants.SyncByte;
        if (nativeEnabled)
        {
            if (physicalSynchronization)
            {
                nativeAddressMarkDetected = true;
                nativeDataCell = false;
            }
            else nativeDataCell = !nativeDataCell;
            if (!nativeDataCell)
            {
                if (nativeAddressMarkDetected && !nativeAccepted)
                {
                    var previous = false;
                    syncByte = Acb4000MfmEncoding.Decode(shift, ref previous, out _);
                    synchronization = aic.TrySynchronizeRead(syncByte, addressMarkDetected: true);
                    if (synchronization)
                    {
                        nativeAccepted = true;
                        nativeTransferStart = aic.SequencerTransferByteCount;
                    }
                }
                if (!synchronization) aic.SequencerClockBit(cell);
            }
        }
        if (synchronization)
        {
            FieldSequence = unchecked(FieldSequence + 1);
            active = true;
            previousData = (syncByte & 1) != 0;
            clocksValid = true;
            count = 1;
            fieldCells = expectedLength = completedLength = 0;
            kind = Acb4000FieldKind.None;
            FieldClockValid = false;
            buffer[0] = syncByte;
            return Acb4000FieldKind.None;
        }
        if (!active) return Acb4000FieldKind.None;
        fieldCells++;
        // After synchronization the first cell is CLOCK, the second DATA.
        // Keep the visible syndrome current even between assembled bytes.
        if (fieldCells != Aic250MfmFormat.CellsPerByte) return Acb4000FieldKind.None;
        fieldCells = 0;
        var value = Acb4000MfmEncoding.Decode(shift, ref previousData, out var valid);
        clocksValid &= valid;
        buffer[count++] = value;
        if (count == Acb4000FieldConstants.DataOffset)
        {
            kind = value switch { Acb4000FieldConstants.IdMark => Acb4000FieldKind.Id, Acb4000FieldConstants.DataMark => Acb4000FieldKind.Data, _ => Acb4000FieldKind.None };
            expectedLength = kind switch
            {
                Acb4000FieldKind.Id => Acb4000FieldConstants.IdRecordLength,
                Acb4000FieldKind.Data => blockSize + Acb4000FieldConstants.DataOverhead,
                _ => 0
            };
            if (kind == Acb4000FieldKind.None) active = false;
        }
        if (!active || count != expectedLength) return Acb4000FieldKind.None;
        active = false;
        completedLength = count;
        FieldClockValid = clocksValid;
        return kind;
    }
}
