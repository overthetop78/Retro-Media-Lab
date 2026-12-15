# Saturn — suite architecturale du commit c4bf12c9

## Plan de réalisation, dans l’ordre fourni

- [x] 1. Extraire les accès mémoire
  - [x] Créer `src/RetroMediaLab.Chips/Common/Memory/Memory.Access{,.BigEndian,.WordSwapped,.Reversed,.Stream}.cs` avec les méthodes existantes renommées ; supprimer `Controllers/Sega/Saturn.Memory.Access.cs` et modifier leurs références dans les consommateurs et tests.
  - [x] Modifier ce document avec les contrôles d’équivalence et mesures ciblées Debug/Release de cette extraction.
  - [x] Supprimer artifacts/saturn-memory-check après conservation des résultats JSON dans artifacts/saturn-memory-results.
- [x] 2. Déplacer le CDDA
  - [x] Créer `Machines/Saturn/Hardware/CD/Audio/Saturn.Cd.Audio{,.Control,.Receive,.Read}.cs` avec les membres existants, supprimer `Chips/Controllers/Sega/CD/SaturnCdAudio.cs` et modifier les imports des consommateurs.
  - [x] Déplacer les deux tests CDDA de 	ests/RetroMediaLab.Chips.Tests/SegaEmu/ScspHardwareTests.cs vers 	ests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/Saturn.Cd.Audio.Tests.cs : ils testent désormais le composant de SegaEmu ; conserver les assertions. Valider ces seuls tests puis consigner les résultats.
  - [x] Créer un banc autonome temporaire artifacts/saturn-cdda-check/ comparant l’ancien tampon et les fichiers déplacés ; enregistrer l’identité PCM et les coûts Debug/Release dans artifacts/saturn-cdda-results/, puis supprimer le banc après validation.
  - [x] Modifier 	ests/RetroMediaLab.LocalEmulationTests/RetroMediaLab.LocalEmulationTests.csproj : corriger la référence introuvable à Shared/Upd765TestCommands.cs vers le fichier existant, puis vérifier la compilation et les seuls tests CDDA déplacés (demande utilisateur explicite).
- [x] 3. Découpler les cartouches de la cartographie
  - [x] Modifier `SaturnCartridge.cs`, `Saturn.Memory.cs` et leurs raccordements après identification des dépendances ; inscrire ici les changements précis avant exécution.
  - [x] Modifier SaturnCartridge.cs : recevoir le formateur Backup RAM par constructeur au lieu d’appeler SaturnMemory ; modifier Saturn.Memory.cs pour rendre le formateur existant accessible et Managed.Core.cs pour le raccorder, sans changement de contenu formaté.
  - [x] Modifier Saturn.Memory.cs : recevoir une fabrique de MemoryHandlers CS0/CS1/CS2 au lieu du type SaturnCartridge ; déplacer les mêmes délégués dans une méthode de raccordement de Saturn.Machine.cs, appelée uniquement à l’initialisation. Compiler SegaEmu pour valider ces frontières.
- [x] 4. Déplacer les cartouches et le modem
  - [x] Créer les fichiers `Hardware/Cartridge/Contracts/Saturn.Cartridge.Type.cs`, `Hardware/Cartridge/Services/Saturn.Cartridge.*.cs` et `Hardware/Modem/Saturn.Japanese.Modem.cs` selon la répartition fournie ; supprimer les sources remplacées et modifier leurs consommateurs.
  - [x] Créer artifacts/saturn-cartridge-layout/Cartridge.Split.csproj et Cartridge.Split.cs : découper syntaxiquement les membres sans réécriture, enregistrer leur identité dans artifacts/saturn-cartridge-results/, puis supprimer l’outil après validation.
  - [x] Modifier Machines/Saturn/Saturn.Bios.cs : rendre interne le BIOS HLE propre à la machine pour correspondre au type cartouche interne ; modifier Common/Memory/Memory.Access.Word.Swapped.cs : rendre publics les deux accès octet utilisés par la cartouche déplacée, corps inchangés.
  - [x] Modifier Common/Memory/Memory.Access.Stream.cs : rendre publics Load/Save existants, nécessaires à la cartouche désormais hors de Chips ; conserver les corps. Recompiler SegaEmu après ces corrections de frontière d’assembly.
- [x] 5. Dissocier le bus SH-2
  - [x] Modifier les fichiers SH-2/SH7034/SCU et les contrats existants après analyse, en inscrivant les changements précis ici avant exécution ; conserver les chemins cache, fetch et DMA.
  - [x] Modifier CPU/Hitachi/SH2/Saturn.Sh2.Core.cs : extraire le décodage Sh2DmaAccess sans changer son corps vers Controllers/Sega/Saturn.Memory.Mapping.Dma.cs ; ajouter le délégué DmaAccess au bus et le raccorder lors de MappedMemoryInit. Garder les séquences de transfert DMA internes au CPU.
  - [x] Modifier CPU/Hitachi/SH2/Saturn.Sh2.Interpreter.cs : déplacer InitializeFetchList et les fonctions Fetch propres à la console vers Controllers/Sega/Saturn.Memory.Mapping.Instruction.cs, conserver le test du cache interne dans FetchInstruction ; fournir les mêmes tables par la cartographie lors de l’initialisation SH1/SH2.
  - [x] Modifier puis renommer CPU/Hitachi/SH2/SaturnSh2Idle.cs en Sh2.Idle.cs : adapter ses appels FetchInstruction à la table fournie par le bus, comme l’interpréteur, sans modifier la détection des boucles.
  - [x] Créer CPU/Hitachi/SH2/Sh2.Bus.cs : extraire la classe imbriquée Sh2MemoryMap sous le nom Sh2Bus et le record MemoryHandlers existant ; remplacer les références au type imbriqué dans les consommateurs, conserver les délégués mémoire et les opérations CPU. Retirer ensuite les propriétés de raccordement console de cette classe avant de déplacer SaturnMemory.
  - [x] Modifier Saturn.Memory.Mapping.Dma.cs et Saturn.Memory.Mapping.Instruction.cs : capturer les raccordements console dans les délégués créés à l’initialisation ; retirer de Sh2.Bus.cs InstructionMemory, InstructionVdp1, DmaPeripherals et les champs CS propres aux cartouches. Conserver les adresses, masques, opérations et le test du cache existants.
  - [x] Modifier puis renommer SaturnSh2Cache.cs en Sh2.Cache.cs : déplacer uniquement CacheRefillRead, décodage console, dans Saturn.Memory.Mapping.Cache.cs ; conserver RefillCache, ses cycles et l’ordre des quatre lectures dans le CPU. Ajouter le délégué ReadCacheRefill au bus et le raccorder à l’initialisation.
  - [x] Modifier SH1/Saturn.Sh7034.cs : recevoir ISh2Bus, un signal DREQ et le callback de remise à zéro DRAM ; conserver les registres et RAM internes. Créer Saturn.Memory.Mapping.SH1.cs avec les six lectures/écritures externes existantes ; raccorder ce bus dans Saturn.Machine, sans modifier les masques ou les accès aux données.
  - [x] Modifier Sh2.Bus.cs : exposer les points d’initialisation et de raccordement utilisés par la machine (tables fetch, refill/DMA, paire de CPU, broche capture), sans changer les corps ni exposer les tableaux internes.
- [x] 6. Déplacer la mémoire Saturn
  - [x] Créer les fichiers `Hardware/Memory/Contracts/Saturn.Memory.*.cs` et `Hardware/Memory/Services/Saturn.Memory.*.cs` listés dans la référence ci-dessous ; supprimer la source remplacée et modifier les consommateurs.
  - [x] Modifier CPU/Hitachi/SH2/Sh2.Core.cs : rendre publique la méthode InputCaptureWriteWord existante, broche utilisée par le câblage DMA Saturn déplacé, sans changer son contenu ; compiler ce raccordement.
- [x] 7. Déplacer le contrat A-Bus
  - [x] Déplacer `Chips/Controllers/Sega/Interfaces/ISaturn.ABus.Device.cs` vers la mémoire Saturn dans SegaEmu après découplage ; modifier ses consommateurs.
