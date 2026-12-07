using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private static void DefaultGeometry(Drive drive)
    {
        var image = drive.Image;
        drive.Heads = image is { Heads: > 0 and <= C.MaximumHeads } ? image.Heads : 0;
        var trackBytes = image is null ? 0 : (long)image.SectorsPerTrack * image.SectorSize;
        drive.Sectors = trackBytes > 0 && trackBytes % C.SectorBytes == 0
            && trackBytes / C.SectorBytes <= C.MaximumSectorsPerTrack ? (int)(trackBytes / C.SectorBytes) : 0;
    }

    private bool ValidImage()
    {
        var image = Current.Image;
        return image is { SectorSize: > 0, SectorCount: > 0 }
            && (image.SectorSize % C.SectorBytes == 0 || C.SectorBytes % image.SectorSize == 0)
            && image.SectorCount <= long.MaxValue / image.SectorSize
            && image.SectorCount * image.SectorSize % C.SectorBytes == 0;
    }

    private long Capacity => ValidImage()
        ? Math.Min(C.MaximumSectors, Current.Image!.SectorCount * Current.Image.SectorSize / C.SectorBytes) : 0;
}
