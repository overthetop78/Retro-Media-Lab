using RetroMediaLab.Emulation.HardDisks;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Functions;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using A3020DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Constants.A3020DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Dictionaries;

internal static class A3020DriveModels
{
    internal static IReadOnlyList<FloppyDriveModelChoice> Floppies { get; } =
    [
        new(A3020DriveConstants.Model, string.Empty, BlankImageSize: A3020DriveConstants.Adfs800Bytes)
        {
            DiameterInches = A3020DriveConstants.DiameterInches, Tracks = A3020DriveConstants.Tracks, Sides = A3020DriveConstants.Sides, DoubleDensity = true,
            AcceptedExtensions = [CommonHost.MediaProcessing.FileExtensions[A3020DriveConstants.AdfExtensionKey],
                CommonHost.MediaProcessing.FileExtensions[A3020DriveConstants.AdlExtensionKey], CommonHost.MediaProcessing.FileExtensions[A3020DriveConstants.ImgExtensionKey]],
            CreationFormats =
            [
                new(A3020DriveConstants.Adfs800, CommonHost.MediaProcessing.FileExtensions[A3020DriveConstants.AdfExtensionKey], A3020DriveConstants.AdfsName, A3020DriveConstants.Adfs800Bytes)
                    { Tracks = A3020DriveConstants.Tracks, Sides = A3020DriveConstants.Sides, DoubleDensity = true },
                new(A3020DriveConstants.Adfs640, CommonHost.MediaProcessing.FileExtensions[A3020DriveConstants.AdlExtensionKey], A3020DriveConstants.AdfsName, A3020DriveConstants.Adfs640Bytes)
                    { Tracks = A3020DriveConstants.Tracks, Sides = A3020DriveConstants.Sides, DoubleDensity = true }
            ]
        }
    ];

    internal static IReadOnlyList<FloppyDriveModelChoice> IntegratedFloppies {get;} =
    [Floppies[0] with
    {
        Value=A3020DriveConstants.IntegratedModel,BlankImageSize=A3020DriveConstants.Adfs1600Bytes,
        CreationFormats=[new(A3020DriveConstants.Adfs1600,CommonHost.MediaProcessing.FileExtensions[A3020DriveConstants.AdfExtensionKey],"ADFS F",A3020DriveConstants.Adfs1600Bytes)
            {Tracks=A3020DriveConstants.Tracks,Sides=A3020DriveConstants.Sides,DoubleDensity=true},..Floppies[0].CreationFormats]
    }];
    internal static IReadOnlyList<HardDiskImageFormat> IdeDisks {get;} =
    [new("arm250-ide",".img",A3020DriveConstants.IdeInterface,RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors*512L,
        32L*1024*1024,[HardDiskPreparation.AcornAdfs,HardDiskPreparation.Blank])
        {Operations=DiskFormatOperations.Create|DiskFormatOperations.Read|DiskFormatOperations.Modify,InvariantDisplayName=A3020DriveConstants.IdeInterface}];
    internal static bool SupportsIntegratedFloppy(IEmulationDiskImage image)=>
        image.Cylinders is >0 and <=A3020DriveConstants.Tracks && image.Heads is >0 and <=A3020DriveConstants.Sides && image.SectorSize is >=A3020DriveConstants.MinimumSectorBytes and <=A3020DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize) && (long)image.SectorsPerTrack*image.SectorSize<=2*A3020DriveConstants.MaximumTrackBytes;
    internal static bool SupportsIde(IEmulationDiskImage image)=>image.SectorSize==512 && image.SectorCount>0
        && image.SectorCount<=RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors;

    private static readonly DiskImageGeometry DefaultGeometry = new(A3020DriveConstants.DefaultCylinders, A3020DriveConstants.DefaultHeads,
        A3020DriveConstants.DefaultSectorsPerTrack, A3020DriveConstants.Adfs640SectorBytes);

    internal static IReadOnlyList<HardDiskImageFormat> HardDisks { get; } =
    [
        new(A3020DriveConstants.St506Format, MediaConstants.WinchesterImageExtension, A3020DriveConstants.St506Interface,
            A3020DriveConstants.MaximumHardDiskBytes, DefaultGeometry.Capacity, [HardDiskPreparation.AcornAdfs, HardDiskPreparation.Blank])
        {
            MinimumBytes = A3020DriveConstants.Adfs640SectorBytes, LogicalSectorSizes = new HashSet<int> { A3020DriveConstants.Adfs640SectorBytes },
            Geometry = new(A3020DriveConstants.DefaultHeads, A3020DriveConstants.DefaultSectorsPerTrack), SupportsExplicitGeometry = true,
            SupportsFixedAllocation = true, InvariantDisplayName = A3020DriveConstants.St506Interface,
            Operations = DiskFormatOperations.Create | DiskFormatOperations.Read | DiskFormatOperations.Modify,
            ImageCreator = A3020MachineFunctions.CreateHardDisk
        }
    ];

    internal static bool SupportsFloppy(IEmulationDiskImage image) =>
        image.Cylinders is > 0 and <= A3020DriveConstants.Tracks && image.Heads is > 0 and <= A3020DriveConstants.Sides
        && image.SectorsPerTrack > 0 && image.SectorSize is >= A3020DriveConstants.MinimumSectorBytes and <= A3020DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize)
        && (long)image.SectorsPerTrack * image.SectorSize <= A3020DriveConstants.MaximumTrackBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;

    internal static bool SupportsHardDisk(IEmulationDiskImage image) => image.FormatId == MediaConstants.WinchesterFormatId
        && image.Cylinders is > 0 and <= A3020DriveConstants.MaximumCylinders && image.Heads is > 0 and <= A3020DriveConstants.MaximumHeads
        && image.SectorsPerTrack is > 0 and <= A3020DriveConstants.MaximumSectorsPerTrack && image.SectorSize == A3020DriveConstants.Adfs640SectorBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;
}