- [x] 8. Restructurer YGR
  - [x] Créer `Chips/Controllers/Hitachi/YGR/Constants/Ygr.Constants.cs` et `Services/Ygr.*.cs` selon la référence ; supprimer `SaturnYgr.cs` et modifier les références au type `Ygr`.
  - [x] Créer artifacts/saturn-chip-layout/Chip.Split.csproj et Chip.Split.cs : découpage Roslyn YGR/SMPC/SCU conservant les membres, résultats d’équivalence dans artifacts/saturn-chip-results ; supprimer l’outil après validation des trois composants.
- [x] 9. Restructurer SMPC
  - [x] Créer `Chips/Controllers/Hitachi/SMPC/Contracts/Smpc.*.cs` et `Services/Smpc.*.cs` selon la référence ; supprimer les fichiers remplacés et modifier les références à `Smpc` et `SmpcState`.
- [x] 10. Examiner puis restructurer SCU
  - [x] Modifier ce document avec les usages des deux moteurs, puis créer les fichiers SCU par responsabilité selon la référence, sans fusion ni suppression arbitraire.
- [ ] 11. Valider HLE/LLE et CDDA
  - [x] Modifier ce document avec les résultats des contrôles ciblés et les preuves conservées ; supprimer les seuls bancs temporaires et leurs artefacts après usage.
- [ ] 12. Optimisations individuelles
  - [x] Modifier ce document avec les coûts mesurés et les candidats justifiés avant toute modification des composants ; consigner séparément chaque résultat avant/après.

## Schéma fourni

```mermaid
flowchart BT
 subgraph Chips[RetroMediaLab.Chips]
  Bus[Interfaces de bus et signaux matériels]
  SH1[SH7034] --- Bus
  SH2[SH-2] --- Bus
  SCU[SCU] --- Bus
 end
 subgraph Sega[SegaEmu — Saturn]
  Map[Cartographie mémoire Saturn]
  Bios[BIOS / RAM] --- Map
  Cart[Cartouches] --- Map
  Cd[CD Block] --- Map
  Peripheral[Périphériques] --- Map
 end
 Map --> Bus
```

## Texte technique fourni
J'ai maintenant récupéré **l'arborescence réelle du commit&#x20;**`c4bf12c9`, et pas celle de la branche par défaut.

Il reste effectivement du travail architectural. Le déplacement du CD Saturn n'a résolu qu'une partie des dépendances entre les puces et la machine.

# **1. Inventaire des composants Saturn restant dans Chips**

| Composant                   | Nature                                     | Décision                                |
| --------------------------- | ------------------------------------------ | --------------------------------------- |
| `SaturnCdAudio`             | Tampons CDDA/MPEG                          | Déplacer                                |
| `SaturnMemory`              | Mémoire et bus de la console               | Déplacer après découplage               |
| `SaturnMemoryAccess`        | Fonctions génériques d'accès mémoire       | Extraire et renommer                    |
| `SaturnCartridge`           | Assemblage des cartouches Saturn           | Déplacer                                |
| `SaturnCartridgeChipSelect` | Décodage CS1 des cartouches                | Déplacer                                |
| `SaturnJapaneseModem`       | Simulation du périphérique modem           | Déplacer                                |
| `ISaturnABusDevice`         | Contrat du bus Saturn                      | Déplacer après découplage               |
| `SaturnYgr`                 | Circuit intégré Sega                       | Conserver et renommer                   |
| `SaturnSmpc`                | Circuit intégré Sega                       | Conserver et renommer                   |
| `SaturnScuInterpreter`      | Émulation SCU/DSP                          | Conserver et restructurer               |
| `SaturnScu`                 | Autre implémentation SCU issue de Saturnin | Examiner son utilisation avant décision |

Contrairement à ce que j'avais indiqué précédemment, **le BIOS et le moteur vidéo logiciel sont déjà dans SegaEmu**. Il ne faut donc pas les déplacer depuis Chips.

# **2. Déplacer immédiatement&#x20;**`SaturnCdAudio`

Source :

```
src/RetroMediaLab.Chips/Controllers/Sega/CD/
└── SaturnCdAudio.cs
```

Destination :

```
Machines/Saturn/Hardware/CD/Audio/
├── Saturn.Cd.Audio.cs
├── Saturn.Cd.Audio.Control.cs
├── Saturn.Cd.Audio.Receive.cs
└── Saturn.Cd.Audio.Read.cs
```

Le commentaire du fichier lui-même confirme que ces tampons appartiennent à l'intégration CD/MPEG, et non au SCSP.

Répartition exacte :

| Fichier                      | Méthodes                                        |
| ---------------------------- | ----------------------------------------------- |
| `Saturn.Cd.Audio.cs`         | Champs et constructeur                          |
| `Saturn.Cd.Audio.Control.cs` | `Clear()`                                       |
| `Saturn.Cd.Audio.Receive.cs` | `ReceiveCdda()`, `ReceiveMpeg()`                |
| `Saturn.Cd.Audio.Read.cs`    | `ReadSample()`, `ReadBlock()`, `CompleteRead()` |

Déclaration commune :

```
namespace RetroMediaLab.Emulation.Sega.Emulators
    .SegaEmu.Machines.Saturn.Hardware.CD.Audio;

internal sealed partial class SaturnCdAudio
{
    // Membres existants.
}
```

Modifier les imports des consommateurs, notamment `Saturn.Machine.cs`.

Aucun changement des tampons, des seuils de remplissage, du PCM ou du fonctionnement des deux moteurs SCSP pendant le déplacement.

# **3. Déplacer les cartouches Saturn**

Les fichiers suivants ne représentent pas des puces :

```
SaturnCartridge.cs
SaturnCartridgeChipSelect.cs
SaturnJapaneseModem.cs
```

`SaturnCartridge.cs` contient notamment le décodage des cartouches Action Replay, les extensions DRAM, les cartouches de sauvegarde, la Flash et les chip selects.

Destination :

```
Machines/Saturn/Hardware/Cartridge/
├── Contracts/
│   └── Saturn.Cartridge.Type.cs
└── Services/
    ├── Saturn.Cartridge.cs
    ├── Saturn.Cartridge.Control.cs
    ├── Saturn.Cartridge.Flash.cs
    ├── Saturn.Cartridge.Action.Replay.cs
    ├── Saturn.Cartridge.Dram.cs
    ├── Saturn.Cartridge.Backup.Ram.cs
    ├── Saturn.Cartridge.Rom.cs
    ├── Saturn.Cartridge.Chip.Select.cs
    ├── Saturn.Cartridge.CS0.cs
    ├── Saturn.Cartridge.CS1.cs
    └── Saturn.Cartridge.CS2.cs
```

Transformer :

```
public sealed class SaturnCartridge<TSh2>
```

En :

```
internal sealed partial class SaturnCartridge<TSh2>
```

Déplacer `SaturnJapaneseModem.cs` dans :

```
Machines/Saturn/Hardware/Modem/
└── Saturn.Japanese.Modem.cs
```

Ce dernier contient essentiellement des réponses fixes aux accès CS0, CS1 et CS2. Il ne constitue pas actuellement une véritable émulation de puce modem.

La Flash des cartouches pourra ultérieurement être raccordée à une véritable puce Flash générique, après identification de sa référence. Ne pas modifier son comportement maintenant.

# **4. Extraire les fonctions&#x20;**`SaturnMemoryAccess`

C'est une dépendance commune aux CPU, aux cartouches, au SCSP et aux processeurs vidéo.

Les fonctions T1, T2 et T3 correspondent à trois organisations différentes des octets en mémoire, héritées de Yabause. Ce ne sont pas trois contrôleurs matériels.

Il faut retirer le nom `Saturn` et sortir ce fichier de `Controllers/Sega`.

Destination proposée :

