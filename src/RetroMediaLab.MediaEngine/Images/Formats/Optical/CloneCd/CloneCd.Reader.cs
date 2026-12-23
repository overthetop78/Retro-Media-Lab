using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using System.Collections.Frozen;
using MediaSourceDescriptor = RetroMediaLab.MediaEngine.Contracts.MediaSourceDescriptor;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;

using RetroMediaLab.MediaEngine.Interfaces.Reading;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using RetroMediaLab.MediaEngine.Images.Reading.Recognition;
using RetroMediaLab.MediaEngine.Images.Models.Optical;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd;

/// <summary>Reads a CloneCD descriptor, mandatory raw IMG data, and optional SUB data as one optical document.</summary>
public sealed class CloneCdReader : IMediaImageReader
{
    private static readonly IReadOnlySet<string> SupportedFormatIds = new[] { OpticalImageFormatIds.CloneCd }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    private static readonly IReadOnlySet<MediaKind> SupportedMediaKinds = new[] { MediaKind.Optical }.ToFrozenSet();
    private static readonly IReadOnlySet<MediaRepresentationKind> SupportedRepresentationKinds = new[] { MediaRepresentationKind.OpticalTracks }.ToFrozenSet();
    private readonly CloneCdDescriptorReader descriptors;

    public CloneCdReader(CloneCdDescriptorReader? descriptors = null)
    {
        this.descriptors = descriptors ?? new CloneCdDescriptorReader();
    }

    IReadOnlySet<string> IMediaImageReader.FormatIds => SupportedFormatIds;
    IReadOnlySet<string> IMediaImageReader.Extensions => CloneCdFormat.Extensions;
    IReadOnlyList<ReadOnlyMemory<byte>> IMediaImageReader.Signatures => [];
    IReadOnlySet<string> IMediaImageReader.AssociatedFileExtensions => CloneCdFormat.AssociatedFileExtensions;
    IReadOnlySet<MediaKind> IMediaImageReader.MediaKinds => SupportedMediaKinds;
    IReadOnlySet<MediaRepresentationKind> IMediaImageReader.RepresentationKinds => SupportedRepresentationKinds;

    bool IMediaImageReader.SupportsFormatId(string formatId) => SupportedFormatIds.Contains(formatId);

