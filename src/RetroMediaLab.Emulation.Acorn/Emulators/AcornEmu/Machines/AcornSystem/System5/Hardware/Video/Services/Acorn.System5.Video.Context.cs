using System.IO;
using System.Text.Json;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using AcornSystem5VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Constants.AcornSystem5VideoConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Services;
using System.Runtime.InteropServices;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Services;

internal sealed partial class AcornSystem5Video
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = AcornSystem5VideoConstants.StateVersion,
        Crtc = _crtc.CaptureState(),
        Ram = _ram,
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
        Monochrome = _monochrome?.SaveContext(),
        MonochromeRamIndex = _monochromeRamIndex,
        MonochromeX = _monochromeX,
        MonochromeY = _monochromeY,
        GroupSettledCharacters = GroupSettledCharacters,
        RepresentedSettledCharacters = RepresentedSettledCharacters,
        GroupLinearCharacters = GroupLinearCharacters,
        RepresentedLinearCharacters = RepresentedLinearCharacters,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != AcornSystem5VideoConstants.StateVersion ||
            s.Crtc is null || !_crtc.CanRestoreState(s.Crtc!) ||
            s.Ram is null || s.Ram.Length != _ram.Length ||
            s.RamStart != _ramStart ||
            s.CrtcStart != _crtcStart ||
            s.Drawing is null || s.Drawing.Length != _drawing.Length ||
            s.Completed is null || s.Completed.Length != _completed.Length ||
            (_monochrome is null) != (s.Monochrome is null) || (_monochrome is not null && !_monochrome.CanLoadContext(s.Monochrome))) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        _crtc.RestoreState(s.Crtc!);
        s.Ram.CopyTo(_ram, 0);
        _drawing = s.Drawing;
        _completed = s.Completed;
        _characterClocks = s.CharacterClocks;
        _fieldStartClock = s.FieldStartClock;
        _drawingInterlaced = s.DrawingInterlaced;
        _drawingParity = s.DrawingParity;
        _scanMode = s.ScanMode;
        CompletedFieldClocks = s.CompletedFieldClocks;
        if (_monochrome is not null) _monochrome.LoadContext(s.Monochrome);
        _monochromeRamIndex = s.MonochromeRamIndex;
        _monochromeX = s.MonochromeX;
        _monochromeY = s.MonochromeY;
        GroupSettledCharacters = s.GroupSettledCharacters;
        RepresentedSettledCharacters = s.RepresentedSettledCharacters;
        GroupLinearCharacters = s.GroupLinearCharacters;
        RepresentedLinearCharacters = s.RepresentedLinearCharacters;
    }
}