```
RetroMediaLab.Chips/
└── Common/
    └── Memory/
        ├── Memory.Access.cs
        ├── Memory.Access.Big.Endian.cs
        ├── Memory.Access.Word.Swapped.cs
        ├── Memory.Access.Reversed.cs
        └── Memory.Access.Stream.cs
```

Correspondances :

| Nom actuel           | Nouveau nom           |
| -------------------- | --------------------- |
| `SaturnMemoryAccess` | `MemoryAccess`        |
| `T1ReadByte`         | `ReadByteBigEndian`   |
| `T2ReadByte`         | `ReadByteWordSwapped` |
| `T3ReadByte`         | `ReadByteReversed`    |
| `T123Load`           | `Load`                |
| `T123Save`           | `Save`                |

Même nomenclature pour les opérations Word, Long et les écritures.

### **Exemple complet pour le chemin T2**

`Memory.Access.Word.Swapped.cs` :

```
namespace RetroMediaLab.Chips.Common.Memory;

public static partial class MemoryAccess
{
    public static byte ReadByteWordSwapped(
        ReadOnlySpan<byte> memory, uint address)
    {
        return memory[(int)(
            BitConverter.IsLittleEndian
                ? address ^ 1
                : address)];
    }

    public static ushort ReadWordWordSwapped(
        ReadOnlySpan<byte> memory, uint address)
    {
        return BitConverter.ToUInt16(
            memory[(int)address..]);
    }

    public static uint ReadLongWordSwapped(
        ReadOnlySpan<byte> memory, uint address)
    {
        uint value = BitConverter.ToUInt32(
            memory[(int)address..]);

        return BitConverter.IsLittleEndian
            ? (value << 16) | (value >> 16)
            : value;
    }

    public static void WriteByteWordSwapped(
        Span<byte> memory, uint address, byte value)
    {
        memory[(int)(
            BitConverter.IsLittleEndian
                ? address ^ 1
                : address)] = value;
    }

    public static void WriteWordWordSwapped(
        Span<byte> memory, uint address, ushort value)
    {
        BitConverter.TryWriteBytes(
            memory.Slice((int)address, sizeof(ushort)),
            value);
    }

    public static void WriteLongWordSwapped(
        Span<byte> memory, uint address, uint value)
    {
        if (BitConverter.IsLittleEndian)
            value = (value << 16) | (value >> 16);

        BitConverter.TryWriteBytes(
            memory.Slice((int)address, sizeof(uint)),
            value);
    }
}
```

Les corps restent identiques. Il s'agit uniquement d'une extraction et d'un renommage, sans changer l'organisation effective des octets.

# **5. Sortir&#x20;**`SaturnMemory`**&#x20;de Chips**

C'est la partie la plus délicate. Le problème est plus profond qu'un simple changement de namespace.

Les fichiers suivants dépendent directement de `SaturnMemory.Sh2MemoryMap` :

- `Saturn.Sh2.Core.cs`
- `SaturnSh2Interpreter.cs`
- `SaturnSh2Cache.cs`
- `SaturnSh2Idle.cs`
- `SaturnScuInterpreter.cs`

Le SH7034 dépend également directement de `SaturnMemory` et de `SaturnYgr`.

Le processeur SH-2 connaît actuellement les adresses et les périphériques spécifiques à la Saturn. Ce n'est pas normal pour une implémentation générique de processeur.

## **5.1. Séparer la mémoire physique et le bus du processeur**

Il faut distinguer :

| Responsabilité                                 | Projet propriétaire |
| ---------------------------------------------- | ------------------- |
| BIOS ROM                                       | SegaEmu             |
| WRAM haute et basse                            | SegaEmu             |
| Backup RAM                                     | SegaEmu             |
| DRAM du CD Block                               | SegaEmu             |
| Cartographie des périphériques Saturn          | SegaEmu             |
| Décodage des espaces d'adressage internes SH-2 | Chips               |
| Cache SH-2                                     | Chips               |
| Registres internes SH-2                        | Chips               |
| DMA interne SH-2                               | Chips               |
| Communication avec le bus externe              | Contrats Chips      |

### **Architecture cible**

## **5.2. Utiliser les contrats existants**

Il existe déjà :

```
CPU/Hitachi/SH2/Contracts/ISh2Bus.cs
```

Cette interface fournit notamment :

```
byte Read8(uint address);
ushort Read16(uint address);
uint Read32(uint address);

void Write8(uint address, byte value);
void Write16(uint address, ushort value);
void Write32(uint address, uint value);

ushort Fetch16(uint address);

byte ReadDma8(uint address);
ushort ReadDma16(uint address);
uint ReadDma32(uint address);
```

Il ne faut pas créer un deuxième bus générique identique.

En revanche, le moteur SH-2 Saturn hérité de Yabause possède des chemins spécialisés pour le cache, les lectures d'instructions et le DMA. Il faut préserver ces chemins rapides en externalisant uniquement le décodage spécifique à la console.

Ne pas remplacer brutalement toutes les lectures par des appels génériques `ISh2Bus` sans vérifier les cycles et les performances.

## **5.3. Arborescence mémoire définitive**

```
Machines/Saturn/Hardware/Memory/
├── Contracts/
│   ├── Saturn.Memory.Handlers.cs
│   └── Saturn.Memory.Peripherals.cs
└── Services/
    ├── Saturn.Memory.cs
    ├── Saturn.Memory.Mapping.cs
    ├── Saturn.Memory.Mapping.SH1.cs
    ├── Saturn.Memory.Mapping.SH2.cs
    ├── Saturn.Memory.Mapping.Dma.cs
    ├── Saturn.Memory.Mapping.Instruction.cs
    ├── Saturn.Memory.Bios.cs
    ├── Saturn.Memory.Work.Ram.cs
    ├── Saturn.Memory.Backup.Ram.cs
    └── Saturn.Memory.Dram.cs
```

La classe imbriquée `Sh2MemoryMap` doit être dissociée de `SaturnMemory` : ses parties propres au processeur restent dans Chips, ses tables et raccordements spécifiques à la console passent dans SegaEmu.

# **6. Renommer et découper les véritables contrôleurs Sega**

## **YGR**

Emplacement actuel correct :

`Controllers/Hitachi/YGR/`

Nouveau découpage :

```
YGR/
├── Constants/
│   └── Ygr.Constants.cs
└── Services/
    ├── Ygr.cs
    ├── Ygr.Fifo.cs
    ├── Ygr.Interrupt.cs
    ├── Ygr.Dma.cs
    ├── Ygr.Bus.A.Read.cs
    ├── Ygr.Bus.A.Write.cs
    ├── Ygr.Bus.SH1.Read.cs
    └── Ygr.Bus.SH1.Write.cs
```

```
namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;

public sealed partial class Ygr
```

Les références SH-1 et A-Bus sont légitimes : elles correspondent aux connexions matérielles du circuit.

## **SMPC**

Emplacement actuel correct :

`Controllers/Hitachi/SMPC/`

```
SMPC/
├── Contracts/
│   ├── Smpc.State.cs
│   └── Smpc.Connections.cs
└── Services/
    ├── Smpc.cs
    ├── Smpc.Control.cs
    ├── Smpc.Command.cs
    ├── Smpc.Command.Intback.cs
    ├── Smpc.Clock.cs
    ├── Smpc.Rtc.cs
    ├── Smpc.Interrupt.cs
    ├── Smpc.Peripheral.cs
    ├── Smpc.Register.Read.cs
    ├── Smpc.Register.Write.cs
    └── Smpc.Timing.cs
```

Renommer `SaturnSmpc` en `Smpc` et `SaturnSmpcState` en `SmpcState`.

## **SCU**

Il existe **deux implémentations distinctes** :

| Type                   | Taille | Origine  |
| ---------------------- | ------ | -------- |
| `SaturnScuInterpreter` | 102 Ko | Yabause  |
| `SaturnScu`            | 40 Ko  | Saturnin |

Le premier est utilisé par `SaturnMachine`.

Il ne faut ni fusionner ni supprimer arbitrairement le second.

Structure cible :

