# BBA et raccordement CD-ROM — suite de aa1359468

Aucun commit sans demande. Aucun benchmark Taxi 2 ni campagne générale relancé.

- [x] 1. Autoriser CDI dans SegaEmu
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/Constants/StorageConstants.cs` : ensemble DreamcastDiscExtensions composé des constantes Gdi, Cue, Chd, Cdi.
- [x] 1.1. Harmoniser le fichier de constantes
  - [x] Renommer `src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/Constants/StorageConstants.cs` en `Storage.Constants.cs`, sans modifier le type ni les valeurs.
- [x] 2. Séparer les profils physiques
  - [x] Modifier `Images/Formats/Optical/DiscJuggler/DiscJuggler.Cdi.Descriptor.Reader.cs` et `DiscJuggler.Cdi.Reader.cs` dans MediaEngine : décoder le Medium Type 0x0098 CD-ROM / 0x0038 DVD-ROM dans les en-têtes documentés, conserver le code brut, exposer mediaProfile indépendamment des modes de pistes. Contrôler la cohérence des déclarations et ne rien déduire du seul LBA 45000.
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/GdRom.Disc.cs` : accepter CD-ROM, conserver la validation des zones GD-ROM et transmettre le profil physique en respectant les métadonnées.
- [x] 3. Transmettre le profil via Emulation
  - [x] Modifier `src/RetroMediaLab.Emulation/Interfaces/IEmulationGdRomDisc.cs` et `Services/EmulationMediaProcessingService.GdRom.cs` : propriétés IsGdRom et IsXa relayées, sans dépendance Chips vers MediaEngine.
- [x] 4. Corriger le contrôleur optique
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs` : type, TOC, sessions, lead-out et limite de lecture selon le disque monté, préserver le comportement GD-ROM.
- [x] 5. Raccorder SegaEmu
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastDiscDrive.cs` : résolution du type à partir du contrat Emulation, sans parser CDI ni confondre CD-i et CDI.
- [x] 5.1. Harmoniser les autres fichiers touchés
  - [x] Renommer `src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs` en `GdRom.Media.cs`, `src/RetroMediaLab.Emulation/Interfaces/IEmulationGdRomDisc.cs` en `IEmulation.GdRom.Disc.cs`, `src/RetroMediaLab.Emulation/Services/EmulationMediaProcessingService.GdRom.cs` en `Emulation.Media.Processing.Service.GdRom.cs` et `DreamcastDiscDrive.cs` en `Dreamcast.Disc.Drive.cs` dans son dossier courant ; corriger les inclusions explicites si nécessaires, sans changer les types.
- [x] 6. Valider le raccordement avant optimisation DMA
  - [x] Modifier puis renommer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/GdRom/GdRomMediaTests.cs` en `GdRom.Media.Tests.cs` : contrôles autonomes type CD/GD, TOC, sessions, lead-out et limite de lecture ; réutiliser les contrôles existants concernés.
  - [x] Créer sous `artifacts/bba-lot3` les seuls fichiers de banc nécessaires : compilation ciblée des quatre projets Debug/Release, lancement dcload via BIOS réel et traces BBA/MAC/DHCP/ARP/RX/TX/IRQ ; fermer et libérer les ressources dans finally, résultats conservés séparément.
- [x] 7. Mesurer puis conserver ou retirer l'optimisation DMA
  - [x] Créer `artifacts/bba-lot3/dma/Gaps.Dma.Measure.cs` et `Gaps.Dma.Measure.csproj` : références avant modification puis protocole A/B/B/A, cinq fenêtres après chauffe par build, lecture/écriture 96 octets et empreintes des données ; conserver les DLL avant dans le banc temporaire seulement.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/GAPS/Services/Dma/Gaps.Dma.Read.cs` et `Gaps.Dma.Write.cs` : isoler le chemin Wrapped NoInlining, mesurer séparément avant/après Debug/Release et préserver les données.
