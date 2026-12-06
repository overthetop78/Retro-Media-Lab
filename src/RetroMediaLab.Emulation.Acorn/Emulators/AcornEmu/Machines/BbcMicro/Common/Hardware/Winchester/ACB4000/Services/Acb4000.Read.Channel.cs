using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MfmConstants;
using F = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using A = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;
using R = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Détection et assemblage sériel des champs ; le propriétaire fournit chaque cellule de lecture.</summary>
public sealed class Acb4000ReadChannel
{
    private readonly Aic010 aic;
    private readonly Aic250 aic250;
    private readonly Action clockReferenceCell;
    private readonly Aic250ReadSynchronizer synchronizer;
    private readonly byte[] buffer = new byte[Acb4000ErrorCheckConstants.MaximumRecordLength];
    private ushort shift;
    private int seenCells;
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
    private readonly Aic250ReadPipeline readPipeline;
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
        synchronizer = aic250.ReadSynchronizer;
        readPipeline = aic250.ReadPipeline;
    }

    public bool IntegrityValid => completedLength != 0 && (nativeAccepted && aic.Sequencer.ReadFieldCompleted && aic.Sequencer.ReadFieldEccValid);
    public ReadOnlySpan<byte> Field => buffer.AsSpan(0, completedLength);
    internal ulong TransferredBytes => unchecked(aic.Sequencer.TransferByteCount - nativeTransferStart);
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
        seenCells = fieldCells = count = expectedLength = completedLength = 0;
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
        aic.TryWrite((byte)(S.RamBase + R.IdCompletionState), S.StopState);
        aic.TryWrite((byte)(S.RamBase + R.IdEccState), R.CheckedIdNext);
        aic.TryWrite(A.Branch, R.RetryBranch);
        aic.TryWrite(A.StartStatus, R.ReadIdStart);
    }

    internal void BeginDataRead()
    {
        aic250.ResetReadSynchronization();
        nativeAccepted = nativeAddressMarkDetected = false;
        nativeEnabled = true;
        aic.TryWrite(A.Branch, R.RetryBranch);
        aic.TryWrite(A.StartStatus, R.ReadDataStart);
    }

    internal void StopRead()
    {
        aic250.SetReadGate(aic.Sequencer.ReadGate);
        nativeAccepted = nativeAddressMarkDetected = false;
        nativeEnabled = false;
        aic.TryWrite(A.StartStatus, S.StopState);
        aic250.SetReadGate(aic.Sequencer.ReadGate);
        active = false;
    }

    internal bool TryReadId(out Acb4000IdField id) => ReadIdFromStack(parameterOnly: false, out id);
    internal bool TryReadParameterId(out Acb4000IdField id) => ReadIdFromStack(parameterOnly: true, out id);

    private bool ReadIdFromStack(bool parameterOnly, out Acb4000IdField id)
    {
        id = default;
        if (completedLength != F.IdRecordLength || !nativeAccepted) return false;
        Span<byte> record = stackalloc byte[F.IdRecordLength];
        Field.CopyTo(record);
        var first = parameterOnly ? F.FlagsOffset : F.MarkOffset;
        for (var index = F.FlagsOffset; index >= first; index--)
        {
            if (!aic.Sequencer.TryPop(out var value)) return false;
            record[index] = value;
        }
        return Acb4000FieldCodec.TryDecodeId(record, out id);
    }

    public Acb4000FieldKind Feed(bool cell)
    {
        if (nativeEnabled && !active && aic.Sequencer.Stopped) BeginIdRead();
        var physicalSynchronization = false;
        clockReferenceCell();
        physicalSynchronization = synchronizer.ClockCell(cell, nativeEnabled && aic.Sequencer.ReadGate);
        cell = readPipeline.ClockCell(cell);
        shift = (ushort)((shift << 1) | (cell ? 1 : 0));
        if (seenCells < Aic250MfmConstants.CellsPerByte) seenCells++;
        var synchronization = false;
        var syncByte = F.SyncByte;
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
                        nativeTransferStart = aic.Sequencer.TransferByteCount;
                    }
                }
                if (!synchronization) aic.Sequencer.ClockBit(cell);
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
        if (fieldCells != Aic250MfmConstants.CellsPerByte) return Acb4000FieldKind.None;
        fieldCells = 0;
        var value = Acb4000MfmEncoding.Decode(shift, ref previousData, out var valid);
        clocksValid &= valid;
        buffer[count++] = value;
        if (count == F.DataOffset)
        {
            kind = value switch { F.IdMark => Acb4000FieldKind.Id, F.DataMark => Acb4000FieldKind.Data, _ => Acb4000FieldKind.None };
            expectedLength = kind switch
            {
                Acb4000FieldKind.Id => F.IdRecordLength,
                Acb4000FieldKind.Data => blockSize + F.DataOverhead,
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