    async ValueTask<bool> IMediaImageReader.CanReadAsync(MediaRecognitionContext context, CancellationToken cancellationToken)
    {
        if (context.RequestedFormatId is not null && !SupportedFormatIds.Contains(context.RequestedFormatId))
            return false;
        if (!CloneCdFormat.Extensions.Contains(context.Extension)) return false;
        try
        {
            _ = await descriptors.ReadAsync(context.Source.PrimaryPath, cancellationToken).ConfigureAwait(false);
            return File.Exists(Path.ChangeExtension(context.Source.PrimaryPath, DiskImageFileExtensions.Img));
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or NotSupportedException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    async Task<MediaImageDocument> IMediaImageReader.ReadAsync(MediaRecognitionContext context, CancellationToken cancellationToken)
    {
        var descriptor = await descriptors.ReadAsync(context.Source.PrimaryPath, cancellationToken).ConfigureAwait(false);
        if (descriptor.DataTracksScrambled != 0)
            throw new NotSupportedException(CloneCdConstants.UnsupportedScrambledTracks);
        var imagePath = Path.GetFullPath(Path.ChangeExtension(context.Source.PrimaryPath, DiskImageFileExtensions.Img));
        if (!File.Exists(imagePath)) throw new InvalidDataException("The mandatory CloneCD IMG file is missing.");
        var image = new FileRandomAccessData(imagePath);
        if (image.Length == 0 || image.Length % CloneCdConstants.RawSectorSize != 0)
            throw new InvalidDataException("The CloneCD IMG file is not aligned to 2352-byte sectors.");
        var totalSectors = image.Length / CloneCdConstants.RawSectorSize;

        var subPath = Path.GetFullPath(Path.ChangeExtension(context.Source.PrimaryPath, DiskImageFileExtensions.Sub));
        FileRandomAccessData? subchannels = null;
        if (File.Exists(subPath))
        {
            subchannels = new FileRandomAccessData(subPath);
            if (subchannels.Length != checked(totalSectors * CloneCdConstants.SubchannelSize))
                throw new InvalidDataException("The CloneCD SUB file does not contain one 96-byte record per IMG sector.");
        }

        var declarations = await ReadTrackDeclarationsAsync(descriptor, image, cancellationToken).ConfigureAwait(false);
        var starts = declarations.Select(GetIndexOne).ToArray();
        var storedStarts = new long[starts.Length];
        for (int index = 0; index < starts.Length; index++)
        {
            storedStarts[index] = GetStoredStart(declarations[index], starts[index]);
            if (storedStarts[index] < 0 || starts[index] >= totalSectors ||
                (index > 0 && storedStarts[index] <= starts[index - 1]))
                throw new InvalidDataException(CloneCdConstants.InvalidTrackBoundaries);
        }
        var tracks = new List<OpticalTrackDescriptor>(declarations.Count);
        for (int index = 0; index < declarations.Count; index++)
        {
            var declaration = declarations[index];
            long start = starts[index];
            long end = index + 1 < starts.Length ? storedStarts[index + 1] : totalSectors;
            if (end <= start || end > totalSectors)
                throw new InvalidDataException(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    CloneCdConstants.InvalidRecordedRange, declaration.Number));
            long storedPregap = start - storedStarts[index];
            var session = descriptor.TocEntries.Where(entry => entry.Point == declaration.Number).Select(entry => entry.SessionNumber).FirstOrDefault();
            if (session <= 0) session = 1;
            var flags = declaration.Flags.ToList();
            int control = descriptor.TocEntries.FirstOrDefault(entry => entry.Point == declaration.Number)?.Control ?? 0;
            if ((control & 1) != 0 && !flags.Contains("PRE")) flags.Add("PRE");
            if ((control & 2) != 0 && !flags.Contains("DCP")) flags.Add("DCP");
            if ((control & 8) != 0 && !flags.Contains("4CH")) flags.Add("4CH");
            var (userOffset, userLength) = GetUserDataWindow(declaration.Mode);
            tracks.Add(new OpticalTrackDescriptor(
                session,
                declaration.Number,
                declaration.Mode,
                start,
                end - start,
                CloneCdConstants.RawSectorSize,
                userOffset,
                userLength,
                image,
                checked(start * CloneCdConstants.RawSectorSize),
                declaration.Indexes.Select(item => new OpticalTrackIndex(item.Number, item.RelativeSector - start)).ToArray(),
                flags: flags,
                catalogNumber: descriptor.CatalogNumber,
                isrc: declaration.Isrc,
                subchannelSource: subchannels is null ? null : new OpticalSubchannelData(subchannels),
                subchannelSourceOffset: subchannels is null ? 0 : checked(start * CloneCdConstants.SubchannelSize),
                subchannelBytesPerSector: subchannels is null ? 0 : CloneCdConstants.SubchannelSize,
                storedPregapSectors: storedPregap,
                storedPregapSourceOffset: storedPregap > 0 ? checked((start - storedPregap) * CloneCdConstants.RawSectorSize) : null,
                pregapSubchannels:
                    subchannels is not null && storedPregap > 0
                        ? new OpticalSubchannelStorage(
                            new OpticalSubchannelData(subchannels),
                            checked(
                                (start - storedPregap) *
                                CloneCdConstants.SubchannelSize),
                            storedPregap,
                            CloneCdConstants.SubchannelSize,
                            CloneCdConstants.SubchannelSize)
                        : null));
        }

        var associatedPaths = subchannels is null ? new[] { imagePath } : new[] { imagePath, subPath };
        var source = new MediaSourceDescriptor(context.Source.PrimaryPath, associatedPaths, context.Source.KnownLength, context.Source.RequestedFormatId);
        var representation = new OpticalMediaImageRepresentation(tracks.Sum(track => checked(track.SectorCount * track.UserDataLength)), tracks, associatedFiles: [context.Source.PrimaryPath, .. associatedPaths], cdTextPacks: descriptor.CdTextPacks);
        return new MediaImageDocument(
            source,
            OpticalImageFormatIds.CloneCd,
            MediaKind.Optical,
            representation,
            [],
            [],
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["version"] = descriptor.Version.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["sessionCount"] = descriptor.SessionCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["trackCount"] = tracks.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["subchannels"] = (subchannels is not null).ToString(System.Globalization.CultureInfo.InvariantCulture)
            });
    }

