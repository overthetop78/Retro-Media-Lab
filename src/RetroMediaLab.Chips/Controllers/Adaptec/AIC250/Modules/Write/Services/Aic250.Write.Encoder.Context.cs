using System.IO;
using System.Text.Json;
using Aic250WriteEncoderConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Constants.Aic250WriteEncoderConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services;

internal sealed partial class Aic250WriteEncoder
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic250WriteEncoderConstants.StateVersion,
        delay = delay,
        previousData = previousData,
        suppressNextClock = suppressNextClock,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic250WriteEncoderConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        delay = s.delay;
        previousData = s.previousData;
        suppressNextClock = s.suppressNextClock;
    }
}
