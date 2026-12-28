using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using AcornSystem3M6809VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Constants.AcornSystem3M6809VideoConstants;
using System.Runtime.InteropServices;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Services;

internal sealed partial class AcornSystem3M6809Video
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = AcornSystem3M6809VideoConstants.StateVersion,
        Crtc = _crtc.CaptureState(),
        Ram = _ram,
        Teletext = _teletext?.CaptureState(),
        RamStart = _ramStart,
        CrtcStart = _crtcStart,
        Drawing = _drawing,
        Completed = _completed,
        CharacterClocks = _characterClocks,
        FieldStartClock = _fieldStartClock,
        DrawingInterlaced = _drawingInterlaced,
        DrawingParity = _drawingParity,
        ScanMode = _scanMode,
        CompletedFieldClocks = CompletedFieldClocks,
        TeletextLineHalfDot = _teletextLineHalfDot,
        TeletextRasterParity = _teletextRasterParity,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != AcornSystem3M6809VideoConstants.StateVersion ||
            s.Crtc is null || !_crtc.CanRestoreState(s.Crtc!) ||
            s.Ram is null || s.Ram.Length != _ram.Length ||
            (_teletext is null) != (s.Teletext is null) || (_teletext is not null && !_teletext.CanRestoreState(s.Teletext!)) ||
            s.RamStart != _ramStart ||
            s.CrtcStart != _crtcStart ||
            s.Drawing is null || s.Drawing.Length != _drawing.Length ||
            s.Completed is null || s.Completed.Length != _completed.Length) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _crtc.RestoreState(s.Crtc!);
        s.Ram.CopyTo(_ram, 0);
        if (_teletext is not null) _teletext.RestoreState(s.Teletext!);
        _drawing = s.Drawing;
        _completed = s.Completed;
        _characterClocks = s.CharacterClocks;
        _fieldStartClock = s.FieldStartClock;
        _drawingInterlaced = s.DrawingInterlaced;
        _drawingParity = s.DrawingParity;
        _scanMode = s.ScanMode;
        CompletedFieldClocks = s.CompletedFieldClocks;
        _teletextLineHalfDot = s.TeletextLineHalfDot;
        _teletextRasterParity = s.TeletextRasterParity;
    }
}
