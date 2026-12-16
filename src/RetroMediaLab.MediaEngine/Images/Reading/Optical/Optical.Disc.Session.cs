using IMediaRandomAccessData = RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData;
using System.IO;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using System.Runtime.ExceptionServices;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Models.Optical;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

/// <summary>Owns a recognized optical image and exposes bounded sector reads without filesystem interfaces.</summary>
public sealed partial class OpticalDiscSession : IDisposable
{
    private readonly MediaImageDocument _document;
    private readonly OpticalTrackDescriptor[] _tracks;
    private readonly OpticalSectorReader _sectors = new();
    private bool _disposed;
    private readonly List<IDisposable> _sourceLeases = [];
    private byte[][]? _cachedSectors;
    private byte[]?[]? _cachedSubchannels;
    private byte[]?[]? _cachedPregapSubchannels;
    public IReadOnlyList<OpticalCdTextPack> CdTextPacks
        => ((OpticalMediaImageRepresentation)Document.Representation).CdTextPacks;
    public OpticalCdTextMetadata CdTextMetadata
        => ((OpticalMediaImageRepresentation)Document.Representation).CdTextMetadata;

    public IReadOnlyList<OpticalDiscTrack> Tracks { get; }
    public string? MediaProfile => _document.Metadata.GetValueOrDefault("mediaProfile");
    public string FormatId => _document.FormatId;
    public bool AudioBigEndian => FormatId == OpticalImageFormatIds.Chd && _document.Metadata.GetValueOrDefault("audioByteOrder") != "little";