- [x] 8. Poursuivre les anomalies RTL8139 puis la file RX
  - [x] Modifier `RTL8139/Interfaces/IRtl8139.cs`, `Services/Rtl8139.cs`, créer `Services/Pci/Rtl8139.Pci.Configuration.cs` et modifier `GAPS/Services/Bus/Gaps.Bus.Write.cs` : relayer les écritures PCI, identités et masques documentés (commande, status W1C, BAR, ligne IRQ), sans inventer une nouvelle traduction GAPS.
  - [x] Modifier `RTL8139/Interfaces/IRtl8139.Bus.cs`, `Contracts/Rtl8139.State.cs`, `Services/Rtl8139.cs`, `Services/Timing/Rtl8139.Timing.Timer.cs`, `Services/Control/Rtl8139.Control.Reset.cs`, `Services/Registers/Rtl8139.Register.Read.Dword.cs`, `Rtl8139.Register.Write.Dword.cs`, `Rtl8139.Register.Write.Byte.cs` et `Services/State/Rtl8139.Context.Restore.cs` : timer déterministe par échéances, horloge fournie par le bus, annulation inactif, reprise et restauration ; aucun timer mural ni thread.
  - [x] Modifier `Modem/Interfaces/IBba.Host.cs`, `ModemBbaPort.cs` dans Chips et `Hardware/Bba/Services/Bba.Timing.cs` dans SegaEmu : fournir la conversion de temps depuis l'horloge existante, sans modifier le SH-4.
  - [x] Modifier `RTL8139/Contracts/Rtl8139.Eeprom.State.cs`, `Constants/Rtl8139.Eeprom.Constants.cs`, `Services/Eeprom/Rtl8139.Eeprom.Command.cs`, `Rtl8139.Eeprom.Clock.cs`, `Services/Configuration/Rtl8139.Configuration.cs` et `Services/State/Rtl8139.Context.Capture.cs` / `Restore.cs` : EWEN/EWDS, WRITE/ERASE/WRAL/ERAL, lecture séquentielle et autoload des champs déjà modélisés, conservation de l'autorisation d'écriture dans les bits libres du champ Mode sérialisé (taille inchangée).
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Network/Realtek/RTL8139/Rtl8139.Tests.cs` : bus de test déterministe et contrôles PCI, échéances et EEPROM, restaurations en cours ; ne lancer que les contrôles concernés.
  - [x] Modifier ce rapport : réserver les réponses GAPS absentes/non alignées non documentées ; conserver le couplage réel du pont à son périphérique sans abstraction supplémentaire.
  - [x] Modifier le plan avant les optimisations TX et file RX : chemins et validations ci-dessous.
  - [x] Créer `artifacts/bba-lot3/measure/Bba.Path.Measure.cs` et `Bba.Path.Measure.csproj` : références RX/TX et allocations, même protocole A/B/B/A et empreintes des données ; copier les DLL avant dans le seul banc temporaire.
  - [x] Modifier `artifacts/bba-lot3/measure/Bba.Path.Measure.cs` : corriger TX pour suivre les quatre descripteurs successifs et verifier le nombre effectif de trames ; exclure les anciennes references TX A1.
  - [x] Modifier `RTL8139/Services/Transmit/Rtl8139.Transmit.Descriptor.cs` : dimensionner le tampon stackalloc à la longueur déjà validée du descripteur, sans modifier la taille maximale ni le PCM/réseau ; garder uniquement si les mesures sont favorables.
  - [x] Renommer `src/RetroMediaLab.Chips/Controllers/Sega/Modem/ModemBbaPort.cs` en `Modem.Bba.Port.cs` et `Machines/Dreamcast/DreamcastStateSerializer.Contracts.cs` en `Dreamcast.State.Serializer.Contracts.cs`, sans changer leurs types.
  - [x] Modifier `Hardware/Bba/Services/Bba.Network.Receive.cs`, `Bba.Timing.cs` et `Bba.Control.cs` : file bornée de capacité inchangée, tampons réutilisés, appel device.Receive hors verrou et protection des reprises après reset ; interpréter les rejets sans réinjecter un paquet déjà compté comme perdu par la puce.
  - [x] Modifier `Hardware/Bba/Services/Bba.Context.cs` et `Machines/Dreamcast/DreamcastStateSerializer.Contracts.cs` : sauvegarder la file déjà reçue et la phase de son événement dans une nouvelle version V63, restaurer les états anciens sans file comme précédemment ; aucune perte des paquets déjà acceptés dans les nouveaux états.
  - [x] Modifier le banc `artifacts/bba-lot3/measure/Bba.Path.Measure.cs` : contrôles queue pleine, ordre, mutation de la source, pause RX, reset réentrant et sauvegarde/restauration de la file ; mesurer RX avant/après Debug/Release, puis valider dcload après les changements qui affectent son chemin.

- [x] 9. Documenter et nettoyer
  - [x] Modifier `docs/architecture/Bba.Lot3.aa135946.md` : résultats, mesures et réserves vérifiés ; supprimer les seuls bancs temporaires `artifacts/bba-lot3` après conservation des preuves utiles.

- [x] 10. Intégration CDI complète selon les circuits existants (ajout utilisateur, à la suite)
  - [x] Modifier `docs/architecture/DiscJuggler.Cdi.md` : tracer les raccordements des autres formats optiques pour lecture, écriture, conversion, visualisation pistes/secteurs et explorateur ; préciser les responsabilités et appels MediaEngine → MediaFileSystems → MediaAnalysis réellement utilisés.
  - [x] Créer `src/RetroMediaLab.MediaEngine/Images/Formats/Optical/DiscJuggler/DiscJuggler.Cdi.Writer.cs` : écriture CDI dans le circuit commun, sans dégrader sessions, pistes, données, gaps ou sous-canaux ; définir les limites du format à partir des références.
  - [x] Modifier `docs/architecture/DiscJuggler.Cdi.md` : inscrire les chemins exacts des registres, convertisseurs et consommateurs identifiés avant de les modifier, puis les validations ciblées et le nettoyage des seuls instruments temporaires.

## Demande intégrale

# **Corrections du commit&#x20;**`aa135946`

Le [commit actuel](https://github.com/overthetop78/Retro-Media-Lab/commit/aa1359468e3c837bec47afe9c34836c9eea13600?utm_source=chatgpt.com) contient bien le lecteur CDI, l'extraction Mode 2/XA et les premières corrections du RTL8139/GAPS.

Il reste à corriger le raccordement des images CD-ROM dans SegaEmu pour reprendre les tests réseau, puis à terminer les corrections et optimisations du BBA.

## **1. Autoriser les images CDI dans SegaEmu**

Fichier :

`src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/Constants/StorageConstants.cs`

**Code actuel :**

```
internal static IReadOnlySet<string> DreamcastDiscExtensions { get; } =
    new HashSet<string>(
        [CommonCoreHostFunctions.MediaProcessing.FileExtensions["Gdi"],
         CommonCoreHostFunctions.MediaProcessing.FileExtensions["Cue"],
         CommonCoreHostFunctions.MediaProcessing.FileExtensions["Chd"]],
        StringComparer.OrdinalIgnoreCase);
