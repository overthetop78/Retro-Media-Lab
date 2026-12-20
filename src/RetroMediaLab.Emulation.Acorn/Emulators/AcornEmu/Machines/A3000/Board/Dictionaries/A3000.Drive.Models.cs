using RetroMediaLab.Emulation.HardDisks;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Functions;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using A3000DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants.A3000DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Dictionaries;

internal static class A3000DriveModels
{
    internal static IReadOnlyList<FloppyDriveModelChoice> Floppies { get; } =
    [
        new(A3000DriveConstants.Model, string.Empty, BlankImageSize: A3000DriveConstants.Adfs800Bytes)
        {
            DiameterInches = A3000DriveConstants.DiameterInches, Tracks = A3000DriveConstants.Tracks, Sides = A3000DriveConstants.Sides, DoubleDensity = true,
            AcceptedExtensions = [CommonHost.MediaProcessing.FileExtensions[A3000DriveConstants.AdfExtensionKey],
                CommonHost.MediaProcessing.FileExtensions[A3000DriveConstants.AdlExtensionKey], CommonHost.MediaProcessing.FileExtensions[A3000DriveConstants.ImgExtensionKey]],
            CreationFormats =
            [
                new(A3000DriveConstants.Adfs800, CommonHost.MediaProcessing.FileExtensions[A3000DriveConstants.AdfExtensionKey], A3000DriveConstants.AdfsName, A3000DriveConstants.Adfs800Bytes)
                    { Tracks = A3000DriveConstants.Tracks, Sides = A3000DriveConstants.Sides, DoubleDensity = true },
                new(A3000DriveConstants.Adfs640, CommonHost.MediaProcessing.FileExtensions[A3000DriveConstants.AdlExtensionKey], A3000DriveConstants.AdfsName, A3000DriveConstants.Adfs640Bytes)
                    { Tracks = A3000DriveConstants.Tracks, Sides = A3000DriveConstants.Sides, DoubleDensity = true }
            ]
        }
    ];

    internal static IReadOnlyList<FloppyDriveModelChoice> IntegratedFloppies {get;} =
    [Floppies[0] with
    {
        Value=A3000DriveConstants.IntegratedModel,BlankImageSize=A3000DriveConstants.Adfs1600Bytes,
        CreationFormats=[new(A3000DriveConstants.Adfs1600,CommonHost.MediaProcessing.FileExtensions[A3000DriveConstants.AdfExtensionKey],"ADFS F",A3000DriveConstants.Adfs1600Bytes)
            {Tracks=A3000DriveConstants.Tracks,Sides=A3000DriveConstants.Sides,DoubleDensity=true},..Floppies[0].CreationFormats]
    }];
    internal static IReadOnlyList<HardDiskImageFormat> IdeDisks {get;} =
    [new("arm250-ide",".img",A3000DriveConstants.IdeInterface,RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors*512L,
        32L*1024*1024,[HardDiskPreparation.AcornAdfs,HardDiskPreparation.Blank])
        {Operations=DiskFormatOperations.Create|DiskFormatOperations.Read|DiskFormatOperations.Modify,InvariantDisplayName=A3000DriveConstants.IdeInterface}];
    internal static bool SupportsIntegratedFloppy(IEmulationDiskImage image)=>
        image.Cylinders is >0 and <=A3000DriveConstants.Tracks && image.Heads is >0 and <=A3000DriveConstants.Sides && image.SectorSize is >=A3000DriveConstants.MinimumSectorBytes and <=A3000DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize) && (long)image.SectorsPerTrack*image.SectorSize<=2*A3000DriveConstants.MaximumTrackBytes;
    internal static bool SupportsIde(IEmulationDiskImage image)=>image.SectorSize==512 && image.SectorCount>0
        && image.SectorCount<=RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors;

    private static readonly DiskImageGeometry DefaultGeometry = new(A3000DriveConstants.DefaultCylinders, A3000DriveConstants.DefaultHeads,
        A3000DriveConstants.DefaultSectorsPerTrack, A3000DriveConstants.Adfs640SectorBytes);

    internal static IReadOnlyList<HardDiskImageFormat> HardDisks { get; } =
    [
        new(A3000DriveConstants.St506Format, MediaConstants.WinchesterImageExtension, A3000DriveConstants.St506Interface,
            A3000DriveConstants.MaximumHardDiskBytes, DefaultGeometry.Capacity, [HardDiskPreparation.AcornAdfs, HardDiskPreparation.Blank])
        {
            MinimumBytes = A3000DriveConstants.Adfs640SectorBytes, LogicalSectorSizes = new HashSet<int> { A3000DriveConstants.Adfs640SectorBytes },
            Geometry = new(A3000DriveConstants.DefaultHeads, A3000DriveConstants.DefaultSectorsPerTrack), SupportsExplicitGeometry = true,
            SupportsFixedAllocation = true, InvariantDisplayName = A3000DriveConstants.St506Interface,
            Operations = DiskFormatOperations.Create | DiskFormatOperations.Read | DiskFormatOperations.Modify,
            ImageCreator = A3000MachineFunctions.CreateHardDisk
        }
    ];

    internal static bool SupportsFloppy(IEmulationDiskImage image) =>
        image.Cylinders is > 0 and <= A3000DriveConstants.Tracks && image.Heads is > 0 and <= A3000DriveConstants.Sides
        && image.SectorsPerTrack > 0 && image.SectorSize is >= A3000DriveConstants.MinimumSectorBytes and <= A3000DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize)
        && (long)image.SectorsPerTrack * image.SectorSize <= A3000DriveConstants.MaximumTrackBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;

    internal static bool SupportsHardDisk(IEmulationDiskImage image) => image.FormatId == MediaConstants.WinchesterFormatId
        && image.Cylinders is > 0 and <= A3000DriveConstants.MaximumCylinders && image.Heads is > 0 and <= A3000DriveConstants.MaximumHeads
        && image.SectorsPerTrack is > 0 and <= A3000DriveConstants.MaximumSectorsPerTrack && image.SectorSize == A3000DriveConstants.Adfs640SectorBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;
}
