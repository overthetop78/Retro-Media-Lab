# GD-ROM — architecture, corrections et validation après 06c818f

## Plan concret, dans l’ordre demandé

Les chemins GDROM ci-dessous désignent `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Hardware/GDROM/`. Les noms de fichiers suivent Composant.Fonction.SousFonction. Aucun commit sans instruction ; aucune délégation.

- [x] Inventaire initial
  - [x] Créer `artifacts/GdRom.Consumers.txt` : références actuelles du lecteur, du média et du firmware dans src/tests, avant modification.
  - [x] Créer ce fichier : audit fourni intégral, ordre de travail, résultats et réserves.
- [x] Références préalables nécessaires aux déplacements
  - [x] Créer `artifacts/gdrom-audit/Baseline/Debug/` et `Release/` : assemblies actuelles Chips, Sega, SDK et MediaEngine, PDB et manifeste SHA-256 ; conserver leur configuration.
  - [x] Créer `artifacts/gdrom-audit/Before.Media.Debug.log` et `.Release.log` : références fonctionnelles du lecteur actuel ; conserver les assemblies et la scène Taxi 2 PAL pour la comparaison par paires au point 11 (50 images de chauffe/200 mesurées, ARM7/DSP natifs, D3D11 WPF sans OIT, synchrone).
  - [x] Créer `artifacts/gdrom-refactor/` : outil Roslyn provisoire d’inventaire/répartition syntaxique des membres C#, sans modifier leur corps ; supprimer outil et binaires à la fin.
- [x] 1. Déplacer et découper le lecteur dans SegaEmu
  - [x] Déplacer les sept fichiers de `src/RetroMediaLab.Chips/Controllers/Sega/GdRom/` vers GDROM : répartir constantes/réponses, contrats/enums, services Control/Ata/Spi/Dma/Pio/Registers/Audio/Media/Timing/State dans les fichiers GdRom.*.cs indiqués par l’audit, sans changer les algorithmes.
  - [x] Créer `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Interfaces/IHolly.G1.Device.cs` et `Services/G1/Holly.G1.Port.cs` : contrat de port et propriété matérielle du slot scheduler, sans dépendance de Chips vers SegaEmu ; créer GDROM `Services/GdRom.Bus.Binding.cs` et modifier `Dreamcast.Emulator.cs` pour attacher le lecteur avant l’initialisation mémoire.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Holly.Area0.cs`, `Holly.System.Bus.cs` et `CPU/Hitachi/SH4/Sh4.Scheduler.Contracts.cs` avec les contrats indispensables au raccordement : retirer les références concrètes au lecteur déplacé, sans dépendance de Chips vers SegaEmu.
  - [x] Déplacer les tests propres au lecteur de `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/GdRom/` vers `tests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/GDROM/`, corriger noms/imports et consommateurs dans les tests Dreamcast/AICA concernés ; ne pas déplacer les tests des autres puces sans nécessité.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4Machine.cs` et créer `Sh4.Machine.Scheduler.cs` : façade étroite de raccordement des échéances de périphériques externes, sans changement du scheduler ou du CPU ; créer GDROM `Interfaces/IGdRom.Bus.cs` et `Machines/Dreamcast/Dreamcast.GdRom.Bus.cs` pour les callbacks/IRQ du lecteur sans accès à des types internes de Chips.
  - [x] Renommer `CPU/Hitachi/SH4/Sh4Machine.cs` en `Sh4.Machine.cs` et `Controllers/Sega/Holly/Holly.Firmware.cs` en `Holly.Firmware.cs` lors de leurs modifications de raccordement ; conserver leurs types et algorithmes existants.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/RetroMediaLab.LocalEmulationTests.csproj` : autoriser le code unsafe des tests GD-ROM déplacés, sans modifier leurs assertions.
- [x] 2. Isoler le DMA G1 dans Holly
  - [x] Créer les fichiers nécessaires sous `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Interfaces/` et `Services/G1/` : contrat matériel de lecteur et DMA G1, registres et transfert côté console ; séparer les échéances DMA et mécaniques.
  - [x] Modifier GDROM `Interfaces/IGdRom.Bus.cs`, `IGdRom.Media.cs`, `Services/Dma/GdRom.Dma.Buffer.cs` et `.Transfer.cs`, `Services/Timing/GdRom.Timing.cs` : raccordement matériel sans appels directs du lecteur au SH-4/Holly.
- [x] 3. Raccorder le firmware HLE existant
  - [x] Déplacer la façade firmware auprès de `Machines/Dreamcast/DreamcastGdRomHle*.cs`, harmoniser les fichiers concernés en Dreamcast.GdRom.*.cs et modifier leurs références, le serializer et les consommateurs Dreamcast.
- [x] 4. Mutualiser les traitements optiques
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/GdRom.Disc.cs` et les services optiques existants : recherche FAD, tailles utiles/brutes, sous-canaux et CDDA mutualisés ; pas de second lecteur ni de parseur dans SegaEmu.
  - [x] Modifier `src/RetroMediaLab.Emulation/Interfaces/IEmulation.GdRom.Disc.cs`, `Services/Emulation.Media.Processing.Service.GdRom.cs` et GDROM `Services/Media/GdRom.Media.Adapter.cs` : utiliser les contrats SDK et conserver la lecture directe vers le tampon DMA sans copie/allocation intermédiaire.