```

**Code complet de remplacement :**

```
internal static IReadOnlySet<string> DreamcastDiscExtensions { get; } =
    new HashSet<string>(
        [Gdi, Cue, Chd, Cdi],
        StringComparer.OrdinalIgnoreCase);
```

Les quatre constantes existent déjà dans cette classe. Inutile de rechercher leurs valeurs dans un dictionnaire.

## **2. Séparer les profils CD-ROM et GD-ROM**

Fichier :

`src/RetroMediaLab.MediaEngine/Images/Reading/Optical/GdRom.Disc.cs`

Actuellement, `OpenAsync()` refuse systématiquement les disques ne comportant pas de piste 3 à LBA 45000.

Le lecteur doit accepter les CD-ROM classiques ainsi que les GD-ROM, tout en conservant la validation spécifique des deux zones de densité pour ces derniers.

Il faut ensuite transmettre le profil physique du disque au contrôleur GD-ROM de la Dreamcast. Le format du fichier CDI ne détermine pas à lui seul ce profil.

### `GdRom.Disc.cs`**&#x20;— remplacer&#x20;**`OpenAsync()`

**Code actuel :**

```
public static async Task<GdRomDisc> OpenAsync(
    string path,
    CancellationToken cancellationToken = default)
{
    var session = await OpticalDiscSession.OpenAsync(
        path, cancellationToken).ConfigureAwait(false);

    bool transferred = false;

    try
    {
        if (!session.Tracks.Any(track => track.SessionNumber == 1) ||
            !session.Tracks.Any(track => track is
            {
                TrackNumber: 3,
                SessionNumber: 2,
                FirstSector: GdiConstants.HighDensityStartLba,
                IsAudio: false
            }))
            throw new InvalidDataException(
                "The image does not contain both GD-ROM density areas.");

        var disc = new GdRomDisc(session);
        transferred = true;
        return disc;
    }
    finally
    {
        if (!transferred)
            session.Dispose();
    }
}
```

**Code de remplacement :**

```
public static async Task<GdRomDisc> OpenAsync(
    string path,
    CancellationToken cancellationToken = default)
{
    var session = await OpticalDiscSession.OpenAsync(
        path, cancellationToken).ConfigureAwait(false);

    try
    {
        bool isGdRom =
            session.FormatId == OpticalImageFormatIds.Gdi ||
            session.Document.Metadata.GetValueOrDefault("mediaProfile")
                == GdiConstants.MediaProfile ||
            session.Tracks.Any(track => track is
            {
                TrackNumber: 3,
                SessionNumber: 2,
                FirstSector: GdiConstants.HighDensityStartLba,
                IsAudio: false
            });

        if (isGdRom)
        {
            if (!session.Tracks.Any(track => track.SessionNumber == 1) ||
                !session.Tracks.Any(track => track is
                {
                    TrackNumber: 3,
                    SessionNumber: 2,
                    FirstSector: GdiConstants.HighDensityStartLba,
                    IsAudio: false
                }))
            {
                throw new InvalidDataException(
                    "The image does not contain both GD-ROM density areas.");
            }
        }

        return new GdRomDisc(session);
    }
    catch
    {
        session.Dispose();
        throw;
    }
}
```

Ajouter également :

```
using RetroMediaLab.MediaEngine.Constants;
```

La détection par structure constitue un repli pour les conteneurs ne déclarant pas explicitement leur profil physique. Il faudra privilégier leurs métadonnées lorsqu'elles existent.

## **3. Transmettre le profil physique au contrôleur**

Le deuxième problème se trouve dans `GdRomMedia.cs`. Actuellement, **tout disque monté est déclaré GD-ROM**, même lorsqu'il s'agit d'un CD-ROM.

Il faut transmettre cette information depuis MediaEngine en passant par Emulation, sans introduire de dépendance directe entre Chips et MediaEngine.

### `GdRom.Disc.cs`

Ajouter cette propriété :

```
public bool IsGdRom { get; }
```

Remplacer :

```
private GdRomDisc(OpticalDiscSession session) =>
    _session = session;
