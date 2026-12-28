using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Aic250MfmFormat = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Contracts.Aic250MfmFormat;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Acb4000ReadSequencerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000ReadChannel
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000FieldConstants.StateVersion,
        buffer = buffer,
        shift = shift,
        fieldCells = fieldCells,
        count = count,
        expectedLength = expectedLength,
        completedLength = completedLength,
        active = active,
        previousData = previousData,
        clocksValid = clocksValid,
        blockSize = blockSize,
        kind = kind,
        nativeDataCell = nativeDataCell,
        nativeAccepted = nativeAccepted,
        nativeEnabled = nativeEnabled,
        nativeTransferStart = nativeTransferStart,
        nativeAddressMarkDetected = nativeAddressMarkDetected,
        FieldClockValid = FieldClockValid,
        FieldSequence = FieldSequence,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Acb4000FieldConstants.StateVersion ||
            s.buffer is null || s.buffer.Length != buffer.Length) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.buffer.CopyTo(buffer, 0);
        shift = s.shift;
        fieldCells = s.fieldCells;
        count = s.count;
        expectedLength = s.expectedLength;
        completedLength = s.completedLength;
        active = s.active;
        previousData = s.previousData;
        clocksValid = s.clocksValid;
        blockSize = s.blockSize;
        kind = s.kind;
        nativeDataCell = s.nativeDataCell;
        nativeAccepted = s.nativeAccepted;
        nativeEnabled = s.nativeEnabled;
        nativeTransferStart = s.nativeTransferStart;
        nativeAddressMarkDetected = s.nativeAddressMarkDetected;
        FieldClockValid = s.FieldClockValid;
        FieldSequence = s.FieldSequence;
    }
}