- [x] 5. Retirer progressivement les états statiques du lecteur
  - [x] Modifier GDROM `Services/GdRom.cs`, `Contracts/GdRom.State.cs`, les partials et `Machines/Dreamcast/Dreamcast.Machine.cs`, `Dreamcast.Disc.Drive.cs`, `Dreamcast.Emulator.cs` : propriété du média par machine : convertir GdRomMedia en instance, conserver temporairement les registres du cœur Dreamcast encore statique, corriger les consommateurs et fermer les échéances/médias dans finally.
- [x] Nommage complémentaire demandé
  - [x] Renommer les fichiers Holly*.cs et les fichiers Dreamcast*.cs du dossier machine, leurs partials et tests associés avec des points ; modifier les chemins explicites des projets et les références documentaires concernées, sans modifier les types dont la responsabilité reste identique.
- [x] 6. Corriger lecture, DMA et CDDA
  - [x] Modifier GDROM `Services/Media/` : supprimer le faux secteur brut 2048+zéros ; lecture 2048/2340/2352 correcte via MediaEngine ; stopOnMiss préserve la destination, DMA normal direct conservé.
  - [x] Modifier Holly `Services/G1/` : démarrage conditionné par GDEN, demandes répétées vérifiées, désactivation annule uniquement l’échéance DMA.
  - [x] Modifier GDROM `Services/Audio/GdRom.Cdda.Read.cs` : échec sans décrémenter le FAD, état terminé/pause et silence, tailles nommées.
  - [x] Modifier les tests GD-ROM existants déplacés : remplacer l’attendu du fallback erroné par un secteur brut valide ou un échec ; ajouter uniquement les contrôles autonomes manquants de DMA/CDDA/stopOnMiss.
- [x] 7. Compléter les commandes documentées
  - [x] Créer `artifacts/References/Machines/Sega/Dreamcast/` : documentation matérielle et références originales relatives aux commandes ATA/SPI, GD_DEVCTRL, sens DMA et chronogrammes, avec provenance ; distinguer mesures, documentation et hypothèses.
  - [x] Modifier GDROM `Services/Ata/`, `Spi/`, `Registers/` et `Timing/` : comportements documentés OPEN/SCAN/READ/DEVCTRL et erreurs de lecture/protocole ; pas de Die sur commande invalide, pas de comportement arbitraire pour les champs inconnus.
  - [x] Créer GDROM `Services/Spi/GdRom.Spi.Control.cs` : OPEN manuel, SCAN documenté et erreur SPI ; modifier `Contracts/GdRom.State.cs`, `Services/Registers/GdRom.Register.Write.cs` et `Services/Audio/GdRom.Cdda.Control.cs` pour nIEN, état SCAN et interruption en attente. Ajouter leur contexte au point 10.
- [x] 8. Constantes et diagnostics
  - [x] Modifier GDROM `Constants/GdRom.{Constants,Ata.Constants,Spi.Constants,Sense.Constants,Timing.Constants,Diagnostics,Responses}.cs` et consommateurs : constantes nommées pour adresses/tailles/masques/chaînes techniques, distinction mécanique/support/bus/buffer/fast loading.
- [x] 9. Localisation
  - [x] Modifier uniquement les ressources de localisation existantes et leurs consommateurs si un texte utilisateur est nécessaire : identifiants génériques, base commune et toutes langues via Argos ; aucune traduction dans Chips ni résolution dans les chemins critiques.
