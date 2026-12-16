using System.Collections.Frozen;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.Gdi;
using MediaSourceDescriptor = RetroMediaLab.MediaEngine.Contracts.MediaSourceDescriptor;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;

using RetroMediaLab.MediaEngine.Interfaces.Reading;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using RetroMediaLab.MediaEngine.Images.Reading.Recognition;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using IMediaRandomAccessData = RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.BinCue;

/// <summary>Resolves a CUE sheet and its binary track files into one optical media document.</summary>
public sealed class BinCueReader : IMediaImageReader
{
    private static readonly IReadOnlySet<string> SupportedFormatIds = new[] { OpticalImageFormatIds.BinCue }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    private static readonly IReadOnlySet<MediaKind> SupportedMediaKinds = new[] { MediaKind.Optical }.ToFrozenSet();
    private static readonly IReadOnlySet<MediaRepresentationKind> SupportedRepresentationKinds = new[] { MediaRepresentationKind.OpticalTracks }.ToFrozenSet();
    private readonly CueSheetReader cueSheets;

    public BinCueReader(CueSheetReader? cueSheets = null)
    {
        this.cueSheets = cueSheets ?? new CueSheetReader();
    }

    IReadOnlySet<string> IMediaImageReader.FormatIds => SupportedFormatIds;
    IReadOnlySet<string> IMediaImageReader.Extensions => BinCueFormat.Extensions;
    IReadOnlyList<ReadOnlyMemory<byte>> IMediaImageReader.Signatures => [];
    IReadOnlySet<string> IMediaImageReader.AssociatedFileExtensions => BinCueFormat.AssociatedFileExtensions;
    IReadOnlySet<MediaKind> IMediaImageReader.MediaKinds => SupportedMediaKinds;
    IReadOnlySet<MediaRepresentationKind> IMediaImageReader.RepresentationKinds => SupportedRepresentationKinds;

    bool IMediaImageReader.SupportsFormatId(string formatId) => SupportedFormatIds.Contains(formatId);