```
SCU/
├── Constants/
├── Contracts/
├── Interfaces/
└── Services/
    ├── Scu.cs
    ├── Control/
    ├── Registers/
    ├── Interrupts/
    ├── Dma/
    ├── Timers/
    └── Dsp/
        ├── Scu.Dsp.cs
        ├── Scu.Dsp.Instruction.cs
        ├── Scu.Dsp.Arithmetic.cs
        ├── Scu.Dsp.Memory.cs
        ├── Scu.Dsp.Dma.cs
        └── Scu.Dsp.Control.cs
```

Le DSP appartient matériellement au SCU. Il doit rester dans son arborescence.

# **7. Ordre impératif des travaux**

| Étape | Intervention                                        |
| ----- | --------------------------------------------------- |
| 1     | Extraire `SaturnMemoryAccess`                       |
| 2     | Déplacer et découper `SaturnCdAudio`                |
| 3     | Découpler les cartouches de la cartographie mémoire |
| 4     | Déplacer les cartouches et le modem japonais        |
| 5     | Dissocier le bus SH-2 de la mémoire Saturn          |
| 6     | Déplacer et découper `SaturnMemory`                 |
| 7     | Déplacer `ISaturnABusDevice`                        |
| 8     | Renommer et découper YGR                            |
| 9     | Renommer et découper SMPC                           |
| 10    | Auditer et restructurer SCU                         |
| 11    | Valider le démarrage Saturn HLE/LLE et CDDA         |
| 12    | Optimiser individuellement les composants           |

**Réserve importante :** j'ai inspecté l'arborescence et les principales dépendances du commit exact. Le découplage complet du bus SH-2 nécessite encore des remplacements de code précis ; je ne considère pas les étapes 3 à 7 comme directement compilables en l'état de cette proposition.

Ne pas modifier les instructions CPU, ne pas introduire de régression de performances et ne pas créer de dépendance de Chips vers SegaEmu.

## Étape 1 — résultats

Extraction et références mises à jour ; compilation ciblée SegaEmu Debug : zéro erreur. Banc autonome compilé Debug et Release : 3 075 comparaisons identiques (trois organisations mémoire, chargement/sauvegarde). Deux millions de couples écriture/lecture T2 32 bits, six passages alternés, tiering désactivé : Debug 40,1686 → 40,7078 ns (+1,34 % de coût) ; Release 1,130875 → 1,037575 ns (-8,25 %). Dispersion enregistrée dans artifacts/saturn-memory-results ; aucun gain architectural revendiqué.






## Étape 2 — CDDA

Quatre fichiers déplacés et deux méthodes de test transférées sans changement d’assertions. Hôte ciblé : 4/4 cas Debug (573 ms) et Release (627 ms). Comparaison autonome : 40 blocs PCM identiques dans chacun des deux builds, modes sectorBuffered activé et désactivé. Six passages alternés, tiering désactivé : réception/lecture/validation d’un secteur Debug 192,505 → 182,960 ns (-4,96 %), Release 50,690 → 47,660 ns (-5,98 %). Dispersion conservée dans artifacts/saturn-cdda-results ; aucun nouvel algorithme.

Le projet général avait échoué sur un lien périmé Upd765TestCommands.cs ; le fichier réel est Shared/Upd765.Test.Commands.cs. Correction autorisée par l’utilisateur, inscrite au plan.



Référence UPD765 corrigée dans Include et Link ; projet LocalEmulationTests recompilé avec succès. Les seuls tests SaturnCdAudioTests exécutés : 4/4 réussis en Debug, 488 ms. Pas de campagne générale.



## Étape 3 — raccordements des cartouches

Le formateur Backup RAM existant est transmis au constructeur ; ses écritures restent inchangées. MappedMemoryInit reçoit une fabrique des MemoryHandlers existants, liée dans Saturn.Machine ; elle est appelée deux fois à l’initialisation, pour les contextes maître/esclave. Les délégués des tables mémoire restent directs, sans couche par lecture/écriture. La référence du bus mémoire au type SaturnCartridge est supprimée. Compilation ciblée SegaEmu Debug : zéro erreur (13,86 s).



## Complément utilisateur — nommage des fichiers modifiés

- [x] Renommer Machines/Saturn/SaturnVideoShared.cs en Saturn.Video.Shared.cs, SaturnVideoSharedTypes.cs en Saturn.Video.Shared.Types.cs et SaturnVideoSoftware.cs en Saturn.Video.Software.cs ; corriger les références explicites de fichiers sans changer le code.



### Renommages complémentaires après inventaire du worktree
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/SaturnSh2Interpreter.cs` en `Saturn.Sh2.Interpreter.cs` et mettre à jour les chemins explicitement référencés.
- [x] Renommer `src/RetroMediaLab.Chips/Video/Sega/VDP1/SaturnVdp1.cs` en `Saturn.Vdp1.cs` et mettre à jour les chemins explicitement référencés.
- [x] Renommer `src/RetroMediaLab.Chips/Video/Sega/VDP2/SaturnVdp2.cs` en `Saturn.Vdp2.cs` et mettre à jour les chemins explicitement référencés.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnBios.cs` en `Saturn.Bios.cs` et mettre à jour les chemins explicitement référencés.
- [x] Renommer `tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspHardwareTests.cs` en `Scsp.Hardware.Tests.cs` et mettre à jour les chemins explicitement référencés.



## Complément utilisateur — en-têtes

- [x] Modifier les fichiers C# recensés ci-dessous : supprimer uniquement les blocs d’en-tête de commentaires attribuant la source à Yabause ; conserver le code et les commentaires fonctionnels.
  - [x] Modifier `src\RetroMediaLab.Chips\Video\Sega\VDP2\SaturnVdp2State.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Video\Sega\VDP2\Saturn.Vdp2.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Video\Sega\VDP1\SaturnVdp1State.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Video\Sega\VDP1\Saturn.Vdp1.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\Yabause\Factories\MachineFactory.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\Yabause\Constants\OptionConstants.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\Yabause\Constants\FirmwareConstants.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\Yabause\Constants\CoreConstants.cs` si son en-tête contient cette référence.
  - [x] Modifier `tests\RetroMediaLab.LocalEmulationTests\Architecture\ConsoleFamilyModuleTests.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Common\Machines\Common\Enums\CoreEnums.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\SaturnTitanTypes.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\SaturnTitan.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\SaturnPeripheralTypes.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\SaturnPeripheral.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\SaturnMpegCard.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Saturn.Video.Software.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Saturn.Video.Shared.Types.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Saturn.Video.Shared.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Saturn.Machine.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Saturn.Bios.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\Modem\Saturn.Japanese.Modem.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Media\Saturn.Cd.Interface.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Drive\Services\Saturn.Cd.Drive.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Drive\Contracts\Saturn.Cd.Drive.State.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Block\Services\Saturn.Cd.Block.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Block\Contracts\Saturn.Cd.Block.State.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\Cartridge\Services\Saturn.Cartridge.Chip.Select.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Constants\FirmwareConstants.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kState.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOpF.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOpE.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOpD.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOpC.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOpB.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOpA.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp9.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp8.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp7.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp6.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp5.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp4.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp3.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp2.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp1.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kOp0.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kMacros.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kJumpTable.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kInterface.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kGeneratorTypes.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kGeneratorSupport.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kGenerator.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68kExecution.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Motorola\M68000\SaturnC68k.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Emulation.Sega\Emulators\Common\Interop\Dictionaries\CoreCatalog.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Controllers\Hitachi\YGR\SaturnYgr.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Controllers\Hitachi\SMPC\SaturnSmpcState.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Controllers\Hitachi\SMPC\SaturnSmpc.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Controllers\Yamaha\SCU\SaturnScuInterpreterState.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Controllers\Yamaha\SCU\SaturnScuInterpreter.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\Controllers\Sega\Saturn.Memory.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\SaturnSh2State.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\SaturnSh2Idle.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\SaturnSh2CacheState.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\SaturnSh2Cache.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\Saturn.Sh2.Interpreter.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\Saturn.Sh2.Core.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\Memory\Sh2ReadPageMap.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\Contracts\ISh2NativeMappedBus.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH2\Compilation\Sh2X64Block.Memory.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH1\SaturnSh7034State.cs` si son en-tête contient cette référence.
  - [x] Modifier `src\RetroMediaLab.Chips\CPU\Hitachi\SH1\Saturn.Sh7034.cs` si son en-tête contient cette référence.


