using System.IO;
using System.Text.Json;
using SystemConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;

internal sealed partial class SystemHexDisplay
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemConstants.StateVersion,
        Pixels = _pixels,
        LitTicks = _litTicks,
        PreviousLitTicks = _previousLitTicks,
        PreviousDuration = _previousDuration,
        LastTick = _lastTick,
        FrameStart = _frameStart,
        Digit = _digit,
        Segments = _segments,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemConstants.StateVersion ||
            s.Pixels is null || s.Pixels.Length != _pixels.Length ||
            s.LitTicks is null || s.LitTicks.Length != _litTicks.Length ||
            s.PreviousLitTicks is null || s.PreviousLitTicks.Length != _previousLitTicks.Length ||
            s.Digit < -1 || s.Digit >= SystemConstants.DisplayDigits ||
            s.FrameStart < 0 || s.LastTick < s.FrameStart || s.PreviousDuration < 0) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.Pixels.CopyTo(_pixels, 0);
        s.LitTicks.CopyTo(_litTicks, 0);
        s.PreviousLitTicks.CopyTo(_previousLitTicks, 0);
        _previousDuration = s.PreviousDuration;
        _lastTick = s.LastTick;
        _frameStart = s.FrameStart;
        _digit = s.Digit;
        _segments = s.Segments;
    }
}
