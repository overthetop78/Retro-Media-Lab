namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Disposition physique décodée d'une piste, sans dépendance au conteneur.</summary>
public interface IEmulationOpticalTrack
{
    int TrackNumber { get; }
    int SessionNumber { get; }
    long FirstSector { get; }
    long SectorCount { get; }
    int StoredSectorSize { get; }
    int UserDataOffset { get; }
    int UserDataLength { get; }
    long PregapSectors { get; }
    long PostgapSectors { get; }
    long StoredPregapSectors { get; }
    bool HasSubchannels { get; }
    int LoopMode { get; }
    int LoopOffset { get; }
    bool IsAudio { get; }
    bool IsMode2 { get; }
}

/// <summary>Session optique possédée et libérée par son appelant.</summary>
public interface IEmulationOpticalDisc : IDisposable
{
    IReadOnlyList<IEmulationOpticalTrack> Tracks { get; }
    string FormatId { get; }
    bool IsBinCue { get; }
    bool AudioBigEndian { get; }
    Task PrecacheAsync(CancellationToken cancellationToken = default);
    ValueTask ReadStoredSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default);
    ValueTask<byte[]?> ReadSubchannelAsync(int trackIndex, long relativeSector, CancellationToken cancellationToken = default);
}
