using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using WinchesterDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterDriveConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

internal sealed partial class WinchesterTrackSignals
{
    private int MediaIndex(IEmulationDiskImage? image)
    {
        if (image is null) return -1;
        for (var index = 0; index < rotation.Length; index++)
            if (ReferenceEquals(image, storage(index)?.Image)) return index;
        throw new InvalidDataException();
    }
    private IEmulationDiskImage? MediaAt(int index) => index < 0 ? null : storage(index)?.Image;

    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = WinchesterDriveConstants.StateVersion,
        Written = writtenPulses.ToArray(), WritingMedia = MediaIndex(writingImage),
        Cursors = cache.Select(cursor => new CursorContext
        {
            MediaIndex = MediaIndex(cursor.image),
            cylinder = cursor.cylinder,
            head = cursor.head,
            pulses = cursor.pulses,
            next = cursor.next,
            previousPhase = cursor.previousPhase,
        }).ToArray(),
        Drives = drives.Select(drive => new DriveContext
        {
            MediaIndex = MediaIndex(drive.Storage?.Image),
            Settle = drive.Settle,
            Reading = drive.Reading,
            Writing = drive.Writing,
            InputsChanged = drive.InputsChanged,
            StepPending = drive.StepPending,
            DirectionIn = drive.DirectionIn,
        }).ToArray(),
        ownerClock = ownerClock,
        rotation = rotation,
        ownerFraction = ownerFraction,
        time = time,
        writingCylinder = writingCylinder,
        writingHead = writingHead,
        writingUnit = writingUnit,
        writingPhase = writingPhase,
        writeStart = writeStart,
        reading = reading,
        readUnit = readUnit,
        selectedUnit = selectedUnit,
        selectedHead = selectedHead,
        selectedCylinder = selectedCylinder,
        selectedWriteHead = selectedWriteHead,
        readGate = readGate,
        writeGate = writeGate,
        activityChanged = activityChanged,
        refreshDrives = refreshDrives,
        mechanicsPending = mechanicsPending,
        stepsPending = stepsPending,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != WinchesterDriveConstants.StateVersion ||
            s.ownerClock != ownerClock ||
            s.rotation is null || s.rotation.Length != rotation.Length) throw new InvalidDataException();
        if (s.Cursors is null || s.Cursors.Length != cache.Length || s.Drives is null || s.Drives.Length != drives.Length || s.Written is null || s.WritingMedia < -1 || s.WritingMedia >= rotation.Length) throw new InvalidDataException();
        foreach (var cursor in s.Cursors)
            if (cursor is null || cursor.MediaIndex < -1 || cursor.MediaIndex >= rotation.Length || cursor.pulses is null || cursor.next < 0 || cursor.next > cursor.pulses.Length) throw new InvalidDataException();
        foreach (var drive in s.Drives)
            if (drive is null || drive.MediaIndex < -1 || drive.MediaIndex >= rotation.Length) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        writtenPulses.Clear(); writtenPulses.AddRange(s.Written); writingImage = MediaAt(s.WritingMedia);
        for (var index = 0; index < cache.Length; index++)
        {
            var saved = s.Cursors[index]; var cursor = cache[index];
            cursor.image = MediaAt(saved.MediaIndex);
            cursor.cylinder = saved.cylinder;
            cursor.head = saved.head;
            cursor.pulses = saved.pulses;
            cursor.next = saved.next;
            cursor.previousPhase = saved.previousPhase;
        }
        for (var index = 0; index < drives.Length; index++)
        {
            var saved = s.Drives[index]; var drive = drives[index];
            drive.Storage = saved.MediaIndex < 0 ? null : storage(saved.MediaIndex);
            drive.Settle = saved.Settle;
            drive.Reading = saved.Reading;
            drive.Writing = saved.Writing;
            drive.InputsChanged = saved.InputsChanged;
            drive.StepPending = saved.StepPending;
            drive.DirectionIn = saved.DirectionIn;
        }

        s.rotation.CopyTo(rotation, 0);
        ownerFraction = s.ownerFraction;
        time = s.time;
        writingCylinder = s.writingCylinder;
        writingHead = s.writingHead;
        writingUnit = s.writingUnit;
        writingPhase = s.writingPhase;
        writeStart = s.writeStart;
        reading = s.reading;
        readUnit = s.readUnit;
        selectedUnit = s.selectedUnit;
        selectedHead = s.selectedHead;
        selectedCylinder = s.selectedCylinder;
        selectedWriteHead = s.selectedWriteHead;
        readGate = s.readGate;
        writeGate = s.writeGate;
        activityChanged = s.activityChanged;
        refreshDrives = s.refreshDrives;
        mechanicsPending = s.mechanicsPending;
        stepsPending = s.stepsPending;
    }
}
