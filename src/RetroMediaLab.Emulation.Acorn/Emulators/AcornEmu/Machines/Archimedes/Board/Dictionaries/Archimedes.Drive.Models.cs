using RetroMediaLab.Emulation.HardDisks;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Functions;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using ArchimedesDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants.ArchimedesDriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Dictionaries;

internal static class ArchimedesDriveModels
{
    internal static IReadOnlyList<FloppyDriveModelChoice> Floppies { get; } =
    [
        new(ArchimedesDriveConstants.Model, string.Empty, BlankImageSize: ArchimedesDriveConstants.Adfs800Bytes)
        {
            DiameterInches = ArchimedesDriveConstants.DiameterInches, Tracks = ArchimedesDriveConstants.Tracks, Sides = ArchimedesDriveConstants.Sides, DoubleDensity = true,
            AcceptedExtensions = [CommonHost.MediaProcessing.FileExtensions[ArchimedesDriveConstants.AdfExtensionKey],
                CommonHost.MediaProcessing.FileExtensions[ArchimedesDriveConstants.AdlExtensionKey], CommonHost.MediaProcessing.FileExtensions[ArchimedesDriveConstants.ImgExtensionKey]],
            CreationFormats =
            [
                new(ArchimedesDriveConstants.Adfs800, CommonHost.MediaProcessing.FileExtensions[ArchimedesDriveConstants.AdfExtensionKey], ArchimedesDriveConstants.AdfsName, ArchimedesDriveConstants.Adfs800Bytes)
                    { Tracks = ArchimedesDriveConstants.Tracks, Sides = ArchimedesDriveConstants.Sides, DoubleDensity = true },
                new(ArchimedesDriveConstants.Adfs640, CommonHost.MediaProcessing.FileExtensions[ArchimedesDriveConstants.AdlExtensionKey], ArchimedesDriveConstants.AdfsName, ArchimedesDriveConstants.Adfs640Bytes)
                    { Tracks = ArchimedesDriveConstants.Tracks, Sides = ArchimedesDriveConstants.Sides, DoubleDensity = true }
            ]
        }
    ];

    internal static IReadOnlyList<FloppyDriveModelChoice> IntegratedFloppies {get;} =
    [Floppies[0] with
    {
        Value=ArchimedesDriveConstants.IntegratedModel,BlankImageSize=ArchimedesDriveConstants.Adfs1600Bytes,
        CreationFormats=[new(ArchimedesDriveConstants.Adfs1600,CommonHost.MediaProcessing.FileExtensions[ArchimedesDriveConstants.AdfExtensionKey],"ADFS F",ArchimedesDriveConstants.Adfs1600Bytes)
            {Tracks=ArchimedesDriveConstants.Tracks,Sides=ArchimedesDriveConstants.Sides,DoubleDensity=true},..Floppies[0].CreationFormats]
    }];
    internal static IReadOnlyList<HardDiskImageFormat> IdeDisks {get;} =
    [new("arm250-ide",".img",ArchimedesDriveConstants.IdeInterface,RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors*512L,
        32L*1024*1024,[HardDiskPreparation.AcornAdfs,HardDiskPreparation.Blank])
        {Operations=DiskFormatOperations.Create|DiskFormatOperations.Read|DiskFormatOperations.Modify,InvariantDisplayName=ArchimedesDriveConstants.IdeInterface}];
    internal static bool SupportsIntegratedFloppy(IEmulationDiskImage image)=>
        image.Cylinders is >0 and <=ArchimedesDriveConstants.Tracks && image.Heads is >0 and <=ArchimedesDriveConstants.Sides && image.SectorSize is >=ArchimedesDriveConstants.MinimumSectorBytes and <=ArchimedesDriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize) && (long)image.SectorsPerTrack*image.SectorSize<=2*ArchimedesDriveConstants.MaximumTrackBytes;
    internal static bool SupportsIde(IEmulationDiskImage image)=>image.SectorSize==512 && image.SectorCount>0
        && image.SectorCount<=RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors;

    private static readonly DiskImageGeometry DefaultGeometry = new(ArchimedesDriveConstants.DefaultCylinders, ArchimedesDriveConstants.DefaultHeads,
        ArchimedesDriveConstants.DefaultSectorsPerTrack, ArchimedesDriveConstants.Adfs640SectorBytes);

    internal static IReadOnlyList<HardDiskImageFormat> HardDisks { get; } =
    [
        new(ArchimedesDriveConstants.St506Format, MediaConstants.WinchesterImageExtension, ArchimedesDriveConstants.St506Interface,
            ArchimedesDriveConstants.MaximumHardDiskBytes, DefaultGeometry.Capacity, [HardDiskPreparation.AcornAdfs, HardDiskPreparation.Blank])
        {
            MinimumBytes = ArchimedesDriveConstants.Adfs640SectorBytes, LogicalSectorSizes = new HashSet<int> { ArchimedesDriveConstants.Adfs640SectorBytes },
            Geometry = new(ArchimedesDriveConstants.DefaultHeads, ArchimedesDriveConstants.DefaultSectorsPerTrack), SupportsExplicitGeometry = true,
            SupportsFixedAllocation = true, InvariantDisplayName = ArchimedesDriveConstants.St506Interface,
            Operations = DiskFormatOperations.Create | DiskFormatOperations.Read | DiskFormatOperations.Modify,
            ImageCreator = ArchimedesMachineFunctions.CreateHardDisk
        }
    ];

    internal static bool SupportsFloppy(IEmulationDiskImage image) =>
        image.Cylinders is > 0 and <= ArchimedesDriveConstants.Tracks && image.Heads is > 0 and <= ArchimedesDriveConstants.Sides
        && image.SectorsPerTrack > 0 && image.SectorSize is >= ArchimedesDriveConstants.MinimumSectorBytes and <= ArchimedesDriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize)
        && (long)image.SectorsPerTrack * image.SectorSize <= ArchimedesDriveConstants.MaximumTrackBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;

    internal static bool SupportsHardDisk(IEmulationDiskImage image) => image.FormatId == MediaConstants.WinchesterFormatId
        && image.Cylinders is > 0 and <= ArchimedesDriveConstants.MaximumCylinders && image.Heads is > 0 and <= ArchimedesDriveConstants.MaximumHeads
        && image.SectorsPerTrack is > 0 and <= ArchimedesDriveConstants.MaximumSectorsPerTrack && image.SectorSize == ArchimedesDriveConstants.Adfs640SectorBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;
}
