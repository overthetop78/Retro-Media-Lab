using System.IO;
using System.Text.Json;
using Master512RefreshContextConstants = RetroMediaLab.Chips.Custom.Acorn.Master512.Refresh.Constants.Master512RefreshContextConstants;
namespace RetroMediaLab.Chips.Custom.Acorn.Master512.Refresh.Services;

public sealed partial class Master512Refresh
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Master512RefreshContextConstants.StateVersion,
        RequestQ = _requestQ,
        RefreshQ = _refreshQ,
        TimerOutput = _timerOutput,
        HoldAcknowledged = _holdAcknowledged,
        UpperMemorySelected = _upperMemorySelected,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Master512RefreshContextConstants.StateVersion) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _requestQ = s.RequestQ;
        _refreshQ = s.RefreshQ;
        _timerOutput = s.TimerOutput;
        _holdAcknowledged = s.HoldAcknowledged;
        _upperMemorySelected = s.UpperMemorySelected;
    }
}