- [x] 10. Contextes, interruptions et temporisations
  - [x] Modifier GDROM `Services/State/GdRom.Context.Capture.cs`, `.Restore.cs`, les raccordements scheduler/HLE et tests existants : états en cours, échéances distinctes, reset/éjection/changement de disque, PIO/DMA/CDDA, isolation des machines et intégrité des données.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` : vérifier nIEN et interruption en attente, SCAN avant/arrière et limites, OPEN manuel, restauration du contexte pendant SCAN/échéance mécanique ; réutiliser le cœur synthétique existant et sa libération.
  - [x] Modifier GDROM `Services/Control/GdRom.Control.State.cs`, `Constants/GdRom.Diagnostics.cs` et consommateurs : remplacer les assertions Sh4Machine par une vérification interne du lecteur et retirer les imports CPU/Holly inutilisés ; conserver les erreurs techniques en constantes.
- [x] 11. Terminer les validations, documenter et nettoyer
  - [x] Créer les substitutions MSBuild et les seules sources modifiées de référence dans le dossier temporaire : références 06c818f12 compilées en Debug/Release, sans copie complète du dépôt.
  - [x] Ajouter les bancs temporaires dans le projet existant : comparaisons intrinsèques et Taxi 2, état PAL, sources BIOS d’origine et mêmes entrées.
  - [x] Corriger le banc intrinsèque après contrôle JIT : deux AssemblyLoadContext collectibles équivalents, tiering/ReadyToRun désactivés ; aucun changement de production PIO.
  - [x] Déplacer uniquement les artefacts du lot vers `artifacts/Tests_Machines/Sega/Dreamcast` et corriger leurs chemins dans les bancs et ce document.
  - [x] Modifier GDROM `Constants/GdRom.Media.Constants.cs`, `Constants/GdRom.Constants.cs` et consommateurs : nommer les capacités, limites FAD, tailles de paquet/TOC et masques restants, sans modifier leurs valeurs.
  - [x] Supprimer le nouveau contrôle SPI provisoire dans `Dreamcast.Boot.Tests.cs` après ses validations Debug/Release, ainsi que les deux fichiers `GdRom.Benchmark.Temporary.Tests.cs` et `GdRom.Taxi.Benchmark.Temporary.Tests.cs` ; conserver les tests de régression autonomes ajoutés.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/SegaEmu/AicaStateTests.cs` en `Aica.State.Tests.cs` et corriger ses références de projet, sans modifier son contenu.

  - [x] Consolider les mesures réalisées et documenter les mesures FPS Debug non exécutées ; ne pas relancer de campagne en présence de l’instabilité constatée, conformément à la dernière consigne utilisateur.
  - [x] Modifier les rapports Markdown : mesures avant/après, pourcentages, unités, dispersion, allocations, empreintes et réserves ; ne pas attribuer au seul déplacement les résultats du lot complet.
  - [x] Supprimer les anciennes arborescences GD-ROM devenues vides et vérifier l’absence de dépendance Chips vers SegaEmu/MediaEngine.
  - [x] Supprimer les deux sources de benchmarks temporaires, les substitutions MSBuild et leurs sources/binaires/journaux après consolidation ; conserver les références techniques, ne toucher à aucun ancien chantier et ne créer aucun commit.

- [x] 12. Ranger rapidement toute la documentation
  - [x] Déplacer les documents de `docs` selon le fabricant, la puce, la machine ou la responsabilité transversale ; les chemins concrets sont consignés dans le plan temporaire de rangement.
  - [x] Supprimer `docs/README.md`, index de navigation demandé sans utilité technique, les doublons Markdown strictement identiques et les fichiers vides ; conserver les sources et mesures uniques.
  - [x] Supprimer les dossiers devenus vides, sans créer d’index ni mettre à jour les liens de navigation.

Les actions indispensables découvertes seront précisées dans ce suivi avant exécution. Les corrections fournies ne sont pas assimilées à une preuve matérielle tant que leurs références ne sont pas vérifiées.

## Audit fourni

J'ai récupéré les sept fichiers du dossier `Controllers/Sega/GdRom` dans le commit `06c818f`.

**Premier constat : ce dossier ne représente pas une puce unique.** Il contient pratiquement tout le sous-système du lecteur GD-ROM de la Dreamcast.

## **1. Analyse des fichiers actuels**

| Fichier                       | Responsabilité                                                 | Taille  |
| ----------------------------- | -------------------------------------------------------------- | ------- |
| `GdRom.Media.cs`              | Montage, pistes, secteurs, TOC, changement de disque           | 16 Ko   |
| `GdRomFirmware.cs`            | Interface avec le firmware HLE                                 | 2,5 Ko  |
| `GdRomInterface.Audio.cs`     | Lecture CDDA                                                   | 1,7 Ko  |
| `GdRomInterface.Contracts.cs` | Contrats et types                                              | 1,1 Ko  |
| `GdRomInterface.Registers.cs` | Registres, commandes et structures                             | 12,7 Ko |
| `GdRomInterface.Responses.cs` | Réponses prédéfinies du lecteur                                | 5,1 Ko  |
| `GdRomInterface.cs`           | ATA, SPI, DMA, PIO, interruptions, temporisations et contextes | 50,4 Ko |

Il existe plusieurs problèmes architecturaux évidents :

- Le lecteur appelle directement le scheduler SH-4.
- Il appelle directement le contrôleur d'interruptions Holly.
- Les états du lecteur sont statiques.
- Les opérations de lecture des médias sont mélangées au comportement matériel.
- Le firmware HLE dispose d'une façade dans Chips.
- Le fichier principal est beaucoup trop volumineux.

## **2. Identification du matériel réel**

La Dreamcast a notamment utilisé des lecteurs GD-ROM Yamaha et Samsung. Le lecteur est un assemblage de plusieurs circuits, avec sa propre mécanique, son électronique de commande et son firmware.

La documentation Sega confirme que Holly communique avec ce lecteur par le bus G1, avec une interface dérivée de l'ATA et des transferts DMA.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrotechwiki.com\&sz=32)

RetroTechCollection+1



Il faut donc distinguer trois responsabilités :

| Fonction                                    | Emplacement correct |
| ------------------------------------------- | ------------------- |
| Contrôleur G1 et DMA côté console           | Chips/Holly         |
| Lecteur GD-ROM et firmware simulé           | SegaEmu/Dreamcast   |
| Lecture et traitement des supports optiques | MediaEngine         |

**Je déplacerais donc l'intégralité du lecteur GD-ROM hors de&#x20;**`Controllers/Sega/GdRom`**.**

Il ne faut pas attribuer arbitrairement l'implémentation actuelle à une référence de puce Yamaha ou Samsung : elle émule le comportement externe du lecteur complet.

