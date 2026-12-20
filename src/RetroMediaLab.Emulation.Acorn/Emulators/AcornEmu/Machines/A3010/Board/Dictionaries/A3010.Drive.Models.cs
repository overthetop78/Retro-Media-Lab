using RetroMediaLab.Emulation.HardDisks;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Functions;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using A3010DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Constants.A3010DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Dictionaries;

internal static class A3010DriveModels
{
    internal static IReadOnlyList<FloppyDriveModelChoice> Floppies { get; } =
    [
        new(A3010DriveConstants.Model, string.Empty, BlankImageSize: A3010DriveConstants.Adfs800Bytes)
        {
            DiameterInches = A3010DriveConstants.DiameterInches, Tracks = A3010DriveConstants.Tracks, Sides = A3010DriveConstants.Sides, DoubleDensity = true,
            AcceptedExtensions = [CommonHost.MediaProcessing.FileExtensions[A3010DriveConstants.AdfExtensionKey],
                CommonHost.MediaProcessing.FileExtensions[A3010DriveConstants.AdlExtensionKey], CommonHost.MediaProcessing.FileExtensions[A3010DriveConstants.ImgExtensionKey]],
            CreationFormats =
            [
                new(A3010DriveConstants.Adfs800, CommonHost.MediaProcessing.FileExtensions[A3010DriveConstants.AdfExtensionKey], A3010DriveConstants.AdfsName, A3010DriveConstants.Adfs800Bytes)
                    { Tracks = A3010DriveConstants.Tracks, Sides = A3010DriveConstants.Sides, DoubleDensity = true },
                new(A3010DriveConstants.Adfs640, CommonHost.MediaProcessing.FileExtensions[A3010DriveConstants.AdlExtensionKey], A3010DriveConstants.AdfsName, A3010DriveConstants.Adfs640Bytes)
                    { Tracks = A3010DriveConstants.Tracks, Sides = A3010DriveConstants.Sides, DoubleDensity = true }
            ]
        }
    ];

    internal static IReadOnlyList<FloppyDriveModelChoice> IntegratedFloppies {get;} =
    [Floppies[0] with
    {
        Value=A3010DriveConstants.IntegratedModel,BlankImageSize=A3010DriveConstants.Adfs1600Bytes,
        CreationFormats=[new(A3010DriveConstants.Adfs1600,CommonHost.MediaProcessing.FileExtensions[A3010DriveConstants.AdfExtensionKey],"ADFS F",A3010DriveConstants.Adfs1600Bytes)
            {Tracks=A3010DriveConstants.Tracks,Sides=A3010DriveConstants.Sides,DoubleDensity=true},..Floppies[0].CreationFormats]
    }];
    internal static IReadOnlyList<HardDiskImageFormat> IdeDisks {get;} =
    [new("arm250-ide",".img",A3010DriveConstants.IdeInterface,RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors*512L,
        32L*1024*1024,[HardDiskPreparation.AcornAdfs,HardDiskPreparation.Blank])
        {Operations=DiskFormatOperations.Create|DiskFormatOperations.Read|DiskFormatOperations.Modify,InvariantDisplayName=A3010DriveConstants.IdeInterface}];
    internal static bool SupportsIntegratedFloppy(IEmulationDiskImage image)=>
        image.Cylinders is >0 and <=A3010DriveConstants.Tracks && image.Heads is >0 and <=A3010DriveConstants.Sides && image.SectorSize is >=A3010DriveConstants.MinimumSectorBytes and <=A3010DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize) && (long)image.SectorsPerTrack*image.SectorSize<=2*A3010DriveConstants.MaximumTrackBytes;
    internal static bool SupportsIde(IEmulationDiskImage image)=>image.SectorSize==512 && image.SectorCount>0
        && image.SectorCount<=RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors;

    private static readonly DiskImageGeometry DefaultGeometry = new(A3010DriveConstants.DefaultCylinders, A3010DriveConstants.DefaultHeads,
        A3010DriveConstants.DefaultSectorsPerTrack, A3010DriveConstants.Adfs640SectorBytes);

    internal static IReadOnlyList<HardDiskImageFormat> HardDisks { get; } =
    [
        new(A3010DriveConstants.St506Format, MediaConstants.WinchesterImageExtension, A3010DriveConstants.St506Interface,
            A3010DriveConstants.MaximumHardDiskBytes, DefaultGeometry.Capacity, [HardDiskPreparation.AcornAdfs, HardDiskPreparation.Blank])
        {
            MinimumBytes = A3010DriveConstants.Adfs640SectorBytes, LogicalSectorSizes = new HashSet<int> { A3010DriveConstants.Adfs640SectorBytes },
            Geometry = new(A3010DriveConstants.DefaultHeads, A3010DriveConstants.DefaultSectorsPerTrack), SupportsExplicitGeometry = true,
            SupportsFixedAllocation = true, InvariantDisplayName = A3010DriveConstants.St506Interface,
            Operations = DiskFormatOperations.Create | DiskFormatOperations.Read | DiskFormatOperations.Modify,
            ImageCreator = A3010MachineFunctions.CreateHardDisk
        }
    ];

    internal static bool SupportsFloppy(IEmulationDiskImage image) =>
        image.Cylinders is > 0 and <= A3010DriveConstants.Tracks && image.Heads is > 0 and <= A3010DriveConstants.Sides
        && image.SectorsPerTrack > 0 && image.SectorSize is >= A3010DriveConstants.MinimumSectorBytes and <= A3010DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize)
        && (long)image.SectorsPerTrack * image.SectorSize <= A3010DriveConstants.MaximumTrackBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;

    internal static bool SupportsHardDisk(IEmulationDiskImage image) => image.FormatId == MediaConstants.WinchesterFormatId
        && image.Cylinders is > 0 and <= A3010DriveConstants.MaximumCylinders && image.Heads is > 0 and <= A3010DriveConstants.MaximumHeads
        && image.SectorsPerTrack is > 0 and <= A3010DriveConstants.MaximumSectorsPerTrack && image.SectorSize == A3010DriveConstants.Adfs640SectorBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;
}
