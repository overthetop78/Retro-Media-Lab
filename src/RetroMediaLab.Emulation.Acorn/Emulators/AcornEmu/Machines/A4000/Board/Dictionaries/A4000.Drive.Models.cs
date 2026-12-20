using RetroMediaLab.Emulation.HardDisks;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Functions;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using A4000DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Constants.A4000DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Dictionaries;

internal static class A4000DriveModels
{
    internal static IReadOnlyList<FloppyDriveModelChoice> Floppies { get; } =
    [
        new(A4000DriveConstants.Model, string.Empty, BlankImageSize: A4000DriveConstants.Adfs800Bytes)
        {
            DiameterInches = A4000DriveConstants.DiameterInches, Tracks = A4000DriveConstants.Tracks, Sides = A4000DriveConstants.Sides, DoubleDensity = true,
            AcceptedExtensions = [CommonHost.MediaProcessing.FileExtensions[A4000DriveConstants.AdfExtensionKey],
                CommonHost.MediaProcessing.FileExtensions[A4000DriveConstants.AdlExtensionKey], CommonHost.MediaProcessing.FileExtensions[A4000DriveConstants.ImgExtensionKey]],
            CreationFormats =
            [
                new(A4000DriveConstants.Adfs800, CommonHost.MediaProcessing.FileExtensions[A4000DriveConstants.AdfExtensionKey], A4000DriveConstants.AdfsName, A4000DriveConstants.Adfs800Bytes)
                    { Tracks = A4000DriveConstants.Tracks, Sides = A4000DriveConstants.Sides, DoubleDensity = true },
                new(A4000DriveConstants.Adfs640, CommonHost.MediaProcessing.FileExtensions[A4000DriveConstants.AdlExtensionKey], A4000DriveConstants.AdfsName, A4000DriveConstants.Adfs640Bytes)
                    { Tracks = A4000DriveConstants.Tracks, Sides = A4000DriveConstants.Sides, DoubleDensity = true }
            ]
        }
    ];

    internal static IReadOnlyList<FloppyDriveModelChoice> IntegratedFloppies {get;} =
    [Floppies[0] with
    {
        Value=A4000DriveConstants.IntegratedModel,BlankImageSize=A4000DriveConstants.Adfs1600Bytes,
        CreationFormats=[new(A4000DriveConstants.Adfs1600,CommonHost.MediaProcessing.FileExtensions[A4000DriveConstants.AdfExtensionKey],"ADFS F",A4000DriveConstants.Adfs1600Bytes)
            {Tracks=A4000DriveConstants.Tracks,Sides=A4000DriveConstants.Sides,DoubleDensity=true},..Floppies[0].CreationFormats]
    }];
    internal static IReadOnlyList<HardDiskImageFormat> IdeDisks {get;} =
    [new("arm250-ide",".img",A4000DriveConstants.IdeInterface,RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors*512L,
        32L*1024*1024,[HardDiskPreparation.AcornAdfs,HardDiskPreparation.Blank])
        {Operations=DiskFormatOperations.Create|DiskFormatOperations.Read|DiskFormatOperations.Modify,InvariantDisplayName=A4000DriveConstants.IdeInterface}];
    internal static bool SupportsIntegratedFloppy(IEmulationDiskImage image)=>
        image.Cylinders is >0 and <=A4000DriveConstants.Tracks && image.Heads is >0 and <=A4000DriveConstants.Sides && image.SectorSize is >=A4000DriveConstants.MinimumSectorBytes and <=A4000DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize) && (long)image.SectorsPerTrack*image.SectorSize<=2*A4000DriveConstants.MaximumTrackBytes;
    internal static bool SupportsIde(IEmulationDiskImage image)=>image.SectorSize==512 && image.SectorCount>0
        && image.SectorCount<=RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants.MaximumSectors;

    private static readonly DiskImageGeometry DefaultGeometry = new(A4000DriveConstants.DefaultCylinders, A4000DriveConstants.DefaultHeads,
        A4000DriveConstants.DefaultSectorsPerTrack, A4000DriveConstants.Adfs640SectorBytes);

    internal static IReadOnlyList<HardDiskImageFormat> HardDisks { get; } =
    [
        new(A4000DriveConstants.St506Format, MediaConstants.WinchesterImageExtension, A4000DriveConstants.St506Interface,
            A4000DriveConstants.MaximumHardDiskBytes, DefaultGeometry.Capacity, [HardDiskPreparation.AcornAdfs, HardDiskPreparation.Blank])
        {
            MinimumBytes = A4000DriveConstants.Adfs640SectorBytes, LogicalSectorSizes = new HashSet<int> { A4000DriveConstants.Adfs640SectorBytes },
            Geometry = new(A4000DriveConstants.DefaultHeads, A4000DriveConstants.DefaultSectorsPerTrack), SupportsExplicitGeometry = true,
            SupportsFixedAllocation = true, InvariantDisplayName = A4000DriveConstants.St506Interface,
            Operations = DiskFormatOperations.Create | DiskFormatOperations.Read | DiskFormatOperations.Modify,
            ImageCreator = A4000MachineFunctions.CreateHardDisk
        }
    ];

    internal static bool SupportsFloppy(IEmulationDiskImage image) =>
        image.Cylinders is > 0 and <= A4000DriveConstants.Tracks && image.Heads is > 0 and <= A4000DriveConstants.Sides
        && image.SectorsPerTrack > 0 && image.SectorSize is >= A4000DriveConstants.MinimumSectorBytes and <= A4000DriveConstants.Adfs800SectorBytes
        && System.Numerics.BitOperations.IsPow2(image.SectorSize)
        && (long)image.SectorsPerTrack * image.SectorSize <= A4000DriveConstants.MaximumTrackBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;

    internal static bool SupportsHardDisk(IEmulationDiskImage image) => image.FormatId == MediaConstants.WinchesterFormatId
        && image.Cylinders is > 0 and <= A4000DriveConstants.MaximumCylinders && image.Heads is > 0 and <= A4000DriveConstants.MaximumHeads
        && image.SectorsPerTrack is > 0 and <= A4000DriveConstants.MaximumSectorsPerTrack && image.SectorSize == A4000DriveConstants.Adfs640SectorBytes
        && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;
}
