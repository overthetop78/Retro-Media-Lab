# Restructuration du CD Saturn — b1449f6

Architecture uniquement, avant toute correction ou optimisation matérielle. Les noms de types SaturnCdBlock et SaturnCdDrive sont conservés ; ce sont le sous-système HLE et le lecteur, pas le circuit YGR. Les cinq fichiers actuels doivent quitter Chips pour SegaEmu.

## Schéma matériel fourni

```mermaid
flowchart TB
    Bus["Saturn — SH-2 / A-Bus"]
    subgraph CD["Sous-système CD de la Saturn"]
        Ygr["Sega OCU / YGR<br/>315-5873 — YGR019A"]
        Sh1["Hitachi SH-1<br/>SH7034"]
        Ram["Buffer RAM<br/>512 Kio"]
        Ygr --- Sh1
        Ygr --- Ram
    end
    Drive["Lecteur CD-ROM 2×"]
    Bus --- Ygr
    Sh1 --- Drive
    Ram --- Drive
```

Ce schéma reprend les informations fournies par l’utilisateur ; il ne signifie pas que de nouveaux circuits sont implémentés. Le CD Block HLE ne doit pas être renommé arbitrairement YGR.

## Réalisation

- [x] 1. Références et dépendances
  - [x] Modifier ce document : responsabilités, dépendances exactes (mémoire CS2, série, DMA SH7034, YGR/MPEG, QuickLoad/BIOS) et actions de raccordement requises avant déplacement.
  - [x] Créer `artifacts/saturn-cd-layout` : outils temporaires de découpage syntaxique et contrôles ciblés avant/après, préserver les mesures et identités dans `artifacts/saturn-cd-layout-results`.
