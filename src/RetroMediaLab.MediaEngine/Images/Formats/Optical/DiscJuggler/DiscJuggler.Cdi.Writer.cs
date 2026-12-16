using System.Collections.Frozen;
using System.Globalization;
using System.IO;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Interfaces;
using RetroMediaLab.MediaEngine.Interfaces.Writing;
using RetroMediaLab.MediaFileSystems.Interfaces;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

/// <summary>Writes DiscJuggler 3.5 through the common atomic optical-image writer contract.</summary>
public sealed partial class DiscJugglerCdiWriter(IAtomicImageFileWriter? files = null) : IMediaImageWriter
{
    private readonly IAtomicImageFileWriter _files = files ?? new AtomicImageFileWriter();
    public string Id => "optical-discjuggler-cdi";
    public IReadOnlySet<string> FormatIds { get; } = new[] { OpticalImageFormatIds.DiscJugglerCdi }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    public IReadOnlySet<MediaRepresentationKind> RepresentationKinds { get; } = new[] { MediaRepresentationKind.OpticalTracks }.ToFrozenSet();
    public IReadOnlySet<string> ProducedFileExtensions => DiscJugglerCdiFormat.Extensions;
    public bool ProducesMultipleFiles => false;

    public bool CanWrite(MediaImageDocument document, string targetFormatId, string targetExtension)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!FormatIds.Contains(targetFormatId) || !ProducedFileExtensions.Contains(targetExtension)
            || document.MediaKind != MediaKind.Optical
            || document.Representation is not OpticalMediaImageRepresentation { Tracks: { Count: > 0 and <= 99 } tracks } optical
            || optical.LayerCount is not null || optical.FaceCount is not null
            || document.Metadata.GetValueOrDefault("mediaProfile") is { } profile && profile is not ("CD" or "DVD"))
            return false;
        if (optical.CdTextPacks.Count > OpticalCdTextConstants.MaximumPacks)
            return false;
        if (optical.CdTextPacks.Count != 0 && document.Metadata.GetValueOrDefault("mediaProfile") == "DVD")
            return false;
        if (document.Metadata.ContainsKey(DiscJugglerCdiConstants.DiscCdTextMetadataKey))
        {
            try
            {
                _ = DiscJugglerCdiCdText.ResolveDiscData(optical.CdTextPacks, document.Metadata);
            }
            catch (Exception exception) when (exception is FormatException or InvalidDataException)
            {
                return false;
            }
        }
        if (document.Metadata.GetValueOrDefault("mediaProfile") == "DVD" && tracks.Any(track => track.Mode != OpticalTrackMode.Mode1Data2048 || track.HasSubchannels))
            return false;
        if (tracks.Select(track => track.CatalogNumber).Distinct(StringComparer.Ordinal).Count() != 1)
            return false;
        int previousSession = 1;
        for (int i = 0; i < tracks.Count; i++)
        {
            var track = tracks[i];
            if (track.TrackNumber != i + 1 || track.SessionNumber < previousSession || track.SessionNumber > previousSession + 1
                || i == 0 && track.SessionNumber != 1 || !CanWriteTrack(track))
                return false;
            previousSession = track.SessionNumber;
        }
        return true;
    }

    private static bool CanWriteTrack(OpticalTrackDescriptor track)
    {
        int payload = track.IsAudio || track.Mode is OpticalTrackMode.Mode1Raw2352 or OpticalTrackMode.Mode2Raw2352 ? 2352
            : track.Mode == OpticalTrackMode.Mode1Data2048 ? 2048 : track.Mode == OpticalTrackMode.Mode2Data2336 ? 2336 : 0;
        long pregap = OutputPregap(track);
        if (payload == 0 || track.FirstSector + 150 < pregap
            || track.FirstSector + 150 > uint.MaxValue || pregap + track.SectorCount + track.PostgapSectors > uint.MaxValue
            || track.StoredSectorSize != payload && track.StoredSectorSize != payload + track.SubchannelBytesPerSector
            || track.HasSubchannels && (payload != 2352 || track.SubchannelBytesPerSector is not (16 or 96))
            || !track.HasSubchannels && track.StoredSectorSize != payload
            || track.Flags.Any(flag => flag is not ("PRE" or "DCP" or "4CH"))
            || track.CatalogNumber is { } catalog && (catalog.Length != 13 || catalog.Any(value => value is < '0' or > '9'))
            || track.Isrc is { Length: not 12 }
            || track.Isrc?.Any(c => c > 127) == true)
            return false;
        if (track.Metadata.Keys.Any(key => key is not ("cdiStoredPostgapOffset" or DiscJugglerCdiConstants.TrackCdTextCountMetadataKey or DiscJugglerCdiConstants.TrackCdTextMetadataKey)))
            return false;
        if (!DiscJugglerCdiCdText.TryGetTrackBlocks(track.Metadata, out _, out _))
            return false;
        var indexes = track.Indexes.Where(index => index.Number > 0).ToArray();
        if (indexes.Length == 0)
            return true;
        for (int i = 0; i < indexes.Length; i++)
            if (indexes[i].Number != i + 1 || indexes[i].RelativeSector < 0 || indexes[i].RelativeSector >= track.SectorCount
                || i == 0 && indexes[i].RelativeSector != 0
                || i > 0 && indexes[i].RelativeSector <= indexes[i - 1].RelativeSector)
                return false;
        return true;
    }

    private static long OutputPregap(OpticalTrackDescriptor track) =>
        Math.Max(checked(track.PregapSectors + track.StoredPregapSectors), track.TrackNumber == 1 ? 150 : 0);

    public async Task<IReadOnlyList<string>> WriteAsync(
        MediaImageDocument document,
        string outputPath,
        string targetFormatId,
        CancellationToken cancellationToken = default)
    {
        if (!CanWrite(
            document,
            targetFormatId,
            Path.GetExtension(outputPath).ToLowerInvariant()))
        {
            throw new InvalidDataException(
                "The optical layout cannot be represented losslessly " +
                "as a DiscJuggler image.");
        }

        var optical =
            (OpticalMediaImageRepresentation)document.Representation;

        cancellationToken.ThrowIfCancellationRequested();

        byte[] discText =
            DiscJugglerCdiCdText.ResolveDiscData(
                optical.CdTextPacks,
                document.Metadata);

        ushort mediumType =
            document.Metadata.GetValueOrDefault("mediaProfile") == "DVD"
                ? (ushort)0x0038
                : (ushort)0x0098;

        await _files.WriteAsync(
            outputPath,
            async (output, token) =>
            {
                foreach (var track in optical.Tracks!)
                {
                    await WriteTrackAsync(
                        track,
                        output,
                        token).ConfigureAwait(false);
                }

                long descriptorOffset = output.Position;

                WriteDescriptor(
                    output,
                    optical.Tracks!,
                    descriptorOffset,
                    mediumType,
                    discText);
            },
            cancellationToken).ConfigureAwait(false);

        return [outputPath];
    }

    private static async Task WriteTrackAsync(OpticalTrackDescriptor track, Stream output, CancellationToken token)
    {
        int storedSize = track.HasSubchannels ? 2352 + track.SubchannelBytesPerSector : track.StoredSectorSize;
        long pregap = OutputPregap(track);
        var buffer = new byte[64 * 1024];
        await WriteZerosAsync(output, checked((pregap - track.StoredPregapSectors) * storedSize), buffer, token).ConfigureAwait(false);
        if (track.StoredPregapSectors > 0)
        {
            if (track.StoredSectorSize != storedSize)
                throw new InvalidDataException("Separate pregap subchannels are unavailable.");
            await CopyAsync(track.DataSource, track.StoredPregapSourceOffset!.Value,
                checked(track.StoredPregapSectors * storedSize), output, buffer, token).ConfigureAwait(false);
        }
        if (!track.HasSubchannels || track.StoredSectorSize == storedSize
            && ReferenceEquals(track.SubchannelSource, track.DataSource)
            && track.SubchannelSourceOffset == track.SourceOffset + 2352 && track.SubchannelStride == storedSize)
            await CopyAsync(track.DataSource, track.SourceOffset, checked(track.SectorCount * storedSize), output, buffer, token).ConfigureAwait(false);
        else
        {
            for (long sector = 0; sector < track.SectorCount; sector++)
            {
                await track.DataSource.ReadExactlyAsync(checked(track.SourceOffset + sector * track.StoredSectorSize), buffer.AsMemory(0, 2352), token).ConfigureAwait(false);
                await track.SubchannelSource!.ReadExactlyAsync(checked(track.SubchannelSourceOffset + sector * track.SubchannelStride), buffer.AsMemory(2352, track.SubchannelBytesPerSector), token).ConfigureAwait(false);
                await output.WriteAsync(buffer.AsMemory(0, storedSize), token).ConfigureAwait(false);
            }
        }
        if (track.Metadata.TryGetValue("cdiStoredPostgapOffset", out string? value))
            await CopyAsync(track.DataSource, long.Parse(value, CultureInfo.InvariantCulture), checked(track.PostgapSectors * storedSize), output, buffer, token).ConfigureAwait(false);
        else
            await WriteZerosAsync(output, checked(track.PostgapSectors * storedSize), buffer, token).ConfigureAwait(false);
    }

    private static async Task CopyAsync(IMediaRandomAccessData source, long offset, long length, Stream output, byte[] buffer, CancellationToken token)
    {
        while (length > 0)
        {
            int count = (int)Math.Min(buffer.Length, length);
            await source.ReadExactlyAsync(offset, buffer.AsMemory(0, count), token).ConfigureAwait(false);
            await output.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
            offset = checked(offset + count);
            length -= count;
        }
    }

    private static async Task WriteZerosAsync(Stream output, long length, byte[] buffer, CancellationToken token)
    {
        Array.Clear(buffer);
        while (length > 0)
        {
            int count = (int)Math.Min(buffer.Length, length);
            await output.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
            length -= count;
        }
    }
}