```

Par :

```
private GdRomDisc(OpticalDiscSession session, bool isGdRom)
{
    _session = session;
    IsGdRom = isGdRom;
}
```

Dans la nouvelle méthode `OpenAsync()` donnée précédemment, remplacer :

```
return new GdRomDisc(session);
```

Par :

```
return new GdRomDisc(session, isGdRom);
```

### `RetroMediaLab.Emulation/Interfaces/IEmulationGdRomDisc.cs`

Ajouter au contrat :

```
bool IsGdRom { get; }
```

### `RetroMediaLab.Emulation/Services/EmulationMediaProcessingService.GdRom.cs`

Dans la classe privée `GdRom`, ajouter :

```
public bool IsGdRom => session.IsGdRom;
```

Cette propriété doit ensuite être utilisée par `DreamcastDiscDrive.MountDisk()` pour déterminer le type de disque transmis au contrôleur.

## **4. Corriger le type de disque, la TOC et les sessions**

Fichier :

`src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs`

Ce fichier contient trois comportements incorrects pour un CD-ROM :

- Le type de disque est systématiquement `GdRom`.
- La TOC suppose deux zones de densité.
- Le nombre de sessions est fixé à deux.

### **4.1. Remplacer le contrat&#x20;**`MountedDisc`

**Code actuel :**

```
internal sealed record MountedDisc(
    object Owner,
    GdRomMediaTrack[] Tracks,
    Func<int, Memory<byte>, bool> ReadData,
    Func<int, Memory<byte>, bool> ReadAudio,
    Func<int, Memory<byte>, bool> ReadRaw,
    Func<int, byte[]?>? ReadSubchannel);
```

**Nouveau code complet :**

```
internal sealed record MountedDisc(
    object Owner,
    GdRomMediaTrack[] Tracks,
    Func<int, Memory<byte>, bool> ReadData,
    Func<int, Memory<byte>, bool> ReadAudio,
    Func<int, Memory<byte>, bool> ReadRaw,
    Func<int, byte[]?>? ReadSubchannel,
    GdRomDiscType DiscType,
    uint LeadOutFad,
    int SessionCount);
```

### **4.2. Remplacer les deux surcharges de&#x20;**`Mount()`

**Nouveau code complet :**

```
public static void Mount(
    object owner,
    IReadOnlyList<GdRomMediaTrack> tracks,
    Func<int, Memory<byte>, bool> readData,
    Func<int, Memory<byte>, bool> readAudio,
    Func<int, Memory<byte>, bool> readRaw)
{
    Mount(
        owner, tracks,
        readData, readAudio, readRaw,
        null,
        GdRomDiscType.GdRom);
}

public static void Mount(
    object owner,
    IReadOnlyList<GdRomMediaTrack> tracks,
    Func<int, Memory<byte>, bool> readData,
    Func<int, Memory<byte>, bool> readAudio,
    Func<int, Memory<byte>, bool> readRaw,
    Func<int, byte[]?>? readSubchannel,
    GdRomDiscType discType = GdRomDiscType.GdRom)
{
    ArgumentNullException.ThrowIfNull(owner);
    ArgumentNullException.ThrowIfNull(tracks);
    ArgumentNullException.ThrowIfNull(readData);
    ArgumentNullException.ThrowIfNull(readAudio);
    ArgumentNullException.ThrowIfNull(readRaw);

    GdRomMediaTrack[] ordered =
        tracks.OrderBy(track => track.Number).ToArray();

    if (ordered.Length == 0 || ordered.Length > 99)
        throw new ArgumentException(
            "Invalid optical track count.", nameof(tracks));

    uint leadOut = discType == GdRomDiscType.GdRom
        ? GdRomEndFad
        : ordered.Max(track => track.EndFadExclusive);

    int sessionCount = ordered.Max(track => track.Session);

    var mounted = new MountedDisc(
        owner,
        ordered,
        readData,
        readAudio,
        readRaw,
        readSubchannel,
        discType,
        leadOut,
        sessionCount);

    CancelDiscSwap();

    Volatile.Write(
        ref _nullDriveDiscType,
        (int)GdRomDiscType.NoDisk);

    Volatile.Write(ref _disc, mounted);

    GdRomInterface.SetDisc();
}
```

### **4.3. Remplacer&#x20;**`GetDiscType()`

**Code actuel :**

```
public static GdRomDiscType GetDiscType() =>
    CurrentDisc is not null &&
    (_swapSchedulerId < 0 ||
     !Sh4DreamcastRuntime.Scheduler.IsScheduled(_swapSchedulerId))
        ? GdRomDiscType.GdRom
        : (GdRomDiscType)Volatile.Read(ref _nullDriveDiscType);
