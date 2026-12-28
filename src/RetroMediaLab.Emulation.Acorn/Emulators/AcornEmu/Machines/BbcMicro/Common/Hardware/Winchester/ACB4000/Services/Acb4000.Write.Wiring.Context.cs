using System.IO;
using System.Text.Json;
using Acb4000WriteWiringContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteWiringContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

internal sealed partial class Acb4000WriteWiring
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000WriteWiringContextConstants.StateVersion,
        dataCellPending = dataCellPending,
        pair = pair,
        writeGate = writeGate,
        started = started,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Acb4000WriteWiringContextConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        dataCellPending = s.dataCellPending;
        pair = s.pair;
        writeGate = s.writeGate;
        started = s.started;
    }
}
