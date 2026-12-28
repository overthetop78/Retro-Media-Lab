using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000PhysicalParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000ParameterChannel
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000PhysicalParameterConstants.StateVersion,
        flags = flags,
        previous = previous,
        active = active,
        reading = reading,
        indexLevel = indexLevel,
        count = count,
        physicalOrdinal = physicalOrdinal,
        idCheckAttempts = idCheckAttempts,
        lastIdSequence = lastIdSequence,
        firstLogicalAddress = firstLogicalAddress,
        sequentialLayout = sequentialLayout,
        Complete = Complete,
        FormatValid = FormatValid,
        Parameters = Parameters,
        SequentialLayout = SequentialLayout,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Acb4000PhysicalParameterConstants.StateVersion ||
            s.flags is null || s.flags.Length != flags.Length) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.flags.CopyTo(flags, 0);
        previous = s.previous;
        active = s.active;
        reading = s.reading;
        indexLevel = s.indexLevel;
        count = s.count;
        physicalOrdinal = s.physicalOrdinal;
        idCheckAttempts = s.idCheckAttempts;
        lastIdSequence = s.lastIdSequence;
        firstLogicalAddress = s.firstLogicalAddress;
        sequentialLayout = s.sequentialLayout;
        Complete = s.Complete;
        FormatValid = s.FormatValid;
        Parameters = s.Parameters;
        SequentialLayout = s.SequentialLayout;
    }
}
