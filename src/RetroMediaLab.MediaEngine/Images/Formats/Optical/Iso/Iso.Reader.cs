using System.Collections.Frozen;
using System.IO;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;

using RetroMediaLab.MediaEngine.Interfaces.Reading;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using RetroMediaLab.MediaEngine.Images.Reading.Recognition;
using RetroMediaLab.MediaEngine.Images.Models.Optical;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.Iso;

/// <summary>Reads one cooked ISO or a physically identified raw CD data track.</summary>
public sealed class IsoReader : IMediaImageReader
{
    private static readonly IReadOnlySet<string> SupportedFormatIds = new[] { OpticalImageFormatIds.Iso }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    private static readonly IReadOnlySet<MediaKind> SupportedMediaKinds = new[] { MediaKind.Optical }.ToFrozenSet();
    private static readonly IReadOnlySet<MediaRepresentationKind> SupportedRepresentationKinds = new[] { MediaRepresentationKind.OpticalTracks }.ToFrozenSet();

    IReadOnlySet<string> IMediaImageReader.FormatIds => SupportedFormatIds;
    private static readonly IReadOnlySet<string> ReadableExtensions = new[] { ".iso", ".gcm", ".bin", ".img", ".raw" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    IReadOnlySet<string> IMediaImageReader.Extensions => ReadableExtensions;
    IReadOnlyList<ReadOnlyMemory<byte>> IMediaImageReader.Signatures => [];
    IReadOnlySet<string> IMediaImageReader.AssociatedFileExtensions => FrozenSet<string>.Empty;
    IReadOnlySet<MediaKind> IMediaImageReader.MediaKinds => SupportedMediaKinds;
    IReadOnlySet<MediaRepresentationKind> IMediaImageReader.RepresentationKinds => SupportedRepresentationKinds;

    bool IMediaImageReader.SupportsFormatId(string formatId) => SupportedFormatIds.Contains(formatId);

    async ValueTask<bool> IMediaImageReader.CanReadAsync(MediaRecognitionContext context, CancellationToken cancellationToken)
    {
        if (context.RequestedFormatId is not null && !SupportedFormatIds.Contains(context.RequestedFormatId)) return false;
        return await GetSectorSize(context, cancellationToken).ConfigureAwait(false) != 0;
    }

    private static async ValueTask<int> GetSectorSize(MediaRecognitionContext context, CancellationToken cancellationToken)
    {
        if (!ReadableExtensions.Contains(context.Extension) || context.Length < 16) return 0;
        if (context.Length % 2352 == 0)
        {
            var header = await context.ReadAsync(0, 16, cancellationToken).ConfigureAwait(false);
            if (header.Span[..12].SequenceEqual(new byte[] { 0,255,255,255,255,255,255,255,255,255,255,0 }) && header.Span[15] is 1 or 2)
                return 2352;
        }
        if (!IsoFormat.IsLengthCompatible(context.Length)) return 0;
        if (IsoFormat.Extensions.Contains(context.Extension)) return 2048;
        if (context.Length < 17 * 2048) return 0;
        var descriptor = await context.ReadAsync(16 * 2048 + 1, 5, cancellationToken).ConfigureAwait(false);
        return descriptor.Span.SequenceEqual("CD001"u8) ? 2048 : 0;
    }

    async Task<MediaImageDocument> IMediaImageReader.ReadAsync(MediaRecognitionContext context, CancellationToken cancellationToken)
    {
        int size = await GetSectorSize(context, cancellationToken).ConfigureAwait(false);
        if (size == 0) throw new InvalidDataException("The image has no supported CD sector layout.");
        bool mode2 = false;
        if (size == 2352)
        {
            var header = await context.ReadAsync(15, 1, cancellationToken).ConfigureAwait(false);
            mode2 = header.Span[0] == 2;
        }
        var source = new FileRandomAccessData(context.Source.PrimaryPath);
        if (source.Length != context.Length)
            throw new InvalidDataException("The ISO image length changed after recognition.");
        var sectorCount = context.Length / size;
        var track = new OpticalTrackDescriptor(1, 1, size == 2048 ? OpticalTrackMode.Mode1Data2048 : mode2 ? OpticalTrackMode.Mode2Raw2352 : OpticalTrackMode.Mode1Raw2352,
            0, sectorCount, size, size == 2048 ? 0 : 16, size == 2352 && mode2 ? 2336 : 2048, source, 0, [new OpticalTrackIndex(1, 0)]);
        var representation = new OpticalMediaImageRepresentation(context.Length, [track], associatedFiles: [context.Source.PrimaryPath]);
        return new MediaImageDocument(
            context.Source,
            OpticalImageFormatIds.Iso,
            MediaKind.Optical,
            representation,
            [],
            [],
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["sectorSize"] = size.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["trackCount"] = "1",
                ["sourceExtension"] = Path.GetExtension(context.Source.PrimaryPath)
            });
    }
}