## **3. Nouvelle architecture**

Destination principale :

`src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Hardware/GDROM/`

```
GDROM/
├── Constants/
│   ├── GdRom.Constants.cs
│   ├── GdRom.Ata.Constants.cs
│   ├── GdRom.Spi.Constants.cs
│   ├── GdRom.Sense.Constants.cs
│   ├── GdRom.Timing.Constants.cs
│   ├── GdRom.Diagnostics.cs
│   └── GdRom.Responses.cs
├── Contracts/
│   ├── GdRom.State.cs
│   ├── GdRom.Hardware.Info.cs
│   ├── GdRom.Read.Parameters.cs
│   ├── GdRom.Packet.Command.cs
│   ├── GdRom.Cdda.State.cs
│   └── GdRom.Media.Track.cs
├── Enums/
│   ├── GdRom.Drive.State.cs
│   ├── GdRom.Disc.Type.cs
│   └── GdRom.Cdda.Status.cs
├── Interfaces/
│   ├── IGdRom.Bus.cs
│   └── IGdRom.Media.cs
└── Services/
    ├── GdRom.cs
    ├── Control/
    │   ├── GdRom.Control.Initialize.cs
    │   ├── GdRom.Control.Reset.cs
    │   └── GdRom.Control.State.cs
    ├── Ata/
    │   └── GdRom.Ata.Command.cs
    ├── Spi/
    │   ├── GdRom.Spi.Command.cs
    │   ├── GdRom.Spi.Read.cs
    │   ├── GdRom.Spi.Mode.cs
    │   ├── GdRom.Spi.Status.cs
    │   ├── GdRom.Spi.Seek.cs
    │   └── GdRom.Spi.Play.cs
    ├── Dma/
    │   ├── GdRom.Dma.Buffer.cs
    │   └── GdRom.Dma.Transfer.cs
    ├── Pio/
    │   ├── GdRom.Pio.Buffer.cs
    │   ├── GdRom.Pio.Read.cs
    │   └── GdRom.Pio.Write.cs
    ├── Registers/
    │   ├── GdRom.Register.Read.cs
    │   └── GdRom.Register.Write.cs
    ├── Audio/
    │   ├── GdRom.Cdda.Read.cs
    │   └── GdRom.Cdda.Control.cs
    ├── Media/
    │   ├── GdRom.Media.Mount.cs
    │   ├── GdRom.Media.Unmount.cs
    │   ├── GdRom.Media.Swap.cs
    │   └── GdRom.Media.Adapter.cs
    ├── Timing/
    │   └── GdRom.Timing.cs
    └── State/
        ├── GdRom.Context.Capture.cs
        └── GdRom.Context.Restore.cs
```

La façade firmware doit rejoindre les fichiers Dreamcast HLE déjà présents dans SegaEmu.

Les registres et mécanismes de DMA appartenant réellement à Holly doivent rester dans Holly.

**Aucun appel de Holly, du SH-4 ou d'AICA vers une classe concrète de SegaEmu.** Le raccordement doit être effectué par la machine Dreamcast à travers des contrats matériels.

## **4. MediaEngine — Ce qui doit être déplacé**

Les interfaces existent déjà :

```
RetroMediaLab.Emulation/
├── Interfaces/IEmulation.GdRom.Disc.cs
└── Services/Emulation.Media.Processing.Service.GdRom.cs

RetroMediaLab.MediaEngine/
└── Images/Reading/Optical/GdRom.Disc.cs
```

Il ne faut pas créer un deuxième lecteur GD-ROM.

Dans `GdRom.Media.cs`, les opérations suivantes doivent être mutualisées avec les fonctionnalités existantes de MediaEngine :

| Opération                              | Destination |
| -------------------------------------- | ----------- |
| Recherche de piste par FAD             | MediaEngine |
| Lecture 2048/2340/2352 octets          | MediaEngine |
| Reconstruction des secteurs bruts      | MediaEngine |
| Lecture des sous-canaux                | MediaEngine |
| Décodage CDDA                          | MediaEngine |
| Construction de la réponse SPI GET TOC | SegaEmu     |
| Montage et démontage                   | SegaEmu     |
| Ouverture du capot                     | SegaEmu     |
| Changement de disque temporisé         | SegaEmu     |
| Position de lecture et seek            | SegaEmu     |

Conserver le chemin de lecture directe vers le tampon DMA déjà optimisé. Ne pas réintroduire de copie ou d'allocation intermédiaire.

## **5. Correction — Lecture brute incorrecte**

Dans `GdRom.Media.cs`, j'ai retrouvé ceci :

```
if (size != RawSectorSize ||
    track.Value.IsAudio ||
    !disc.ReadData(address, transfer[..DataSectorSize]))
{
    return false;
}

transfer.Span[DataSectorSize..RawSectorSize].Clear();

return true;
```

En cas d'échec de lecture brute, le code place les 2048 octets utiles au début du secteur de 2352 octets, puis complète avec des zéros.

**Ce n'est pas un secteur brut valide.** Il manque notamment la synchronisation, l'en-tête et, selon le format, les EDC/ECC.

Il faut supprimer ce fallback et utiliser la reconstruction déjà disponible dans MediaEngine.

