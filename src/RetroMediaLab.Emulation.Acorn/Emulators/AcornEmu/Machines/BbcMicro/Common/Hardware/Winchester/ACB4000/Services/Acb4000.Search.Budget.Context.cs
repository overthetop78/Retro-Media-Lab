using System.IO;
using System.Text.Json;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000SearchConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000SearchConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000SearchBudget
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000FormatConstants.StateVersion,
        Remaining = Remaining,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Acb4000FormatConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        Remaining = s.Remaining;
    }
}
