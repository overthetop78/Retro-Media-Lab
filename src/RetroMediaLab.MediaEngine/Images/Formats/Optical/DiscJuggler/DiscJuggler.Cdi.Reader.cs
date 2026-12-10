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

            bool hasSubchannels = track.SectorSize == 2448;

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
                [new OpticalTrackIndex(1, 0)],
                pregapSectors: track.Pregap,
                postgapSectors: postgap,
                storedPregapSectors: track.Pregap,
                storedPregapSourceOffset: track.Pregap > 0
                    ? track.DataOffset
                    : null,
                subchannelSource: hasSubchannels
                    ? source
                    : null,
                subchannelSourceOffset: hasSubchannels
                    ? checked(sourceOffset + payloadSize)
                    : 0,
                subchannelBytesPerSector: hasSubchannels
                    ? 96
                    : 0,
                subchannelStride: hasSubchannels
                    ? track.SectorSize
                    : 0));
        }

        var representation = new OpticalMediaImageRepresentation(
            tracks.Sum(track =>
                checked(track.SectorCount * track.UserDataLength)),
            tracks,
            associatedFiles: [context.Source.PrimaryPath]);

        var metadata = new Dictionary<string, string>(
            StringComparer.Ordinal)
        {
            ["version"] = $"0x{descriptor.Version:X8}",
            ["sessionCount"] = descriptor.SessionCount
                .ToString(CultureInfo.InvariantCulture),
            ["trackCount"] = tracks.Count
                .ToString(CultureInfo.InvariantCulture)
        };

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