    private static async Task<IReadOnlyList<CueTrackDeclaration>> ReadTrackDeclarationsAsync(
        CloneCdDescriptor descriptor, RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData image, CancellationToken cancellationToken)
    {
        if (descriptor.Tracks.Count != 0) return descriptor.Tracks;

        // Some CloneCD descriptors store the track layout exclusively in the TOC.
        var entries = descriptor.TocEntries
            .Where(entry => entry.Point is >= 1 and <= OpticalSectorConstants.CdMaximumTrackNumber)
            .OrderBy(entry => entry.Point).ToArray();
        if (entries.Length == 0 || entries.Select(entry => entry.Point).Distinct().Count() != entries.Length)
            throw new InvalidDataException(CloneCdConstants.InvalidTrackBoundaries);
        var tracks = new List<CueTrackDeclaration>(entries.Length);
        byte[] header = new byte[16];
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.PointLba < 0 || entry.PointLba >= image.Length / CloneCdConstants.RawSectorSize
                || !descriptor.Sessions.ContainsKey(entry.SessionNumber))
                throw new InvalidDataException(CloneCdConstants.InvalidTrackBoundaries);
            var mode = OpticalTrackMode.Audio;
            if ((entry.Control & 4) != 0)
            {
                await image.ReadExactlyAsync(checked(entry.PointLba * CloneCdConstants.RawSectorSize), header, cancellationToken).ConfigureAwait(false);
                if (!header.AsSpan(0, 12).SequenceEqual(new byte[] { 0, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 0 }))
                    throw new InvalidDataException("The CloneCD data track has no raw CD sector header.");
                mode = header[15] switch
                {
                    CloneCdConstants.Mode1 => OpticalTrackMode.Mode1Raw2352,
                    CloneCdConstants.Mode2 => OpticalTrackMode.Mode2Raw2352,
                    _ => throw new NotSupportedException(CloneCdConstants.UnsupportedTrackMode)
                };
            }
            tracks.Add(new CueTrackDeclaration(entry.Point, mode, [new OpticalTrackIndex(CloneCdConstants.ProgramIndex, entry.PointLba)]));
        }
        return tracks;
    }

    private static long GetStoredStart(CueTrackDeclaration track, long indexOne)
    {
        long start = track.Indexes.SingleOrDefault(index => index.Number == CloneCdConstants.PregapIndex)
            ?.RelativeSector ?? indexOne;
        if (start < 0 || start > indexOne)
            throw new InvalidDataException(CloneCdConstants.InvalidPregapPosition);
        return start;
    }

    private static long GetIndexOne(CueTrackDeclaration track)
        => track.Indexes.SingleOrDefault(index => index.Number == CloneCdConstants.ProgramIndex)
            ?.RelativeSector ?? throw new InvalidDataException(CloneCdConstants.MissingProgramIndex);

    private static (int Offset, int Length) GetUserDataWindow(OpticalTrackMode mode) => mode switch
    {
        OpticalTrackMode.Audio => (0, OpticalSectorConstants.AudioSectorSize),
        OpticalTrackMode.Mode1Raw2352 => (OpticalSectorConstants.Mode1RawUserDataOffset, OpticalSectorConstants.Mode1RawUserDataLength),
        OpticalTrackMode.Mode2Raw2352 => (OpticalSectorConstants.Mode2RawUserDataOffset, OpticalSectorConstants.Mode2RawUserDataLength),
        _ => throw new NotSupportedException($"Unsupported CloneCD track mode '{mode}'.")
    };
}
