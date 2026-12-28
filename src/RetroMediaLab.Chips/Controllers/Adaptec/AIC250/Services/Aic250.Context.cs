using System.IO;
using System.Text.Json;
using Aic250WriteEncoder = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services.Aic250WriteEncoder;
using Aic250ReadSynchronizer = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services.Aic250ReadSynchronizer;
using Aic250ReadPipeline = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services.Aic250ReadPipeline;
using Aic250ContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants.Aic250ContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;

public sealed partial class Aic250
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic250ContextConstants.StateVersion,
        ReadSynchronizer = ReadSynchronizer.SaveContext(),
        ReadPipeline = ReadPipeline.SaveContext(),
        WriteEncoder = WriteEncoder.SaveContext(),
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic250ContextConstants.StateVersion ||
            s.ReadSynchronizer is null || !ReadSynchronizer.CanLoadContext(s.ReadSynchronizer) ||
            s.ReadPipeline is null || !ReadPipeline.CanLoadContext(s.ReadPipeline) ||
            s.WriteEncoder is null || !WriteEncoder.CanLoadContext(s.WriteEncoder)) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        ReadSynchronizer.LoadContext(s.ReadSynchronizer);
        ReadPipeline.LoadContext(s.ReadPipeline);
        WriteEncoder.LoadContext(s.WriteEncoder);
    }
}
