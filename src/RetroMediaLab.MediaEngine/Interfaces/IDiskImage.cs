using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.MediaEngine.Interfaces;

/// <summary>Géométrie et données d'un média, sans format de fichier, persistance ni mécanique.</summary>
/// <remarks>Le propriétaire du média conserve ses ressources ; le contrôleur emprunte cette interface.</remarks>
public interface IDiskImage
{
    int SectorSize { get; }
    long SectorCount { get; }
    long Cylinders { get; }
    int Heads { get; }
    int SectorsPerTrack { get; }
    bool IsReadOnly { get; }
    long? FindSector(int cylinder, int head, int number);
    /// <summary>Indices distincts des champs dans leur ordre physique enregistré, identifiants répétés compris.</summary>
    IReadOnlyList<long> GetTrackSectors(int cylinder, int head);
    ValueTask<MediaDiskSector> ReadSectorAsync(long index, CancellationToken cancellationToken = default);
    void WriteSector(long index, ReadOnlySpan<byte> data);
    void WriteSector(long index, ReadOnlySpan<byte> data, bool deletedDataMark)
    {
        if (deletedDataMark) throw new NotSupportedException();
        WriteSector(index, data);
    }
    void FormatTrack(int cylinder, int head, IReadOnlyList<MediaDiskSector> sectors,
        int? dataRate = null, bool? mfm = null) => throw new NotSupportedException();
}
