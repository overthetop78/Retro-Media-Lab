using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using WinchesterDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterDriveConstants;
using ScsiHostAdapterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Constants.ScsiHostAdapterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

internal sealed partial class Winchester
{
    private static MediaState? MediaIdentity(IEmulationDiskImage? image) => image is null ? null :
        new(image.SourcePath, image.FormatId, image.IsReadOnly, image.SectorCount, image.SectorSize, image.Cylinders, image.Heads);

    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = WinchesterDriveConstants.StateVersion, Enabled = enabled,
        Media = _images.Select(MediaIdentity).ToArray(),
        Controller = _controller?.SaveContext(),
        Storage = _storage.Select(drive => drive?.SaveContext()).ToArray(),
        NextClockEvent = _nextClockEvent,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != WinchesterDriveConstants.StateVersion) throw new InvalidDataException();
        if (s.Enabled != enabled || s.Media is null || !s.Media.SequenceEqual(_images.Select(MediaIdentity)) ||
            s.Storage is null || s.Storage.Length != _storage.Length) throw new InvalidDataException();
        for (var index = 0; index < _storage.Length; index++)
            if ((_storage[index] is null) != (s.Storage[index] is null) ||
                (_storage[index] is { } drive && !drive.CanLoadContext(s.Storage[index]))) throw new InvalidDataException();
        if (s.Controller is not null && !(_controller ?? new WinchesterController(unit => _storage[unit])).CanLoadContext(s.Controller)) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        for (var index = 0; index < _storage.Length; index++)
            _storage[index]?.LoadContext(s.Storage[index]);
        if (s.Controller is null) _controller = null;
        else Controller.LoadContext(s.Controller);

        _nextClockEvent = s.NextClockEvent;
    }
}
