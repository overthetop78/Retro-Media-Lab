using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants;
using Aic250ReadPipelineContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants.Aic250ReadPipelineContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services;

internal sealed partial class Aic250ReadPipeline
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic250ReadPipelineContextConstants.StateVersion,
        pipeline = pipeline,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic250ReadPipelineContextConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        pipeline = s.pipeline;
    }
}
