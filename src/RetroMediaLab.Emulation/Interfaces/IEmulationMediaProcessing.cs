using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Préparations de médias accessibles aux modules par le SDK et réalisées par MediaEngine.</summary>
/// <remarks>Les modules conservent les choix de formats, contraintes du cœur et répertoires de session.
/// Les types des bibliothèques médias restent encapsulés derrière ces contrats.</remarks>
public interface IEmulationMediaProcessing
{
    /// <summary>Ouvre une image ELF dans la limite fournie ; aucun flux ne reste ouvert après cet appel.</summary>
    bool TryReadElf(string path, int maximumImageBytes, [NotNullWhen(true)] out IEmulationElfImage? file);

    /// <summary>Encode les secteurs fournis dans leur ordre physique avec l'encodeur MFM du service média.</summary>
    IReadOnlyList<bool> EncodeMfmTrack(int cylinder, int head, IReadOnlyList<(int Number, byte[] Data)> sectors, IReadOnlyDictionary<string, int> attributes, uint bitCellTicks, uint indexTimeTicks)
        => throw new NotSupportedException();
    /// <summary>Ouvre une session GD-ROM ; l'appelant doit la libérer.</summary>
    Task<IEmulationGdRomDisc> OpenGdRomDiscAsync(string path, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    /// <summary>Ouvre une session optique ; l'appelant doit la libérer.</summary>
    Task<IEmulationOpticalDisc> OpenOpticalDiscAsync(string path, CancellationToken cancellationToken = default, bool includeCompanionAudio = false)
        => throw new NotSupportedException();
    /// <summary>Ouvre une session PCM ; l'appelant doit la libérer.</summary>
    Task<IEmulationPcmPlayback> OpenPcmPlaybackAsync(string path, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    /// <summary>Crée l'image vierge correspondant au format déclaré par le modèle du lecteur.</summary>
    Task CreateBlankDiskAsync(string path, string formatId, CancellationToken cancellationToken = default);
    /// <summary>Crée un disque et ses fichiers associés avec la géométrie déclarée et une préparation de volume facultative.</summary>
    Task CreateHardDiskAsync(string path, string formatId, RetroMediaLab.Emulation.HardDisks.DiskImageGeometry geometry, string? fileSystemId = null, CancellationToken cancellationToken = default, bool preallocate = false, bool overwrite = false);
    /// <summary>Ouvre un disque pour un cœur ; le propriétaire libère le résultat après sauvegarde et détachement.</summary>
    Task<IEmulationDiskImage> OpenDiskAsync(string path, bool writable = false, string? formatId = null, CancellationToken cancellationToken = default, IEmulationDriveMechanics? mechanics = null);
    /// <summary>Crée la mécanique commune d’un lecteur, indépendante de l’image qui y sera montée.</summary>
    IEmulationDriveMechanics CreateDriveMechanics(string device, bool hostAudio = false);
    /// <summary>Prépare le signal d'une tape UEF, CSW, WAV ou RAW sans exposer les types de MediaEngine au module.</summary>
    Task<EmulationTapeSignal> ReadTapeAsync(string path, CancellationToken cancellationToken = default, string? machineId = null, IReadOnlyDictionary<string, string>? parameters = null);
    /// <summary>Extensions d'images dans lesquelles le signal d'un enregistreur peut être conservé intégralement.</summary>
    IReadOnlyList<string> TapeRecordingExtensions { get; }
    /// <summary>Profils de mécanismes tape, disquette, disque dur et optique, possédés par MediaEngine.</summary>
    IReadOnlyList<string> MechanicalSoundProfiles(string device);
    /// <summary>Libellé technique invariant du profil sonore choisi.</summary>
    string MechanicalSoundProfileDisplayName(string profile);
    /// <summary>Bruit mécanique rendu par MediaEngine ; le consommateur possède l'horloge et la sortie audio. Les opérations sont définies dans EmulationMechanicalSoundConstants.</summary>
    short[] RenderMechanicalSound(string device, string operation, int sampleRate, int sampleCount, long offset, string? profile = null, double volumePercent = RetroMediaLab.Emulation.Constants.EmulationMechanicalSoundConstants.DefaultVolumePercent);
    double MechanicalSoundDurationSeconds(string device, string profile, string operation);
    short[] ProtectMechanicalAudioMix(IReadOnlyList<double> samples);
    /// <summary>Enregistre la bande complète via MediaEngine ; les échantillons restent empruntés pendant l'appel.</summary>
    Task WriteTapeAsync(string path, EmulationTapeSignal signal, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, string>? parameters = null);
    /// <summary>Extensions du catalogue, indexées par leur nom invariant, par exemple Iso ou Scp.</summary>
    IReadOnlyDictionary<string, string> FileExtensions { get; }
    /// <summary>Taille en octets d'un secteur optique brut.</summary>
    int RawOpticalSectorSize { get; }
    /// <summary>Taille en octets d'un secteur audio optique.</summary>
    int AudioSectorSize { get; }
    /// <summary>Taille en octets des sous-canaux optiques.</summary>
    int OpticalSubchannelSize { get; }

    /// <summary>Extracts the Q packet and verifies its CRC.</summary>
    bool TryDecodeOpticalSubchannelQ(ReadOnlySpan<byte> subchannels, Span<byte> packet);
    /// <summary>Convertit une capture SCP vers l'extension demandée par le module.</summary>
    /// <param name="sourcePath">Source empruntée, conservée intacte.</param>
    /// <param name="outputPath">Destination préparée et gérée par le module.</param>
    /// <param name="outputExtension">Extension ADF, ATR ou ST du catalogue, avec son point.</param>
    /// <param name="cancellationToken">Annulation transmise au convertisseur existant.</param>
    /// <returns>Attente de la conversion, sans démarrer de cœur.</returns>
    Task ConvertScpAsync(string sourcePath, string outputPath, string outputExtension, CancellationToken cancellationToken = default);
    /// <summary>Lit les lignes d'un CUE et conserve ses pistes et métadonnées sans ouvrir les fichiers déclarés.</summary>
    IEmulationCueSheet ReadCueSheet(IEnumerable<string> lines);
    /// <summary>Contrôle un fichier binaire unique avec pistes audio ou MODE1/2352, numérotées et indexées.</summary>
    /// <param name="sheet">Document retourné par ce service.</param>
    /// <param name="maximumTracks">Limite native choisie par le module.</param>
    /// <returns>Compatibilité de la disposition ; le module choisit son diagnostic en cas de refus.</returns>
    bool IsSingleBinaryRawAudioCue(IEmulationCueSheet sheet, int maximumTracks);
    /// <summary>Remplace le chemin du fichier unique sans modifier les pistes ou métadonnées du document source.</summary>
    IEmulationCueSheet WithSingleCueFile(IEmulationCueSheet sheet, string declaredPath);
    /// <summary>Écrit un document dans un flux emprunté qui reste ouvert après l'appel.</summary>
    Task WriteCueSheetAsync(IEmulationCueSheet sheet, Stream destination, CancellationToken cancellationToken = default);
    /// <summary>Prépare les fichiers du CUE et convertit leurs pistes WAVE en données audio brutes.</summary>
    /// <param name="sourceCue">CUE source emprunté.</param>
    /// <param name="stagedCue">CUE de destination appartenant à la session du module.</param>
    /// <param name="stageFile">Copie de session fournie par le propriétaire, retournant le chemin préparé.</param>
    /// <param name="unsupported">Diagnostic du module pour une piste WAVE qui n'est pas audio.</param>
    /// <param name="copyBufferBytes">Capacité du tampon de copie, en octets, choisie par le module.</param>
    /// <param name="cancellationToken">Annulation des lectures et écritures.</param>
    /// <returns>Attente de la préparation ; les flux créés par le traitement sont fermés dans finally.</returns>
    Task PrepareCueWaveFilesAsync(string sourceCue, string stagedCue, Func<string, string> stageFile, Func<Exception> unsupported, int copyBufferBytes, CancellationToken cancellationToken = default);
}