- [x] 2. Contrats indépendants de SegaEmu
  - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH1/Interfaces/ISerial.Device.cs` : GetSerialBit/SetSerialBit comme demandé ; modifier SaturnSh7034.cs et SaturnSh2Core.cs pour utiliser ce contrat, sans changer l'ordre des opérations.
  - [x] Modifier ce document avant de réaliser les raccordements CS2 et DMA : inscrire les fichiers et contenus nécessaires après lecture de leurs usages, sans dépendance de Chips vers SegaEmu.
  - [x] Créer `src/RetroMediaLab.Chips/Controllers/Sega/Interfaces/ISaturn.ABus.Device.cs` : lectures/écritures 16/32 bits du périphérique A-Bus, sans type CD HLE ; modifier puis renommer `SaturnMemory.cs` en `Saturn.Memory.cs` pour ce contrat et conserver les octets CS2 routés par SaturnCartridge comme auparavant.
  - [x] Modifier puis renommer `CPU/Hitachi/SH1/SaturnSh7034.cs` en `Saturn.Sh7034.cs` : exposer uniquement les lectures du transfert DMA0 et sa complétion (TE/IRQ), ainsi que les deux broches déjà présentes ; conserver leurs opérations. Rendre accessible le tampon Sh1Dram existant dans Saturn.Memory.cs pour ce raccordement matériel.
  - [x] Modifier puis renommer `CPU/Hitachi/SH2/SaturnSh2Core.cs` en `Saturn.Sh2.Core.cs` : contrat série seulement, ordre interpréteur/périphériques/WDT/cycles inchangé.
  - [x] Modifier puis renommer `src/RetroMediaLab.Chips/Controllers/Sega/SaturnMemoryAccess.cs` en `Saturn.Memory.Access.cs` : rendre publics les deux helpers T2WriteWord/T2WriteLong déjà utilisés, sans changer leur contenu, pour conserver les écritures RAM exactes après la frontière d’assembly.
- [x] 3. Déplacement et découpage
  - [x] Déplacer et découper les cinq fichiers CD de Chips dans `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block`, `/Drive` et `/Media`, selon la pièce originale ; conserver chaque corps de méthode et l’ordre des opérations.
  - [x] Déplacer `Machines/Saturn/Saturn.Disc.Drive.cs` dans `Hardware/CD/Media/Saturn.Disc.Drive.cs` et modifier les imports/références de Saturn.Machine.cs et Managed.Core.cs ; aucun parseur ni circuit ajouté.
- [x] 4. Validation et clôture
  - [x] Créer `artifacts/saturn-cd-layout-results/*.json` et journaux : équivalence des méthodes déplacées, raccordements CS2/série/DMA/YGR/MPEG/QuickLoad, compilation ciblée et performances avant/après Debug/Release sur les chemins affectés.
  - [x] Modifier ce document avec les résultats et limites effectivement vérifiés ; conserver les références.
  - [x] Supprimer `artifacts/saturn-cd-layout` après conservation des preuves sans supprimer les composants CD hors périmètre ; aucune compilation après nettoyage.

SSE2 et NEON sont différés dans [Optical.Simd.SSE2.NEON.md](../future/Optical.Simd.SSE2.NEON.md). Aucun changement SIMD dans ce lot. Aucun commit sans demande.

## Consignes techniques de référence

Les consignes suivantes sont celles du lot fourni, à appliquer sans modifier les algorithmes CPU. Les raccordements encore incomplets doivent être résolus avant déplacement ; le code proposé n’est pas présenté comme déjà validé.

Le dossier `src/RetroMediaLab.Chips/Controllers/Sega/CD` nécessite effectivement une restructuration.

Sur le commit `b1449f6`, j'ai retrouvé cinq fichiers :

| Fichier                 | Responsabilité                                                       | Taille |
| ----------------------- | -------------------------------------------------------------------- | ------ |
| `Saturn.Cd.Block.cs`    | Commandes CD, registres, filtres, buffers, MPEG, système de fichiers | 132 Ko |
| `SaturnCdBlockState.cs` | État du contrôleur CD                                                | 7,5 Ko |
| `SaturnCdDrive.cs`      | Lecteur, communication série, mécanique et DMA                       | 21 Ko  |
| `SaturnCdDriveState.cs` | État du lecteur                                                      | 1,1 Ko |
| `SaturnCdInterface.cs`  | Interface entre lecteur et fournisseur de média                      | 1,3 Ko |

Les deux anciens fichiers `SaturnCdImageDrive.cs` et `SaturnCdSectorEncoder.cs` ont bien disparu.

**Le problème principal : ce dossier mélange plusieurs niveaux matériels et logiciels.** Ce n'est pas l'émulation d'une seule puce.

## **1. Emplacement matériel réel**

Le manuel technique Sega distingue les éléments suivants :

Architecture matérielle simplifiée du sous-système CD Saturn.

Le CD Block est un sous-système complet comprenant un processeur SH-1, de la RAM, un circuit OCU/YGR et un lecteur optique. Ce n'est pas une référence de circuit intégré.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://gamingdoc.org\&sz=32)

gamingdoc.org+2



Dans ton code :

| Composant              | Nature                                       | Emplacement correct |
| ---------------------- | -------------------------------------------- | ------------------- |
| `SaturnCdBlock`        | Émulation HLE du sous-système                | SegaEmu             |
| `SaturnCdDrive`        | Émulation du lecteur et de ses raccordements | SegaEmu             |
| `SaturnCdInterface`    | Contrat logiciel du fournisseur de média     | SegaEmu             |
| YGR                    | Véritable circuit intégré Sega               | Chips               |
| SH7034                 | Véritable microprocesseur Hitachi            | Chips               |
| Reconstruction EDC/ECC | Traitement des supports                      | MediaEngine         |

**Les cinq fichiers du dossier CD doivent donc sortir de Chips.** Il ne faut surtout pas renommer arbitrairement `SaturnCdBlock` en `YGR`, car ils ne représentent pas la même chose.

## **2. Nouvelle architecture**

Destination :

`src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/`

```
CD/
├── Block/
│   ├── Constants/
│   │   └── Saturn.Cd.Block.Constants.cs
│   ├── Contracts/
│   │   └── Saturn.Cd.Block.State.cs
│   └── Services/
│       ├── Saturn.Cd.Block.cs
│       ├── Saturn.Cd.Block.Control.cs
│       ├── Saturn.Cd.Block.Reset.cs
│       ├── Saturn.Cd.Block.Register.Read.cs
│       ├── Saturn.Cd.Block.Register.Write.cs
│       ├── Saturn.Cd.Block.Interrupt.cs
│       ├── Saturn.Cd.Block.Command.cs
│       ├── Saturn.Cd.Block.Command.Status.cs
│       ├── Saturn.Cd.Block.Command.Playback.cs
│       ├── Saturn.Cd.Block.Command.Filter.cs
│       ├── Saturn.Cd.Block.Command.Selector.cs
│       ├── Saturn.Cd.Block.Command.Transfer.cs
│       ├── Saturn.Cd.Block.Command.Authentication.cs
│       ├── Saturn.Cd.Block.Buffer.cs
│       ├── Saturn.Cd.Block.Partition.cs
│       ├── Saturn.Cd.Block.File.System.cs
│       ├── Saturn.Cd.Block.Subchannel.cs
│       ├── Saturn.Cd.Block.Mpeg.cs
│       ├── Saturn.Cd.Block.Timing.cs
│       ├── Saturn.Cd.Block.Media.cs
│       └── Saturn.Cd.Block.Quick.Load.cs
├── Drive/
│   ├── Constants/
│   │   └── Saturn.Cd.Drive.Constants.cs
│   ├── Contracts/
│   │   └── Saturn.Cd.Drive.State.cs
│   └── Services/
│       ├── Saturn.Cd.Drive.cs
│       ├── Saturn.Cd.Drive.Command.cs
│       ├── Saturn.Cd.Drive.Control.cs
│       ├── Saturn.Cd.Drive.Serial.cs
│       ├── Saturn.Cd.Drive.Dma.cs
│       ├── Saturn.Cd.Drive.Toc.cs
│       ├── Saturn.Cd.Drive.Status.cs
│       ├── Saturn.Cd.Drive.Security.cs
│       ├── Saturn.Cd.Drive.Seek.cs
│       └── Saturn.Cd.Drive.Timing.cs
└── Media/
    ├── Saturn.Cd.Interface.cs
    └── Saturn.Disc.Drive.cs
```

Transformer les deux classes principales en :

```
internal sealed partial class SaturnCdBlock : IDisposable
```

```
internal sealed partial class SaturnCdDrive
```

Conserver leurs noms de types.

## **3. Corriger les dépendances avant le déplacement**

J'ai identifié un problème architectural supplémentaire : le SH7034 et le SH-2 dépendent directement de `SaturnCdDrive`.

Ce couplage empêche de déplacer simplement les fichiers, puisque Chips ne doit jamais référencer SegaEmu.

### **Nouveau fichier**

`src/RetroMediaLab.Chips/CPU/Hitachi/SH1/Interfaces/ISerial.Device.cs`

```
namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;

public interface ISerialDevice
{
    int GetSerialBit();
    void SetSerialBit(int bit);
}
```

### **Dans&#x20;**`SaturnSh7034.cs`

Supprimer la dépendance au dossier CD :

```
using RetroMediaLab.Chips.Controllers.Sega.CD;
```

Remplacer par :

```
using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
```

Remplacer les deux méthodes par :

```
private void TickSerial(int channel, ISerialDevice device)
{
    ref SerialChannel serial = ref _sci[channel];

    int cyclesPerBit = (serial.Brr + 1) * 4;

    if ((_sci[0].Ssr & SciTend) != 0)
    {
        serial.SerialClockCounter = 0;
        return;
    }

    Debug.Assert((serial.Smr & 3) < 2);

    serial.SerialClockCounter++;

    if (serial.SerialClockCounter > cyclesPerBit)
    {
        if ((serial.Scr & SciTe) != 0 &&
            (serial.Scr & SciRe) != 0)
        {
            ReceiveSerialBit(device.GetSerialBit(), 0);
            device.SetSerialBit(TransmitSerialBit(0));
        }

        serial.SerialClockCounter = 0;
    }
}

internal void RunOnchipCycles(
    int cycles,
    ISerialDevice device)
{
    TickTimerFast(3, cycles);
    TickTimerFast(4, cycles);

    for (int cycle = 0; cycle < cycles; cycle++)
        TickSerial(0, device);
}
```

### **Dans&#x20;**`SaturnSh2Core.cs`

Remplacer `ExecuteSh1()` par :

```
public void ExecuteSh1(
    SaturnMemory.Sh2MemoryMap memory,
    uint cycles,
    ISerialDevice device)
{
    SaturnSh2Interpreter.ExecuteSh1(
        State, memory, cycles);

    memory.Sh1!.RunOnchipCycles(
        (int)cycles, device);

    WdtExec(cycles);

    State.Cycles = State.Cycles < cycles
        ? 0
        : State.Cycles - cycles;
}
```

### **Dans&#x20;**`SaturnCdDrive`

Implémenter `ISerialDevice` avec les méthodes existantes, sans modifier leur comportement.

Cela supprime la dépendance directe du CPU envers le lecteur CD.

## **4. Autres dépendances à résoudre**

Le déplacement nécessite également de traiter :

- `SaturnMemory` : dépendance directe à `SaturnCdBlock`.
- `SaturnCartridge` : accès CS2.
- Les accès internes DMA du SH7034 depuis `SaturnCdDrive`.
- Les raccordements YGR et MPEG.
- Les accès QuickLoad et BIOS HLE.

Je n'ai pas encore terminé l'inspection de ces dépendances. L'arborescence proposée est donc la cible architecturale, mais pas encore un déplacement directement compilable.

**Il faut d'abord finaliser l'architecture et le découpage, puis seulement s'occuper des corrections matérielles et des optimisations.** Ne pas modifier les algorithmes CPU pendant cette restructuration.
## Dépendances établies avant déplacement

- CS2 : SaturnMemory possède déjà les tables de délégués mémoire ; son champ Cs2 doit seulement exposer les opérations 16/32 bits du périphérique A-Bus. Les accès octet du CD HLE ne faisaient que transmettre à SaturnCartridge avec le contexte CPU concerné : ce même raccordement direct est conservé. Aucun code de cartouche n'a besoin d'être déplacé.
- DMA SH7034 : le lecteur ne doit pas recevoir un accès global aux internes de Chips. Les registres DMA0 restent propriété du processeur ; les méthodes d'accès et de complétion nécessaires sont exposées. Destination et compteur sont lus après la récupération du secteur comme auparavant, TE puis IRQ après les écritures RAM. Aucun compteur de cycles émulé ne change.
- Le buffer SH1 DRAM reste dans SaturnMemory ; seul son accès nécessaire au câblage devient public. YGR reste dans Chips et ses méthodes publiques sont réutilisées. Les connexions MPEG et QuickLoad/BIOS restent dans le sous-système déplacé ou dans Saturn.Machine, sans nouvel algorithme.
- Aucun InternalsVisibleTo supplémentaire de Chips vers SegaEmu n'est ajouté.

## Ajustements imposés par l’arborescence réelle

Le dossier CD contient aussi CDC/CDD/GFX Mega-CD et SaturnCdAudio, hors des cinq fichiers visés par la revue ; ils sont conservés. Le dossier parent ne doit donc pas être supprimé. L'import CD de Saturn.Machine reste nécessaire pour SaturnCdAudio, pas pour l’ancien contrôleur déplacé.

Les fichiers du Block et son état partagent le namespace Hardware.CD ; leurs dossiers Block/Constants/Contracts/Services restent conformes à la cible. Cela évite de masquer le type de tampon interne Block par un namespace du même nom. Les noms de types et leurs corps sont conservés.

## Validation intermédiaire

- Compilation ciblée SegaEmu Debug : réussie, zéro erreur.
- Comparaison syntaxique des corps de 178 méthodes déplacées : aucune différence inattendue. Seul DoDataRead change son accès au port DMA SH7034 ; ce raccordement reste à valider fonctionnellement.
- Preuve : artifacts/saturn-cd-layout-results/method-equivalence.json.
- Compilation Release réussie ; contrôles ciblés et mesures terminés ci-dessous.


### Premières mesures ciblées

Banc temporaire dans la même assembly de test : ancienne source et version déplacée, six passages alternés, médiane. Charge : Execute(1) sans disque et deux lectures de registres. Les sommes de registres (74586103944) et les 60 notifications IRQ sont identiques à chaque passage.

| Configuration | Avant | Après | Variation du coût |
|---|---:|---:|---:|
| Debug | 88,370 ns | 88,025 ns | -0,39 % |
| Release, tiering désactivé | 13,020 ns | 13,416 ns | +3,04 % |

Ces chiffres concernent uniquement cette charge ; ils ne prouvent pas la fidélité du DMA, du CDDA ou du démarrage LLE. La dispersion est conservée dans bench-Debug.json et bench-Release.json. Le premier passage Release avec tiering actif a été écarté : la compilation progressive rendait ses médianes non comparables. Compilation ciblée Release : réussie, zéro erreur.

### Validation DMA et série

- Debug et Release : 16 cas DMA identiques (CHCR 0/1/3/5 × TCR 0/1/32/1170), RAM complète, TE, IRQ et FAD comparés. Destination masquée testée avec DAR=0x80020 ; secteur synthétique pregap FAD=12.
- Debug et Release : 104 bits émis et reçus identiques ; compteurs et octets reçus identiques.
- Le média réel, le CDDA et le démarrage du firmware SH1 ne sont pas couverts par ce banc.

Dernière campagne, six passages alternés, tiering désactivé :

| Charge | Debug avant → après | Release avant → après |
|---|---:|---:|
| Execute + deux registres | 91,349 → 88,860 ns (-2,72 %) | 13,402 → 14,298 ns (+6,68 %) |
| DMA 32 mots, secteur pregap | 890,675 → 859,840 ns (-3,46 %) | 88,560 → 92,805 ns (+4,79 %) |

Il ne s'agit pas d'une optimisation. Les variations Release sont signalées ; aucune amélioration globale ni FPS n'est revendiquée. Les valeurs des campagnes précédentes ci-dessus sont historiques ; les JSON courants contiennent cette dernière campagne et sa dispersion.

## Bilan du lot architectural

Les cinq fichiers visés sont répartis dans SegaEmu ; SH7034 et YGR restent dans Chips. Les raccordements mémoire, série, DMA, MPEG et QuickLoad compilent en Debug/Release. La recherche des anciens types SaturnCdBlock/SaturnCdDrive/SaturnCdInterface dans Chips ne retourne aucune référence. git diff --check ne signale aucun défaut. Aucun algorithme CPU n’a été modifié. Les tests ponctuels ne constituent pas une validation complète du démarrage LLE ni du CDDA sur disque réel ; ces comportements ne sont pas déclarés nouvellement validés.

Les fichiers techniques fournis sont intégrés dans ce document, le schéma est en Mermaid, et le travail SIMD futur reste dans ../future/Optical.Simd.SSE2.NEON.md. Aucun commit créé.