### **Nouveau code de&#x20;**`TryReadSector()`**&#x20;avant mutualisation**

```
private static bool TryReadSector(
    MountedDisc disc,
    uint fad,
    int size,
    Memory<byte> transfer)
{
    GdRomMediaTrack? track = null;

    for (int i = disc.Tracks.Length - 1; i >= 0; i--)
    {
        GdRomMediaTrack candidate = disc.Tracks[i];

        if (fad >= candidate.StartFad &&
            fad < candidate.EndFadExclusive)
        {
            track = candidate;
            break;
        }
    }

    if (track is null || fad > int.MaxValue)
        return false;

    int address = (int)fad;

    return size switch
    {
        DataSectorSize =>
            !track.Value.IsAudio &&
            disc.ReadData(
                address,
                transfer[..DataSectorSize]),

        RawSectorSize or 2340 =>
            track.Value.IsAudio
                ? disc.ReadAudio(
                    address,
                    transfer[..RawSectorSize])
                : disc.ReadRaw(
                    address,
                    transfer[..RawSectorSize]),

        _ => false
    };
}
```

Créer une constante pour la taille 2340.

Attention : un test existant valide explicitement l'ancien fallback erroné (`PartialFailuresPreserveRawFallbackAndSubchannelPolicy`). Il faut remplacer cet attendu par un oracle de secteur brut valide ou un échec de lecture, selon le cas.

## **6. Correction —&#x20;**`stopOnMiss`**&#x20;ne fonctionne pas complètement**

Dans `ReadSectors()`, lorsqu'une lecture échoue, le code efface le tampon mais continue comme si le secteur avait été lu.

Cela affecte notamment le CDDA, qui utilise `stopOnMiss: true`.

Remplacer :

```
if (!TryReadSector(disc, fad, size, transfer))
{
    output.Clear();
    Array.Clear(Subchannel);
}
```

Par :

```
if (!TryReadSector(disc, fad, size, transfer))
{
    Array.Clear(Subchannel);

    if (stopOnMiss)
        return i;

    output.Clear();
}
```

Pour garantir que la destination reste intacte lors d'un échec avec `stopOnMiss`, ne pas écrire directement dedans avant confirmation de la lecture :

```
bool direct =
    !stopOnMiss &&
    useManaged &&
    size is DataSectorSize or RawSectorSize;
```

Le chemin DMA normal conserve ainsi ses lectures directes.

## **7. Correction — Démarrage DMA invalide**

Dans `GdRomInterface.cs`, la méthode `StartDma()` positionne `SB_GDST` avant de vérifier `SB_GDEN`.

Une demande DMA alors que le DMA est désactivé peut donc laisser le registre de démarrage actif.

### **Nouveau code complet**

```
private static void StartDma(uint address, uint data)
{
    if ((data & 1u) == 0)
        return;

    if ((SB_GDEN & 1u) == 0)
        return;

    if ((SB_GDST & 1u) != 0)
        return;

    SB_GDST = 1;

    SB_GDSTARD = SB_GDSTAR;
    SB_GDLEND = 0;

    int ticks = GetGdRomTicks();

    if (ticks < Sh4Scheduler.TimeSlice)
        ticks = ScheduleGdRom(0, 0, 0, 0);

    if (ticks > 0)
    {
        Sh4DreamcastRuntime.Scheduler.Request(
            _schedulerId,
            ticks);
    }
}
```

Cette méthode devra rejoindre le raccordement DMA Holly lors du déplacement. Vérifier le comportement exact du registre lors d'une demande de démarrage répétée.

## **8. Correction — Annulation DMA**

Actuellement, la désactivation du DMA laisse potentiellement une échéance programmée dans le scheduler.

### **Nouveau code proposé**

```
private static void EnableDma(uint address, uint data)
{
    SB_GDEN = data & 1u;

    if (SB_GDEN != 0 || SB_GDST == 0)
        return;

    SB_GDST = 0;

    Sh4DreamcastRuntime.Scheduler.Request(
        _schedulerId, -1);
}
```

Attention : `_schedulerId` est actuellement partagé avec les opérations SEEK/BUSY. **Il faut séparer les échéances DMA et mécaniques avant d'appliquer cette annulation**, pour ne pas supprimer une opération indépendante.

## **9. Correction — Débordement du FAD CDDA**

Dans `ReadCddaSector()` :

```
_cdda.CurrentAddress.Fad--;
```

Cette décrémentation intervient lorsque la lecture échoue, alors que le FAD n'a pas encore été incrémenté.

Il faut supprimer cette ligne.

```
internal static partial void ReadCddaSector(
    short* sector)
{
    Span<byte> output = new(sector, 2352);

    if (_cdda.Status != CddaStatus.Playing)
    {
        output.Clear();
        return;
    }

    uint count = GdRomMedia.ReadSector(
        (byte*)sector,
        _cdda.CurrentAddress.Fad,
        1,
        2352,
        true);

    if (count == 0)
    {
        _cdda.Status = CddaStatus.Terminated;
        _sectorNumber.Status = GD_PAUSE;

        output.Clear();
        return;
    }

    _cdda.CurrentAddress.Fad++;
}
```