```

**Nouveau code complet :**

```
public static GdRomDiscType GetDiscType()
{
    MountedDisc? disc = CurrentDisc;

    if (disc is not null &&
        (_swapSchedulerId < 0 ||
         !Sh4DreamcastRuntime.Scheduler.IsScheduled(_swapSchedulerId)))
    {
        return disc.DiscType;
    }

    return (GdRomDiscType)Volatile.Read(ref _nullDriveDiscType);
}
```

### **4.4. Remplacer&#x20;**`GetToc()`

**Nouveau code complet :**

```
public static void GetToc(uint* toc, int area)
{
    Span<uint> entries = new(toc, 102);
    entries.Fill(uint.MaxValue);

    MountedDisc? disc = CurrentDisc;

    if (disc is null || area is not (0 or 1))
        return;

    bool isGdRom =
        disc.DiscType == GdRomDiscType.GdRom;

    if (!isGdRom && area == 1)
        return;

    GdRomMediaTrack? first = null;
    GdRomMediaTrack? last = null;

    foreach (GdRomMediaTrack track in disc.Tracks)
    {
        if (isGdRom &&
            (area == 0 ? track.Number >= 3 : track.Number < 3))
        {
            continue;
        }

        if (track.Number is < 1 or > 99)
            continue;

        first ??= track;
        last = track;

        entries[track.Number - 1] =
            TrackInfo(track.Control, track.StartFad);
    }

    if (first is not { } initial ||
        last is not { } final)
    {
        return;
    }

    entries[99] = TrackInfo(
        initial.Control,
        (uint)initial.Number << 16);

    entries[100] = TrackInfo(
        final.Control,
        (uint)final.Number << 16);

    uint leadOut = isGdRom && area == 0
        ? final.EndFadExclusive
        : disc.LeadOutFad;

    entries[101] = TrackInfo(4, leadOut);
}
```

### **4.5. Remplacer&#x20;**`GetSessionInfo()`

**Nouveau code complet :**

```
internal static void GetSessionInfo(byte* info, uint session)
{
    MountedDisc? disc = CurrentDisc;

    if (disc is null)
        return;

    info[0] = 2;
    info[1] = 0;

    byte track = 0;
    uint fad = 0;

    if (session == 0)
    {
        track = checked((byte)disc.SessionCount);
        fad = disc.LeadOutFad;
    }
    else
    {
        foreach (GdRomMediaTrack entry in disc.Tracks)
        {
            if (entry.Session != session)
                continue;

            track = checked((byte)entry.Number);
            fad = entry.StartFad;
            break;
        }
    }

    info[2] = track;
    info[3] = (byte)(fad >> 16);
    info[4] = (byte)(fad >> 8);
    info[5] = (byte)fad;
}
```

### **4.6. Corriger la limite de lecture**

Dans `ReadSectors()`, remplacer :

```
if (stopOnMiss && fad >= GdRomEndFad)
    return i;
```

Par :

```
if (stopOnMiss && fad >= disc.LeadOutFad)
    return i;
```

Il faudra vérifier le comportement du lead-out des CD-ROM à partir des informations de session du conteneur. La fin de la dernière piste constitue ici un repli, pas nécessairement la position exacte du lead-out physique.

## **5. Raccorder le type de disque dans SegaEmu**

Fichier : `DreamcastDiscDrive.cs`.

Le type `GdRomDiscType` existe déjà :

```
public enum GdRomDiscType
{
    CdDA = 0x00,
    CdRom = 0x10,
    CdRom_XA = 0x20,
    CdRom_Extra = 0x30,
    CdRom_CDI = 0x40,
    GdRom = 0x80,
    NoDisk = 0x1,
    Open = 0x2
}
```

Attention : `CdRom_CDI` désigne le standard CD-i de Philips, pas le conteneur DiscJuggler CDI.

Pour dcload-ip, il faut transmettre le type `CdRom_XA`.

Le contrat `IEmulationGdRomDisc` doit donc également exposer l'information Mode 2 issue de MediaEngine.

Dans `GdRom.Disc.cs`, ajouter :

```
public bool IsXa =>
    Tracks.Any(track => track.Mode is
        RetroMediaLab.MediaEngine.Enums.OpticalTrackMode.Mode2Data2336
        or RetroMediaLab.MediaEngine.Enums.OpticalTrackMode.Mode2FormMixData2336
        or RetroMediaLab.MediaEngine.Enums.OpticalTrackMode.Mode2Raw2352);