    async ValueTask<bool> IMediaImageReader.CanReadAsync(MediaRecognitionContext context, CancellationToken cancellationToken)
    {
        if (context.RequestedFormatId is not null && !SupportedFormatIds.Contains(context.RequestedFormatId))
            return false;
        if (!BinCueFormat.Extensions.Contains(context.Extension)) return false;
        try
        {
            var sheet = await cueSheets.ReadAsync(context.Source.PrimaryPath, cancellationToken).ConfigureAwait(false);
            _ = IsGdRomSheet(sheet);
            var cueDirectory = Path.GetDirectoryName(Path.GetFullPath(context.Source.PrimaryPath)) ?? Directory.GetCurrentDirectory();
            if (sheet.CdTextFile is { } declaredCdText &&
                !File.Exists(ResolveAssociatedPath(cueDirectory, declaredCdText)))
                return false;
            foreach (var file in sheet.Files)
            {
                var path = ResolveAssociatedPath(cueDirectory, file.DeclaredPath);
                if (!File.Exists(path)) return false;
                if (file.Kind == CueFileKind.WavePcm)
                {
                    if (file.Tracks.Any(track => track.Mode != OpticalTrackMode.Audio)) return false;
                    _ = WavePcmRandomAccessData.Open(path);
                }
                else if (file.Kind == CueFileKind.Vorbis)
                {
                    if (file.Tracks.Any(track => track.Mode != OpticalTrackMode.Audio)) return false;
                    VorbisPcmRandomAccessData? probe=null;
                    try { probe=OpenVorbisAudio(path,cancellationToken); }
                    finally { probe?.Dispose(); }
                }
            }
            return true;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException
            or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    async Task<MediaImageDocument> IMediaImageReader.ReadAsync(MediaRecognitionContext context, CancellationToken cancellationToken)
    {
        var sheet = await cueSheets.ReadAsync(context.Source.PrimaryPath, cancellationToken).ConfigureAwait(false);
        var cueDirectory = Path.GetDirectoryName(Path.GetFullPath(context.Source.PrimaryPath)) ?? Directory.GetCurrentDirectory();
        var associatedPaths = new List<string>();
        var tracks = new List<OpticalTrackDescriptor>();
        var ownedResources = new List<IDisposable>();
        bool transferred = false;
        bool isGdRom = IsGdRomSheet(sheet);
        long firstSector = 0;

        try
        {
            IReadOnlyList<OpticalCdTextPack> cdTextPacks = [];
            if (sheet.CdTextFile is { } declaredCdText)
            {
                string path = ResolveAssociatedPath(cueDirectory, declaredCdText);
                if (path.Equals(Path.GetFullPath(context.Source.PrimaryPath), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(OpticalCdTextDiagnostics.CueSelfReference);
                cdTextPacks = await CdTextFile.ReadAsync(path, cancellationToken).ConfigureAwait(false);
                associatedPaths.Add(path);
            }
            foreach (var file in sheet.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = ResolveAssociatedPath(cueDirectory, file.DeclaredPath);
                if (!File.Exists(path)) throw new InvalidDataException($"CUE track file '{file.DeclaredPath}' is missing.");
                if (path.Equals(Path.GetFullPath(context.Source.PrimaryPath), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("A CUE sheet cannot use itself as track data.");

                IMediaRandomAccessData source = file.Kind switch
                {
                    CueFileKind.Binary => new FileRandomAccessData(path),
                    CueFileKind.WavePcm => WavePcmRandomAccessData.Open(path),
                    CueFileKind.Vorbis => OpenVorbisAudio(path,cancellationToken),
                    _ => throw new NotSupportedException($"Unsupported CUE source kind '{file.Kind}'.")
                };
                if (source is IDisposable resource) ownedResources.Add(resource);
                if (file.Kind is CueFileKind.WavePcm or CueFileKind.Vorbis
                    && file.Tracks.Any(track => track.Mode != OpticalTrackMode.Audio))
                    throw new InvalidDataException("WAVE CUE files can contain only AUDIO tracks.");
                var sectorSizes = file.Tracks.Select(track => GetStoredSectorSize(track.Mode)).Distinct().ToArray();
                if (sectorSizes.Length != 1)
                    throw new NotSupportedException("Tracks with different stored sector sizes must use separate CUE files in the initial profile.");
                var sectorSize = sectorSizes[0];
                if (source.Length < sectorSize || file.Kind != CueFileKind.Vorbis && source.Length % sectorSize != 0)
                    throw new InvalidDataException($"CUE track file '{file.DeclaredPath}' is not aligned to {sectorSize}-byte sectors.");
                var fileSectorCount = source.Length / sectorSize;
                var starts = file.Tracks.Select(GetIndexOnePosition).ToArray();
                if (!starts.SequenceEqual(starts.Order()))
                    throw new InvalidDataException("CUE INDEX 01 positions must increase within each file.");

                for (var index = 0; index < file.Tracks.Count; index++)
                {
                    var declaration = file.Tracks[index];
                    var start = starts[index];
                    var end = index + 1 < starts.Length ? starts[index + 1] : fileSectorCount;
                    if (index + 1 < starts.Length)
                        end -= GetStoredPregap(file.Tracks[index + 1], end);
                    if (start < 0 || start >= fileSectorCount || end <= start || end > fileSectorCount)
                        throw new InvalidDataException($"CUE track {declaration.Number} exceeds its source file.");
                    var storedPregap = GetStoredPregap(declaration, start);
                    int session = isGdRom ? declaration.GdRomSession ?? 1 : 1;
                    if (isGdRom)
                    {
                        if (tracks.Count == 0 || declaration.Number == 3)
                        {
                            long sessionStart = session == 2 ? GdiConstants.HighDensityStartLba : 0;
                            if (firstSector > sessionStart || storedPregap > sessionStart)
                                throw new InvalidDataException("The CUE GD-ROM density areas overlap or the pregap starts before the disc.");
                            firstSector = sessionStart;
                        }
                        else
                        {
                            firstSector = checked(firstSector + storedPregap + declaration.PregapSectors);
                        }
                    }
                    if (!isGdRom) firstSector = checked(firstSector + storedPregap + declaration.PregapSectors);
                    var (userOffset, userLength) = GetUserDataWindow(declaration.Mode);
                    tracks.Add(new OpticalTrackDescriptor(
                        session,
                        declaration.Number,
                        declaration.Mode,
                        firstSector,
                        end - start,
                        sectorSize,
                        userOffset,
                        userLength,
                        source,
                        checked(start * sectorSize),
                        declaration.Indexes.Select(item => new OpticalTrackIndex(item.Number, item.RelativeSector - start)).ToArray(),
                        declaration.PregapSectors,
                        declaration.PostgapSectors,
                        declaration.Flags,
                        sheet.CatalogNumber,
                        declaration.Isrc,
                        storedPregapSectors: storedPregap,
                        storedPregapSourceOffset: storedPregap > 0 ? checked((start - storedPregap) * sectorSize) : null)
                        { Metadata = declaration.Metadata });
                    firstSector = checked(firstSector + end - start + declaration.PostgapSectors);
                }

                associatedPaths.Add(path);
            }

            var sourceDescriptor = context.Source with { AssociatedPaths = associatedPaths };
            var representation = new OpticalMediaImageRepresentation(tracks.Sum(track => checked(track.SectorCount * track.UserDataLength)), tracks, associatedFiles: [context.Source.PrimaryPath, .. associatedPaths], cdTextPacks: cdTextPacks);
            var metadata = new Dictionary<string, string>(sheet.Metadata, StringComparer.OrdinalIgnoreCase)
            {
                ["trackCount"] = tracks.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["fileCount"] = associatedPaths.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
            if (isGdRom) metadata["mediaProfile"] = GdiConstants.MediaProfile;
            var document = new MediaImageDocument(sourceDescriptor, OpticalImageFormatIds.BinCue, MediaKind.Optical,
                representation, [], [], metadata);
            transferred = true;
            return document;
        }
        finally
        {
            if (!transferred)
                foreach (var resource in ownedResources)
                    resource.Dispose();
        }
    }

    private static bool IsGdRomSheet(CueSheetDocument sheet)
    {
        var tracks = sheet.Files.SelectMany(file => file.Tracks).ToArray();
        if (!tracks.Any(track => track.GdRomSession == 2))
            return false;

        if (tracks.Length is < 3 or > 99 || tracks[0].GdRomSession != 1 || tracks[1].GdRomSession != 1 ||
            tracks.Skip(2).Any(track => track.GdRomSession != 2) ||
            tracks.Where((track, index) => track.Number != index + 1).Any() ||
            tracks[0].Mode == OpticalTrackMode.Audio || tracks[1].Mode != OpticalTrackMode.Audio ||
            tracks[2].Mode == OpticalTrackMode.Audio)
            throw new InvalidDataException("The CUE GD-ROM must declare two low-density tracks followed by a high-density data track.");

        return true;
    }

    private static string ResolveAssociatedPath(string cueDirectory, string declaredPath)
    {
        if (Path.IsPathFullyQualified(declaredPath))
            return Path.GetFullPath(declaredPath);
        return Path.GetFullPath(Path.Combine(cueDirectory, declaredPath));
    }

    private static VorbisPcmRandomAccessData OpenVorbisAudio(string path,CancellationToken cancellation)
    {
        VorbisPcmRandomAccessData? source=null; bool transferred=false;
        try
        {
            source=VorbisPcmRandomAccessData.Open(path,cancellation);
            if (source.Channels!=2 || source.SampleRate!=44100) throw new InvalidDataException("CD audio requires stereo PCM at 44100 Hz.");
            transferred=true; return source;
        }
        finally { if (!transferred) source?.Dispose(); }
    }

    private static long GetIndexOnePosition(CueTrackDeclaration track) => track.Indexes.SingleOrDefault(index => index.Number == 1)?.RelativeSector ?? throw new InvalidDataException($"CUE track {track.Number} does not contain INDEX 01.");

    private static long GetStoredPregap(CueTrackDeclaration track, long indexOne)
    {
        var indexZero = track.Indexes.SingleOrDefault(index => index.Number == 0);
        if (indexZero is null) return 0;
        if (indexZero.RelativeSector > indexOne)
            throw new InvalidDataException($"CUE track {track.Number} has INDEX 00 after INDEX 01.");
        return indexOne - indexZero.RelativeSector;
    }

    private static int GetStoredSectorSize(OpticalTrackMode mode) => mode switch
    {
        OpticalTrackMode.Audio => OpticalSectorConstants.AudioSectorSize,
        OpticalTrackMode.Mode1Data2048 => OpticalSectorConstants.Data2048Size,
        OpticalTrackMode.Mode1Raw2352 => OpticalSectorConstants.RawSectorSize,
        OpticalTrackMode.Mode2Data2336 => OpticalSectorConstants.Mode2Data2336Size,
        OpticalTrackMode.Mode2Raw2352 => OpticalSectorConstants.RawSectorSize,
        _ => throw new NotSupportedException($"Unsupported optical track mode '{mode}'.")
    };

    private static (int Offset, int Length) GetUserDataWindow(OpticalTrackMode mode) => mode switch
    {
        OpticalTrackMode.Audio => (0, OpticalSectorConstants.AudioSectorSize),
        OpticalTrackMode.Mode1Data2048 => (0, OpticalSectorConstants.Data2048Size),
        OpticalTrackMode.Mode1Raw2352 => (OpticalSectorConstants.Mode1RawUserDataOffset, OpticalSectorConstants.Mode1RawUserDataLength),
        OpticalTrackMode.Mode2Data2336 => (0, OpticalSectorConstants.Mode2Data2336Size),
        OpticalTrackMode.Mode2Raw2352 => (OpticalSectorConstants.Mode2RawUserDataOffset, OpticalSectorConstants.Mode2RawUserDataLength),
        _ => throw new NotSupportedException($"Unsupported optical track mode '{mode}'.")
    };
}
