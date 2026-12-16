using System.IO;
using System.Collections.Frozen;
using System.Globalization;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Reading.Recognition;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using RetroMediaLab.MediaEngine.Interfaces.Reading;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

public sealed class DiscJugglerCdiReader : IMediaImageReader
{
    private static readonly IReadOnlySet<string> SupportedFormatIds =
        new[] { OpticalImageFormatIds.DiscJugglerCdi }
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<MediaKind> SupportedMediaKinds =
        new[] { MediaKind.Optical }.ToFrozenSet();

    private static readonly IReadOnlySet<MediaRepresentationKind>
        SupportedRepresentationKinds =
            new[] { MediaRepresentationKind.OpticalTracks }
                .ToFrozenSet();

    private readonly DiscJugglerCdiDescriptorReader _reader = new();

    IReadOnlySet<string> IMediaImageReader.FormatIds =>
        SupportedFormatIds;

    IReadOnlySet<string> IMediaImageReader.Extensions =>
        DiscJugglerCdiFormat.Extensions;

    IReadOnlyList<ReadOnlyMemory<byte>> IMediaImageReader.Signatures =>
        [];

    IReadOnlySet<string> IMediaImageReader.AssociatedFileExtensions =>
        Array.Empty<string>().ToFrozenSet();

    IReadOnlySet<MediaKind> IMediaImageReader.MediaKinds =>
        SupportedMediaKinds;

    IReadOnlySet<MediaRepresentationKind>
        IMediaImageReader.RepresentationKinds =>
            SupportedRepresentationKinds;

    bool IMediaImageReader.SupportsFormatId(string formatId) =>
        SupportedFormatIds.Contains(formatId);

    ValueTask<bool> IMediaImageReader.CanReadAsync(
        MediaRecognitionContext context,
        CancellationToken cancellationToken)
    {
        if (context.RequestedFormatId is not null &&
            !SupportedFormatIds.Contains(context.RequestedFormatId))
        {
            return ValueTask.FromResult(false);
        }

        if (!DiscJugglerCdiFormat.Extensions.Contains(context.Extension))
            return ValueTask.FromResult(false);

        try
        {
            var descriptor = _reader.Read(
                context.Source.PrimaryPath,
                cancellationToken);
            foreach (var track in descriptor.Tracks)
                ResolveMode(track.Mode, track.SectorSize == 2448 ? 2352 : track.SectorSize);

            return ValueTask.FromResult(true);
        }
        catch (Exception exception) when (
            exception is IOException
                or InvalidDataException
                or NotSupportedException
                or UnauthorizedAccessException
                or OverflowException)
        {
            return ValueTask.FromResult(false);
        }
    }

