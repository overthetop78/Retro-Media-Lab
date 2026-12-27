namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Accès disque commun aux émulateurs internes, relayé vers les lecteurs et écrivains de MediaEngine.</summary>
/// <remarks>Le cœur possède cette image, sérialise ses appels, la sauvegarde et la libère dans finally.
/// Une géométrie nulle est représentée par zéro ; elle n'est pas déduite d'une simple capacité.</remarks>
public interface IEmulationDiskImage : IDisposable, RetroMediaLab.Chips.Controllers.Common.Interfaces.IDiskSectors
{
    /// <summary>Mécanique du lecteur emprunté ; fermer cette image ne détruit pas un lecteur fourni.</summary>
    IEmulationDriveMechanics Mechanics { get; }
    string FormatId { get; }
    /// <summary>Chemin canonique du média ouvert, ou null pour une image sans fichier.</summary>
    string? SourcePath => null;
    bool HasChanges { get; }
    IReadOnlyDictionary<string, string> Metadata { get; }
    void UpdateMetadata(IReadOnlyDictionary<string, string> metadata);
    /// <summary>Paramètres matériels binaires conservés par le format, ou null lorsqu'ils sont absents.</summary>
    byte[]? ReadDeviceParameters() => Functions.EmulationDiskImageFunctions.ReadDeviceParameters(this);
    /// <summary>Prépare les paramètres matériels ; le format valide leur prise en charge et FlushAsync les publie.</summary>
    void WriteDeviceParameters(ReadOnlySpan<byte> parameters)
        => Functions.EmulationDiskImageFunctions.WriteDeviceParameters(this, parameters);
    /// <summary>Prépare une géométrie pour les écritures de formatage, sans remplir ni publier l'image.</summary>
    void PrepareBlockFormat(HardDisks.DiskImageGeometry geometry) => throw new NotSupportedException();
    /// <summary>Prépare les révolutions physiques depuis l'état actuel du média, sans accès mécanique.</summary>
    EmulationDiskTrack ReadTrack(int cylinder, int head, string encodingId, uint bitCellNanoseconds,
        uint indexTimeNanoseconds, IReadOnlyDictionary<string, int>? attributes = null)
        => throw new NotSupportedException();
    /// <summary>Prépare une piste selon l'encodage physique du contrat, sans exposer l'identifiant du moteur média.</summary>
    EmulationDiskTrack ReadTrack(int cylinder, int head, Enums.EmulationDiskTrackEncoding encoding,
        uint bitCellNanoseconds, uint indexTimeNanoseconds, IReadOnlyDictionary<string, int>? attributes = null)
        => ReadTrack(cylinder, head, Functions.EmulationDiskImageFunctions.EncodingId(encoding),
            bitCellNanoseconds, indexTimeNanoseconds, attributes);
    /// <summary>Transmet les impulsions réellement émises pendant une fenêtre d'écriture ; durées en nanosecondes.</summary>
    void WriteTrackWindow(int cylinder, int head, string encodingId, uint bitCellNanoseconds,
        uint indexTimeNanoseconds, uint startNanoseconds, uint durationNanoseconds,
        IReadOnlyList<uint> transitionOffsetsNanoseconds, IReadOnlyDictionary<string, int>? attributes = null,
        bool includeEndingInstant = false)
        => throw new NotSupportedException();
    /// <summary>Transmet une fenêtre d'écriture au relais SDK avec un encodage physique typé.</summary>
    void WriteTrackWindow(int cylinder, int head, Enums.EmulationDiskTrackEncoding encoding,
        uint bitCellNanoseconds, uint indexTimeNanoseconds, uint startNanoseconds, uint durationNanoseconds,
        IReadOnlyList<uint> transitionOffsetsNanoseconds, IReadOnlyDictionary<string, int>? attributes = null,
        bool includeEndingInstant = false)
        => WriteTrackWindow(cylinder, head, Functions.EmulationDiskImageFunctions.EncodingId(encoding),
            bitCellNanoseconds, indexTimeNanoseconds, startNanoseconds, durationNanoseconds,
            transitionOffsetsNanoseconds, attributes, includeEndingInstant);
    /// <summary>Écrit les données et leur marque lorsqu’elle est prise en charge par le fournisseur média.</summary>
    void WriteSector(long index, ReadOnlySpan<byte> data, bool deletedDataMark)
    {
        if (deletedDataMark) throw new NotSupportedException();
        WriteSector(index, data);
    }
    Task FlushAsync(CancellationToken cancellationToken = default);
    void FormatTrack(int cylinder, int head, IReadOnlyList<RetroMediaLab.Chips.Controllers.Common.Interfaces.IDiskSector> sectors,
        int? dataRate = null, bool? mfm = null) => throw new NotSupportedException();
}