```

Dans `IEmulationGdRomDisc.cs`, ajouter :

```
bool IsXa { get; }
```

Dans `EmulationMediaProcessingService.GdRom.cs`, ajouter :

```
public bool IsXa => session.IsXa;
```

Dans `DreamcastDiscDrive.cs`, ajouter :

```
private static GdRomDiscType ResolveDiscType(GdRomDisc disc)
{
    if (disc.IsGdRom)
        return GdRomDiscType.GdRom;

    if (disc.IsXa)
        return GdRomDiscType.CdRom_XA;

    if (disc.Tracks.All(track => track.IsAudio))
        return GdRomDiscType.CdDA;

    return GdRomDiscType.CdRom;
}
```

**Remplacer l'appel actuel à&#x20;**`GdRomMedia.Mount()`**&#x20;par :**

```
GdRomMedia.Mount(
    disc,
    tracks,
    (frame, destination) => ReadSector(data, frame, destination),
    (frame, destination) => ReadSector(audio, frame, destination),
    (frame, destination) => ReadSector(raw, frame, destination),
    disc.Tracks.Any(track => track.HasSubchannels)
        ? frame => ReadSubchannel(disc, frame)
        : null,
    ResolveDiscType(disc));
```

Ce raccordement couvre les profils nécessaires à dcload-ip. L'identification exhaustive des profils CD Extra et CD-i reste distincte.

## **6. Reprendre le GAPS — optimisation DMA**

Les régressions mesurées sont importantes :

- Lecture Debug : 22,382 → 27,251 ns.
- Écriture Debug : 21,874 → 26,870 ns.
- Lecture Release : 4,675 → 6,015 ns.
- Écriture Release : 4,247 → 5,925 ns.

Il faut isoler le chemin lent du chemin rapide pour faciliter l'inlining par le JIT.

### `Gaps.Dma.Read.cs`

Remplacer intégralement le fichier par :

```
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ReadDma(
        ulong address,
        Span<byte> destination)
    {
        int offset = (int)(address & GapsRamMask);

        if (destination.Length <= GapsRamSize - offset)
        {
            Ram.AsSpan(offset, destination.Length)
                .CopyTo(destination);

            return;
        }

        ReadDmaWrapped(offset, destination);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ReadDmaWrapped(
        int offset,
        Span<byte> destination)
    {
        while (!destination.IsEmpty)
        {
            int length = Math.Min(
                destination.Length,
                GapsRamSize - offset);

            Ram.AsSpan(offset, length).CopyTo(destination);

            destination = destination[length..];
            offset = 0;
        }
    }
}
```

### `Gaps.Dma.Write.cs`

Remplacer intégralement le fichier par :

```
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteDma(
        ulong address,
        ReadOnlySpan<byte> source)
    {
        int offset = (int)(address & GapsRamMask);

        if (source.Length <= GapsRamSize - offset)
        {
            source.CopyTo(
                Ram.AsSpan(offset, source.Length));

            return;
        }

        WriteDmaWrapped(offset, source);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void WriteDmaWrapped(
        int offset,
        ReadOnlySpan<byte> source)
    {
        while (!source.IsEmpty)
        {
            int length = Math.Min(
                source.Length,
                GapsRamSize - offset);

            source[..length].CopyTo(
                Ram.AsSpan(offset, length));

            source = source[length..];
            offset = 0;
        }
    }
}
```

Le bouclage reste une hypothèse matérielle documentée. Cette optimisation ne change pas son comportement.

Conserver cette modification uniquement si les mesures démontrent une amélioration.

## **7. Validation et suite du chantier**

L'ordre des opérations doit maintenant être le suivant :

1. Appliquer le raccordement CD-ROM/GD-ROM.
2. Compiler MediaEngine, Emulation, Chips et SegaEmu en Debug et Release.
3. Démarrer l'image CDI dcload-ip avec le BIOS réel.
4. Vérifier la détection du BBA, la MAC, DHCP, ARP, RX/TX et IRQ.
5. Mesurer l'optimisation DMA proposée.
6. Revenir aux anomalies restantes du RTL8139 : PCI, timer, EEPROM, réception et transmission.
7. Optimiser la file de réception du BBA.

Ne pas relancer Taxi 2 ni l'intégralité des campagnes précédentes.

Les corrections proposées ci-dessus reposent sur les sources du commit `aa135946`. Elles n'ont toutefois pas été compilées ni exécutées. Le démarrage MIL-CD, les adresses de session et la fidélité des réponses du lecteur restent à valider avant de considérer le raccordement terminé. La méthode `ReadBootImageAsync()` demeure spécifique au GD-ROM ; elle ne doit pas servir à contourner le démarrage MIL-CD par le BIOS réel.

**Aucun commit sans autorisation.**
## Rectification utilisateur — classification physique

Le repli par piste 3/session 2/LBA 45000 est supprimé, y compris pour un profil inconnu. Aucune exception dcload. Les métadonnées physiques priment ; les modes de pistes servent séparément à déterminer XA/audio. Comparer le type retourné au BIOS avec Flycast. Référence : https://psx-spx.consoledev.net/dev/ps1/cdr/cdromfileformats/diskimages/#trackdisc-header-30hf-bytes-used-in-track-blocks-and-disc-info-block (Medium Type à 2Eh+F : 0098h CD-ROM, 0038h DVD-ROM). Le descripteur réel dcload contient 0098h dans les trois en-têtes de pistes et celui du disque.

## Demande supplémentaire conservée

Procéder comme pour les autres formats : lire et écrire le CDI, convertir vers et depuis CDI, visualiser pistes et secteurs, explorer fichiers et dossiers. Vérifier la chaîne existante de MediaFileSystems vers MediaAnalysis ; réutiliser celle des autres formats. Cette extension suit les tâches du lot en cours, sans abandon de celui-ci.

## Précision utilisateur — couverture complète du CDI

Le lot indépendant CDI doit couvrir les versions 2/3/3.5 en lecture, la création, les conversions bidirectionnelles avec contrôle des pertes, l'analyse (média, sessions, pistes, secteurs, pregaps/postgaps, modes, sous-canaux, intégrité), la visualisation physique, l'exploration logique (fichiers/dossiers, extraction et reconnaissance des systèmes de fichiers), le montage par les machines compatibles et les actions correspondantes de l'interface graphique. Examiner les raccordements réels BIN/CUE, GDI, ISO et Alcohol MDS dans tous les projets, respecter MediaEngine/MediaFileSystems/MediaAnalysis/Emulation/App, ne créer ni circuit parallèle ni duplication. Nommage par points. Ce lot ne bloque pas la reprise des contrôles BBA ; aucun commit sans demande.

## Validation du raccordement — résultats

Les quatre projets compilent Debug/Release, zéro erreur (avertissements existants conservés). Les neuf tests GD-ROM ciblés passent dans les deux builds : types CD, XA et GD-ROM, TOC, sessions, lead-out et limite de lecture. Un GDI de contrôle reste GD-ROM ; les profils CDI 2/3/3.5 avec Medium Type 0x98 sont CD/XA.

Avec le CDI original et le BIOS réel, dcload affiche HIT-0400, MAC 02:00:00:00:81:39, IP DHCP 192.168.50.100 et Idle. Après attente de l'ACK DHCP, la sonde ARP reçoit sa réponse : 3 TX et 3 RX, 1 réponse ARP, arrêt au 870e appel. Le premier banc envoyait ARP avant l'installation de l'adresse ; son échec ARP n'est pas attribué au RTL8139.

IRQ séparée, CPU arrêté : masques sauvegardés, RxOK activé, paquet reçu par le véritable callback de livraison BBA ; ISR RxOK, assertion GAPS/Holly bit 3 et effacement après acquittement vérifiés, puis masques restaurés. dcload lui-même laisse l'IMR désactivé et fonctionne en polling. Le rapport distingue ce contrôle de l'exécution applicative.

SegaEmu retourne CD-ROM XA, registre BIOS GD_SECTNUM=0x21 (type 0x20, statut 1). Comparaison de référence Flycast : son lecteur CDI fixe CD_M2 pour la piste Mode 2 ; `GuessDiscType` retourne CdRom_XA et `libGDR_GetDiscType` transmet ce type au lecteur (https://github.com/flyinghead/flycast/blob/master/core/imgread/cdi.cpp et common.cpp). L'image a aussi effectivement démarré dans Flycast lors du contrôle précédent. Le DLL libretro disponible n'exporte pas de lecture du registre GD-ROM : la valeur native 0x20 est établie par le code de référence, pas annoncée comme une mesure de ce registre dans le processus natif.

Preuves : `artifacts/bba-lot3-results/dcload-current.json`, `dcload-verified.log`, captures dcload de la première exécution, `profile-checks.json`, journaux de compilation et tests GD-ROM. Aucun contournement par ReadBootImageAsync, aucun programme injecté et aucune modification du démarrage MIL-CD.

## DMA — décision après mesure

Le premier A/B/B/A est conservé sous `initial-dma-*` mais exclu : référence du banc incorrecte et très forte dispersion. Le banc corrigé charge explicitement chaque DLL avant chaque passage et enregistre son SHA-256 ; A1=A2, B1=B2, A≠B vérifiés. Tiered compilation désactivée identiquement, cinq fenêtres de 5 millions d'appels après chauffe par passage, données identiques.

| Build | Opération 96 octets | Avant → après ns | Gain de coût |
| --- | --- | --- | --- |
| Debug | Lecture | 23,105 → 24,087 | −4,25 % |
| Debug | Écriture | 22,942 → 22,658 | +1,24 % |
| Release | Lecture | 4,928 → 3,302 | +33,01 % |
| Release | Écriture | 4,866 → 3,297 | +32,24 % |

Plages Debug lecture 22,044–26,336 avant / 22,302–27,373 après ; écriture 21,770–24,891 / 21,460–25,669. Aucun gain Debug revendiqué ; le faible écart lecture est publié. Les plages Release sont séparées (lecture 4,695–5,401 / 3,204–4,234 ; écriture 4,690–4,962 / 3,196–3,790). Optimisation conservée pour son bénéfice Release net. Empreintes RAM et données identiques et 65 tests DMA réussis par build ; pas de benchmark machine relancé.

Référence matérielle RTL8139C(L), Realtek rev. 1.6 : https://people.freebsd.org/~wpaul/RealTek/spec-8139c(160).pdf (TCTR/TimerInt §6, PCI §8). Le timer existant est masqué par RTL8139_TIMER, et l'EEPROM WRITE reste dans le mode none ; ces fonctions nécessitent une correction, pas une hypothèse GAPS.

## RTL8139 — PCI, timer et EEPROM

Les 24 contrôles RTL8139 réussissent en Debug et Release après corrections ; les projets d'intégration Sega recompilent également dans les deux builds. PCI : identité Realtek/Ethernet, masques de commande, BAR et W1C ; GAPS relaie les écritures. La traduction physique des BAR par le GAPS n'est pas réinventée. Le contrôle des spans empêche déjà l'accès mémoire hors tableau ; les réponses matérielles aux accès non alignés, non mappés ou sans périphérique restent à documenter plutôt que choisir une valeur arbitraire. Le lien du pont à son périphérique réel IRtl8139 reste en place, sans abstraction générique inutile.

Timer : horloge virtuelle fournie par le bus, aucun thread ni temps mural, compteur 32 bits, remise à zéro, échéance IRQ et acquittement, conservation de phase lors de l'arrêt/reprise, échéance restaurée et ligne IRQ rétablie après chargement. Les délais longs sont découpés selon la limite du scheduler hôte ; TimerInt=0 ne programme aucun événement. Le champ TctrBase existant conserve l'état, pas de changement de taille du contexte RTL. Les IRQ sont désactivées et les événements libérés lors de la destruction.

EEPROM : EWEN/EWDS, WRITE/ERASE/WRAL/ERAL, lecture séquentielle avec rebouclage et autoload des MAC/identités déjà modélisées. Le bit d'autorisation d'écriture occupe le bit libre 0x100 du champ Mode sérialisé ; taille et alignement inchangés. Reprise d'une écriture à mi-mot vérifiée trois fois. Les cycles analogiques de programmation EEPROM ne sont pas simulés ; aucune durée arbitraire n'est ajoutée. Référence : Microchip 93LC46/56/66, https://ww1.microchip.com/downloads/en/devicedoc/21712B.pdf .

Le résultat Receive=0 correspond ici à un débordement déjà enregistré dans RxMissed et l'ISR ; le réinjecter compterait plusieurs fois le même paquet. Un résultat négatif indique dans ce moteur un paquet non reçu (horloge/RX arrêté ou trame invalide). L'optimisation de file conservera cette consommation/rejet, avec contrôle de réentrance et sans supposer que tout résultat non positif est à rejouer.

## TX et file de reception

Banc corrige : chaque passage TX emet effectivement 504 096 trames, suivant les quatre descripteurs. Les premiers A1 TX (une seule trame) et A1 Release chargeant une DLL Debug sont exclus ; aucun gain ne repose sur eux. Les fichiers `path-summary.json` et les passages corriges conservent les empreintes des DLL et des resultats.

| Chemin | Debug avant → apres ns/trame | Release avant → apres ns/trame |
| --- | --- | --- |
| TX 96 octets | 10 134,508 → 10 073,410 (−0,60 %) | 115,562 → 41,847 (−63,79 %) |
| RX 96 octets | 10 386,053 → 10 392,433 (+0,06 %) | 102,026 → 105,494 (+3,40 %) |

Le stackalloc TX dimensionne a la trame est conserve pour le gain Release. La file RX supprime 120 octets alloues par trame : Release 120 → 0, Debug environ 503,78 → 383,78 (les traces Debug preexistantes restent couteuses). L'ecart temporel RX est publie, avec plages qui se chevauchent ; aucun gain de temps RX revendique. Capacite 64 et limites 6–1514 octets inchangees. Le callback RTL est execute hors verrou, apres retrait du paquet ; un reset reentrant interrompt la livraison de l'ancienne generation. Les paquets rejetes ou debordant le ring ne sont pas rejoues.

Six controles cibles passent dans les deux builds : saturation, copie de la source, ordre, restauration des paquets et du ring, RX desactive et reset depuis IRQ. L'echec initial du controle RX desactive etait une erreur du banc (bit TX desactive a la place du bit RX), corrigee sans changement de production. Le contexte Dreamcast V63 conserve la file et l'echeance RX ; les anciens contextes restent sans file comme precedemment. Le polling RX 1 ms est conserve : le producteur reseau ne doit pas programmer directement un scheduler d'emulation non protege depuis son thread.

Validation finale apres PCI/timer/EEPROM/TX/file RX : dcload via BIOS reel, 870 appels, DHCP et ARP reussis, 3 TX/3 RX, CD-ROM XA et registre BIOS 0x21, IRQ GAPS/Holly assertee puis acquittee. Preuve finale : dcload-current.json et dcload-final.log. Aucun benchmark Taxi relance. Les bancs temporaires sont supprimes ; journaux, captures et JSON utiles conserves dans artifacts/bba-lot3-results.
