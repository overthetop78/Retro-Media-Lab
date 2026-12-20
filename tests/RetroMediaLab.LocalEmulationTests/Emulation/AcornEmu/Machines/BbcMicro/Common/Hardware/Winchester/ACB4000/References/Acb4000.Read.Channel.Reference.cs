global using RetroMediaLab.Tests.Emulation.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.References;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000MfmConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MfmConstants;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Aic010RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;
using Acb4000ReadSequencerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;
using Aic250ReadSynchronizerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants.Aic250ReadSynchronizerConstants;

namespace RetroMediaLab.Tests.Emulation.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.References;

/// <summary>Détection et assemblage sériel des champs ; le propriétaire fournit chaque cellule de lecture.</summary>
public sealed class Acb4000ReadChannelReference
{
    private readonly Aic010Ecc ecc;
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

    public Acb4000ReadChannelReference(int blockSize = Acb4000ParameterConstants.MinimumBlockSize)
        : this(Acb4000FirmwareTestAccess.CreateFirmwareEcc(), blockSize) { }

    internal Acb4000ReadChannelReference(Aic010Ecc ecc, int blockSize = Acb4000ParameterConstants.MinimumBlockSize)
    {
        ArgumentNullException.ThrowIfNull(ecc);
        this.ecc = ecc;
        Configure(blockSize);
    }


    public bool IntegrityValid => completedLength != 0 && ecc.CheckPassed;
    public ReadOnlySpan<byte> Field => buffer.AsSpan(0, completedLength);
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
    }

    internal void BeginIdRead() { }

    internal void BeginDataRead() { }

    internal void StopRead() => active = false;

    internal bool TryReadId(out Acb4000IdField id) => Acb4000FieldCodec.TryDecodeId(Field, out id);
    internal bool TryReadParameterId(out Acb4000IdField id) => Acb4000FieldCodec.TryDecodeId(Field, out id);

    public Acb4000FieldKind Feed(bool cell)
    {
        shift = (ushort)((shift << 1) | (cell ? 1 : 0));
        if (seenCells < Aic250MfmConstants.CellsPerByte) seenCells++;
        var synchronization = seenCells == Aic250MfmConstants.CellsPerByte && shift == Aic250MfmConstants.MissingClockA1;
        var syncByte = Acb4000FieldConstants.SyncByte;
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
            ecc.BeginField();
            ecc.TryClockDataByte(Acb4000FieldConstants.SyncByte);
            return Acb4000FieldKind.None;
        }
        if (!active) return Acb4000FieldKind.None;
        fieldCells++;
        // After synchronization the first cell is CLOCK, the second DATA.
        // Keep the visible syndrome current even between assembled bytes.
        if (fieldCells % Aic250MfmConstants.CellsPerBit == 0) ecc.TryClockDataBit(cell);
        if (fieldCells != Aic250MfmConstants.CellsPerByte) return Acb4000FieldKind.None;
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