Remplacer les tailles littérales par les constantes CDDA existantes ou nouvelles.

## **10. Vérifier la vitesse du GD-ROM**

Le code actuel utilise :

```
1_800_000
25_000_000
10240
512
```

Il mélange la vitesse du support, la vitesse de transfert DMA, la taille des blocs et le mode de chargement accéléré.

Le lecteur physique Dreamcast fonctionne en CAV, avec une vitesse comprise entre 4× et 12×.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://wiki.retrotechcollection.com\&sz=32)

RetroTechCollection+1



Il faut distinguer :

- Temps de déplacement mécanique.
- Temps de rotation.
- Débit du support optique.
- Débit du bus G1.
- Remplissage du buffer interne.
- Transfert DMA vers la mémoire.
- Option de chargement accéléré.

Ne pas appliquer les temporisations du Mega-CD 1× au GD-ROM.

## **11. Fonctions encore incomplètes**

J'ai retrouvé explicitement dans le code plusieurs opérations non implémentées ou partiellement implémentées.

| Fonction                       | État actuel               |
| ------------------------------ | ------------------------- |
| SPI_CD_OPEN                    | Non implémentée           |
| SPI_CD_SCAN                    | Non implémentée           |
| GD_DEVCTRL                     | Non implémenté            |
| Paramètres SPI_CD_READ         | Partiellement implémentés |
| DMA en direction inverse       | Non implémenté            |
| Gestion des erreurs DMAOR      | Diagnostic uniquement     |
| Temporisations mécaniques      | Approximatives            |
| Gestion des erreurs de lecture | Incomplète                |

Il faut compléter les comportements matériellement documentés, sans inventer les commandes ou registres inconnus.

Les commandes invalides doivent produire une réponse d'erreur conforme au protocole plutôt que provoquer un arrêt de l'émulateur avec `Sh4HostRuntime.Die()`.

## **12. Ordre des travaux**

1. Déplacer et découper le lecteur GD-ROM dans SegaEmu.
2. Isoler le DMA G1 dans Holly.
3. Raccorder le firmware HLE existant.
4. Mutualiser les traitements optiques dans MediaEngine.
5. Supprimer progressivement les états statiques propres au lecteur.
6. Corriger les erreurs de lecture, DMA et CDDA.
7. Compléter les commandes ATA/SPI documentées.
8. Mettre toutes les constantes et chaînes techniques dans `Constants`.
9. Utiliser les traductions existantes pour les messages utilisateur.
10. Valider les contextes, interruptions et temporisations.
11. Optimiser et mesurer en Debug et Release.

Pour les performances globales, reprendre **Taxi 2 PAL**, avec ton protocole Dreamcast habituel, puis ajouter les tests PIO, DMA, CDDA et changement de disque.

**Le dossier&#x20;**`Controllers/Sega/GdRom`**&#x20;devrait finalement disparaître.** En revanche, les véritables fonctions matérielles de Holly doivent rester dans Chips.

Je n'ai pas compilé les corrections proposées. Le déplacement complet nécessite encore l'inventaire des consommateurs de GdRomInterface dans Holly, SH-4, AICA et SegaEmu. Il ne faut pas modifier leurs algorithmes pendant cette restructuration.
## Inventaire vérifié avant déplacement

Les trois fichiers Dreamcast.Machine.cs, Dreamcast.Bootstrap.Firmware.cs et Dreamcast.GdRom.Firmware.cs de l’ancien chemin sont explicitement exclus par le csproj Sega. Ils ne constituent pas le raccordement actif et ne seront pas réactivés. Le chemin courant est DreamcastEmulator/DreamcastDiscDrive/DreamcastGdRomHle.

Référence média avant : 9/9 tests réussis en Debug et Release, rapports locaux Before.Media.*. Les copies binaires avant modification sont conservées. Les comparaisons Taxi 2 seront réalisées par paires contre ces assemblies conservées, avec la même scène/protocole, sans considérer les anciennes mesures BBA comme une référence de cette nouvelle campagne.

Le premier build du déplacement expose les accès internes hérités de l’ancien emplacement (HollySystemBus, HollyInterruptId, scheduler). Le raccordement typé et l’extraction G1 sont nécessaires à la compilation de ce déplacement ; aucune visibilité générale des internes de Chips n’est ajoutée. Les trois sources Dreamcast exclues du projet restent exclues.

Validation du déplacement et du raccordement G1 : compilation Sega Debug réussie, 47/47 contrôles GD-ROM réussis (PIO, DMA, médias, CDDA et compatibilité des buffers/contextes). La façade firmware rejoint le HLE actif ; le lecteur ne dépend plus de cette façade.

Point 4 : les quatre opérations optiques partagent désormais la recherche de piste dans MediaEngine. Le contrat SDK et ses wrappers disposent déjà des lectures Memory<byte> nécessaires, sans copie supplémentaire ; aucun contrat concurrent n’est ajouté.

Progression des instances : le média monté, les sous-canaux et l’échéance de changement de disque sont désormais dans GdRomMedia, possédé par DreamcastEmulator. Les registres ATA/SPI et le cœur Dreamcast encore statiques restent sélectionnés par le raccordement actif ; ce lot ne rend donc pas le cœur Dreamcast multi-instance. Renommage à points étendu aux fichiers Holly/Dreamcast et aux tests correspondants ; build Sega Debug réussi après ces changements.