- [x] Nettoyer les commentaires en tête de tous les fichiers C# de src et tests, indépendamment de leur contenu ; conserver le code et les commentaires internes. Consigner les chemins dans artifacts/header-cleanup-files.txt.



## Complément utilisateur — puces indépendantes de la Saturn

- [x] Renommer les fichiers et types Chips préfixés Saturn, puis leurs consommateurs et tests : SH7034 → Sh7034.*, SH-2 hérité → Sh2.Core/Interpreter/Cache/State/Idle, C68k → C68k.*, VDP1/VDP2 → Vdp1/Vdp2.*, contrôleurs YGR/SMPC/SCU selon les étapes déjà prévues. Vérifier les collisions avec les moteurs existants avant chaque renommage ; ne fusionner aucun moteur. La mémoire et les contrats propres à la console sont déplacés selon les étapes 5–7, pas maquillés en puces génériques.


## Étape 4 — déplacement des cartouches

128 membres comparés syntaxiquement avant/après découpage : tous identiques. Modem japonais et CS1 déplacés sans modification des opérations. Le BIOS HLE propre à la machine est interne ; les accès mémoire communs nécessaires aux cartouches sont publics. Compilation SegaEmu Debug : zéro erreur, 14,72 s. Preuve conservée : artifacts/saturn-cartridge-results/layout.json. L’outil temporaire est supprimé après validation.








### Étape 5 — état intermédiaire vérifié

Sh2Bus extrait et compilé. Les propriétés InstructionMemory, InstructionVdp1, DmaPeripherals et les champs CS console sont retirés de ce bus. Les tables fetch, le décodage DMA et le décodage des remplissages cache sont désormais dans les fichiers Saturn.Memory.Mapping.* ; cache interne et opérations d’instruction restent dans le CPU. Compilation ciblée Debug : zéro erreur, 13,76 s. Le découplage SH7034 reste à réaliser avant le déplacement de SaturnMemory ; aucune validation machine ni conclusion de performance n’est encore annoncée pour cette étape.



## Correction immédiate du nommage du worktree demandée par utilisateur
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Sega/Saturn.Memory.cs` en `Memory.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Sega/Saturn.Memory.Mapping.Cache.cs` en `Memory.Mapping.Cache.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Sega/Saturn.Memory.Mapping.Dma.cs` en `Memory.Mapping.Dma.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Sega/Saturn.Memory.Mapping.Instruction.cs` en `Memory.Mapping.Instruction.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Sega/Saturn.Memory.Mapping.SH1.cs` en `Memory.Mapping.SH1.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/SaturnInterrupt.cs` en `Scu.Interrupt.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/SaturnInterruptSources.cs` en `Scu.Interrupt.Sources.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/SaturnScu.cs` en `Scu.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/SaturnScuInterpreter.cs` en `Scu.Interpreter.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/SaturnScuInterpreterState.cs` en `Scu.Interpreter.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/SaturnScuRegisters.cs` en `Scu.Registers.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/SaturnScuState.cs` en `Scu.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/SaturnSmpc.cs` en `Smpc.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/SaturnSmpcState.cs` en `Smpc.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Controllers/Hitachi/YGR/SaturnYgr.cs` en `Ygr.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH1/Saturn.Sh7034.cs` en `Sh7034.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH1/SaturnSh7034State.cs` en `Sh7034.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Contracts/ISh2NativeMappedBus.cs` en `ISh2.Native.Mapped.Bus.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Saturn.Sh2.Core.cs` en `Sh2.Core.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Saturn.Sh2.Interpreter.cs` en `Sh2.Interpreter.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/SaturnSh2CacheState.cs` en `Sh2.Cache.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/SaturnSh2State.cs` en `Sh2.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68k.cs` en `C68k.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kExecution.cs` en `C68k.Execution.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kGenerator.cs` en `C68k.Generator.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kGeneratorSupport.cs` en `C68k.Generator.Support.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kGeneratorTypes.cs` en `C68k.Generator.Types.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kInterface.cs` en `C68k.Interface.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kJumpTable.cs` en `C68k.Jump.Table.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kMacros.cs` en `C68k.Macros.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp0.cs` en `C68k.Opcode.0.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp1.cs` en `C68k.Opcode.1.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp2.cs` en `C68k.Opcode.2.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp3.cs` en `C68k.Opcode.3.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp4.cs` en `C68k.Opcode.4.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp5.cs` en `C68k.Opcode.5.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp6.cs` en `C68k.Opcode.6.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp7.cs` en `C68k.Opcode.7.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp8.cs` en `C68k.Opcode.8.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOp9.cs` en `C68k.Opcode.9.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOpA.cs` en `C68k.Opcode.A.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOpB.cs` en `C68k.Opcode.B.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOpC.cs` en `C68k.Opcode.C.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOpD.cs` en `C68k.Opcode.D.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOpE.cs` en `C68k.Opcode.E.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kOpF.cs` en `C68k.Opcode.F.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/SaturnC68kState.cs` en `C68k.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Video/Sega/VDP1/Saturn.Vdp1.cs` en `Vdp1.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Video/Sega/VDP1/SaturnVdp1State.cs` en `Vdp1.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Video/Sega/VDP2/Saturn.Vdp2.cs` en `Vdp2.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Chips/Video/Sega/VDP2/SaturnVdp2State.cs` en `Vdp2.State.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Example/EmulationGlobalUsings.cs` en `Emulation.Global.Usings.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnDigitalGamepad.cs` en `Saturn.Digital.Gamepad.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnLightGun.cs` en `Saturn.Light.Gun.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnMpegCard.cs` en `Saturn.Mpeg.Card.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnPeripheral.cs` en `Saturn.Peripheral.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnPeripheralTypes.cs` en `Saturn.Peripheral.Types.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnTitan.cs` en `Saturn.Titan.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/SaturnTitanTypes.cs` en `Saturn.Titan.Types.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.
- [x] Renommer `src/RetroMediaLab.Emulation/HardDisks/FileSystems/Amiga/Pfs3/Doctor/Pfs3DoctorAccess.cs` en `Pfs3.Doctor.Access.cs`, corriger les références explicites et les types Chips préfixés Saturn correspondants.


- [x] Modifier Sh2.Cache.cs, Sh2.Bus.cs, Vdp1.State.cs, Vdp2.State.cs et leurs consommateurs : remplacer les derniers types SaturnSh2Cache, ISaturnVdp1Video et ISaturnVdp2Video par Sh2Cache, IVdp1Video et IVdp2Video. La mémoire et ISaturnABusDevice restent des éléments de la machine, à déplacer selon les étapes 6–7.





Étapes 5–6 : SH7034 découplé via ISh2Bus et signal DREQ, mémoire déplacée dans Hardware/Memory ; compilation SegaEmu Debug réussie (13,69 s). Les opérations CPU restent dans Chips. MemoryHandlers est réutilisé depuis Sh2Bus ; aucun second contrat identique créé.



## YGR et SMPC

YGR : 41 membres identiques après découpage, compilation Debug réussie. SMPC : 36 membres identiques, état et connexions déplacés dans Contracts, compilation Debug réussie (6,04 s). Les preuves sont dans artifacts/saturn-chip-results. Aucun algorithme changé.

## Étape 10 — usages SCU et découpage retenu

Saturn.Machine instancie ScuInterpreter ; aucune instanciation de Scu (moteur alternatif) n’est trouvée dans src/tests. Les deux moteurs restent distincts et sont conservés. Le DSP reste dans SCU. Le bloc conditionnel OPTIMIZED_DMA préexistant est conservé tel quel ; il contient encore des références au câblage console et demande un raccordement explicite avant validation de ce mode optionnel.

