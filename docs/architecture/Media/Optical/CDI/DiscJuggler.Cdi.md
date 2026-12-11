# DiscJuggler CDI — chantier indépendant du BBA

- [x] 1. Lecteur générique
  - [x] Créer `Images/Formats/Optical/DiscJuggler/DiscJugglerCdiConstants.cs`, `DiscJugglerCdiFormat.cs`, `DiscJugglerCdiDescriptorReader.cs` et `DiscJugglerCdiReader.cs` dans MediaEngine : lire les versions 2/3/3.5, préserver les pistes et contrôler les limites selon les références et contrats existants.
- [x] 2. Raccordements
  - [x] Modifier `Constants/OpticalImageFormatIds.cs`, `Constants/DiskImageFileExtensions.cs`, `Images/Reading/MediaRecognitionComposition.cs` et les catalogues/filtres existants identifiés : déclarer le format CDI en lecture seule et exposer ses pistes sans parseur concurrent.
  - [x] Modifier les raccordements optiques compatibles identifiés après examen : exploiter le lecteur MediaEngine ; documenter séparément les limites de démarrage MIL-CD, sans prétendre les corriger par une extension de fichier.
- [ ] 3. Validation ciblée
  - [x] Créer un banc temporaire sous `artifacts/cdi-validation` : versions, multisession, CDDA, Mode 1/2, sous-canaux, pregaps/postgaps et troncatures ; utiliser le CDI dcload réel et la comparaison Flycast conservée.
  - [x] Modifier `docs/architecture/DiscJuggler.Cdi.md` : résultats réels, conventions vérifiées et réserves, références et compilations ciblées.
  - [x] Supprimer `artifacts/cdi-validation`, `artifacts/cdi-build-release.log` et `artifacts/cdi-validation-run.log` après conservation des résultats définitifs dans `artifacts/cdi-results` ; conserver le CDI utilisateur.

Aucun commit sans autorisation. Le lot BBA reste distinct et inchangé.

## Demande intégrale

Il faut effectivement ajouter le support **DiscJuggler CDI dans MediaEngine**, indépendamment du chantier BBA.

J'ai vérifié l'arborescence GitHub. Les lecteurs Alcohol MDS, BIN/CUE, CHD, CloneCD, GDI et ISO disposent déjà de leurs propres dossiers.

Le nouvel emplacement sera donc :

```
src/RetroMediaLab.MediaEngine/
└── Images/Formats/Optical/
    └── DiscJuggler/
        ├── DiscJugglerCdiConstants.cs
        ├── DiscJugglerCdiFormat.cs
        ├── DiscJugglerCdiReader.cs
        └── DiscJugglerCdiDescriptorReader.cs
```

Il s'agit d'un lecteur d'images optiques générique, **pas d'un lecteur spécifique à Sega ou à la Dreamcast**. Il devra notamment conserver les sessions, pistes, pregaps, modes de secteurs et adresses LBA.

## **1. Références techniques**

Le CDI DiscJuggler possède ses métadonnées en fin de fichier, contrairement aux formats GDI et CUE qui utilisent un descripteur externe.

Il faudra prendre en charge les trois versions courantes :

| Version | Identifiant  |
| ------- | ------------ |
| CDI 2   | `0x80000004` |
| CDI 3   | `0x80000005` |
| CDI 3.5 | `0x80000006` |

