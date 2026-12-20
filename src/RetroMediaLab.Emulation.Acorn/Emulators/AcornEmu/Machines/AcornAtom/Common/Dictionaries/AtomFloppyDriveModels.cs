using AtomDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Constants.AtomDriveConstants;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common.Dictionaries;

/// <summary>Lecteur simple face de 40 pistes du Disc Pack et format Atom DOS.</summary>
internal static class AtomFloppyDriveModels
{
    private static string Extension => CommonHost.MediaProcessing.FileExtensions[AtomDriveConstants.ExtensionKey];

    internal static IReadOnlyList<FloppyDriveModelChoice> All { get; } =
    [
        new(StorageConstants.Single40, string.Empty, BlankImageSize: AtomDriveConstants.Capacity)
        {
            DiameterInches = AtomDriveConstants.DiameterInches,
            Tracks = AtomDriveConstants.Tracks,
            Sides = AtomDriveConstants.Sides,
            DoubleDensity = false,
            AcceptedExtensions = [Extension],
            CreationFormats = [new(AtomDriveConstants.FormatId, Extension, AtomDriveConstants.FormatName, AtomDriveConstants.Capacity) { Tracks = AtomDriveConstants.Tracks, Sides = AtomDriveConstants.Sides }],
            BlankFormats = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [Extension] = AtomDriveConstants.FormatId }
        }
    ];
}
