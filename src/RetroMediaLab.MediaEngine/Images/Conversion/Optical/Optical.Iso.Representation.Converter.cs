using RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Interfaces.Conversion;

namespace RetroMediaLab.MediaEngine.Images.Conversion.Optical;

/// <summary>Exports a single cooked data track while reporting structure that ISO cannot carry.</summary>
internal sealed class OpticalIsoRepresentationConverter : IMediaRepresentationConverter
{
    public string Id => "optical-cooked-track-to-iso";
    public IReadOnlySet<MediaRepresentationKind> SourceRepresentationKinds { get; } = new HashSet<MediaRepresentationKind> { MediaRepresentationKind.OpticalTracks };
    public IReadOnlySet<MediaRepresentationKind> TargetRepresentationKinds => SourceRepresentationKinds;
    public bool CanConvert(MediaImageDocument source, string targetFormatId, MediaRepresentationKind targetRepresentationKind) =>
        targetFormatId == OpticalImageFormatIds.Iso && targetRepresentationKind == MediaRepresentationKind.OpticalTracks &&
        source.Representation is OpticalMediaImageRepresentation { Tracks: [var track], LayerCount: null, FaceCount: null } &&
        track is { Mode: OpticalTrackMode.Mode1Data2048, StoredSectorSize: 2048, UserDataOffset: 0, UserDataLength: 2048, FirstSector: 0 };

    public Task<MediaRepresentationConversionResult> ConvertAsync(MediaImageDocument source, string targetFormatId, MediaRepresentationKind targetRepresentationKind,
        IReadOnlyDictionary<string, string> options, Action<MediaExplorationProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!CanConvert(source, targetFormatId, targetRepresentationKind))
            throw new NotSupportedException("ISO export requires a single compatible data track at LBA zero.");
        var track = ((OpticalMediaImageRepresentation)source.Representation).Tracks![0];
        var losses = new List<string>();
        if (track.PregapSectors != 0 || track.StoredPregapSectors != 0 || track.PostgapSectors != 0)
            losses.Add("Conversion.OpticalLoss.Gaps");
        if (track.HasSubchannels) losses.Add("Conversion.OpticalLoss.Subchannels");
        if (track.Flags.Count > 0 || track.CatalogNumber is not null || track.Isrc is not null || track.Indexes.Any(index => index.Number != 1 || index.RelativeSector != 0) || track.Metadata.Count > 0 || ((OpticalMediaImageRepresentation)source.Representation).CdTextPacks.Count != 0 || source.Metadata.ContainsKey(DiscJugglerCdiConstants.DiscCdTextMetadataKey))
            losses.Add("Conversion.OpticalLoss.Metadata");
        var output = new OpticalTrackDescriptor(1, 1, OpticalTrackMode.Mode1Data2048, 0, track.SectorCount,
            2048, 0, 2048, track.DataSource, track.SourceOffset, [new(1, 0)]);
        var document = new MediaImageDocument(source.Source, OpticalImageFormatIds.Iso, MediaKind.Optical,
            new OpticalMediaImageRepresentation(checked(track.SectorCount * 2048), [output]), [], [], source.Metadata);
        return Task.FromResult(new MediaRepresentationConversionResult(document, [], losses));
    }
}