Références : [documentation du format CDI](https://psx-spx.consoledev.net/dev/ps1/cdr/cdromfileformats/diskimages/?utm_source=chatgpt.com), [Aaru](https://github.com/aaru-dps/aaru?utm_source=chatgpt.com) et les lecteurs CDI utilisés par les émulateurs Dreamcast.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://psx-spx.consoledev.net\&sz=32)

psx-spx+2



## **2. Déclaration du format**

Dans `Constants/OpticalImageFormatIds.cs`, ajouter :

```
public const string DiscJugglerCdi = "optical-discjuggler-cdi";
```

Dans `Constants/DiskImageFileExtensions.cs`, ajouter l'extension `.cdi` en respectant la convention existante.

### `DiscJugglerCdiConstants.cs`

```
namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

internal static class DiscJugglerCdiConstants
{
    public const uint Version2 = 0x80000004;
    public const uint Version3 = 0x80000005;
    public const uint Version35 = 0x80000006;

    public const int FooterSize = 8;
    public const int MaximumSessions = 99;
    public const int MaximumTracks = 99;
    public const int LeadInSectors = 150;

    public static ReadOnlySpan<byte> TrackMarker =>
    [
        0x00, 0x00, 0x01, 0x00, 0x00,
        0x00, 0xFF, 0xFF, 0xFF, 0xFF
    ];

    public static bool IsSupportedVersion(uint version) =>
        version is Version2 or Version3 or Version35;
}
```

### `DiscJugglerCdiFormat.cs`

```
using System.Collections.Frozen;
using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

internal static class DiscJugglerCdiFormat
{
    public static readonly IReadOnlySet<string> Extensions =
        new[] { ".cdi" }
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public static string FormatId =>
        OpticalImageFormatIds.DiscJugglerCdi;

    public static bool CanRead => true;

    public static bool CanWrite => false;
}
```

La signature étant située en fin de fichier, ne pas utiliser la reconnaissance par signature d'en-tête habituelle.

## **3. Lecture du descripteur CDI**

J'ai également vérifié le [parseur CDI de Flycast](https://github.com/flyinghead/flycast/blob/master/core/deps/chdpsr/cdipsr.cpp?utm_source=chatgpt.com).

**Point important :** la signification du dernier entier du fichier change suivant la version.

- CDI 2 et 3 : position absolue du descripteur.
- CDI 3.5 : distance entre le descripteur et la fin du fichier.

Voici une implémentation C# proposée pour ce profil CDI, avec contrôle des limites, sans charger l'intégralité de l'image disque en mémoire.

### `DiscJugglerCdiDescriptorReader.cs`

```
using System.Text;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

internal sealed record CdiTrack(
    int SessionNumber,
    int TrackNumber,
    uint Mode,
    int SectorSize,
    long StartFrame,
    long Pregap,
    long Length,
    long TotalLength,
    long DataOffset);

internal sealed record CdiDescriptor(
    uint Version,
    int SessionCount,
    long DescriptorOffset,
    IReadOnlyList<CdiTrack> Tracks);

internal sealed class DiscJugglerCdiDescriptorReader
{
    public CdiDescriptor Read(
        string path,
        CancellationToken cancellationToken = default)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(
            stream, Encoding.ASCII, leaveOpen: true);

        if (stream.Length < 8)
            throw new InvalidDataException("Invalid CDI footer.");

        long footer = stream.Length - 8;
        stream.Position = footer;

        uint version = reader.ReadUInt32();
        uint offset = reader.ReadUInt32();

        if (!DiscJugglerCdiConstants.IsSupportedVersion(version))
            throw new NotSupportedException(
                $"Unsupported CDI version 0x{version:X8}.");

        long descriptorOffset =
            version == DiscJugglerCdiConstants.Version35
                ? stream.Length - offset
                : offset;

        if (descriptorOffset <= 0 ||
            descriptorOffset > footer - 2)
        {
            throw new InvalidDataException(
                "Invalid CDI descriptor offset.");
        }

        stream.Position = descriptorOffset;

        ushort sessions = reader.ReadUInt16();

        if (sessions == 0 ||
            sessions > DiscJugglerCdiConstants.MaximumSessions)
        {
            throw new InvalidDataException(
                "Invalid CDI session count.");
        }

        var tracks = new List<CdiTrack>();

        long dataOffset = 0;
        int trackNumber = 0;

        for (int session = 1; session <= sessions; session++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Ensure(reader, 2, footer);

            ushort count = reader.ReadUInt16();

            if (count > DiscJugglerCdiConstants.MaximumTracks
                - trackNumber)
            {
                throw new InvalidDataException(
                    "Invalid CDI track count.");
            }

            for (int index = 0; index < count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                CdiTrack track = ReadTrack(
                    reader,
                    footer,
                    version,
                    session,
                    ++trackNumber,
                    dataOffset);

                long bytes = checked(
                    track.TotalLength * track.SectorSize);

                if (bytes > descriptorOffset - dataOffset)
                {
                    throw new InvalidDataException(
                        "CDI track overlaps its descriptor.");
                }

                tracks.Add(track);
                dataOffset = checked(dataOffset + bytes);
            }

            Skip(reader,
                version == DiscJugglerCdiConstants.Version2
                    ? 12
                    : 13,
                footer);
        }

        if (tracks.Count == 0)
            throw new InvalidDataException("CDI contains no tracks.");

        return new CdiDescriptor(
            version, sessions, descriptorOffset, tracks);
    }

    private static CdiTrack ReadTrack(
        BinaryReader reader,
        long limit,
        uint version,
        int session,
        int number,
        long dataOffset)
    {
        if (ReadUInt32(reader, limit) != 0)
            Skip(reader, 8, limit);

        ReadMarker(reader, limit);
        ReadMarker(reader, limit);

        Skip(reader, 4, limit);

        Ensure(reader, 1, limit);
        int filenameLength = reader.ReadByte();

        Skip(reader, filenameLength, limit);
        Skip(reader, 19, limit);

        if (ReadUInt32(reader, limit) == 0x80000000)
            Skip(reader, 8, limit);

        Skip(reader, 2, limit);

        long pregap = ReadUInt32(reader, limit);
        long length = ReadUInt32(reader, limit);

        Skip(reader, 6, limit);

        uint mode = ReadUInt32(reader, limit);

        Skip(reader, 12, limit);

        long startFrame = ReadUInt32(reader, limit);
        long totalLength = ReadUInt32(reader, limit);

        Skip(reader, 16, limit);

        int sectorSize = ReadUInt32(reader, limit) switch
        {
            0 => 2048,
            1 => 2336,
            2 => 2352,
            4 => 2448,
            _ => throw new NotSupportedException(
                "Unsupported CDI sector size.")
        };

        if (mode > 2)
            throw new NotSupportedException(
                "Unsupported CDI track mode.");

        if (length <= 0 ||
            totalLength < checked(pregap + length))
        {
            throw new InvalidDataException(
                "Invalid CDI track dimensions.");
        }

        Skip(reader, 29, limit);

        if (version != DiscJugglerCdiConstants.Version2)
        {
            Skip(reader, 5, limit);

            if (ReadUInt32(reader, limit) == uint.MaxValue)
                Skip(reader, 78, limit);
        }

        return new CdiTrack(
            session,
            number,
            mode,
            sectorSize,
            startFrame,
            pregap,
            length,
            totalLength,
            dataOffset);
    }

    private static void ReadMarker(
        BinaryReader reader,
        long limit)
    {
        Ensure(reader, 10, limit);

        Span<byte> marker = stackalloc byte[10];
        reader.BaseStream.ReadExactly(marker);

        if (!marker.SequenceEqual(
                DiscJugglerCdiConstants.TrackMarker))
        {
            throw new InvalidDataException(
                "Invalid CDI track marker.");
        }
    }

    private static uint ReadUInt32(
        BinaryReader reader,
        long limit)
    {
        Ensure(reader, 4, limit);
        return reader.ReadUInt32();
    }

    private static void Skip(
        BinaryReader reader,
        long length,
        long limit)
    {
        Ensure(reader, length, limit);
        reader.BaseStream.Position += length;
    }

    private static void Ensure(
        BinaryReader reader,
        long length,
        long limit)
    {
        if (length < 0 ||
            reader.BaseStream.Position > limit - length)
        {
            throw new InvalidDataException(
                "Truncated CDI descriptor.");
        }
    }
}
```

## **4. Raccordement à MediaEngine**

Le lecteur doit implémenter `IMediaImageReader`, comme `GdiReader` et `AlcoholMdsReader`, et produire des `OpticalTrackDescriptor`.

### `DiscJugglerCdiReader.cs`

```
using System.Collections.Frozen;
using System.Globalization;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Reading.Recognition;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using RetroMediaLab.MediaEngine.Interfaces.Reading;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

public sealed class DiscJugglerCdiReader : IMediaImageReader
{
    private static readonly IReadOnlySet<string> SupportedFormatIds =
        new[] { OpticalImageFormatIds.DiscJugglerCdi }
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<MediaKind> SupportedMediaKinds =
        new[] { MediaKind.Optical }.ToFrozenSet();

    private static readonly IReadOnlySet<MediaRepresentationKind>
        SupportedRepresentationKinds =
            new[] { MediaRepresentationKind.OpticalTracks }
                .ToFrozenSet();

    private readonly DiscJugglerCdiDescriptorReader _reader = new();

    IReadOnlySet<string> IMediaImageReader.FormatIds =>
        SupportedFormatIds;

    IReadOnlySet<string> IMediaImageReader.Extensions =>
        DiscJugglerCdiFormat.Extensions;

    IReadOnlyList<ReadOnlyMemory<byte>> IMediaImageReader.Signatures =>
        [];

    IReadOnlySet<string> IMediaImageReader.AssociatedFileExtensions =>
        Array.Empty<string>().ToFrozenSet();

    IReadOnlySet<MediaKind> IMediaImageReader.MediaKinds =>
        SupportedMediaKinds;

    IReadOnlySet<MediaRepresentationKind>
        IMediaImageReader.RepresentationKinds =>
            SupportedRepresentationKinds;

    bool IMediaImageReader.SupportsFormatId(string formatId) =>
        SupportedFormatIds.Contains(formatId);

    ValueTask<bool> IMediaImageReader.CanReadAsync(
        MediaRecognitionContext context,
        CancellationToken cancellationToken)
    {
        if (context.RequestedFormatId is not null &&
            !SupportedFormatIds.Contains(context.RequestedFormatId))
        {
            return ValueTask.FromResult(false);
        }

        if (!DiscJugglerCdiFormat.Extensions.Contains(context.Extension))
            return ValueTask.FromResult(false);

        try
        {
            _reader.Read(
                context.Source.PrimaryPath,
                cancellationToken);

            return ValueTask.FromResult(true);
        }
        catch (Exception exception) when (
            exception is IOException
                or InvalidDataException
                or NotSupportedException
                or UnauthorizedAccessException
                or OverflowException)
        {
            return ValueTask.FromResult(false);
        }
    }

    Task<MediaImageDocument> IMediaImageReader.ReadAsync(
        MediaRecognitionContext context,
        CancellationToken cancellationToken)
    {
        var descriptor = _reader.Read(
            context.Source.PrimaryPath,
            cancellationToken);

        var source = new FileRandomAccessData(
            context.Source.PrimaryPath);

        var tracks = new List<OpticalTrackDescriptor>(
            descriptor.Tracks.Count);

        foreach (var track in descriptor.Tracks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool hasSubchannels = track.SectorSize == 2448;

            int payloadSize = hasSubchannels
                ? 2352
                : track.SectorSize;

            var mode = ResolveMode(track.Mode, payloadSize);

            var (userOffset, userLength) =
                ResolveUserWindow(mode);

            long firstSector = checked(
                track.StartFrame + track.Pregap -
                DiscJugglerCdiConstants.LeadInSectors);

            if (firstSector < 0)
                throw new InvalidDataException("Invalid CDI LBA.");

            long sourceOffset = checked(
                track.DataOffset +
                track.Pregap * track.SectorSize);

            long postgap = checked(
                track.TotalLength -
                track.Pregap -
                track.Length);

            tracks.Add(new OpticalTrackDescriptor(
                track.SessionNumber,
                track.TrackNumber,
                mode,
                firstSector,
                track.Length,
                track.SectorSize,
                userOffset,
                userLength,
                source,
                sourceOffset,
                [new OpticalTrackIndex(1, 0)],
                pregapSectors: track.Pregap,
                postgapSectors: postgap,
                storedPregapSectors: track.Pregap,
                storedPregapSourceOffset: track.Pregap > 0
                    ? track.DataOffset
                    : null,
                subchannelSource: hasSubchannels
                    ? source
                    : null,
                subchannelSourceOffset: hasSubchannels
                    ? checked(sourceOffset + payloadSize)
                    : 0,
                subchannelBytesPerSector: hasSubchannels
                    ? 96
                    : 0,
                subchannelStride: hasSubchannels
                    ? track.SectorSize
                    : 0));
        }

        var representation = new OpticalMediaImageRepresentation(
            tracks.Sum(track =>
                checked(track.SectorCount * track.UserDataLength)),
            tracks,
            associatedFiles: [context.Source.PrimaryPath]);

        var metadata = new Dictionary<string, string>(
            StringComparer.Ordinal)
        {
            ["version"] = $"0x{descriptor.Version:X8}",
            ["sessionCount"] = descriptor.SessionCount
                .ToString(CultureInfo.InvariantCulture),
            ["trackCount"] = tracks.Count
                .ToString(CultureInfo.InvariantCulture)
        };

        var document = new MediaImageDocument(
            context.Source,
            OpticalImageFormatIds.DiscJugglerCdi,
            MediaKind.Optical,
            representation,
            [],
            [],
            metadata);

        return Task.FromResult(document);
    }

    private static OpticalTrackMode ResolveMode(
        uint mode,
        int sectorSize) =>
        (mode, sectorSize) switch
        {
            (0, 2352) => OpticalTrackMode.Audio,
            (1, 2048) => OpticalTrackMode.Mode1Data2048,
            (1, 2352) => OpticalTrackMode.Mode1Raw2352,
            (2, 2336) => OpticalTrackMode.Mode2Data2336,
            (2, 2352) => OpticalTrackMode.Mode2Raw2352,

            _ => throw new NotSupportedException(
                $"Unsupported CDI mode {mode}/{sectorSize}.")
        };

    private static (int Offset, int Length) ResolveUserWindow(
        OpticalTrackMode mode) =>
        mode switch
        {
            OpticalTrackMode.Audio => (0, 2352),
            OpticalTrackMode.Mode1Data2048 => (0, 2048),
            OpticalTrackMode.Mode1Raw2352 => (16, 2048),
            OpticalTrackMode.Mode2Data2336 => (0, 2336),
            OpticalTrackMode.Mode2Raw2352 => (
                OpticalSectorConstants.Mode2RawUserDataOffset,
                OpticalSectorConstants.Mode2RawUserDataLength),

            _ => throw new NotSupportedException(
                $"Unsupported CDI track mode {mode}.")
        };
}
```

## **5. Intégration dans le reste du projet**

Rechercher tous les raccordements existants de `AlcoholMdsReader` et `OpticalImageFormatIds.AlcoholMds`, puis ajouter leurs équivalents CDI dans :

- Le registre des lecteurs.
- Le catalogue des formats.
- La reconnaissance des extensions.
- Les filtres d'ouverture de fichiers.
- L'explorateur de médias.
- Les formats optiques acceptés par les émulateurs compatibles.

Ne pas créer de second parseur CDI dans SegaEmu. Celui-ci doit exploiter les pistes fournies par MediaEngine.

## **6. Tests nécessaires**

| Fonctionnalité  | Validation               |
| --------------- | ------------------------ |
| CDI 2 / 3 / 3.5 | Reconnaissance           |
| Multisession    | Sessions et pistes       |
| CDDA            | Audio 2352 octets        |
| Mode 1          | 2048 / 2352 octets       |
| Mode 2          | 2336 / 2352 octets       |
| Sous-canaux     | 2448 octets              |
| Pregap          | Adresses et données      |
| Postgap         | Limites des pistes       |
| Image tronquée  | Rejet                    |
| dcload-ip       | Comparaison avec Flycast |

**Réserves :** le code proposé n'a pas été compilé. Il faudra notamment vérifier la normalisation FAD/LBA, les sessions ouvertes, les variantes Mode 2 et le format des sous-canaux sur de véritables images CDI. Ce premier lecteur couvre le profil classique utilisé par Flycast, pas nécessairement toutes les variantes DiscJuggler existantes.

Aucun commit avant ton autorisation.
Raccordements examinés : le filtre App utilise `Recognition.SupportedExtensions`, et `OpticalDiscSession` utilise la composition commune. Le catalogue reçoit une entrée CDI invariante (nom de format sans traduction). Aucun changement MIL-CD ni ajout aveugle à DreamcastDiscExtensions : le contrat GD-ROM actuel reste distinct.

## Vérifications techniques en cours

- Références : https://github.com/flyinghead/flycast/blob/master/core/deps/chdpsr/cdipsr.cpp et https://github.com/flyinghead/flycast/blob/master/core/imgread/cdi.cpp (versions classiques, offsets, StartFAD) ; https://github.com/aaru-dps/Aaru/blob/devel/Aaru.Images/DiscJuggler/Read.cs (sous-canaux 96 octets bruts entrelacés et Mode 2 sans forme fixe).
- Le CDI dcload original expose deux pistes CDDA (LBA 0 et 16875) et une piste Mode 2/2336 (LBA 45000, session 2). La disposition est donc compatible avec les deux zones attendues ; la réserve BBA précédente attribuant au CDI une absence de zones ne doit pas être généralisée à cette image.
- Le contrat générique conserve les 2336 octets Mode 2 (sous-en-tête XA inclus). `GdRomDisc` exige actuellement 2048 octets utilisateur et ne sait pas les extraire de cette piste. Un simple ajout d'extension dans SegaEmu serait donc insuffisant. Aucun format spécifique ou second parseur n'est ajouté dans SegaEmu ; le démarrage MIL-CD reste distinct.

## Résultats définitifs du lecteur générique

| Vérification | Debug | Release | Portée |
| --- | --- | --- | --- |
| Compilation MediaEngine | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement | Projet ciblé, pas de compilation globale |
| Contrôles fonctionnels | 172/172 | 172/172 | Même banc et mêmes données |
| Versions CDI 2, 3, 3.5 | OK | OK | Fixtures synthétiques, sept pistes par version |
| Sessions et session ouverte | OK | OK | Deux sessions avec pistes ; troisième session vide conservée dans sessionCount |
| CDDA, Mode 1 2048/2352, Mode 2 2336/2352 | OK | OK | Données stockées exactes et limites de piste |
| Secteurs 2448 / sous-canaux | OK | OK | 2352 + 96 octets bruts entrelacés, stride 2448 |
| Pregap / postgap / LBA | OK | OK | Lecture du pregap stocké, rejet au-delà des données, normalisation FAD moins 150 |
| Troncatures, mauvais offset, marqueur, dimensions, version | Rejet | Rejet | Aucun dépassement ni acceptation silencieuse |
| Registre / ouverture / lecture seule | OK | OK | Extension exposée ; aucune écriture CDI annoncée au catalogue |
| CDI dcload-ip réel | OK | OK | Trois pistes reconnues, bootstrap SEGA SEGAKATANA après huit octets XA |

Preuves conservées : `artifacts/cdi-results/build-Debug.log`, `build-Release.log`, `validation-Debug.log`, `validation-Release.log` et les deux JSON correspondants. Les noms de formats et extensions invariants restent communs ; aucune traduction artificielle ni duplication de ressources.

Comparaison dcload : l'image originale a déjà démarré dans Flycast (captures et rapport `artifacts/bba-lot2/results/dcload-flycast*`). Les adresses de pistes CDI sont normalisées selon le StartFAD du lecteur Flycast ; le premier secteur de données est lu et vérifié dans MediaEngine. **Aucune équivalence d'exécution ou validation réseau SegaEmu n'est revendiquée.** Son raccordement actuel refuse encore le Mode 2/2336 pour la lecture de données 2048 ; il reste à adapter dans un travail explicitement distinct du lecteur générique et du BBA, sans second parseur CDI.

Avant : aucune reconnaissance CDI dans MediaEngine. Après : ouverture et lecture génériques validées sur ces scénarios. Aucun gain de performances annoncé : ajout de format, sans comparaison de deux implémentations préexistantes ni campagne FPS.

Limites : seul le CDI dcload 3.5 est une image réelle utilisée ici. Les versions 2 et 3, les sous-canaux et postgaps ont été validés par fixtures ; la diversité des images DiscJuggler n'est pas couverte exhaustivement. Les profils supplémentaires (dont les sous-canaux Q16 du read mode 3) restent explicitement non pris en charge plutôt que mal interprétés. Aucun changement de production BBA, aucun ajout au mécanisme MIL-CD et aucun commit.

## Suite demandée — extraction XA, puis nomenclature

- [x] 4. Extraire les données XA dans MediaEngine, sans modifier MIL-CD
  - [x] Modifier `Constants/OpticalSectorConstants.cs`, `Images/Reading/Optical/OpticalSectorReader.cs` et créer `Images/Reading/Optical/OpticalSectorReader.Mode2.cs` : extraction explicite par taille de destination, contrôle des deux copies du sous-en-tête et du bit Form ; préserver les lectures de 2336 octets et les secteurs sans forme XA.
  - [x] Modifier `Images/Reading/Optical/OpticalDiscSession.cs` et `GdRomDisc.cs` : même extraction depuis le cache et accès par l'interface existante 2048 octets ; aucun changement du bootstrap ou de MIL-CD.
  - [x] Créer un banc temporaire `artifacts/cdi-xa-validation` : Form 1/Form 2 alternés, secteurs 2336/2352/2448, mauvais sous-en-têtes et tailles, secteur sans forme, intégrité des données stockées, accès préchargé et CDI réel ; conserver les résultats dans `artifacts/cdi-results`.
- [x] 5. Harmoniser les noms de fichiers
  - [x] Renommer les quatre fichiers `Images/Formats/Optical/DiscJuggler/DiscJugglerCdi*.cs` en `DiscJuggler.Cdi.Constants.cs`, `DiscJuggler.Cdi.Format.cs`, `DiscJuggler.Cdi.Reader.cs` et `DiscJuggler.Cdi.Descriptor.Reader.cs` ; actualiser les chemins documentaires, sans modifier la logique.
  - [x] Renommer dans MediaEngine les fichiers également concernés : `Constants/DiskImageFileExtensions.cs` → `Disk.Image.File.Extensions.cs`, `OpticalImageFormatIds.cs` → `Optical.Image.Format.Ids.cs`, `OpticalSectorConstants.cs` → `Optical.Sector.Constants.cs`, `Images/Formats/ImageFormatCatalog.cs` → `Image.Format.Catalog.cs`, `Images/Reading/MediaRecognitionComposition.cs` → `Media.Recognition.Composition.cs`, `Images/Reading/Optical/OpticalSectorReader.cs` → `Optical.Sector.Reader.cs`, `OpticalSectorReader.Mode2.cs` → `Optical.Sector.Reader.Mode2.cs`, `OpticalDiscSession.cs` → `Optical.Disc.Session.cs`, `GdRomDisc.cs` → `GdRom.Disc.cs`. Vérifier les inclusions explicites avant déplacement ; seuls les chemins changent.
  - [x] Modifier ce rapport : résultats ciblés Debug/Release et limites de l'extraction ; supprimer `artifacts/cdi-xa-validation` et ses données temporaires après conservation des preuves.

Périmètre du renommage confirmé : tous les fichiers C# modifiés ou créés dans le lot actuel, BBA inclus. Les noms BBA comportent déjà les séparateurs fonctionnels (`Gaps.Dma.Read.cs`, `Rtl8139.Crc.Functions.cs`, tests compris) et seront conservés après vérification.


- [x] Renommer `docs/architecture/DiscJuggler.Cdi.md` en `DiscJuggler.Cdi.md` et `Bba.Lot2.9c55dac94.md` en `Bba.Lot2.9c55dac94.md` ; actualiser les liens des deux rapports et les commentaires dans `Gaps.Dma.Read.cs` / `Gaps.Dma.Write.cs`. Les journaux de mesures historiques restent inchangés.

## Extraction XA — validation finale

L'extraction est exclusivement dans MediaEngine (`Optical.Sector.Reader.Mode2.cs`). Le contrat existant acceptant un tampon de destination choisit explicitement 2048 octets (Form 1) ou 2324 (Form 2). Les deux copies du sous-en-tête doivent concorder et le bit 0x20 du sous-mode détermine la forme de chaque secteur. Les données commencent à 8 pour les secteurs stockés en 2336 octets, à 24 pour ceux en 2352/2448 ; EDC, ECC et sous-canaux sont exclus de la destination. Il ne s'agit pas d'une validation ni d'une réparation EDC/ECC.

Une demande 2048 sur Form 2, 2324 sur Form 1 ou un sous-en-tête incohérent est rejetée avant toute écriture dans le tampon. Les demandes historiques de 2336 octets, y compris les secteurs sans forme XA, restent intégrales. Le mode d'une piste n'est pas réécrit à partir de son premier secteur : deux formes peuvent alterner dans la même piste. Les secteurs stockés et la source restent inchangés.

`Optical.Disc.Session.cs` applique exactement la même extraction en lecture directe et après précache. `GdRom.Disc.cs` laisse sa méthode de lecture des données 2048 demander cette extraction à la session. Aucun traitement n'est ajouté dans SegaEmu ; aucune logique de bootstrap, BIOS ou MIL-CD n'est modifiée.

| Contrôle | Debug | Release |
| --- | --- | --- |
| Compilation ciblée MediaEngine | 0 erreur / 0 avertissement | 0 erreur / 0 avertissement |
| Extraction XA, limites et conservation | 61/61 | 61/61 |
| Form 1 / Form 2 alternés | 2048 / 2324 exacts | 2048 / 2324 exacts |
| Stockages 2336, 2352 et 2448 | OK | OK |
| Refus de troncature / sous-en-tête incohérent | OK, destination intacte | OK, destination intacte |
| Lecture 2336 et données stockées | Inchangées | Inchangées |
| Session directe / précachée | Identiques | Identiques |
| CDI dcload réel par ReadDataSectorAsync(45150) | Bootstrap 2048 correct | Bootstrap 2048 correct |

Avant cette étape, la requête 2048 du raccordement GD-ROM ne pouvait pas lire la piste 2336. Après, le bootstrap réel est lu et vérifié par cette même méthode. Le lancement complet de dcload, la validation réseau réelle et MIL-CD ne sont pas validés par ce contrôle. La réserve antérieure relative à l'extraction 2336 → 2048 est levée ; les réserves de démarrage et réseau restent distinctes. Aucun nouveau benchmark FPS ni nouveau gain de performances revendiqué.

Les résultats sont conservés dans `artifacts/cdi-results/xa-Debug.json`, `xa-Release.json` et leurs journaux, ainsi que les deux journaux de compilation XA. Les 172 contrôles du parseur CDI précédent n'ont pas été relancés : son contenu reste identique après renommage. Le banc XA couvre les nouvelles branches partagées. Référence du sous-mode XA : https://github.com/libyal/libodraw/blob/main/documentation/Optical%20disc%20RAW%20format.asciidoc .

Treize fichiers C# MediaEngine renommés ; leur contenu a été comparé octet par octet avant/après déplacement. Les sept fichiers de production et les deux tests BBA possèdent déjà la nomenclature par points. Aucun fichier hors du lot n'est renommé.

## Integration complete — plan suivant le lot BBA

Raccordements examines : `Media.Recognition.Composition.cs` enregistre ISO/BIN-CUE/GDI/MDS/CDI dans le meme registre. `MediaWritingComposition.cs` enregistre IsoWriter, BinCueWriter et GdiWriter ; MDS est actuellement un lecteur, pas un exemple de writer. `MediaConversionService` choisit les writers selon la representation et CanWrite ; `OpticalImageConversionService` l'utilise. `Image.Format.Catalog.cs` alimente les filtres et destinations de l'application. `OpticalMediaVisualizationProvider` fonctionne par representation, independamment du format. `ExplorerMediaChoicesPresenter` utilise directement sessions et pistes. Les fichiers sont explores par MediaEngine.Explorer puis MediaFileSystems.Exploration ; MediaFileSystems reference MediaAnalysis, qui n'a pas de dependance inverse. Chips reste sans reference vers ces bibliotheques.

L'exploration Mode 2 necessite une projection logique XA Form 1 de 2048 octets : le descripteur physique conserve ses 2336/2352 octets. L'extraction est deja dans OpticalSectorReader, jamais dans SegaEmu. Creation signifie produire le conteneur depuis une representation optique via le writer commun ; aucun editeur de systeme de fichiers concurrent n'est ajoute.

- [x] A. Cartographier les circuits existants
  - [x] Modifier `docs/architecture/DiscJuggler.Cdi.md` : chemins reels, dependances et distinction creation de conteneur/edition de systeme de fichiers ci-dessus.
- [x] B. Completer lecture et ecriture
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/DiscJuggler/DiscJuggler.Cdi.Descriptor.Reader.cs` et `DiscJuggler.Cdi.Reader.cs` : preserver indices, controle, ISRC, sous-canaux disponibles et dimensions ; ne pas tronquer les secteurs Mode 2.
  - [x] Creer `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/DiscJuggler/DiscJuggler.Cdi.Writer.cs` et `DiscJuggler.Cdi.Writer.Descriptor.cs` : writer atomique CDI 3.5 utilisant les contrats existants, sessions et pistes, pregaps et sous-canaux ; refuser les profils non representables sans perte silencieuse.
- [x] C. Raccorder conversion et interface
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Writing/MediaWritingComposition.cs` et `Images/Formats/Image.Format.Catalog.cs` : enregistrer le writer, destinations bidirectionnelles des formats optiques compatibles dans les circuits existants.
  - [x] Modifier `docs/architecture/DiscJuggler.Cdi.md` : preciser les chemins concrets des projections logiques, controles d'integrite et consommateurs GUI avant leurs modifications necessaires.
  - [x] Renommer `src/RetroMediaLab.MediaEngine/Contracts/Optical/OpticalTrackDescriptor.cs` en `Optical.Track.Descriptor.cs`, rendre la classe partial et creer `Optical.Track.Descriptor.FileSystem.cs` : projection explicite du contrat MediaFileSystems pour les blocs XA Form 1, reutilisant OpticalSectorReader ; conserver la lecture physique publique.
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Formats/RuntimeImageFormatCatalog.cs` et `CapabilityAwareImageFormatCatalog.cs` uniquement si leur composition necessite une declaration CDI supplementaire ; sinon documenter les raccordements generiques effectivement verifies sans modification inutile.
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/BinCue/BinCueWriter.cs` et le renommer `Bin.Cue.Writer.cs` : refuser les exports dont les adresses ou metadonnees CDI (CD-Text, postgap stocke) ne sont pas preservables par ce writer, sans inventer un profil GD-ROM.
  - [x] Modifier puis renommer `src/RetroMediaLab.MediaFileSystems/FileSystems/Iso9660/Iso9660FileSystemReader.cs` en `Iso9660.FileSystem.Reader.cs` : generaliser la resolution des extents absolus des sessions optiques, deja utilisee pour GD-ROM, sans deduire le type physique du disque ; verifier extraction synthetique multisession et CDI reel.
  - [x] Modifier puis renommer `src/RetroMediaLab.MediaEngine/Images/Formats/Common/Chd/ChdContainer.Codecs.cs` en `Chd.Container.Codecs.cs` : exposer en interne la verification ECC utilisant les calculs existants ; creer `Images/Reading/Optical/Optical.Sector.Integrity.cs` pour les resultats EDC/ECC des secteurs physiques, sans correction des donnees.
  - [x] Renommer `src/RetroMediaLab.App/Theme/Base/Views/Controls/Visualization/OpticalMediaView.xaml` et `.xaml.cs` en `Optical.Media.View.xaml` et `.xaml.cs`, et creer `Optical.Media.View.Sectors.cs` : consultation LBA bornee, contenu hexadecimal du secteur et sous-canaux disponibles, textes de la base commune existante.
  - [x] Renommer `src/RetroMediaLab.App/Services/DiskImages/Visualization/MediaVisualizationController.cs` en `Media.Visualization.Controller.cs`, creer `Media.Visualization.Controller.Optical.cs` : brancher les demandes de secteurs sur OpticalSectorReader et l'analyse commune, annuler les lectures lors du changement de media/dechargement ; aucun parseur CDI dans App.
  - [x] Renommer `src/RetroMediaLab.App/Presenters/Visualization/OpticalMediaInspectorPresenter.cs` en `Optical.Media.Inspector.Presenter.cs` : renseigner les types audio/donnees et indices a partir du descripteur commun.
  - [x] Modifier `DiscJuggler.Cdi.Writer.cs` et `DiscJuggler.Cdi.Writer.Descriptor.cs` : materialiser le lead-in initial de 150 secteurs prevu par CDI, sans perdre les pregaps deja presents ; comparer le descripteur canonique a libmirage/Aaru, independamment du lecteur RML.
  - [x] Modifier puis renommer `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/Iso/IsoWriter.cs` en `Iso.Writer.cs` : ne pas qualifier silencieusement de lossless la suppression d'un pregap stocke.
  - [x] Creer `Images/Conversion/Optical/Optical.Iso.Representation.Converter.cs` et l'enregistrer dans `MediaConversionComposition.cs` et `OpticalImageConversionService.cs` : export ISO d'une unique piste 2048 compatible avec declaration explicite des pertes de structure, sans choisir arbitrairement une piste parmi plusieurs.
  - [x] Modifier puis renommer `Images/Conversion/MediaConversionService.cs` en `Media.Conversion.Service.cs` : exposer la preparation existante avant ecriture pour consulter ses pertes, reutiliser la meme preparation lors de la conversion.
  - [x] Modifier puis renommer `src/RetroMediaLab.App/Controllers/MainWindow/ConversionTabController.cs` en `Conversion.Tab.Controller.cs` et `Services/Conversion/ConversionBatchExecutor.cs` en `Conversion.Batch.Executor.cs` : reutiliser la confirmation et les textes de pertes existants pour CDI, presenter les diagnostics du convertisseur dans le journal ; aucun circuit de conversion concurrent.
  - [x] Modifier `src/RetroMediaLab.App/Resources/00-Base/Conversion.resx` et `Resources/<culture>/Conversion.resx` pour toutes les cultures existantes : trois messages Conversion.OpticalLoss.Gaps/Subchannels/Metadata via Argos local, tokens ISO et noms techniques preserves ; modifier Conversion.Batch.Executor.cs et Conversion.Tab.Controller.cs pour localiser ces identifiants avant affichage.
  - [x] Modifier puis renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Media/CdDrive.cs` en `Cd.Drive.cs`, `Media/SegaBoard.Media.cs` en `Sega.Board.Media.cs`, `Services/ManagedCore.cs` en `Managed.Core.cs` et `Constants/CoreConstants.cs` en `Core.Constants.cs` : autoriser CDI sur le chemin Mega-CD qui utilise deja OpenOpticalDiscAsync du SDK ; conserver les autres moteurs natifs selon leurs capacites reelles, sans annoncer CDI lorsqu'ils ont leur propre lecteur incompatible.
  - [x] Renommer `src/RetroMediaLab.MediaEngine/Images/Conversion/Optical/OpticalImageConversionService.cs` en `Optical.Image.Conversion.Service.cs`, `Images/Conversion/MediaConversionComposition.cs` en `Media.Conversion.Composition.cs` et `Images/Writing/MediaWritingComposition.cs` en `Media.Writing.Composition.cs` ; verifier tous les autres fichiers modifies du lot et actualiser les inclusions explicites eventuelles, sans modifier les types.
  - [x] Modifier `src/RetroMediaLab.App/Presenters/Visualization/Optical.Media.Inspector.Presenter.cs` : fournir au modele graphique une etendue en secteurs LBA et non la longueur logique en octets ; verifier les consommateurs renderer/inspecteur sans changer les algorithmes de rendu.
  - [x] Modifier `src/RetroMediaLab.App/Services/DiskImages/Visualization/Media.Visualization.Controller.Optical.cs` : absorber uniquement la fermeture d'une source deja annulee lors d'un changement de media.
  - [x] Modifier `Optical.Media.View.xaml`, `Optical.Media.View.xaml.cs` et `Optical.Media.Inspector.Presenter.cs` dans leurs dossiers App : reutiliser les libelles Explorer.Session/Track/Layers/Faces existants, masquer les libelles dont le selecteur est masque et adapter le padding des boutons compacts pour garder leurs glyphes visibles dans le theme reel.
- [x] D. Valider les usages demandes
  - [x] Creer les seuls bancs temporaires sous `artifacts/cdi-integration` : versions 2/3/3.5, aller-retour donnees et structure, refus des pertes, exploration physique/logique et extraction, raccordements UI et montage ; reutiliser les tests optiques existants affectes.
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.cs` : exposer les sous-canaux entrelaces pour les lecteurs emules en conservant la lecture physique Q16 et dimensionner le cache selon SubchannelBytesPerSector (16 ou 96) ; Q sur le bit 6 selon libmirage, aucun autre canal reconstruit.
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/GdRom.Disc.cs` : extraire 2352 octets des secteurs 2368 comme des 2448, et utiliser les sous-canaux runtime normalises.
  - [x] Modifier puis renommer `src/RetroMediaLab.Emulation/Services/EmulationMediaProcessingService.Optical.cs` en `Emulation.Media.Processing.Service.Optical.cs` : relayer la normalisation commune, sans traitement CDI dans l'emulateur ; verifier les consommateurs GD-ROM et Mega-CD.
  - [x] Modifier le banc temporaire `artifacts/cdi-integration/ui/Cdi.Ui.Validation.cs` : verifier la lecture brute et les bits Q pour Q16 en direct, apres precache et via SDK ; lancer seulement ce controle apres les validations generales acquises.
  - [x] Modifier `docs/architecture/DiscJuggler.Cdi.md` avec les resultats et reserves verifies ; conserver les preuves utiles sous `artifacts/cdi-integration-results`.
  - [x] Supprimer `artifacts/cdi-integration` et ses seuls artefacts temporaires apres validation.
Reference du descripteur : https://psx-spx.consoledev.net/dev/ps1/cdr/cdromfileformats/diskimages/#cdrom-disk-images-cdi-discjuggler ; comparaison aux lecteurs Flycast et libmirage pour les variantes historiques. Aucun commit.

Constat du CDI reel : piste de donnees a LBA 45000, racine ISO declaree a 45023. Le lecteur ISO la traitait comme une adresse relative et retournait un repertoire vide. Le profil physique reste CD/XA ; cette disposition n'en fait pas un GD-ROM. La resolution doit utiliser les adresses du volume optique, pas son nom de format.

Raccordement des consommateurs : le SDK OpenOpticalDiscAsync accepte tout lecteur optique enregistre. Le Mega-CD de SegaEmu l'utilise deja mais filtrait CDI par extension. Le lecteur Saturn actuel est un parseur historique dans Chips ; aucun parseur CDI ne lui sera ajoute, aucune dependance MediaEngine vers Chips ou inverse n'est creee. Les moteurs natifs restent limites aux formats qu'ils prennent effectivement en charge.


## Bilan actuel — intégration générique CDI

Ce bilan remplace les limites des étapes historiques ci-dessus lorsqu'elles sont explicitement levées ici. Le CDI est un conteneur optique générique ; aucune détection particulière de dcload-ip n'est ajoutée.

La lecture couvre les versions 2, 3 et 3.5. Le writer commun produit du CDI 3.5 atomiquement, avec sessions, pistes, indices, contrôles, ISRC, catalogue et sous-canaux disponibles. Le lead-in initial de 150 secteurs est matérialisé sans supprimer le pregap existant. Les profils CD compatibles et DVD Mode 1/2048 explicites sont acceptés ; un GD-ROM n'est jamais réétiqueté CD. Les métadonnées physiques déterminent CD/DVD, indépendamment du mode Audio/Mode 1/Mode 2-XA des pistes.

L'écriture et les conversions utilisent `Media.Writing.Composition.cs`, `Media.Conversion.Composition.cs`, `Media.Conversion.Service.cs` et `Optical.Image.Conversion.Service.cs`. Le catalogue expose CDI aux circuits existants. Les conversions incompatibles sont refusées ; l'export ISO compatible déclare les pertes de gaps, sous-canaux et métadonnées avant confirmation utilisateur. Aucun choix arbitraire d'une piste parmi plusieurs n'est effectué. La création utilise une représentation optique existante : aucun éditeur de système de fichiers depuis des dossiers n'a été ajouté.

La projection logique XA Form 1 réutilise l'extraction commune de MediaEngine. Le lecteur ISO de MediaFileSystems résout les extents absolus des sessions optiques, sans déduire un profil GD-ROM de leurs adresses. L'explorateur peut ainsi parcourir et extraire les fichiers du CDI réel. MediaFileSystems conserve son appel à MediaAnalysis ; Chips reste indépendant de ces bibliothèques.

Le composant existant `Optical.Media.View` permet de consulter les pistes, un LBA, les octets et sous-canaux ainsi que l'intégrité EDC/ECC disponible, sans réparer les données. Le modèle graphique reçoit désormais une longueur en secteurs, au lieu d'une longueur en octets. La capture conservée utilise le composant réel et les ressources de RML dans un hôte WPF isolé, avec quatre octets synthétiques ; elle ne représente pas une capture de l'application complète ni du contenu du CDI. Les fenêtres et le dispatcher de cet hôte ont été fermés dans les blocs finally.

Les trois nouveaux messages de pertes sont présents dans la base et les 29 cultures. Traduction via Argos, puis révision du français et de l'allemand. Les noms techniques invariants ne sont pas dupliqués comme traductions.

### Résultats effectivement obtenus

| Vérification | Debug | Release |
| --- | --- | --- |
| Banc CDI : aller-retour, versions historiques, conversions, exploration et image réelle | 15 scénarios réussis | 15 scénarios réussis |
| Tests optiques existants affectés | 8/8 | 8/8 |
| SDK optique, adaptateur Mega-CD, composant WPF et ressources | OK | OK |
| Q16 : physique intact, Q entrelacé exact, SDK direct/précaché et lecture brute GD-ROM | OK | OK |
| Sous-canaux 96 octets : lecture directe/précachée préservée | OK | OK |

Un oracle de descripteur distinct du lecteur RML a également validé les 15 images CDI 3.5 produites, selon les structures libmirage/Aaru. Ce n'est pas une validation par l'application DiscJuggler originale. Les compilations ciblées Debug/Release nécessaires à ces contrôles ont réussi ; aucune campagne des 24 modules ni nouveau benchmark FPS n'a été exécuté. Les durées de banc (11 535,16 ms et 6 746,50 ms) ne constituent pas une mesure de gain.

Le contrôle Q16 a révélé une dimension de cache fixée à 96 octets. Le cache utilise désormais la largeur réellement stockée (16/96). La lecture physique conserve les 16 octets ; les consommateurs runtime reçoivent 96 octets entrelacés avec Q sur le bit 6 à partir des 12 premiers octets. Aucun canal P/R–W inconnu n'est reconstitué. Référence : libmirage, `mirage/fragment.c`, conversion Q16. Cette normalisation est dans MediaEngine, relayée par `Emulation.Media.Processing.Service.Optical.cs`, sans parseur CDI dans l'émulateur.

Preuves : `artifacts/cdi-integration-results/` (JSON, journaux Debug/Release, oracle, captures WPF, traductions et contrôles Q16). Le résultat réseau réel de dcload-ip est consigné séparément dans `Bba.Lot3.aa135946.md` ; la réserve historique de validation BBA est levée sur ce scénario.

### Limites conservées

Seule l'image dcload-ip 3.5 a servi d'image réelle ; versions 2/3, DVD et autres géométries utilisent des fixtures. La diversité des images DiscJuggler n'est donc pas couverte exhaustivement. La conservation du CD-Text est implémentée, mais aucun scénario de CD-Text non nul n'est revendiqué ici. Aucun gain de performances CDI n'est annoncé faute d'implémentation antérieure comparable.

Le SDK et l'adaptateur Mega-CD sont raccordés. Le lot ultérieur décrit dans [Optical.Readers.Sega.Acorn.md](Optical.Readers.Sega.Acorn.md) raccorde également SegaEmu Saturn au SDK et retire ses anciens parseurs ; Mega-CD et Dreamcast partagent la reconstruction brute MediaEngine. Les moteurs tiers portés restent hors périmètre : aucune compatibilité CDI universelle des machines n'est annoncée. Aucun algorithme de rendu ou nouveau système de conversion parallèle n'est ajouté. Aucun commit.
