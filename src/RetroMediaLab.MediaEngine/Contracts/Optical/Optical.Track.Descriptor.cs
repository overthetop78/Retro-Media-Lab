using RetroMediaLab.MediaEngine.Constants;
using System.Collections.ObjectModel;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using IMediaOpticalTrack = RetroMediaLab.MediaFileSystems.Interfaces.IMediaOpticalTrack;
using IMediaRandomAccessData = RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData;

namespace RetroMediaLab.MediaEngine.Contracts;

/// <summary>Describes one readable optical track without exposing its container format to consumers.</summary>
public sealed partial class OpticalTrackDescriptor : IMediaOpticalTrack
{
    private static readonly OpticalSectorReader SectorReader = new();
    public OpticalTrackDescriptor(
        int sessionNumber,
        int trackNumber,
        OpticalTrackMode mode,
        long firstSector,
        long sectorCount,
        int storedSectorSize,
        int userDataOffset,
        int userDataLength,
        IMediaRandomAccessData dataSource,
        long sourceOffset,
        IReadOnlyList<OpticalTrackIndex>? indexes = null,
        long pregapSectors = 0,
        long postgapSectors = 0,
        IReadOnlyList<string>? flags = null,
        string? catalogNumber = null,
        string? isrc = null,
        IMediaRandomAccessData? subchannelSource = null,
        long subchannelSourceOffset = 0,
        int subchannelBytesPerSector = 0,
        long storedPregapSectors = 0,
        long? storedPregapSourceOffset = null,
        int subchannelStride = 0,
        OpticalSubchannelStorage? pregapSubchannels = null,
        OpticalTrackMode? storedPregapMode = null,
        int? storedPregapUserDataOffset = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sessionNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(trackNumber);
        ArgumentOutOfRangeException.ThrowIfNegative(firstSector);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sectorCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(storedSectorSize);
        ArgumentOutOfRangeException.ThrowIfNegative(userDataOffset);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDataLength);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceOffset);
        ArgumentOutOfRangeException.ThrowIfNegative(pregapSectors);
        ArgumentOutOfRangeException.ThrowIfNegative(postgapSectors);
        ArgumentOutOfRangeException.ThrowIfNegative(subchannelSourceOffset);
        ArgumentOutOfRangeException.ThrowIfNegative(subchannelBytesPerSector);
        ArgumentOutOfRangeException.ThrowIfNegative(storedPregapSectors);
        ArgumentOutOfRangeException.ThrowIfNegative(subchannelStride);
        ArgumentNullException.ThrowIfNull(dataSource);
        if (userDataOffset > storedSectorSize - userDataLength)
            throw new ArgumentException("The user data window exceeds one stored sector.");
        if (sourceOffset > dataSource.Length - checked(sectorCount * storedSectorSize))
            throw new ArgumentException("The track data exceeds its source.", nameof(sourceOffset));
        if (subchannelSource is null && (subchannelSourceOffset != 0 || subchannelBytesPerSector != 0 || subchannelStride != 0))
            throw new ArgumentException("Subchannel dimensions require a subchannel source.");
        var effectiveSubchannelStride = subchannelStride == 0 ? subchannelBytesPerSector : subchannelStride;
        if (subchannelSource is not null
            && (subchannelBytesPerSector <= 0
                || effectiveSubchannelStride < subchannelBytesPerSector
                || subchannelSourceOffset > subchannelSource.Length
                    - checked((sectorCount - 1) * effectiveSubchannelStride + subchannelBytesPerSector)))
            throw new ArgumentException("The subchannel data exceeds its source.", nameof(subchannelSourceOffset));
        if (storedPregapSectors == 0 && storedPregapSourceOffset is not null)
            throw new ArgumentException("A stored pregap source offset requires stored pregap sectors.", nameof(storedPregapSourceOffset));
        if (storedPregapSectors > 0
            && (storedPregapSourceOffset is null
                || storedPregapSourceOffset < 0
                || storedPregapSourceOffset > dataSource.Length - checked(storedPregapSectors * storedSectorSize)))
            throw new ArgumentException("The stored pregap exceeds its source.", nameof(storedPregapSourceOffset));

        if (pregapSubchannels is not null && pregapSubchannels.SectorCount > storedPregapSectors)
            throw new ArgumentException(OpticalPregapDiagnostics.PregapSubchannelsExceedStored, nameof(pregapSubchannels));
        PregapSubchannels = pregapSubchannels;
        StoredPregapMode = storedPregapMode ?? mode;
        StoredPregapUserDataOffset = storedPregapUserDataOffset ?? userDataOffset;
        if (StoredPregapUserDataOffset < 0 || StoredPregapUserDataOffset >= storedSectorSize)
            throw new ArgumentOutOfRangeException(nameof(storedPregapUserDataOffset));

        SessionNumber = sessionNumber;
        TrackNumber = trackNumber;
        Mode = mode;
        FirstSector = firstSector;
        SectorCount = sectorCount;
        StoredSectorSize = storedSectorSize;
        UserDataOffset = userDataOffset;
        UserDataLength = userDataLength;
        DataSource = dataSource;
        SourceOffset = sourceOffset;
        Indexes = new ReadOnlyCollection<OpticalTrackIndex>((indexes ?? []).OrderBy(index => index.Number).ToArray());
        PregapSectors = pregapSectors;
        PostgapSectors = postgapSectors;
        Flags = new ReadOnlyCollection<string>((flags ?? []).ToArray());
        CatalogNumber = catalogNumber;
        Isrc = isrc;
        SubchannelSource = subchannelSource;
        SubchannelSourceOffset = subchannelSourceOffset;
        SubchannelBytesPerSector = subchannelBytesPerSector;
        StoredPregapSectors = storedPregapSectors;
        StoredPregapSourceOffset = storedPregapSourceOffset;
        SubchannelStride = effectiveSubchannelStride;
    }

    public int SessionNumber { get; }
    public int TrackNumber { get; }
    public OpticalTrackMode Mode { get; }
    public long FirstSector { get; }
    public long SectorCount { get; }
    public int StoredSectorSize { get; }
    public int UserDataOffset { get; }
    public int UserDataLength { get; }
    public IMediaRandomAccessData DataSource { get; }
    public long SourceOffset { get; }
    public IReadOnlyList<OpticalTrackIndex> Indexes { get; }
    public long PregapSectors { get; }
    public long PostgapSectors { get; }
    public IReadOnlyList<string> Flags { get; }
    private static readonly IReadOnlyDictionary<string,string> EmptyMetadata = new ReadOnlyDictionary<string,string>(new Dictionary<string,string>());
    private IReadOnlyDictionary<string,string> _metadata = EmptyMetadata;
    public IReadOnlyDictionary<string,string> Metadata
    {
        get => _metadata;
        init => _metadata = new ReadOnlyDictionary<string,string>(new Dictionary<string,string>(value ?? EmptyMetadata,StringComparer.OrdinalIgnoreCase));
    }
    public string? CatalogNumber { get; }
    public string? Isrc { get; }
    public IMediaRandomAccessData? SubchannelSource { get; }
    public long SubchannelSourceOffset { get; }
    public int SubchannelBytesPerSector { get; }
    public long StoredPregapSectors { get; }
    public long? StoredPregapSourceOffset { get; }
    public int SubchannelStride { get; }
    public OpticalSubchannelStorage? PregapSubchannels { get; }
    public long StoredSubchannelPregapSectors => PregapSubchannels?.SectorCount ?? 0;
    public OpticalTrackMode StoredPregapMode { get; }
    public int StoredPregapUserDataOffset { get; }

    public bool HasSubchannels => SubchannelSource is not null;
    public bool IsAudio => Mode == OpticalTrackMode.Audio;

    public ValueTask<byte[]> ReadUserDataAsync(long relativeSector, CancellationToken cancellationToken = default) => SectorReader.ReadUserDataAsync(this, relativeSector, cancellationToken);
    internal bool HasStoredSubchannel(long relativeSector)
    {
        if (relativeSector < 0)
        {
            return PregapSubchannels is { } pregap &&
                relativeSector >= -pregap.SectorCount;
        }

        return HasSubchannels &&
            relativeSector < SectorCount;
    }

    internal int GetStoredSubchannelWidth(
        long relativeSector)
    {
        return relativeSector < 0
            ? PregapSubchannels?.BytesPerSector ?? 0
            : SubchannelBytesPerSector;
    }

    internal ValueTask ReadStoredSubchannelAsync(
        long relativeSector,
        Memory<byte> destination,
        CancellationToken cancellationToken)
    {
        if (!HasStoredSubchannel(relativeSector))
        {
            throw new ArgumentOutOfRangeException(
                nameof(relativeSector));
        }

        if (relativeSector < 0)
        {
            OpticalSubchannelStorage pregap =
                PregapSubchannels!;

            if (destination.Length != pregap.BytesPerSector)
            {
                throw new ArgumentException(
                    OpticalPregapDiagnostics.InvalidSubchannelLength,
                    nameof(destination));
            }

            return pregap.Source.ReadExactlyAsync(
                pregap.GetOffset(
                    relativeSector + pregap.SectorCount),
                destination,
                cancellationToken);
        }

        if (destination.Length != SubchannelBytesPerSector)
        {
            throw new ArgumentException(
                OpticalPregapDiagnostics.InvalidSubchannelLength,
                nameof(destination));
        }

        return SubchannelSource!.ReadExactlyAsync(
            checked(
                SubchannelSourceOffset +
                relativeSector * SubchannelStride),
            destination,
            cancellationToken);
    }

    internal OpticalTrackMode GetStoredMode(
        long relativeSector)
    {
        return relativeSector < 0
            ? StoredPregapMode
            : Mode;
    }

    internal int GetStoredUserDataOffset(
        long relativeSector)
    {
        return relativeSector < 0
            ? StoredPregapUserDataOffset
            : UserDataOffset;
    }
}
