using System.IO;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000DiskConstants;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;

internal sealed partial class Sf7000DiskDrive
{
    internal void Insert(string? path, bool writable = false)
    {
        IEmulationDiskImage? next = null;
        try
        {
            if (path is not null)
            {
                next = EmulationSdk.MediaProcessing.OpenDiskAsync(path, writable: writable,
                    formatId: DiskFormat).GetAwaiter().GetResult();
                if (next.Cylinders != Cylinders || next.Heads != 1 ||
                    next.SectorsPerTrack != SectorsPerTrack || next.SectorSize != SectorSize)
                    throw new InvalidDataException(path);
            }
            Eject();
            _image = next;
            _imagePath = path is null ? null : Path.GetFullPath(path);
            next = null;
            InvalidateTrack();
            _image?.Mechanics.Insert();
            _image?.Mechanics.SetMotor(_motor);
            Controller.SetIndex(Index);
        }
        finally { next?.Dispose(); }
    }

    internal void Eject()
    {
        if (_image is not { } image) return;
        try
        {
            PublishWriteWindow(CurrentNanoseconds);
            if (image.HasChanges) image.FlushAsync().GetAwaiter().GetResult();
        }
        finally
        {
            _image = null;
            _imagePath = null;
            _writingImage = null;
            _writtenPulses.Clear();
            InvalidateTrack();
            Controller.SetIndex(false);
            try { image.Mechanics.Eject(); }
            finally { image.Dispose(); }
        }
    }

    internal bool HasChanges => _image?.HasChanges == true || _writingImage is not null;

    internal void Flush()
    {
        PublishWriteWindow(CurrentNanoseconds, keepWriting: _writingImage is not null);
        if (_image?.HasChanges == true) _image.FlushAsync().GetAwaiter().GetResult();
    }

    private void InvalidateTrack() { Array.Clear(_tracks); Array.Clear(_contextFlux); }
    public void Dispose() => Eject();
}
