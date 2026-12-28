using System.IO;
using System.Text.Json;
using ElectronUlaConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronUlaConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronVideoTiming
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = ElectronUlaConstants.StateVersion, Component = nameof(ElectronVideoTiming),
            Line = _line,
            Dot = _dot,
            PictureClock = _pictureClock,
            Fields = _fields,
            FieldEnded = _fieldEnded,
            RtcEdge = _rtcEdge,
            DisplayEndEdge = _displayEndEdge,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != ElectronUlaConstants.StateVersion || s.Component != nameof(ElectronVideoTiming) ||
            s.Line < 0 || s.Line >= 313 ||
            s.Dot < 0 || s.Dot >= 1024 ||
            s.PictureClock < 0 || s.PictureClock >= 640000 ||
            s.Fields < 0) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _line = s.Line;
        _dot = s.Dot;
        _pictureClock = s.PictureClock;
        _fields = s.Fields;
        _fieldEnded = s.FieldEnded;
        _rtcEdge = s.RtcEdge;
        _displayEndEdge = s.DisplayEndEdge;
    }
}
