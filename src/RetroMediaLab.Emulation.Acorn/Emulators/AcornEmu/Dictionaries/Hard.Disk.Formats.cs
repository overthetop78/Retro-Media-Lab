using RetroMediaLab.Emulation.HardDisks;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;
using WinchesterModelConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterModelConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using RetroMediaLab.Emulation.Acorn.Common.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Dictionaries;

/// <summary>Format Winchester du BBC : géométrie explicite, paramètres DSC et préparation ADFS par le SDK.</summary>
internal static class HardDiskFormats
{
    internal static bool Supports(IEmulationDiskImage image)
    {
        if (image.FormatId == MediaConstants.WinchesterPhysicalFormatId)
            return image.Cylinders is >= Acb4000ParameterConstants.MinimumCylinders and <= Acb4000ParameterConstants.MaximumCylinders
                && image.Heads is >= Acb4000ParameterConstants.MinimumHeads and <= Acb4000ParameterConstants.MaximumHeads
                && image.SectorSize is 0 or Acb4000ParameterConstants.MinimumBlockSize or Acb4000ParameterConstants.MediumBlockSize or Acb4000ParameterConstants.MaximumBlockSize;
        return image.FormatId == StorageConstants.HardDiskFormat
            && image.Cylinders is >= Acb4000ParameterConstants.MinimumCylinders and <= Acb4000ParameterConstants.MaximumCylinders
            && image.Heads is >= Acb4000ParameterConstants.MinimumHeads and <= Acb4000ParameterConstants.MaximumHeads
            && image.SectorSize == Acb4000ParameterConstants.MinimumBlockSize
            && image.SectorsPerTrack is Acb4000FormatConstants.SmallBlockSequentialSectors or Acb4000FormatConstants.SmallBlockInterleavedSectors
            && All.Any(format => HardDiskImageValidation.IsSupportedCapacity(image.SectorCount * image.SectorSize, format));
    }

    internal static IReadOnlyList<HardDiskImageFormat> All { get; } = Array.AsReadOnly<HardDiskImageFormat>(
    [
        Create(WinchesterModelConstants.Model110, WinchesterModelConstants.Model110Name, new(WinchesterModelConstants.Cylinders110, WinchesterModelConstants.Heads110, Acb4000FormatConstants.SmallBlockInterleavedSectors, Acb4000ParameterConstants.MinimumBlockSize)),
        Create(WinchesterModelConstants.Model130, WinchesterModelConstants.Model130Name, new(WinchesterModelConstants.Cylinders130, WinchesterModelConstants.Heads130, Acb4000FormatConstants.SmallBlockInterleavedSectors, Acb4000ParameterConstants.MinimumBlockSize)),
        Create(WinchesterModelConstants.Custom, WinchesterModelConstants.CustomName, new(WinchesterModelConstants.Cylinders110, WinchesterModelConstants.Heads110, Acb4000FormatConstants.SmallBlockInterleavedSectors, Acb4000ParameterConstants.MinimumBlockSize), custom: true),
        Create(WinchesterModelConstants.PhysicalModel110, WinchesterModelConstants.Model110Name, new(WinchesterModelConstants.Cylinders110, WinchesterModelConstants.Heads110, Acb4000FormatConstants.SmallBlockInterleavedSectors, Acb4000ParameterConstants.MinimumBlockSize), physical: true),
        Create(WinchesterModelConstants.PhysicalModel130, WinchesterModelConstants.Model130Name, new(WinchesterModelConstants.Cylinders130, WinchesterModelConstants.Heads130, Acb4000FormatConstants.SmallBlockInterleavedSectors, Acb4000ParameterConstants.MinimumBlockSize), physical: true),
        Create(WinchesterModelConstants.PhysicalCustom, WinchesterModelConstants.CustomName, new(WinchesterModelConstants.Cylinders110, WinchesterModelConstants.Heads110, Acb4000FormatConstants.SmallBlockInterleavedSectors, Acb4000ParameterConstants.MinimumBlockSize), custom: true, physical: true)
    ]);

    private static HardDiskImageFormat Create(string id, string name, DiskImageGeometry geometry, bool custom = false, bool physical = false) =>
        new(id, physical ? MediaConstants.WinchesterPhysicalImageExtension : MediaConstants.WinchesterImageExtension,
            StorageConstants.ScsiDisplay, custom ? WinchesterModelConstants.MaximumBytes : geometry.Capacity, geometry.Capacity,
            [HardDiskPreparation.AcornAdfs, HardDiskPreparation.Blank])
        {
            MinimumBytes = custom ? geometry.SectorsPerTrack * geometry.SectorSize : geometry.Capacity,
            AllowedCapacitiesBytes = custom ? null : [geometry.Capacity],
            LogicalSectorSizes = new HashSet<int> { geometry.SectorSize },
            Geometry = new DiskChsGeometry(geometry.Heads, geometry.SectorsPerTrack),
            FixedGeometry = custom ? null : geometry,
            SupportsExplicitGeometry = true,
            SupportsFixedAllocation = true,
            InvariantDisplayName = name,
            Operations = DiskFormatOperations.Create | DiskFormatOperations.Read | DiskFormatOperations.Modify,
            ImageCreator = physical ? AcornDiskFunctions.CreatePhysicalWinchester : AcornDiskFunctions.CreateWinchester
        };
}