- [x] Déplacer et découper SCU/Scu.Interpreter.cs en Services/Interpreter/Scu.Interpreter.cs, Control/Scu.Interpreter.Control.cs, Dma/Scu.Interpreter.Dma.cs, Dsp/Scu.Interpreter.Dsp.Arithmetic.cs, Dsp/Scu.Interpreter.Dsp.Dma.cs, Dsp/Scu.Interpreter.Dsp.Instruction.cs, Registers/Scu.Interpreter.Registers.cs, Interrupts/Scu.Interpreter.Interrupts.cs ; conserver les régions conditionnelles et les méthodes entières. Déplacer Scu.Interpreter.State.cs dans Contracts. Conserver séparément le moteur alternatif.


- [x] Découper SCU/Scu.cs (moteur alternatif) en Services/Alternative/{Scu.cs,Control/Scu.Control.cs,Registers/Scu.Registers.Access.cs,Dma/Scu.Dma.cs,Interrupts/Scu.Interrupts.cs,Timers/Scu.Timers.cs} ; déplacer Scu.State.cs et Scu.Registers.cs dans Contracts/Alternative et les interruptions dans Enums. Harmoniser le namespace SCU et ses consommateurs ; conserver chaque membre.


SCU alternatif : 39 membres identiques après répartition par registres, DMA, interruptions et timers ; fichiers conservés sous Services/Alternative et Contracts/Alternative. Le moteur actif reste sous Services/Interpreter avec son DSP. Compilation SegaEmu Debug : zéro erreur, 13,69 s. Aucune fusion ni suppression de moteur.


## Validation finale — premiers résultats

SCU actif : 101/101 corps de méthodes identiques aux sources de c4bf12c9, après normalisation des noms de types ; comparaison sous les symboles de compilation par défaut. Tests ScspHardwareTests : 78/78 Debug (2 s), 78/78 Release (1 s). Aucune autre suite exécutée par ces filtres. Preuves dans artifacts/saturn-chip-results/Scu-interpreter-methods.json et artifacts/saturn-chips-tests-{Debug,Release}.log.


### Validation intégration et coûts — banc temporaire

- [x] Créer artifacts/saturn-integration/ : conserver les DLL Sega/Chips de référence encore présentes dans les sorties LocalEmulationTests avant reconstruction ; créer Saturn.Integration.csproj et Saturn.Integration.cs utilisant ManagedCore, Sega Rally et les BIOS locaux. Produire les signatures PCM/vidéo et les mesures dans artifacts/saturn-integration-results. Fermer chaque core dans finally et supprimer le banc après conservation des résultats.


- [x] Créer une copie de référence de c4bf12c9 dans artifacts/saturn-integration/baseline depuis git archive (sources et props), construire uniquement SegaEmu Debug/Release, comparer avec le worktree selon le même banc, puis supprimer cette copie après conservation des résultats. L’ancienne sortie x64/Release des tests datée du 4 novembre est exclue car non comparable.


### Validation du chemin conditionnel SCU

- [x] Créer Chips/Controllers/Yamaha/SCU/Contracts/Scu.Dma.Memory.cs avec les délégués de buffer, copie CD et notification RAM sonore nécessaires au chemin OPTIMIZED_DMA. Modifier Scu.Interpreter.Dma.cs pour utiliser ces raccordements au lieu des anciens champs console supprimés du bus ; conserver les transferts existants.
- [x] Créer SegaEmu/Machines/Saturn/Hardware/Memory/Services/Saturn.Memory.Mapping.Scu.cs : fournir ces raccordements depuis les mémoires et périphériques de la machine ; modifier MappedMemoryInit pour les affecter. Compiler le symbole YAB_OPTIMIZED_DMA=true et consigner le résultat sans activer ce mode par défaut.


- [x] Modifier Scsp.Memory.cs et Vdp2.cs : rendre accessibles leurs buffers DMA et la notification RAM sonore existants pour le raccordement console déplacé, sans changer les corps. Ajouter au contrat A-Bus local SegaEmu la signature RapidCopyT2 déjà implémentée par le CD Block.


- [x] Modifier le banc temporaire Saturn.Integration.cs : ajouter les mesures intrinsèques YGR, SMPC, SCU, bus SH2 et bus SH7034 avec délégués liés une seule fois ; comparer c4bf12c9/worktree Debug/Release, six passages par charge, résultats et signatures conservés dans artifacts/saturn-integration-results.


- [x] Corriger le surcoût introduit dans Sh7034.cs : essayer de lier une fois les six opérations ISh2Bus dans les MemoryHandlers existants, sans nouvelle interface ni allocation par accès. Remesurer uniquement le couple externe SH7034 en Debug/Release ; retirer cet essai si le bénéfice ne se confirme pas.


## Mesures intrinsèques et essai retiré

Toutes les signatures des cinq charges sont identiques avant/après. Premières médianes de six passages : SH7034 paire externe Debug 57,063 → 63,253 ns (+10,85 %), Release 4,242 → 6,436 ns (+51,73 %). Le coût absolu est faible mais la régression locale reste réelle dans ces médianes, et doit être distinguée des FPS HLE qui n’exercent pas ce CPU. Essai de liaison préalable des délégués : 6,693 ns Release, aucun bénéfice démontré ; essai retiré immédiatement. Les JSON complets et la dispersion sont conservés. Le raccordement ISh2Bus direct est rétabli.

OPTIMIZED_DMA : raccordements mémoire/son/CD fournis par SegaEmu, compilation Release sous YAB_OPTIMIZED_DMA=true réussie (zéro erreur). Mode non activé par défaut. Les buffers matériels existants sont exposés pour ce câblage, sans changement de leur contenu.


- [x] Essayer dans Sh7034.cs un dispatch préconstruit de 16 régions utilisant les MemoryHandlers existants : les régions RAM/registres internes appellent les mêmes opérations, les autres les six méthodes du bus externe. Mesurer seulement le couple externe SH7034 ; conserver uniquement si le surcoût baisse, sans altération des adresses.


Essai de dispatch par régions : 6,624 ns Release, contre 6,436 ns pour le bus direct ; aucun bénéfice démontré. Essai retiré, fichier Sh7034 rétabli à sa version avant l’essai. Aucun nouveau tableau ou délégué conservé pour ce dispatch.


### Analyse JIT SH7034

Le chemin externe Read16 se termine déjà par un tail.jmp vers ISh2Bus.Read16 ; il n’accumule pas de piles d’appels intermédiaires. Le coût ajouté est le routage et la résolution du bus externe, absents de l’ancienne lecture directe de la mémoire console. Nouvelle mesure avec code natif vérifié : 5,952 ns par paire, contre la première référence 4,242 ns. Le surcoût reste documenté et non résolu ; aucune optimisation artificielle ni dépendance Saturn n’est réintroduite. Désassemblages conservés dans artifacts/saturn-integration-results/sh7034-{before,current}-native.txt.

La première inspection JIT avait révélé une assembly de l’essai de dispatch encore jugée à jour par MSBuild après restauration d’un ancien timestamp. La source restaurée a été retouchée temporellement et recompilée ; le désassemblage final confirme le bus ISh2Bus direct. Les mesures de l’essai restent étiquetées comme telles.


### Tableau des premières mesures intrinsèques

| Build | Charge | Avant (ns) | Après (ns) | Écart du coût |
|---|---|---:|---:|---:|
| Debug | YGR register | 4,904 | 5,457 | 11,27 % |
| Debug | SMPC register | 3,682 | 3,997 | 8,54 % |
| Debug | SCU register | 4,727 | 4,361 | -7,75 % |
| Debug | SH2 bus word pair | 55,452 | 59,514 | 7,32 % |
| Debug | SH7034 external word pair | 57,063 | 63,253 | 10,85 % |
| Release | YGR register | 2,546 | 1,744 | -31,49 % |
| Release | SMPC register | 1,729 | 1,309 | -24,28 % |
| Release | SCU register | 1,743 | 2,461 | 41,18 % |
| Release | SH2 bus word pair | 6,169 | 6,676 | 8,21 % |
| Release | SH7034 external word pair | 4,242 | 6,436 | 51,73 % |

