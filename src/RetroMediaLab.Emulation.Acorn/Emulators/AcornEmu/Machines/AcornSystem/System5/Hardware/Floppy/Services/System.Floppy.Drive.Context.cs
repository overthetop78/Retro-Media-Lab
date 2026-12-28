using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Enums;
using Intel8271DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Intel8271DriveConstants;
using System.IO;
using SystemFloppyDriveContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Constants.SystemFloppyDriveContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Services;

internal sealed partial class SystemFloppyDrive
{
    private static MediaState? MediaIdentity(IEmulationDiskImage? image) => image is null ? null :
        new(image.SourcePath, image.FormatId, image.IsReadOnly, image.SectorCount, image.SectorSize, image.Cylinders, image.Heads);

    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = SystemFloppyDriveContextConstants.StateVersion,
        Drives = _drives.Select(drive => new DriveState
        {
            Media = MediaIdentity(drive.Image), Written = drive.Written.ToArray(),
            Heads = drive.Heads,
            Track = drive.Track,
            Head = drive.Head,
            Rotation = drive.Rotation,
            Time = drive.Time,
            Selected = drive.Selected,
            Motor = drive.Motor,
            Writing = drive.Writing,
            Pulses = drive.Pulses,
            Pulse = drive.Pulse,
            WriteStart = drive.WriteStart,
            WritePhase = drive.WritePhase,
        }).ToArray(),
        Time = _time,
        PulseEnd = _pulseEnd,
        Next = _next,
        Levels = _levels,
        Known = _known,
        Index = _index,
        TrackZero = _trackZero,
        ProtectedDisk = _protectedDisk,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != SystemFloppyDriveContextConstants.StateVersion) throw new InvalidDataException();
        if (s.Drives is null || s.Drives.Length != _drives.Length) throw new InvalidDataException();
        for (var index = 0; index < _drives.Length; index++)
        {
            var d = s.Drives[index];
            if (d is null || d.Heads != _drives[index].Heads || d.Media != MediaIdentity(_drives[index].Image) ||
                d.Written is null || d.Pulses is null || d.Pulse < 0 || d.Pulse > d.Pulses.Length || d.Track < 0 || d.Head < 0 || d.Head >= d.Heads)
                throw new InvalidDataException();
        }
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        for (var index = 0; index < _drives.Length; index++)
        {
            var saved = s.Drives[index]; var drive = _drives[index];
            drive.Track = saved.Track;
            drive.Head = saved.Head;
            drive.Rotation = saved.Rotation;
            drive.Time = saved.Time;
            drive.Selected = saved.Selected;
            drive.Motor = saved.Motor;
            drive.Writing = saved.Writing;
            drive.Pulses = saved.Pulses;
            drive.Pulse = saved.Pulse;
            drive.WriteStart = saved.WriteStart;
            drive.WritePhase = saved.WritePhase;
            drive.Written.Clear(); drive.Written.AddRange(saved.Written);
        }

        _time = s.Time;
        _pulseEnd = s.PulseEnd;
        _next = s.Next;
        _levels = s.Levels;
        _known = s.Known;
        _index = s.Index;
        _trackZero = s.TrackZero;
        _protectedDisk = s.ProtectedDisk;
    }
}
