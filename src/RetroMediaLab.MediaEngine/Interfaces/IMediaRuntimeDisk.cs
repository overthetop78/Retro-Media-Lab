using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.MediaEngine.Interfaces;

/// <summary>Image possédée par un runtime : accès physique ou sectoriel et publication par son écrivain de conteneur.</summary>
/// <remarks>Le propriétaire sérialise ses appels et libère l'image à l'arrêt. Les écritures restent en mémoire
/// jusqu'à FlushAsync ; une erreur conserve les changements pour une nouvelle tentative.</remarks>
public interface IMediaRuntimeDisk : IDiskImage, IDisposable
{
    /// <summary>Mécanique du lecteur, empruntée lorsqu’elle est fournie par l’appelant.</summary>
    IMediaDriveMechanics Mechanics { get; }
    string FormatId { get; }
    bool HasChanges { get; }
    IReadOnlyDictionary<string, string> Metadata { get; }
    void UpdateMetadata(IReadOnlyDictionary<string, string> metadata);
    /// <summary>Prépare une nouvelle géométrie bloc sans remplir ses secteurs ni publier de fichier.
    /// Les octets conservés restent accessibles ; les octets ajoutés restent indisponibles jusqu'à écriture.</summary>
    void PrepareBlockFormat(HardDiskGeometry geometry) => throw new NotSupportedException();
    /// <summary>Prépare les transitions d'une piste depuis son contenu courant, sans accès mécanique.</summary>
    /// <remarks>Les durées et les intervalles sont exprimés en nanosecondes. Les attributs appartiennent
    /// à l'encodeur demandé ; aucune puce ni machine n'est sélectionnée par ce service.</remarks>
    MediaFluxTrackData ReadTrack(int cylinder, int head, string encodingId, uint bitCellNanoseconds,
        uint indexTimeNanoseconds, IReadOnlyDictionary<string, int>? attributes = null)
        => throw new NotSupportedException();
    /// <summary>Applique les impulsions reçues pendant une fenêtre d'écriture sur la piste courante.</summary>
    /// <remarks>Les durées sont en nanosecondes. Seules les impulsions déjà émises sont fournies ;
    /// un conteneur ne pouvant préserver les champs résultants sera refusé lors de FlushAsync.</remarks>
    void WriteTrackWindow(int cylinder, int head, string encodingId, uint bitCellNanoseconds,
        uint indexTimeNanoseconds, uint startNanoseconds, uint durationNanoseconds,
        IReadOnlyList<uint> transitionOffsetsNanoseconds, IReadOnlyDictionary<string, int>? attributes = null,
        bool includeEndingInstant = false)
        => throw new NotSupportedException();
    Task FlushAsync(CancellationToken cancellationToken = default);
}
