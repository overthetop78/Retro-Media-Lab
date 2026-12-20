using Master = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
using System.Collections.ObjectModel;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using CommonHost = RetroMediaLab.Emulation.Acorn.Common.Functions.CoreHostFunctions;
using FloppyDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.FloppyDriveConstants;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Dictionaries;

/// <summary>Lecteurs BBC et formats autorisés par le matériel ; les fichiers restent créés par MediaEngine.</summary>
internal static class FloppyDriveModels
{
    private sealed record Profile(string Id, int Tracks, int Sides, bool DoubleDensity, decimal Diameter = FloppyDriveConstants.DiameterInches);
    private static readonly IReadOnlyList<Profile> Profiles = Array.AsReadOnly<Profile>(
    [
        new(StorageConstants.Double80, FloppyDriveConstants.EightyTracks, 2, false), new(StorageConstants.Single80, FloppyDriveConstants.EightyTracks, 1, false),
        new(StorageConstants.Double40, FloppyDriveConstants.FortyTracks, 2, false), new(StorageConstants.Single40, FloppyDriveConstants.FortyTracks, 1, false),
        new(StorageConstants.Double80Dd, FloppyDriveConstants.EightyTracks, 2, true), new(StorageConstants.Single80Dd, FloppyDriveConstants.EightyTracks, 1, true),
        new(StorageConstants.Double40Dd, FloppyDriveConstants.FortyTracks, 2, true), new(StorageConstants.Single40Dd, FloppyDriveConstants.FortyTracks, 1, true),
        new(StorageConstants.CompactDriveModel, FloppyDriveConstants.EightyTracks, 2, true, Master.CompactDriveDiameter)
    ]);

    private static readonly IReadOnlyList<FloppyCreationFormatChoice> Formats = Array.AsReadOnly<FloppyCreationFormatChoice>(
    [
        Format(FloppyDriveConstants.DfsSingle40, "Ssd", FloppyDriveConstants.DfsName, FloppyDriveConstants.FortyTracks, 1, false),
        Format(FloppyDriveConstants.DfsSingle80, "Ssd", FloppyDriveConstants.DfsName, FloppyDriveConstants.EightyTracks, 1, false),
        Format(FloppyDriveConstants.DfsDouble40, "Dsd", FloppyDriveConstants.DfsName, FloppyDriveConstants.FortyTracks, 2, false),
        Format(FloppyDriveConstants.DfsDouble80, "Dsd", FloppyDriveConstants.DfsName, FloppyDriveConstants.EightyTracks, 2, false),
        Format(FloppyDriveConstants.Adfs160, "Ads", FloppyDriveConstants.AdfsName, FloppyDriveConstants.FortyTracks, 1, true),
        Format(FloppyDriveConstants.Adfs320, "Adm", FloppyDriveConstants.AdfsName, FloppyDriveConstants.EightyTracks, 1, true),
        Format(FloppyDriveConstants.Adfs640, "Adl", FloppyDriveConstants.AdfsName, FloppyDriveConstants.EightyTracks, 2, true),
        new(FloppyDriveConstants.DosPlus800, CommonHost.MediaProcessing.FileExtensions["Img"], "DOS Plus",
            (long)FloppyDriveConstants.EightyTracks * 2 * FloppyDriveConstants.AdfsLargeSectors * FloppyDriveConstants.AdfsLargeSectorSize)
        { Tracks = FloppyDriveConstants.EightyTracks, Sides = 2, DoubleDensity = true }
    ]);

    internal static IReadOnlyList<FloppyDriveModelChoice> All { get; } = Array.AsReadOnly(Profiles.Select(Describe).ToArray());
    internal static IReadOnlyList<FloppyDriveModelChoice> Available(bool doubleDensity, bool compact = false) =>
        Array.AsReadOnly(All.Where(model => (model.DiameterInches == Master.CompactDriveDiameter) == compact && (doubleDensity || !model.DoubleDensity)).ToArray());

    private static FloppyCreationFormatChoice Format(string id, string extension, string name, int tracks, int sides, bool doubleDensity) =>
        new(id, CommonHost.MediaProcessing.FileExtensions[extension], name, Capacity(tracks, sides, doubleDensity))
        { Tracks = tracks, Sides = sides, DoubleDensity = doubleDensity };

    private static long Capacity(int tracks, int sides, bool doubleDensity) =>
        (long)tracks * sides * FloppyDriveConstants.SectorSize * (doubleDensity ? FloppyDriveConstants.DoubleDensitySectors : FloppyDriveConstants.SingleDensitySectors);

    private static FloppyDriveModelChoice Describe(Profile profile)
    {
        var formats = Formats.Where(format => format.Tracks <= profile.Tracks && format.Sides <= profile.Sides && (!format.DoubleDensity || profile.DoubleDensity)).ToArray();
        var extensions = formats.Select(format => format.Extension).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        extensions.Add(CommonHost.MediaProcessing.FileExtensions["Scp"]);
        extensions.Add(CommonHost.MediaProcessing.FileExtensions["Hfe"]);
        extensions.Add(CommonHost.MediaProcessing.FileExtensions["HxcStream"]);
        extensions.Add(CommonHost.MediaProcessing.FileExtensions["Jfd"]);
        if (formats.Any(format => format.FormatId == FloppyDriveConstants.Adfs640)) extensions.Add(CommonHost.MediaProcessing.FileExtensions["AcornAdfs640"]);
        if (profile.DoubleDensity) { extensions.Add(CommonHost.MediaProcessing.FileExtensions["Adf"]); extensions.Add(CommonHost.MediaProcessing.FileExtensions["Img"]); extensions.Add(CommonHost.MediaProcessing.FileExtensions["AcornDosPlus800"]); }
        return new(profile.Id, string.Empty, BlankImageSize: Capacity(profile.Tracks, profile.Sides, profile.DoubleDensity))
        {
            DiameterInches = profile.Diameter, Tracks = profile.Tracks, Sides = profile.Sides, DoubleDensity = profile.DoubleDensity,
            CreationFormats = Array.AsReadOnly(formats), AcceptedExtensions = extensions.AsReadOnly(),
            BlankFormats = new ReadOnlyDictionary<string, string>(formats.GroupBy(format => format.Extension).ToDictionary(group => group.Key, group => group.Last().FormatId))
        };
    }

    internal static bool Supports(string modelId, IEmulationDiskImage image)
    {
        var profile = Profiles.SingleOrDefault(profile => profile.Id == modelId);
        return profile is not null && (image.SectorSize == 0 && image.SectorCount == 0 && image.SectorsPerTrack == 0
            || image.SectorSize == FloppyDriveConstants.SectorSize && image.SectorsPerTrack == FloppyDriveConstants.SingleDensitySectors
            || profile.DoubleDensity && (image.SectorSize == FloppyDriveConstants.SectorSize && image.SectorsPerTrack == FloppyDriveConstants.DoubleDensitySectors
                || image.SectorSize == FloppyDriveConstants.DosSectorSize && image.SectorsPerTrack == FloppyDriveConstants.DosSectors
                || image.SectorSize == FloppyDriveConstants.AdfsLargeSectorSize && image.SectorsPerTrack == FloppyDriveConstants.AdfsLargeSectors))
            && image.Cylinders > 0 && image.Cylinders <= profile.Tracks && image.Heads > 0 && image.Heads <= profile.Sides
            && image.SectorCount == image.Cylinders * image.Heads * image.SectorsPerTrack;
    }
}