    internal MediaImageDocument Document
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _document;
        }
    }

    private OpticalDiscSession(MediaImageDocument document)
    {
        _document = document;
        if (document.Representation is not OpticalMediaImageRepresentation { Tracks: { Count: > 0 } tracks })
            throw new InvalidDataException("The media does not contain readable optical tracks.");
        _tracks = tracks.OrderBy(track => track.TrackNumber).ToArray();
        Tracks = Array.AsReadOnly(_tracks.Select((track,index) => CreateTrack(track,index==0 ? document.Metadata : null)).ToArray());
        try
        {
            foreach (var source in _tracks
                .SelectMany(EnumerateTrackSources)
                .Select(source => source is OpticalSubchannelData separated
                    ? separated.Source
                    : source)
                .OfType<FileRandomAccessData>()
                .Distinct())
            {
                _sourceLeases.Add(
                    source.LeaseForOpticalSession());
            }
        }
        catch
        {
            foreach (var lease in _sourceLeases)
                lease.Dispose();

            throw;
        }
    }
    private static OpticalDiscTrack CreateTrack(OpticalTrackDescriptor track,IReadOnlyDictionary<string,string>? fallback)
    {
        IReadOnlyDictionary<string,string> metadata = track.Metadata.ContainsKey("REM:LOOP") || track.Metadata.ContainsKey("REM:NOLOOP") ? track.Metadata : fallback ?? track.Metadata;
        int loopMode = metadata.ContainsKey("REM:NOLOOP") ? -1 : metadata.ContainsKey("REM:LOOP") ? 1 : 0;
        int.TryParse(metadata.GetValueOrDefault("REM:LOOP"),System.Globalization.NumberStyles.Integer,System.Globalization.CultureInfo.InvariantCulture,out int loopOffset);
        return new OpticalDiscTrack(track.TrackNumber,track.Mode,track.FirstSector,
            track.SectorCount,track.StoredSectorSize,track.UserDataOffset,track.UserDataLength,track.PregapSectors,
            track.PostgapSectors,track.StoredPregapSectors,track.HasSubchannels,loopMode,loopOffset) { SessionNumber = track.SessionNumber, Indexes = track.Indexes,
                ControlAddress = (byte)(1 | (track.Mode == RetroMediaLab.MediaEngine.Enums.OpticalTrackMode.Audio ? 0 : 0x40)
                    | (track.Flags.Contains("PRE") ? 0x10 : 0)
                    | (track.Flags.Contains("DCP") ? 0x20 : 0)
                    | (track.Flags.Contains("4CH") ? 0x80 : 0)) };
    }
    public static async Task<OpticalDiscSession> OpenAsync(string path, CancellationToken cancellationToken = default, bool includeCompanionAudio = false)
    {
        MediaImageDocument document = await MediaRecognitionComposition.CreateDefault().ReadingService
            .ReadAsync(new MediaSourceDescriptor(path,[]) { TrackDriveAccesses = false },cancellationToken).ConfigureAwait(false);
        bool transferred = false;
        try
        {
            if (includeCompanionAudio) document=await OpticalCompanionAudio.AttachAsync(document,cancellationToken).ConfigureAwait(false);
            OpticalDiscSession session = new(document); transferred = true; return session;
        }
        finally { if (!transferred) ReleaseDocument(document); }
    }
    public ValueTask ReadStoredSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        cancellationToken.ThrowIfCancellationRequested();
        if (_cachedSectors is { } cached)
        {
            OpticalTrackDescriptor track = _tracks[trackIndex];
            long sector = relativeSector + track.StoredPregapSectors;
            if (sector < 0 || sector >= track.SectorCount + track.StoredPregapSectors || destination.Length != track.StoredSectorSize)
                throw new ArgumentOutOfRangeException(nameof(relativeSector));
            cached[trackIndex].AsMemory(checked((int)(sector * track.StoredSectorSize)),track.StoredSectorSize).CopyTo(destination);
            return ValueTask.CompletedTask;
        }
        return _sectors.ReadStoredSectorAsync(_tracks[trackIndex],relativeSector,destination,cancellationToken);
    }
    public ValueTask ReadUserSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        OpticalTrackDescriptor track = _tracks[trackIndex];
        if (_cachedSectors is not { } cached)
            return _sectors.ReadUserDataAsync(track, relativeSector, destination, cancellationToken);

        if (relativeSector < 0 || relativeSector >= track.SectorCount)
            throw new ArgumentOutOfRangeException(nameof(relativeSector));
        if (destination.Length != track.UserDataLength)
        {
            if (!OpticalSectorReader.IsXaDataRequest(track.Mode, destination.Length))
                throw new ArgumentException("The destination must contain exactly one user-data sector.", nameof(destination));
            int storedOffset = checked((int)((relativeSector + track.StoredPregapSectors) * track.StoredSectorSize));
            OpticalSectorReader.CopyXaUserData(track.Mode,
                cached[trackIndex].AsSpan(storedOffset, track.StoredSectorSize), destination.Span);
            return ValueTask.CompletedTask;
        }
        long sector = relativeSector + track.StoredPregapSectors;
        int offset = checked((int)(sector * track.StoredSectorSize + track.UserDataOffset));
        cached[trackIndex].AsMemory(offset, track.UserDataLength).CopyTo(destination);
        return ValueTask.CompletedTask;
    }

    /// <summary>Returns the stored subchannel bytes without converting their physical representation.</summary>
    public ValueTask<byte[]?> ReadSubchannelAsync(int trackIndex, long relativeSector, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        cancellationToken.ThrowIfCancellationRequested();
        if (_cachedSubchannels is { } cached)
        {
            byte[]? data = cached[trackIndex];
            if (data is null) return ValueTask.FromResult<byte[]?>(null);
            if (relativeSector < 0 || relativeSector >= _tracks[trackIndex].SectorCount)
                throw new ArgumentOutOfRangeException(nameof(relativeSector));
            int width = _tracks[trackIndex].SubchannelBytesPerSector;
            return ValueTask.FromResult<byte[]?>(data.AsSpan(checked((int)(relativeSector * width)),width).ToArray());
        }
        return _sectors.ReadSubchannelAsync(_tracks[trackIndex],relativeSector,cancellationToken);
    }
    /// <summary>Provides interleaved runtime subchannels, preserving Q from Q16 storage.</summary>
    public async ValueTask<byte[]?> ReadInterleavedSubchannelAsync(int trackIndex, long relativeSector, CancellationToken cancellationToken = default)
    {
        byte[]? stored = await ReadSubchannelAsync(trackIndex, relativeSector, cancellationToken).ConfigureAwait(false);
        if (stored is not { Length: 16 }) return stored;
        // libmirage fragment.c: Q16 carries the twelve Q bytes first. Other channels are unavailable.
        var interleaved = new byte[96];
        for (int bit = 0; bit < interleaved.Length; bit++)
            if ((stored[bit >> 3] & (0x80 >> (bit & 7))) != 0)
                interleaved[bit] = 0x40;
        return interleaved;
    }

    /// <summary>Caches decoded sectors once; cancellation leaves the existing streaming session usable.</summary>
    public async Task PrecacheAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_cachedSectors is not null)
            return;

        byte[][] sectors = new byte[_tracks.Length][];

        byte[]?[] subchannels =
            new byte[_tracks.Length][];

        byte[]?[] pregapSubchannels =
            new byte[_tracks.Length][];

        for (int index = 0; index < _tracks.Length; index++)
        {
            OpticalTrackDescriptor track = _tracks[index];

            long storedCount = checked(
                track.SectorCount +
                track.StoredPregapSectors);

            sectors[index] = new byte[checked((int)(
                storedCount * track.StoredSectorSize))];

            if (track.HasSubchannels)
            {
                subchannels[index] = new byte[checked((int)(
                    track.SectorCount *
                    track.SubchannelBytesPerSector))];
            }

            if (track.PregapSubchannels is { } pregap)
            {
                pregapSubchannels[index] =
                    new byte[checked((int)(
                        pregap.SectorCount *
                        pregap.BytesPerSector))];
            }

            for (long sector = -track.StoredPregapSectors;
                sector < track.SectorCount;
                sector++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Memory<byte> target = sectors[index].AsMemory(
                    checked((int)(
                        (sector + track.StoredPregapSectors) *
                        track.StoredSectorSize)),
                    track.StoredSectorSize);

                await _sectors.ReadStoredSectorAsync(
                    track,
                    sector,
                    target,
                    cancellationToken).ConfigureAwait(false);

                if (!track.HasStoredSubchannel(sector))
                    continue;

                int width =
                    track.GetStoredSubchannelWidth(sector);

                byte[] data;
                long cacheSector;

                if (sector < 0)
                {
                    data = pregapSubchannels[index]!;

                    cacheSector =
                        sector +
                        track.StoredSubchannelPregapSectors;
                }
                else
                {
                    data = subchannels[index]!;
                    cacheSector = sector;
                }

                Memory<byte> subchannelTarget =
                    data.AsMemory(
                        checked((int)(cacheSector * width)),
                        width);

                await track.ReadStoredSubchannelAsync(
                    sector,
                    subchannelTarget,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        _cachedPregapSubchannels = pregapSubchannels;
        _cachedSubchannels = subchannels;
        _cachedSectors = sectors;
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { ReleaseDocument(_document); }
        finally
        {
            foreach (var lease in _sourceLeases) lease.Dispose();
            _sourceLeases.Clear();
            _cachedSectors = null;
            _cachedSubchannels = null;
            _cachedPregapSubchannels = null;
            _playbackSubchannel = null;
            _playbackData = _playbackAudio = _playbackLogical = _playbackRaw = null;
        }
    }
    internal static void ReleaseDocument(
        MediaImageDocument document)
    {
        Exception? failure = null;

        try
        {
            if (document.Representation is
                OpticalMediaImageRepresentation
                {
                    Tracks: { } tracks
                })
            {
                HashSet<object> released =
                    new(ReferenceEqualityComparer.Instance);

                foreach (OpticalTrackDescriptor track in tracks)
                {
                    foreach (var source in EnumerateTrackSources(track))
                    {
                        if (source is not IDisposable disposable ||
                            !released.Add(source))
                        {
                            continue;
                        }

                        try
                        {
                            disposable.Dispose();
                        }
                        catch (Exception error)
                        {
                            failure ??= error;
                        }
                    }
                }
            }
        }
        finally
        {
            document.Source.Drive?.Reset();
        }

        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
    private static IEnumerable<IMediaRandomAccessData>
        EnumerateTrackSources(OpticalTrackDescriptor track)
    {
        yield return track.DataSource;

        if (track.SubchannelSource is { } subchannel)
            yield return subchannel;

        if (track.PregapSubchannels is { } pregap)
            yield return pregap.Source;
    }
}
