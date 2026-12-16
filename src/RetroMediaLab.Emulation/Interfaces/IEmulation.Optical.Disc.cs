using RetroMediaLab.Emulation.Contracts;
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
    byte ControlAddress => (byte)(IsAudio ? 1 : 0x41);
    IReadOnlyList<(int Number, long RelativeSector)> Indexes => [];
    bool IsAudio { get; }
    bool IsMode2 { get; }
}

/// <summary>Session optique possédée et libérée par son appelant.</summary>
public interface IEmulationOpticalDisc : IDisposable
{
    EmulationOpticalSubchannelProvenance
        GetFrameSubchannelProvenance(
            int trackIndex,
            long relativeSector)
        => throw new NotSupportedException();

    int FindTrack(long lba) => throw new NotSupportedException();
    void ReadDataSector(long lba, Span<byte> destination, Span<byte> subheader, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    int ReadAudio(int trackIndex, long sampleFrame, Span<short> destination, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    void ReadSubchannel(long lba, Span<byte> destination, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    IReadOnlyList<IEmulationOpticalTrack> Tracks { get; }
    string? MediaProfile => null;
    string FormatId { get; }
    bool IsBinCue { get; }
    bool AudioBigEndian { get; }
    Task PrecacheAsync(CancellationToken cancellationToken = default);
    ValueTask ReadFrameSubchannelAsync(int trackIndex, long relativeSector, uint frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    ValueTask ReadRawSectorAsync(int trackIndex, long relativeSector, uint frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    ValueTask ReadUserSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    ValueTask ReadStoredSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default);
    ValueTask<byte[]?> ReadSubchannelAsync(int trackIndex, long relativeSector, CancellationToken cancellationToken = default);
}