Les charges registre sont très courtes et dispersées ; ces premiers écarts ne constituent pas une preuve de gain. Signatures identiques pour les cinq charges dans les deux builds. Le tableau conserve l’état initial avant les essais SH7034 retirés ; le résultat JIT final est donné séparément ci-dessus.


- [x] Spécialiser Sh7034.cs en Sh7034<TBus> sur ISh2Bus, sans changer ses registres ni les instructions. Créer Interfaces/ISh7034.cs pour les broches/périphériques déjà consommés par le câblage, adapter Sh2Bus, le lecteur CD et la carte MPEG à ce contrat matériel. Dans SegaEmu, rendre le bus SH1 struct spécialisé et fournir la fabrique CPU ; mesurer l’accès direct et le chemin réellement routé avant de conserver l’essai.


- [x] Réduire dans les six façades Sh7034<TBus> le double test des régions internes à un seul garde de plage pour les accès externes usuels, sans changer les cas registres/RAM ; remesurer uniquement SH7034 et retirer si défavorable. Le JIT a confirmé la suppression de l’appel d’interface externe par spécialisation, mais conserve les deux comparaisons initiales.


Spécialisation générique : le JIT intègre le bus struct dans Read16 ; plus d’appel d’interface externe. Campagne de cinq millions de paires, six passages : Release direct 4,890 → 5,334 ns, routé 5,722 → 6,534 ns ; Debug direct 61,837 → 67,398 ns, routé 75,532 → 84,854 ns. Signatures identiques. Le surcoût reste présent et n’est pas considéré comme validé. Essai du garde de plage : 5,839 ns direct, aucun bénéfice démontré ; retiré. La spécialisation reste en cours de validation, pas présentée comme une correction achevée.


- [x] Essayer dans Sh2.Bus.cs la liaison des six opérations du SH7034 à l’affectation du composant, en réutilisant MemoryHandlers : garder ISh7034 pour les broches et périphériques, supprimer la résolution répétée de cette interface sur les accès mémoire routés. Mesurer uniquement le chemin routé Debug/Release et retirer si sans bénéfice.


Essai de liaison du routage : Release 7,144 ns (défavorable), Debug 83,099 ns (gain trop faible et dispersé) ; retiré. Le contrat matériel reste appelé directement.
- [x] Modifier le banc temporaire : exécuter une boucle SH-1 synthétique MOV/lecture/écriture/branche/delay slot depuis la DRAM, même budget de cycles avant/après ; comparer PC, cycles et registres et mesurer Debug/Release. Aucun firmware de substitution ni modification du CPU pour ce test.


- [x] Essayer un contrat matériel abstrait Sh7034 (fichier Contracts/Sh7034.Device.cs) pour porter le composant générique dans Sh2Bus et le câblage, au lieu de ISh7034 : mêmes signatures, aucun état ni transfert dans la base. Mesurer le chemin routé ; conserver seulement si cette résolution virtuelle diminue le surcoût, sinon restaurer l’interface.


Essai de classe abstraite de raccordement : 7,102 ns Release routé, défavorable ; retiré. Le contrat ISh7034 est restauré. Aucun type abstrait ajouté conservé.
- [x] Compléter le banc SH7034 en Release avec les paramètres .NET de production (tiering/PGO activés et chauffe effective avant mesure) pour distinguer le surcoût sans PGO de celui du code stabilisé, mêmes paramètres pour c4bf12c9 et le worktree ; conserver les deux protocoles séparés.


- [x] Créer 	ests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH1/Sh7034.Bus.Tests.cs : vérifier les accès externes 8/16/32 bits sans transformation d’adresse, l’isolation de la RAM interne et le signal d’initialisation, avec un bus struct autonome sans fichier ni machine ; exécuter ces seuls contrôles Debug/Release. Conserver ce test de non-régression du nouveau contrat.


- [x] Compléter Saturn.Integration.cs avec l’empreinte des registres, interruptions et cycles des deux SH2, et la progression du tampon CDDA ; comparer la séquence 700+100 trames avant/après en Debug/Release, sans changement du code de production. Conserver les résultats comme validation finale des raccordements HLE.


- [x] Compléter le banc LLE avec le BIOS Saturn EUR local et le candidat cdb/cdb_rom.bin (65536 octets, vecteurs PC=1064 et SP=0x0F001000), trouvé par inspection des images locales. Exécuter le même scénario LLE sur c4bf12c9 et le worktree ; comparer les états et sorties sans présenter une image noire commune comme un démarrage réussi.


- [x] Compléter la capture LLE du banc avec l’état SH1/périphériques et une image PNG native respectant le stride ; exécuter c4bf12c9/worktree après 700+100 trames Release et au démarrage Debug pour qualifier le fonctionnement réel sans corriger de défaut préexistant.


