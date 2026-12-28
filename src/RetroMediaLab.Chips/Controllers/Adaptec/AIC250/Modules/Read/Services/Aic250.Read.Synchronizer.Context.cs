using System.IO;
using System.Text.Json;
using Aic250ReadSynchronizerContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants.Aic250ReadSynchronizerContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services;

internal sealed partial class Aic250ReadSynchronizer
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic250ReadSynchronizerContextConstants.StateVersion,
        shift = shift,
        alternatingCells = alternatingCells,
        count = count,
        oscillatorCells = oscillatorCells,
        previousCell = previousCell,
        clockCell = clockCell,
        acquired = acquired,
        found = found,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic250ReadSynchronizerContextConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        shift = s.shift;
        alternatingCells = s.alternatingCells;
        count = s.count;
        oscillatorCells = s.oscillatorCells;
        previousCell = s.previousCell;
        clockCell = s.clockCell;
        acquired = s.acquired;
        found = s.found;
    }
}