## Référence SPI vérifiée

Spécification Sega GD-ROM Protocol SPI v1.30, 12 janvier 1999, pp. 13–15 (DEVCTRL), 49 (OPEN), 53 (SCAN), 54–57 (READ), disponible dans [la collection technique originale](https://archive.org/download/SCSISpecificationDocumentsSCSIDocuments/Vendor%20SCSI%20documents/Sega/GD-ROM%20Protocol%20SPI%20%28Sega%20Packet%20Interface%29%20Specifications%20Ver.1.30.pdf).

OPEN : le lecteur Dreamcast à capot manuel attend l'ouverture physique ; il n’éjecte pas automatiquement le média. SCAN : vitesses 2/5/9/16, sens avant/arrière, retour en pause aux limites du programme. Le parcours est groupé par secteurs audio et ne prétend pas simuler le moteur mécanique. DEVCTRL : nIEN masque le signal sans perdre l’interruption en attente ; SRST n’est pas utilisé par le protocole, le reset passe par la commande ATA dédiée. Les paramètres PLAY/SEEK invalides retournent désormais ILLEGAL REQUEST/INVALID FIELD au lieu d’arrêter le cœur. Les sélections READ non prises en charge ne sont plus silencieusement interprétées comme 2048 octets.

Réserves G1 : la spécification SPI ne définit pas le DMA Holly inverse ni le traitement DMAOR de la console. Leur diagnostic existant ne vaut pas implémentation matérielle validée ; aucune nouvelle réaction de bus n’est inventée dans ce point. Les débits hérités 1,8 Mo/s / 25 Mo/s et l’échéance mécanique STRICT_MODE sont des approximations conservées, pas des mesures du lecteur CAV.

Localisation : aucun nouveau texte destiné à l’utilisateur, aucune nouvelle traduction nécessaire. Les diagnostics et signatures du lecteur sont regroupés dans Constants, sans service de traduction dans les chemins d’exécution. Les constantes G1 distinguent explicitement débit média hérité, débit du buffer et fast loading, sans modifier leurs valeurs.

Contexte : version Dreamcast V64 (859), avec contrôle nIEN, interruption en attente, ouverture manuelle, progression SCAN et échéance mécanique séparée. Les buffers PIO/DMA historiques conservent leur représentation. Les versions antérieures n’ont pas ces nouveaux champs et les initialisent à zéro.

Validation fonctionnelle consolidée : 50/50 contrôles GD-ROM en Debug et 50/50 en Release. Les deux erreurs du premier passage provenaient des tests : ouverture synthétique sans détachement préalable du média et ancien attendu du faux fallback brut ; les scénarios ont été corrigés pour tester la séquence réelle et la suppression explicitement demandée du fallback. La restauration SCAN et d’une échéance mécanique en attente est vérifiée. Le lecteur ne référence plus Sh4Machine pour ses vérifications internes.

Taxi 2 : source des BIOS imposée par l’utilisateur, `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware`, sans utiliser les copies historiques de system/dc comme source. Le passage préparatoire unique à 93,882 FPS n’est pas une mesure de référence et est exclu des tableaux avant/après. Le GDI est retrouvé sous `G:\Retro\Consoles\SEGA\Dreamcast`.

Les BIOS des consoles et ROM BIOS des ordinateurs ont pour source `%APPDATA%\Retro Media Lab\Emulation\Machines\<module>\Firmware`. Les fichiers manquants doivent être installés dans le dossier du module correspondant, sans prendre les copies de sessions temporaires pour référence.

Contrôle du banc intrinsèque : les premiers relevés sont écartés. Le désassemblage de PioBuffer.Read montrait un appel direct dans la référence collectible et un appel indirect dans la variante chargée normalement (63/64 octets). Le banc est corrigé pour charger les deux variantes dans deux AssemblyLoadContext collectibles équivalents, avec tiering et ReadyToRun désactivés. Aucun changement de production PIO n’est appliqué pour compenser ce biais.

Relevé système initial hors charge : compteur Windows ProcessorFrequency=3401 MHz, PercentProcessorPerformance=116, Utility=5 %. La fréquence rapportée n’est pas assimilée à la fréquence effective du cœur actif. La classe MSAcpi_ThermalZoneTemperature est non prise en charge ; les groupes exposés par AMD uProf PCM ne donnent pas de température. Aucune conclusion de throttling thermique n’est possible à partir de ces seules données. Les passages A/B/B/A conservent les validations fonctionnelles déjà acquises et aucune optimisation du GD-ROM n’est commencée.

Rangement documentaire rapide : 233 fichiers déplacés, 1 fichiers vides/doublons/index supprimés. Aucun index créé et aucune campagne de correction des liens. Les contenus techniques uniques et les mesures sont conservés.

## Bilan consolidé avant commit

Le lecteur et le HLE sont dans SegaEmu ; le transport DMA G1 reste dans Holly. Les fichiers Holly et Dreamcast concernés suivent le nommage à points, y compris les partials et tests. Le contrat matériel ne dépend pas de SegaEmu ni de MediaEngine. Le lecteur exploite les opérations optiques du SDK, adossées à MediaEngine.

Corrections : suppression du faux brut 2048+zéros ; arrêt sur échec préservant la destination ; démarrage DMA conditionnel et annulation de sa seule échéance ; échec CDDA sans recul du FAD ; nIEN et interruption en attente ; OPEN manuel, SCAN et erreurs de paramètres SPI. Contexte Dreamcast V64 (859) avec contrôle, SCAN et échéance mécanique séparée.

Validation initiale : 50/50 contrôles Debug et Release. Le contrôle SPI provisoire utilisait le bootstrap créant des fichiers : il a été supprimé après utilisation. Les deux tests CDDA autonomes et les assertions ajoutées aux tests existants sont conservés. Après les dernières finitions : **49/49 contrôles GD-ROM réussis en Debug et Release**, compilations Sega Debug/Release réussies. Les sources de benchmark temporaires sont retirées.

### Mesures et limites

Les chiffres portent sur le lot complet, comprenant déplacement et corrections. Ils ne constituent pas une mesure isolée du seul déplacement. Aucun travail d’optimisation supplémentaire du GD-ROM n’est lancé.

Le banc intrinsèque corrigé charge les deux variantes dans deux AssemblyLoadContext collectibles équivalents, avec tiering et ReadyToRun désactivés. Les premiers chiffres utilisant des contextes différents sont exclus. Relevés Release consolidés depuis la sortie de mesure :

| Chemin | Avant (ns) | Après (ns) | Écart du temps |
|---|---:|---:|---:|
| Lecture brute 2352 | 41.09 | 34.52 | -15.99 % |
| Lecture 2340 | 68.48 | 64.43 | -5.91 % |
| Lecture utile 2048 | 39.84 | 31.31 | -21.41 % |
| Buffer PIO 2048 | 3154.53 | 2987.43 | -5.30 % |
| CDDA, échantillon stéréo | 6.42 | 5.78 | -9.97 % |

PIO mesure le buffer, pas le bus complet. Le banc utilise des tampons et délégués synthétiques, sans accès disque dans le chronométrage. Les résultats détaillés Debug et les fichiers intermédiaires ne sont plus présents au moment de la consolidation ; aucun chiffre manquant n’est reconstitué ni nouvelle campagne lancée pour le remplacer.

Taxi 2 PAL : BIOS pris dans `%APPDATA%\Retro Media Lab\Emulation\Machines\sega\Firmware`, GDI sous `G:\Retro\Consoles\SEGA\Dreamcast`, sauvegarde `taxi2-early-race-pal.state` SHA-256 `C3BA83193D4EA5C282F733B1879A4E2CDCE3DC4ACF29BC79C7DFDC64F56DF942`, mêmes entrées taxi2-continue. Chauffe 50 images, mesure 200, D3D11 WPF synchrone sans OIT, SH-4 selon ligne, ARM7/DSP dynarec x64, BBA désactivé ; tiering et ReadyToRun désactivés dans les deux variantes. Cinq passages par variante, A/B/B/A puis dernière paire A/B.

| Release | Avant médiane (min–max FPS) | Après médiane (min–max FPS) | Écart médian | Médiane des écarts appariés |
|---|---:|---:|---:|---:|
| Interpréteur | 32.62 (32.40–33.33) | 32.35 (30.65–33.07) | -0.84 % | -0.46 % |
| Dynarec x64 | 100.35 (87.83–101.23) | 91.54 (89.29–102.02) | -8.78 % | +0.78 % |

Chaque passage relève 799 999 872 cycles et 200 images. PCM identique avant/après dans chaque moteur. En dynarec, les comparaisons consolidées confirment également vidéo, registres finaux, BIOS et état initial identiques sur les dix passages. La vidéo et les registres de la série interpréteur n’ont pas été consolidés : ils ne sont pas déclarés identiques sans preuve disponible.

La dérive temporelle, particulièrement visible en dynarec, interdit une attribution certaine au GD-ROM. Les médianes indépendantes et les écarts appariés divergent ; aucune conclusion de gain ou de régression reproductible n’est retenue. **FPS Debug non mesurés** : après constat de cette instabilité, aucune campagne globale supplémentaire n’est lancée, conformément à la dernière consigne utilisateur.

### Réserves ouvertes

Le média devient une instance possédée par la machine ; le cœur Dreamcast et ses registres restent encore globalement statiques. Ce lot ne fournit pas plusieurs Dreamcast actives simultanément. Le DMA inverse, la réaction exacte aux paramètres DMAOR non établis et les temporisations mécaniques précises restent des réserves documentées, pas des fonctionnalités déclarées intégralement validées.

La température CPU n’était pas exposée par les sondes Windows disponibles. Le relevé hors charge donne 3401 MHz rapportés, 116 % de performance et 5 % d’utilisation ; il ne prouve ni la fréquence effective pendant la course ni un throttling thermique. Aucun réglage Windows n’a été modifié.

Documentation : 233 documents rangés par responsabilité, fabricant, puce ou machine. L’index général est supprimé ; aucun nouvel index ni correction systématique des liens. Les contenus techniques et mesures uniques sont conservés.
