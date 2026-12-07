namespace RetroMediaLab.Chips.Controllers.Common.Interfaces;

/// <summary>Accès matériel aux secteurs ; ni mécanique, ni format de fichier, ni persistance.</summary>
public interface IDiskSectors : IDiskGeometry
{
    bool IsReadOnly { get; }
    long? FindSector(int cylinder, int head, int number);
    /// <summary>Ordre physique enregistré, identifiants dupliqués compris.</summary>
    IReadOnlyList<long> GetTrackSectors(int cylinder, int head);
    ValueTask<IDiskSector> ReadSectorAsync(long index, CancellationToken cancellationToken = default);
    void WriteSector(long index, ReadOnlySpan<byte> data);
    void WriteSector(long index, ReadOnlySpan<byte> data, bool deletedDataMark)
    {
        if (deletedDataMark) throw new NotSupportedException();
        WriteSector(index, data);
    }
}
