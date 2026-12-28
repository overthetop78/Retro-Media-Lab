using System.IO;
using System.Text.Json;
using ElectronUlaConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronUlaConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronVideo
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = ElectronUlaConstants.StateVersion, Component = nameof(ElectronVideo),
            CpuClockHeld = _cpuClockHeld,
            CpuClockDirty = _cpuClockDirty,
            Ram = _ram.SaveContext(),
            Timing = _timing.SaveContext(),
            Registers = _registers,
            PackedPalette = _packedPalette,
            Drawing = _drawing,
            Completed = _completed,
            Line = _line,
            Raster = _raster,
            Start = _start,
            RowAddress = _rowAddress,
            ByteAddress = _byteAddress,
            Data = _data,
            ModeHeight = _modeHeight,
            ModeRasters = _modeRasters,
            BytePoints = _bytePoints,
            PixelShift = _pixelShift,
            PenMask = _penMask,
            PixelColor = _pixelColor,
            NextVideoData = _nextVideoData,
            CpuRamAddress = _cpuRamAddress,
            CpuRamWriteData = _cpuRamWriteData,
            CpuRamWrite = _cpuRamWrite,
            CpuEligible = _cpuEligible,
            CpuPriority = _cpuPriority,
            CpuTransfer = _cpuTransfer,
            VideoTransfer = _videoTransfer,
            CpuClockHigh = CpuClockHigh,
            Mode = Mode,
            Frame = Frame,
            ClockInterruptEdge = ClockInterruptEdge,
            DisplayEndInterruptEdge = DisplayEndInterruptEdge,
            VideoAddress = VideoAddress,
            CpuRamPending = CpuRamPending,
            CpuRamData = CpuRamData,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != ElectronUlaConstants.StateVersion || s.Component != nameof(ElectronVideo) ||
            s.Ram is null || !_ram.CanLoadContext(s.Ram) ||
            s.Timing is null || !_timing.CanLoadContext(s.Timing) ||
            s.Registers is null || s.Registers.Length != _registers.Length ||
            s.PackedPalette is null || s.PackedPalette.Length != _packedPalette.Length ||
            s.Drawing is null || s.Drawing.Length != _drawing.Length ||
            s.Completed is null || s.Completed.Length != _completed.Length ||
            s.Mode < 0 || s.Mode > 7 ||
            s.Frame < 0 ||
            s.BytePoints < 1 || s.BytePoints > 16 ||
            s.PixelShift < 0 || s.PixelShift > 8) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _cpuClockHeld = s.CpuClockHeld;
        _cpuClockDirty = s.CpuClockDirty;
        _ram.LoadContext(s.Ram);
        _timing.LoadContext(s.Timing);
        s.Registers.CopyTo(_registers, 0);
        s.PackedPalette.CopyTo(_packedPalette, 0);
        _drawing = s.Drawing;
        _completed = s.Completed;
        _line = s.Line;
        _raster = s.Raster;
        _start = s.Start;
        _rowAddress = s.RowAddress;
        _byteAddress = s.ByteAddress;
        _data = s.Data;
        _modeHeight = s.ModeHeight;
        _modeRasters = s.ModeRasters;
        _bytePoints = s.BytePoints;
        _pixelShift = s.PixelShift;
        _penMask = s.PenMask;
        _pixelColor = s.PixelColor;
        _nextVideoData = s.NextVideoData;
        _cpuRamAddress = s.CpuRamAddress;
        _cpuRamWriteData = s.CpuRamWriteData;
        _cpuRamWrite = s.CpuRamWrite;
        _cpuEligible = s.CpuEligible;
        _cpuPriority = s.CpuPriority;
        _cpuTransfer = s.CpuTransfer;
        _videoTransfer = s.VideoTransfer;
        CpuClockHigh = s.CpuClockHigh;
        Mode = s.Mode;
        Frame = s.Frame;
        ClockInterruptEdge = s.ClockInterruptEdge;
        DisplayEndInterruptEdge = s.DisplayEndInterruptEdge;
        VideoAddress = s.VideoAddress;
        CpuRamPending = s.CpuRamPending;
        CpuRamData = s.CpuRamData;
    }
}