### Dernier contrôle des noms touchés par le nettoyage des en-têtes
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/CpuZ80.DynamicHandlers.cs` en `Z80.Dynamic.Handlers.cs`, corps inchangé ; corriger les références de chemins éventuelles.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.DirectDispatch.cs` en `Sh2.Direct.Dispatch.cs`, corps inchangé ; corriger les références de chemins éventuelles.
- [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.OpcodeTable.cs` en `Sh2.Opcode.Table.cs`, corps inchangé ; corriger les références de chemins éventuelles.
- [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Scsp.SoundCpu.cs` en `Scsp.Sound.Cpu.cs`, corps inchangé ; corriger les références de chemins éventuelles.
- [x] Renommer `src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/Dictionaries/FirmwareCatalog.Known.cs` en `Firmware.Catalog.Known.cs`, corps inchangé ; corriger les références de chemins éventuelles.


- [x] Finaliser le découplage du wait externe : remplacer dans Sh2.Interpreter.cs les constantes Saturn de CheckWait par le masque et la valeur fournis par Sh2Bus.Initialize ; fournir les mêmes constantes dans Saturn.Memory.Mapping.SH2.cs et transmettre la configuration au contrôle DMA. Mesurer ce seul test d’attente dans le banc avant/après et vérifier la compilation.


- [x] Créer 	ests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH2/Sh2.Bus.Wait.Tests.cs : vérifier deux masques d’attente configurés, leurs limites et les alias d’adresse sans appeler le périphérique hors plage ; exécuter ces contrôles et les tests d’autonomie SH7034 en Debug/Release. Compiler ensuite le chemin SCU conditionnel et rétablir les sorties Release par défaut, sans relancer les suites inchangées.


### Complément de nomenclature du worktree
- [x] Terminer les noms de fichiers composés et leurs références.
  - [x] Renommer `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Block\Services\Saturn.Cd.Block.File.System.cs` en `Saturn.Cd.Block.File.System.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Block\Services\Saturn.Cd.Block.Quick.Load.cs` en `Saturn.Cd.Block.Quick.Load.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Chips\Common\Memory\Memory.Access.Big.Endian.cs` en `Memory.Access.Big.Endian.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Chips\Common\Memory\Memory.Access.Word.Swapped.cs` en `Memory.Access.Word.Swapped.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\Cartridge\Services\Saturn.Cartridge.Action.Replay.cs` en `Saturn.Cartridge.Action.Replay.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\Cartridge\Services\Saturn.Cartridge.Backup.Ram.cs` en `Saturn.Cartridge.Backup.Ram.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\Cartridge\Services\Saturn.Cartridge.Chip.Select.cs` en `Saturn.Cartridge.Chip.Select.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\Memory\Services\Saturn.Memory.Backup.Ram.cs` en `Saturn.Memory.Backup.Ram.cs`, sans modifier le contenu.
  - [x] Renommer `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\Memory\Services\Saturn.Memory.Work.Ram.cs` en `Saturn.Memory.Work.Ram.cs`, sans modifier le contenu.
- [x] Modifier les références aux neuf noms dans les fichiers de projet, scripts et documents concernés.

## Bilan vérifié du worktree — 10 décembre 2026

Les étapes architecturales 1 à 10 sont réalisées. Les deux moteurs SCU sont conservés. Les recherches dans SH1, SH2, YGR, SMPC et SCU ne trouvent plus de dépendance à SegaEmu ou MediaEngine, ni de référence Saturn. Les instructions CPU n'ont pas été réécrites.

### Validations acquises

- Accès mémoire : 3 075 comparaisons par build, identité des résultats.
- CDDA/MPEG : quatre cas ciblés par build et 40 comparaisons de blocs PCM identiques.
- SCSP : 78/78 contrôles Debug et Release ; intégration CDDA/SCSP : 15/15 dans chaque build.
- Autonomie SH7034 et configuration du wait SH2 : 8/8 Debug et Release (29 ms chacun).
- Compilation SegaEmu Release, branche SCU DMA conditionnelle puis configuration par défaut : zéro erreur dans les deux cas. Les avertissements restent consignés dans les journaux.
- Renommages finaux : neuf noms composés séparés par des points ; références de chemins mises à jour. Aucun nom composé camelCase dans les fichiers C# ajoutés ou modifiés du worktree.

### Saturn HLE — Sega Rally Europe, intro et CDDA

Protocole identique : 700 images de chauffe, 100 mesurées, SCSP Legacy et DSP interprété. Il s'agit de passages individuels, pas de médianes de cinq passages ni d'une scène de course jouable.

| Build | Avant FPS | Après FPS | Écart |
|---|---:|---:|---:|
| Debug | 28,776 | 29,363 | +2,04 % |
| Release | 136,549 | 133,118 | -2,51 % |

États CPU (registres et cycles), vidéo et PCM strictement identiques avant/après dans chaque build ; 357 progressions du tampon CDDA et 176 368 échantillons non nuls. Résultats complets : `artifacts/saturn-integration-results/*-state.json`.

### Réserve LLE non résolue

Avec le BIOS EUR et le candidat local `cdb/cdb_rom.bin` de 65 536 octets, le démarrage reste vide dans la référence c4bf12c9 comme dans le worktree. Les empreintes des trois CPU, périphériques, vidéo et PCM concordent. Cela établit l'équivalence de ce scénario, mais ne valide pas le démarrage d'un jeu LLE. L'identité matérielle exacte de ce candidat ROM n'est pas établie.

Release 700+100 images : 40,471 → 38,282 FPS (-5,41 %), écran blanc ; cette mesure ne constitue pas une référence de gameplay. Debug 50+100 : 10,431 → 10,337 FPS (-0,90 %), son BIOS sans progression CDDA. Les protocoles Debug et Release étant différents, leurs FPS ne se comparent pas entre eux.

La décision demandée reste en attente : reporter ce défaut commun avec réserve, ou ajouter un chantier LLE distinct. Aucun changement d'algorithme CPU n'est engagé pour le masquer.

### Coût du découplage SH7034

La spécialisation par bus struct supprime l'appel d'interface externe dans le code JIT, mais ne supprime pas tout surcoût mesuré. Les essais de table de régions, délégués liés, garde de plage et classe abstraite ont été retirés : bénéfice non démontré.

| Charge, tiering désactivé | Avant | Après | Écart du coût |
|---|---:|---:|---:|
| Release accès direct, ns/paire | 4,890 | 5,334 | +9,08 % |
| Release accès routé, ns/paire | 5,722 | 6,534 | +14,20 % |
| Debug accès direct, ns/paire | 61,837 | 67,398 | +8,99 % |
| Debug accès routé, ns/paire | 75,532 | 84,854 | +12,34 % |

Avec tiering/PGO activés et chauffe dédiée, le coût routé Release est de 2,652 → 3,032 ns/paire. La boucle synthétique SH1 de 1 000 cycles donne 7,965 → 7,475 µs, avec dispersion et plages qui se recouvrent : aucun gain établi. Les signatures PC/cycles/registres sont identiques. Ces résultats ne permettent pas d'annoncer une absence de régression de performances du découplage.

Les JSON, captures natives et désassemblages utiles sont conservés dans `artifacts/saturn-integration-results/`. Aucun commit créé.
### Vérifications finales restantes
- [x] Mettre en retrait le corps de `Sh1ExternalBus` dans `Saturn.Memory.Mapping.SH1.cs`, sans modifier les jetons C#.
- [x] Compléter ce document avec la mesure Debug du prédicat d'attente, sur les binaires déjà compilés avant/après, puis conserver les JSON.
- [x] Supprimer `artifacts/saturn-integration/`, uniquement après vérification de l'absence de processus propriétaire actif et conservation des résultats utiles.
- [x] Modifier `CPU/Hitachi/SH2/Sh2.Bus.cs` : stocker le masque et la valeur d'attente dans deux champs privés, conserver leurs propriétés de consultation pour le DMA et lire directement les champs dans CheckWait pour éviter deux appels d'accesseurs Debug par contrôle ; comparer uniquement ce prédicat Debug/Release, puis valider les deux cas de configuration existants.

### Dernier contrôle du wait SH2 et nettoyage

Lecture directe des champs privés du masque d'attente dans Sh2Bus.CheckWait ; le DMA conserve les propriétés de consultation. Aucun changement de condition ou de callback. Six passages de cinq millions de contrôles, tiering désactivé :

| Build | Avant découplage | Accesseurs intermédiaires | Champs privés finaux |
|---|---:|---:|---:|
| Debug, ns/contrôle | 10,095 | 14,718 | 11,062 |
| Release, ns/contrôle | 4,102 | 3,408 | 3,457 |

Le retrait des accesseurs réduit le coût Debug de 24,84 % par rapport à la version intermédiaire ; l'écart résiduel au départ est de +9,58 %. En Release, 3,408 et 3,457 ns sont dans la dispersion de ces passages, sans gain attribué au retrait des accesseurs. Signatures identiques ; les deux cas fonctionnels de configuration passent en Debug (21 ms) et Release (20 ms). Les mesures du prédicat couvrent le rejet sans attente ; les callbacks et limites sont vérifiés par les tests fonctionnels, pas chronométrés par cette charge.

Le corps du bus externe SH1 a été réindenté avec identité des jetons hors espaces. Le banc temporaire `artifacts/saturn-integration/` et ses copies sources/binaires ont été supprimés après vérification de l'absence de processus utilisateur de ce banc. Les JSON, journaux, captures et désassemblages utiles sont conservés. Aucune compilation relancée pour ce nettoyage.
## Exigences ouvertes avant clôture

Les cases des actions déjà exécutées (y compris les essais mesurés puis retirés) sont mises à jour ; elles n'indiquent pas que les deux exigences suivantes sont satisfaites.

- [ ] Validation LLE : compléter ce document avec un démarrage de jeu LLE effectivement réussi, ou avec la décision explicite de reporter le défaut également observé sur c4bf12c9. L'identité des états sur un écran vide ne satisfait pas ce critère.
- [ ] Performances : compléter ce document avec la résolution du surcoût SH7034 ou la décision explicite d'accepter provisoirement ce compromis architectural. L'objectif original exclut une régression ; les mesures actuelles ne permettent pas de cocher cette exigence.

Aucune autre correction de production n'est engagée pendant l'attente de cette décision. Les noms et les références sont corrigés ; les preuves conservées permettent une revue du worktree sans nouveau benchmark général.
## Enregistrement demandé le 11 décembre 2026

- [x] Modifier ce document pour préciser que le commit demandé enregistre le lot architectural dans son état vérifié, avec les réserves LLE et performances ci-dessus ; il ne signifie pas que ces exigences sont résolues.
Les fichiers sources, tests et documents du lot sont destinés au commit demandé. Les résultats conservés sous artifacts restent locaux selon les règles existantes du dépôt. La propreté du worktree sera vérifiée après enregistrement.

- [x] Supprimer uniquement les espaces de fin de ligne des fichiers C# du lot indexé, puis vérifier le diff indexé avant commit.