    Task<MediaImageDocument> IMediaImageReader.ReadAsync(
        MediaRecognitionContext context,
        CancellationToken cancellationToken)
    {
        var descriptor = _reader.Read(
            context.Source.PrimaryPath,
            cancellationToken);

        var source = new FileRandomAccessData(
            context.Source.PrimaryPath);

        var tracks = new List<OpticalTrackDescriptor>(
            descriptor.Tracks.Count);

        foreach (var track in descriptor.Tracks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int subchannelSize = track.SectorSize switch { 2448 => 96, 2368 => 16, _ => 0 };
            bool hasSubchannels = subchannelSize != 0;

            int payloadSize = hasSubchannels
                ? 2352
                : track.SectorSize;

            var mode = ResolveMode(track.Mode, payloadSize);

            var (userOffset, userLength) =
                ResolveUserWindow(mode);

            long firstSector = checked(
                track.StartFrame + track.Pregap -
                DiscJugglerCdiConstants.LeadInSectors);

            if (firstSector < 0)
                throw new InvalidDataException("Invalid CDI LBA.");

            long sourceOffset = checked(
                track.DataOffset +
                track.Pregap * track.SectorSize);

            long postgap = checked(
                track.TotalLength -
                track.Pregap -
                track.Length);
            var trackMetadata = new Dictionary<string, string>();
            if (postgap > 0)
                trackMetadata["cdiStoredPostgapOffset"] = checked(sourceOffset + track.Length * track.SectorSize).ToString(CultureInfo.InvariantCulture);
            if (track.CdTextCount > 0)
            {
                trackMetadata[DiscJugglerCdiConstants.TrackCdTextCountMetadataKey] = track.CdTextCount.ToString(CultureInfo.InvariantCulture);
                trackMetadata[DiscJugglerCdiConstants.TrackCdTextMetadataKey] = Convert.ToBase64String(track.CdText);
            }

            tracks.Add(new OpticalTrackDescriptor(
                track.SessionNumber,
                track.TrackNumber,
                mode,
                firstSector,
                track.Length,
                track.SectorSize,
                userOffset,
                userLength,
                source,
                sourceOffset,
                CreateIndexes(track.IndexLengths),
                pregapSectors: 0, // INDEX 00 is already stored, not an additional synthetic gap.
                postgapSectors: postgap,
                storedPregapSectors: track.Pregap,
                storedPregapSourceOffset: track.Pregap > 0
                    ? track.DataOffset
                    : null,
                flags: CreateFlags(track.Control),
                catalogNumber: descriptor.CatalogNumber,
                isrc: track.Isrc,
                subchannelSource: hasSubchannels
                    ? source
                    : null,
                subchannelSourceOffset: hasSubchannels
                    ? checked(sourceOffset + payloadSize)
                    : 0,
                subchannelBytesPerSector: hasSubchannels
                    ? subchannelSize
                    : 0,
                subchannelStride: hasSubchannels
                    ? track.SectorSize
                    : 0,
                pregapSubchannels: hasSubchannels && track.Pregap > 0
                    ? new OpticalSubchannelStorage(source, checked(track.DataOffset + payloadSize),
                        track.Pregap, subchannelSize, track.SectorSize)
                    : null)
            {
                Metadata = trackMetadata
            });
        }

        bool cdTextRecognized = DiscJugglerCdiCdText.TryReadDiscPacks(
            descriptor.CdText, out IReadOnlyList<OpticalCdTextPack> cdTextPacks);
        var representation = new OpticalMediaImageRepresentation(
            tracks.Sum(track =>
                checked(track.SectorCount * track.UserDataLength)),
            tracks,
            associatedFiles: [context.Source.PrimaryPath], cdTextPacks: cdTextPacks);

        var metadata = new Dictionary<string, string>(
            StringComparer.Ordinal)
        {
            ["version"] = $"0x{descriptor.Version:X8}",
            ["sessionCount"] = descriptor.SessionCount
                .ToString(CultureInfo.InvariantCulture),
            ["trackCount"] = tracks.Count
                .ToString(CultureInfo.InvariantCulture)
        };

        if (descriptor.MediumType is { } mediumType)
        {
            metadata["mediumType"] = $"0x{mediumType:X4}";
            if (mediumType == 0x0098)
                metadata["mediaProfile"] = "CD";
            else if (mediumType == 0x0038)
                metadata["mediaProfile"] = "DVD";
        }
        if (!cdTextRecognized && descriptor.CdText.Length > 0)
            metadata[DiscJugglerCdiConstants.DiscCdTextMetadataKey] = Convert.ToBase64String(descriptor.CdText);

        var document = new MediaImageDocument(
            context.Source,
            OpticalImageFormatIds.DiscJugglerCdi,
            MediaKind.Optical,
            representation,
            [],
            [],
            metadata);

        return Task.FromResult(document);
    }

    private static OpticalTrackMode ResolveMode(
        uint mode,
        int sectorSize) =>
        (mode, sectorSize) switch
        {
            (0, 2352) => OpticalTrackMode.Audio,
            (1, 2048) => OpticalTrackMode.Mode1Data2048,
            (1, 2352) => OpticalTrackMode.Mode1Raw2352,
            (2, 2336) => OpticalTrackMode.Mode2Data2336,
            (2, 2352) => OpticalTrackMode.Mode2Raw2352,

            _ => throw new NotSupportedException(
                $"Unsupported CDI mode {mode}/{sectorSize}.")
        };

    private static IReadOnlyList<OpticalTrackIndex> CreateIndexes(IReadOnlyList<uint> lengths)
    {
        var indexes = new List<OpticalTrackIndex>();
        long relative = 0;
        for (int i = 1; i < lengths.Count; i++)
        {
            indexes.Add(new OpticalTrackIndex(i, relative));
            relative = checked(relative + lengths[i]);
        }
        return indexes;
    }

    private static IReadOnlyList<string> CreateFlags(uint control)
    {
        var flags = new List<string>();
        if ((control & 1) != 0) flags.Add("PRE");
        if ((control & 2) != 0) flags.Add("DCP");
        if ((control & 8) != 0) flags.Add("4CH");
        return flags;
    }

    private static (int Offset, int Length) ResolveUserWindow(
        OpticalTrackMode mode) =>
        mode switch
        {
            OpticalTrackMode.Audio => (0, 2352),
            OpticalTrackMode.Mode1Data2048 => (0, 2048),
            OpticalTrackMode.Mode1Raw2352 => (16, 2048),
            OpticalTrackMode.Mode2Data2336 => (0, 2336),
            OpticalTrackMode.Mode2Raw2352 => (
                OpticalSectorConstants.Mode2RawUserDataOffset,
                OpticalSectorConstants.Mode2RawUserDataLength),

            _ => throw new NotSupportedException(
                $"Unsupported CDI track mode {mode}.")
        };
}
