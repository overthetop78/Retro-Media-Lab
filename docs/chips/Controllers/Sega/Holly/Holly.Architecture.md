J'ai examiné les 19 fichiers présents dans `Controllers/Sega/Holly` sur le commit [`aace0b6f`](https://github.com/overthetop78/Retro-Media-Lab/commit/aace0b6f89e24e4e8829b4fcd1abe6950f9a343b?utm_source=chatgpt.com).

Il y a effectivement une grosse réorganisation à faire. Certains fichiers n'ont absolument rien à faire dans Holly.

## **1. Holly est-elle réellement une puce contrôleur ?**

**Oui, mais pas uniquement.**

La documentation officielle Sega distingue trois blocs matériels intégrés dans Holly (CLX) :

| Bloc             | Fonction                            |
| ---------------- | ----------------------------------- |
| System Bus       | Contrôleur système, bus et DMA      |
| PowerVR2 Core    | Processeur graphique                |
| Tile Accelerator | Traitement des données géométriques |

Holly assure notamment les communications avec le SH-4, le GD-ROM, AICA, Maple et les périphériques externes.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://segaretro.org\&sz=32)

segaretro.org+2



Dans ton projet, le dossier Holly représente essentiellement son **System Bus**.

Je conserverais donc :

```
src/RetroMediaLab.Chips/Controllers/Sega/Holly/
```

Le PowerVR2 peut conserver son implémentation indépendante dans `Video/NEC/PowerVr2`. Il n'est pas nécessaire de déplacer tout le moteur graphique pour reproduire physiquement l'intégration des circuits dans un même ASIC.

## **2. Fichiers à déplacer ou à découper**

| Fichier actuel                            | Taille  | Action                                              |
| ----------------------------------------- | ------- | --------------------------------------------------- |
| `Holly.Arcade.Devices.cs`                 | 1,2 Ko  | Séparer contrats et raccordement arcade             |
| `Holly.Area0.Contracts.cs`                | 0,3 Ko  | Déplacer avec la cartographie mémoire               |
| `Holly.Area0.cs`                          | 11,8 Ko | Séparer cartographie machine et décodage matériel   |
| `Holly.Firmware.cs`                       | 1,5 Ko  | Séparer les interfaces publiques par responsabilité |
| `Holly.G2.Dma.cs`                         | 10 Ko   | Découper                                            |
| `Holly.Interrupt.Controller.Contracts.cs` | 2,6 Ko  | Séparer énumérations et constantes                  |
| `Holly.Interrupt.Controller.cs`           | 9 Ko    | Découper                                            |
| `Holly.Memory.Watch.Contracts.cs`         | 5,6 Ko  | Sortir de Holly                                     |
| `Holly.Memory.Watch.cs`                   | 2,4 Ko  | Sortir de Holly                                     |
| `Holly.System.Bus.Aica.cs`                | 0,6 Ko  | Ranger dans Interrupts                              |
| `Holly.System.Bus.Contracts.cs`           | 16,5 Ko | Découper                                            |
| `Holly.System.Bus.cs`                     | 16,9 Ko | Découper                                            |
| `NaomiSerialIds.cs`                       | 2,2 Ko  | Déplacer dans le matériel Naomi                     |
| `Sh4AddressSpace.Contracts.cs`            | 1,4 Ko  | Sortir de Holly                                     |
| `Sh4AddressSpace.cs`                      | 113 Ko  | Sortir de Holly et découper                         |
| `Holly.G1.Constants.cs`                   | 1,1 Ko  | Conserver                                           |
| `IHolly.G1.Device.cs`                     | 0,4 Ko  | Conserver                                           |
| `Holly.G1.Dma.Transfer.cs`                | 3,5 Ko  | Découper                                            |
| `Holly.G1.Port.cs`                        | 1,7 Ko  | Conserver                                           |

## **3. Ce qui n'appartient pas à Holly**

### **3.1. NaomiSerialIds**

Ce fichier instancie deux mémoires série `X76F100SerialFlash` et reproduit le câblage des identifiants de carte mère et de cartouche Naomi.

```
private static readonly X76F100SerialFlash MainSerialId = new();
private static readonly X76F100SerialFlash RomSerialId = new();
```

Ce sont des puces externes à Holly et leur assemblage est spécifique à Naomi.

Il faut déplacer cette classe dans SegaEmu, auprès du matériel Naomi, sous le nom :

```
Naomi.Serial.Ids.cs
```

Les mémoires X76F100 restent évidemment dans `Chips/Memory/Flash`.

Il faut également retirer les appels à `NaomiSerialIds` de `HollyFirmware` et du cycle de vie de `HollySystemBus`.

### **3.2. Sh4AddressSpace**

Le fichier fait à lui seul **113 Ko**, soit plus de la moitié du contenu source actuel de Holly.

Il contient notamment :

- Les accès mémoire génériques.
- La cartographie des plages mémoire.
- La mémoire virtuelle de l'hôte.
- Les pointeurs de fonctions natifs.
- Les raccordements au dynarec.
- Les handlers mémoire x86 et natifs.
- La réservation et la libération de mémoire.
- La protection des pages.

Ce n'est pas le fonctionnement de Holly. C'est l'infrastructure mémoire de l'émulation SH-4, actuellement spécialisée pour les machines Sega.

Il faut séparer l'infrastructure SH-4 générique des raccordements spécifiques aux machines, sans déplacer aveuglément l'intégralité du fichier dans le CPU.

### **3.3. Holly.Memory.Watch**

Ces deux fichiers appartiennent déjà au namespace :

```
namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;
```

Ils utilisent notamment `Sh4RecompilerDriver`, `Sh4VirtualMemory`, les protections mémoire de l'hôte, ainsi que les mémoires RAM, VRAM, AICA et ELAN.

Ce sont des mécanismes logiciels de surveillance mémoire, pas des fonctionnalités matérielles de Holly.

Il faut en extraire la base générique pour le SH-4 et déplacer les spécialisations dépendantes des machines Sega vers leurs raccordements respectifs.

### **3.4. Cartographie Area0**

`Holly.Area0.cs` mélange actuellement plusieurs responsabilités :

| Fonction                                             | Destination                    |
| ---------------------------------------------------- | ------------------------------ |
| Décodage des registres System Bus                    | Holly                          |
| Accès au périphérique G1                             | Holly                          |
| Décodage des accès G2                                | Holly                          |
| Sélection Dreamcast/Naomi/Naomi2/Atomiswave/SystemSp | Raccordement machine           |
| Sélection des mémoires BIOS et Flash                 | Raccordement machine           |
| Initialisation des mémoires externes                 | Raccordement machine           |
| Installation des handlers dans l'espace mémoire SH-4 | Raccordement mémoire           |
| `TryReadBootLiteral()`                               | Infrastructure mémoire/dynarec |

Il ne faut pas déplacer intégralement Area0 dans SegaEmu : une partie du décodage correspond réellement au fonctionnement du contrôleur.

En revanche, Holly ne doit pas décider lui-même quels périphériques sont installés sur une carte mère particulière.

### **3.5. Holly.Firmware**

Le nom est trompeur : ce fichier ne contient aucun firmware.

Il expose des méthodes d'accès aux registres, interruptions, périphériques G1 et contextes.

Je supprimerais le type `HollyFirmware` au profit d'une interface publique de raccordement matériel nommée `Holly`, avec des fichiers partiels :

```
Holly.G1.Binding.cs
Holly.Interrupt.Binding.cs
Holly.Context.cs
```

Les opérations concernant les identifiants Naomi doivent rejoindre la classe Naomi précédemment déplacée.

## **4. Autres responsabilités Holly actuellement mal placées**

J'ai également identifié deux éléments situés **en dehors du dossier Holly**, mais qui implémentent une partie de son fonctionnement.

| Emplacement actuel                                      | Responsabilité                   | Destination                           |
| ------------------------------------------------------- | -------------------------------- | ------------------------------------- |
| `Video/NEC/PowerVr2/PvrSystemBusRegisters.cs`           | DMA PVR, DMA Channel 2, Sort DMA | Holly                                 |
| `Video/NEC/PowerVr2/PvrSystemBusRegisters.Contracts.cs` | Contrats associés                | Holly                                 |
| `Controllers/Sega/Maple/MapleInterface.cs`              | Contrôleur Maple et DMA          | Séparer Holly des périphériques Maple |

Le protocole Maple et les périphériques doivent rester indépendants. En revanche, les registres `SB_MD*`, le déclenchement DMA et les interruptions associées relèvent du contrôleur Holly.

## **5. Nouvelle arborescence Holly**

Voici l'organisation que je préconise :

```
src/RetroMediaLab.Chips/Controllers/Sega/Holly/
├── Constants/
│   ├── Holly.Constants.cs
│   ├── Holly.Register.Constants.cs
│   ├── Holly.System.Bus.Constants.cs
│   ├── Holly.G1.Constants.cs
│   ├── Holly.G2.Constants.cs
│   ├── Holly.Maple.Constants.cs
│   ├── Holly.Pvr.Constants.cs
│   ├── Holly.Interrupt.Constants.cs
│   ├── Holly.Timing.Constants.cs
│   └── Holly.Diagnostics.cs
│
├── Contracts/
│   ├── Holly.State.cs
│   └── Holly.Register.State.cs
│
├── Enums/
│   ├── Holly.Interrupt.Type.cs
│   └── Holly.Interrupt.Id.cs
│
├── Interfaces/
│   ├── IHolly.G1.Device.cs
│   ├── IHolly.G2.Device.cs
│   ├── IHolly.Memory.cs
│   └── IHolly.Interrupt.cs
│
└── Services/
    ├── Holly.cs
    │
    ├── Control/
    │   ├── Holly.Control.Initialize.cs
    │   ├── Holly.Control.Reset.cs
    │   └── Holly.Control.Terminate.cs
    │
    ├── SystemBus/
    │   ├── Holly.System.Bus.cs
    │   ├── Holly.System.Bus.Read.cs
    │   └── Holly.System.Bus.Write.cs
    │
    ├── Registers/
    │   ├── Holly.Registers.cs
    │   ├── Holly.Registers.Initialize.cs
    │   ├── Holly.Registers.Reset.cs
    │   ├── Holly.Registers.System.cs
    │   ├── Holly.Registers.G1.cs
    │   ├── Holly.Registers.G2.cs
    │   ├── Holly.Registers.Maple.cs
    │   ├── Holly.Registers.Pvr.cs
    │   └── Holly.Registers.Interrupt.cs
    │
    ├── Interrupts/
    │   ├── Holly.Interrupt.Controller.cs
    │   ├── Holly.Interrupt.Pending.cs
    │   ├── Holly.Interrupt.Raise.cs
    │   ├── Holly.Interrupt.Cancel.cs
    │   ├── Holly.Interrupt.Mask.cs
    │   └── Holly.Interrupt.Aica.cs
    │
    ├── G1/
    │   ├── Holly.G1.Port.cs
    │   ├── Holly.G1.Binding.cs
    │   ├── Holly.G1.Dma.Control.cs
    │   ├── Holly.G1.Dma.Transfer.cs
    │   └── Holly.G1.Dma.Timing.cs
    │
    ├── G2/
    │   ├── Holly.G2.Port.cs
    │   ├── Holly.G2.Dma.Control.cs
    │   ├── Holly.G2.Dma.Transfer.cs
    │   ├── Holly.G2.Dma.Address.cs
    │   └── Holly.G2.Dma.Timing.cs
    │
    ├── Maple/
    │   ├── Holly.Maple.Dma.Control.cs
    │   ├── Holly.Maple.Dma.Transfer.cs
    │   └── Holly.Maple.Dma.Timing.cs
    │
    ├── Pvr/
    │   ├── Holly.Pvr.Dma.Control.cs
    │   ├── Holly.Pvr.Dma.Transfer.cs
    │   ├── Holly.Pvr.Dma.Channel2.cs
    │   └── Holly.Pvr.Dma.Sort.cs
    │
    └── State/
        ├── Holly.Context.Capture.cs
        └── Holly.Context.Restore.cs
```

Les nouvelles interfaces sont à créer uniquement lorsqu'un découplage réel les nécessite. Pas question de rajouter artificiellement des couches et des appels coûteux.

## **6. Réorganisation de l'espace mémoire SH-4**

Dans le dossier existant :

```
src/RetroMediaLab.Chips/CPU/Hitachi/SH4/
```

Extraire les parties génériques actuellement dans `Sh4AddressSpace.cs` :

```
SH4/
└── Memory/
    ├── AddressSpace/
    │   ├── Sh4.AddressSpace.cs
    │   ├── Sh4.AddressSpace.Constants.cs
    │   ├── Sh4.AddressSpace.Contracts.cs
    │   ├── Sh4.AddressSpace.Read.cs
    │   ├── Sh4.AddressSpace.Write.cs
    │   ├── Sh4.AddressSpace.Mapping.cs
    │   ├── Sh4.AddressSpace.Handlers.cs
    │   └── Sh4.AddressSpace.Allocation.cs
    │
    ├── Native/
    │   ├── Sh4.Memory.Native.Read8.cs
    │   ├── Sh4.Memory.Native.Read16.cs
    │   ├── Sh4.Memory.Native.Read32.cs
    │   ├── Sh4.Memory.Native.Write8.cs
    │   ├── Sh4.Memory.Native.Write16.cs
    │   └── Sh4.Memory.Native.Write32.cs
    │
    └── Watch/
        ├── Sh4.Memory.Watch.cs
        ├── Sh4.Memory.Watch.Page.cs
        ├── Sh4.Memory.Watch.Protection.cs
        └── Sh4.Memory.Watch.Ram.cs
```

Les raccordements VRAM, AICA, ELAN et les cartographies spécifiques aux machines devront être séparés de cette infrastructure générique.

**Attention :** il existe déjà un fichier `Sh4.AddressSpace.Machine.cs` dans le CPU qui instancie directement `HollySystemBus`. C'est également une dépendance architecturale à revoir, mais sans entreprendre maintenant un audit complet du SH-4.

## **7. Ordre des travaux**

1. Extraire les fichiers étrangers à Holly.
2. Rapatrier les fonctionnalités DMA PVR appartenant à Holly.
3. Séparer le contrôleur DMA Maple du protocole et des périphériques.
4. Découper et ranger les fichiers Holly.
5. Séparer les constantes, énumérations, contrats et diagnostics.
6. Corriger les namespaces et les raccordements.
7. Compiler les projets concernés en Debug et Release.
8. Vérifier l'équivalence fonctionnelle et les performances avant/après.

Pour les mesures et la documentation, utiliser les arborescences existantes :

```
artifacts/TestsChips/Controllers/Sega/Holly/
artifacts/TestsMachines/Sega/Dreamcast/

docs/chips/Controllers/Sega/Holly/
```

Les chemins documentaires et la structure cible proposée restent à harmoniser avec les dossiers existants, sans créer de doublons.

**Pour le moment, aucune optimisation algorithmique, aucune correction des comportements DMA et aucune modification des temporisations.** Il faut d'abord obtenir un Holly correctement isolé, organisé et nommé.

Je n'ai modifié aucun fichier ni exécuté de compilation.
## Contraintes complémentaires validées

PowerVR2 (rendu, Tile Accelerator et DMA interne) reste autonome dans `Video/NEC/PowerVr2`. Holly possède uniquement les DMA système vers le GPU et le contrôleur DMA Maple. Le protocole Maple reste dans `Controllers/Sega/Maple`. SegaEmu assemble ces composants. Aucun déplacement intégral de PvrSystemBusRegisters ou MapleInterface sans séparation des responsabilités. Aucun changement algorithmique ni temporel dans cette réorganisation.

## Plan de réalisation

- [x] Réorganisation architecturale Holly
  - [x] Extraire les responsabilités étrangères
    - [x] Renommer `Memory/Flash/X76F100SerialFlash*.cs` en `X76F100.Serial.Flash*.cs` et rendre publique leur interface matérielle existante, pour le raccordement depuis SegaEmu.
    - [x] Déplacer `Holly/NaomiSerialIds.cs` vers `SegaEmu/Machines/Naomi/Hardware/Serial/Naomi.Serial.Ids.cs`, avec propriété et cycle de vie dans la machine.
    - [x] Créer les fichiers `CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.{Read,Write,Mapping,Handlers,Allocation,Compilation}.cs` et `Memory/Native/Sh4.Memory.Native.{Read8,Read16,Read32,Write8,Write16,Write32}.cs` par extraction exacte des méthodes génériques de `Holly/Sh4AddressSpace.cs`.
    - [x] Créer `CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.cs` pour les tables de dispatch génériques et compléter `Sh4.AddressSpace.Compilation.cs` avec les accès constants ; conserver les liaisons VRAM/AICA dans la partie machine à extraire.
    - [x] Créer `CPU/Hitachi/SH4/Memory/Watch/Sh4.Memory.Watch.{Page,Protection,Ram}.cs` avec les classes génériques extraites de `Holly.Memory.Watch.Contracts.cs`.
    - [x] Déplacer les responsabilités machine de `Holly.Area0.*`, `Sh4AddressSpace.*` et `Holly.Memory.Watch.*` vers les fichiers SH4 et SegaEmu correspondants, en conservant les chemins rapides.
      - [x] Créer `CPU/Hitachi/SH4/Interfaces/ISh4.Memory.Map.cs` et `Sh4.Machine.Memory.Map.cs`, puis modifier `Sh4.AddressSpace.Machine.cs`, `Sh4.Memory.cs` et `Sh4.SsaOptimizer.cs` pour recevoir la cartographie externe sans créer Holly.
      - [x] Déplacer `Holly.Area0.cs` vers `SegaEmu/Machines/Dreamcast/Hardware/Memory/Dreamcast.Memory.Area0.cs`, déplacer `Holly.Arcade.Devices.cs` dans le raccordement arcade SegaEmu et supprimer `Holly.Area0.Contracts.cs` ; conserver les délégués mémoire directs et l’ordre des initialisations/reset/terminaisons.
      - [x] Modifier les API matérielles existantes nécessaires au raccordement : `Holly.System.Bus.*`, `Holly.G1.Port.cs`, `PvrMemory*.cs`, `AicaInterface*.cs`, `DreamcastNvMemory*.cs` et `DreamcastModem*.cs`, en renommant les fichiers touchés avec des points ; modifier `Dreamcast.Emulator.cs` pour fournir sa cartographie.
      - [x] Modifier `Audio/Yamaha/AICA/Services/Aica.cs` pour harmoniser l’accessibilité de sa déclaration partielle `AicaInterface` avec les accès matériels exposés.
      - [x] Créer `SegaEmu/Machines/Dreamcast/Hardware/Memory/Dreamcast.Memory.Mappings.cs` par déplacement des allocations machine ; compléter `ISh4.Memory.Map.cs` et `Sh4.Machine.Memory.Map.cs` avec les accès génériques de réservation et de contexte natif ; rendre accessibles les opérations hôtes existantes dans `Sh4.Virtual.Memory.*.cs` et conserver leur implémentation.
      - [x] Exposer les régions mémoire existantes via `Memory/Ram.Region.cs`, `Aica.Interface.cs` et `Pvr.Memory.*.cs` pour leur assemblage dans SegaEmu, sans changer l’allocation ni ajouter de traitement par accès mémoire.
      - [x] Créer `CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Memory.Write.Region.cs` et `Sh4.AddressSpace.Managed.Write.cs` : conserver les écritures RAM et les verrouillages, recevoir les notifications de la région externe au lieu de référencer PowerVR2 ; supprimer `GetAddress()` sans consommateur.
      - [x] Créer `Video/NEC/PowerVr2/Pvr.Memory.Host.cs` et `SegaEmu/Machines/Dreamcast/Hardware/Memory/Dreamcast.Memory.Protection.cs`, déplacer les protections VRAM vers la machine et raccorder le cache graphique sans dépendance de PowerVR2 vers SH-4 pour ces protections.
      - [x] Déplacer `Holly.Memory.Watch.*.cs` vers `Dreamcast.Memory.Watch.*.cs`, exposer les classes de suivi génériques sous SH-4 et raccorder les défauts de page et le cycle de vie par `ISh4MemoryMap`.
      - [x] Supprimer le champ RAM redondant de `Dreamcast.Memory.Watch.Regions.cs`, puis modifier `Pvr.Memory.Host.cs` et `Dreamcast.Memory.Mappings.cs` pour détacher les callbacks de protection dans le `finally` de libération des ressources.
      - [x] Séparer les allocations et protections VRAM/AICA/ELAN restantes de `Holly/Sh4AddressSpace.*` et `Holly.Memory.Watch.*` au moyen des raccordements mémoire de la machine.

    - [x] Modifier `Dreamcast.Memory.Watch.cs`, `Dreamcast.Memory.Protection.cs` et `Dreamcast.Emulator.cs` pour raccorder aussi la sélection Naomi 2 et la déprotection lors du changement de plateforme aux API de la machine.
  - [x] Séparer les DMA système
    - [x] Répartir `PowerVr2/PvrSystemBusRegisters*.cs` entre les fichiers `Holly/Services/Pvr/Holly.Pvr.Dma.*.cs` et les fonctions internes PowerVR2.
      - [x] Créer `Holly/Services/Pvr/Holly.Pvr.Dma.{Control,Transfer,Channel2,Sort}.cs` avec les seuls handlers SB et transferts système de `PvrSystemBusRegisters.cs`, supprimer ses anciennes déclarations partielles et modifier les appels du cycle de vie dans `Holly.System.Bus.cs`.
      - [x] Déplacer le pilotage système du canal 2 de `Sh4.DmaRegisters.cs` vers `Holly.Pvr.Dma.Channel2.cs`, en gardant les registres et l’état du DMAC dans SH-4, puis raccorder son callback de service sans changer le placement des événements ni leur sérialisation.

    - [x] Répartir `Maple/MapleInterface*.cs` entre protocole Maple et fichiers `Holly/Services/Maple/Holly.Maple.Dma.*.cs`.
      - [x] Créer `Holly.Maple.Dma.{Control,Transfer,Timing,State,Context}.cs` dans `Holly/Services/Maple`, y déplacer les registres SB, descripteurs et réponses DMA ; conserver le registre des périphériques et la sélection d’adresse Maple dans `Maple/Maple.Interface*.cs`.
      - [x] Modifier `MapleConfiguration.cs` et `MapleMachine.cs` pour recevoir les callbacks de sauvegarde du contrôleur au même emplacement binaire, puis raccorder ces callbacks dans `Dreamcast.State.Serializer.cs` via `Holly.Firmware.cs`.
      - [x] Modifier `Holly.System.Bus.cs`, `Sh4.Scheduler.Contracts.cs` et `PvrScanGenerator.cs` pour utiliser le contrôleur DMA séparé, en conservant l’ordre des appels et les événements existants.

    - [x] Renommer les fichiers des consommateurs modifiés : `MapleConfiguration*.cs` en `Maple.Configuration*.cs`, `MapleMachine*.cs` en `Maple.Machine*.cs`, `PvrTextureCache*.cs` en `Pvr.Texture.Cache*.cs`, `PvrRuntime*.cs` en `Pvr.Runtime*.cs`, `PvrScanGenerator*.cs` en `Pvr.Scan.Generator*.cs` et `Sh4.DmaRegisters*.cs` en `Sh4.Dma.Registers*.cs` ; corriger les références de compilation éventuelles.
  - [x] Organiser le contrôleur réutilisable
    - [x] Découper les fichiers Holly par responsabilité et remplacer `Holly.Firmware.cs` par les raccordements matériels adéquats.
      - [x] Extraire les classes génériques de `Sh4.HardwareRegisters.cs` vers `Common/Registers/{Hardware.Register,Register.Module,Register.Bank,Register.Memory}.cs`, sans copie parallèle ; conserver les transports série dans `SH4/Sh4.Serial.Transport.cs` et actualiser les consommateurs.
      - [x] Déplacer le délégué d’événement existant vers `Common/Timing/Chip.Scheduler.Callback.cs`, sans modifier sa signature, puis actualiser le scheduler SH-4 et les consommateurs pour que les contrats Holly n’exposent aucun type CPU concret.
      - [x] Extraire l’InlineArray de 32 octets de `SH4/Sh4.Interface.cs` vers `Common/Memory/Memory.Burst32.cs` et sa constante dans `Common/Memory/Constants/Memory.Constants.cs`, puis modifier les consommateurs SH-4/PowerVR2/Holly pour partager la même représentation binaire sans dépendance de type CPU.
      - [x] Compléter `Sh4.Machine.Scheduler.cs`, `Sh4FirmwareContext.cs` et créer `Sh4.Dma.Port.cs` pour exposer les accès déjà utilisés par les raccordements ; créer `SegaEmu/Machines/Dreamcast/Hardware/Holly/Dreamcast.Holly.Bindings.cs` avec les implémentations des interfaces, sans nouveau décodeur ni copie de registres.
      - [x] Créer les interfaces matérielles nécessaires dans `Holly/Interfaces/` pour la mémoire, les interruptions, les échéances et les entrées GPU/DMA ; modifier les contrôleurs Holly pour recevoir ces raccordements au lieu des singletons SH-4/PowerVR2.
      - [x] Renommer et séparer `Sh4FirmwareContext.cs` en `Sh4.Firmware.Context.cs` et `Sh4.Firmware.Memory.cs`, déplacer les niveaux d’interruption identifiés de la nouvelle entrée publique dans `SH4/Constants/Sh4.Interrupt.Constants.cs` et déplacer le nombre de modes graphiques vers `PowerVr2/Constants/Pvr.Memory.Constants.cs`.
      - [x] Créer `PowerVr2/Enums/Pvr.Interrupt.cs` et `Pvr.Runtime.Signals.cs`, modifier les appels GPU vers des signaux sans type Holly et brancher ces signaux dans `Dreamcast.Holly.Bindings.cs` ; remplacer les lectures des modes système GPU par la vue de registres déjà fournie.
      - [x] Modifier `Modem.Bba.Port.cs` et `Dreamcast.Modem.cs` pour exposer leurs lignes d’interruption ; remplacer `IHollyHost.BindSoundInterrupt` par le raccordement des signaux externes, avec détachement en fin de cycle de vie.
      - [x] Créer `Maple/Interfaces/IMaple.Bus.cs` et `Maple.Bus.cs` pour exposer le registre et la sélection de périphériques existants ; déplacer la préparation des entrées hors du DMA Holly et fournir explicitement ce bus au contrôleur depuis SegaEmu.
      - [x] Modifier `Sh4.Scheduler.Contracts.cs`, `Sh4.Scheduler.cs`, `Sh4.Machine.Scheduler.cs`, `Pvr.Runtime.cs` et `Dreamcast.Emulator.cs` pour fournir les identifiants d’événements externes depuis la machine, au même ordre de sauvegarde, sans référence de l’ordonnanceur SH-4 aux contrôleurs Holly.
      - [x] Créer temporairement `artifacts/Tools/Holly.Instance.Refactor.py` pour transformer les accès statiques en accès à leur propriétaire sans modifier les littéraux ni les commentaires ; supprimer ce script après la transformation.
      - [x] Créer `Holly/Services/Holly.cs` et ses fichiers de contrôle, ports et contexte avec un état propre à chaque instance ; remplacer le point d’accès `Holly.Firmware.cs` et assembler l’instance dans SegaEmu.

      - [x] Modifier `Services/Holly.cs`, `Holly.System.Bus.cs`, les terminaisons G2/Maple et `Pvr.Memory.Host.cs` pour libérer les événements et les vues empruntées, y compris après un échec d’initialisation ; détacher uniquement la vue GPU appartenant à cette instance.
      - [x] Modifier `Dreamcast.Emulator.cs` pour disposer l’instance Holly dans le `finally` de terminaison et si l’initialisation suivante échoue ; supprimer le script temporaire de transformation après usage.
      - [x] Répartir `Holly.System.Bus.cs` entre `Services/SystemBus/Holly.System.Bus.{Read,Write}.cs`, `Services/Control/Holly.Control.{Initialize,Reset}.cs` et `Services/State/Holly.Context.{Capture,Restore}.cs`, puis déplacer le dictionnaire de diagnostic dans `Constants/Holly.System.Bus.Constants.cs`.
      - [x] Déplacer la terminaison, Dispose et leur nettoyage vers `Services/Control/Holly.Control.Terminate.cs`, et le raccordement des interruptions externes vers `Services/Interrupts/Holly.Interrupt.Signal.cs`.
      - [x] Répartir `Holly.Interrupt.Controller.cs` entre `Services/Interrupts/Holly.Interrupt.{Controller,Pending,Raise,Cancel,Mask,Registers}.cs`, et `Holly.G2.Dma.cs` entre `Services/G2/Holly.G2.Dma.{Control,Transfer,Address,Timing}.cs`, sans modifier les corps des fonctions.
      - [x] Corriger l’indentation de `Maple.Bus.cs` après extraction de la sélection de périphérique et de la préparation des entrées, sans modifier ses tokens.
    - [x] Séparer constantes, énumérations, contrats et diagnostics dans les dossiers Holly dédiés.
      - [x] Déplacer les adresses de `Holly.System.Bus.Contracts.cs` dans `Constants/Holly.Register.Constants.cs` et les vues d’état dans `Services/Registers/Holly.Registers.Access.cs` ; supprimer l’ancien fichier mélangé.
      - [x] Répartir `Holly.Interrupt.Controller.Contracts.cs` entre `Enums/Holly.Interrupt.Type.cs` et `Enums/Holly.Interrupt.Id.cs`, et déplacer le motif de descripteur Maple dans `Enums/Holly.Maple.Pattern.cs`.
      - [x] Créer `Constants/Holly.Diagnostics.cs`, y déplacer les textes techniques des services et des constantes G1/G2 ; remplacer les fragments textuels des interpolations par leurs constantes en conservant les expressions et formats, sans `string.Format` supplémentaire.
      - [x] Créer `Constants/Holly.Bus.Constants.cs` pour les masques, signatures, tailles et offsets fixes encore présents dans les services ; réutiliser les adresses de registres déjà nommées et conserver le type numérique des littéraux.
      - [x] Déplacer les constantes G2, Maple et des contrôles de registres dans leurs fichiers `Constants/Holly.*.Constants.cs` sans changer les valeurs ; séparer les textes techniques dans les constantes de diagnostic.

      - [x] Modifier `Constants/Holly.Bus.Constants.cs`, `Services/State/Holly.Context.Restore.cs` et `Services/Maple/Holly.Maple.Dma.Context.cs` pour nommer les versions historiques de contexte sans changer leurs seuils.
    - [x] Actualiser les namespaces, types, références et raccordements dans SegaEmu et les tests concernés.
      - [x] Modifier les déclarations et références `RetroMediaLab.Chips.Dreamcast.Holly` dans les sources et tests en `RetroMediaLab.Chips.Controllers.Sega.Holly`, en conservant les types et leur comportement.
      - [x] Supprimer les imports `using RetroMediaLab.Chips.Dreamcast;` devenus sans namespace après le déplacement Holly, dans ses consommateurs Chips et SegaEmu.
  - [x] Validation finale
    - [x] Compléter ce document avec les résultats ciblés Debug/Release, les équivalences fonctionnelles et les mesures avant/après, sans modifier les algorithmes.

## Travail ajouté à la suite — avertissements de compilation

- [x] Corriger les avertissements signalés par les compilations ciblées
  - [x] Compléter ce fichier avec l’inventaire des avertissements encore présents après la réorganisation Holly, leurs codes et les chemins des sources concernées ; ajouter les modifications concrètes au plan avant de les appliquer.
  - [x] Compléter ce fichier avec les corrections réalisées et le bilan de compilation, sans suppression globale des diagnostics ni désactivation des analyses.

Les avertissements introduits par la réorganisation sont à corriger pendant celle-ci. Le traitement des autres avertissements est ajouté après les tâches Holly déjà prévues, conformément à la demande utilisateur.

## Avancement vérifié — première extraction

Référence de départ : `aace0b6f8`. La réorganisation complète reste en cours ; les cases non cochées ne sont pas validées.

- Les deux mémoires série Naomi appartiennent désormais à une instance de la machine dans SegaEmu. La puce X76F100 reste dans Chips, avec son interface matérielle existante rendue publique. Les données initiales, les corps des opérations série et l’ordre de sérialisation sont conservés.
- Les tables de dispatch, accès mémoire génériques, fonctions de compilation et points d’entrée natifs ont été extraits vers les dossiers mémoire du SH-4. Une comparaison exhaustive des tokens des membres avant/après confirme qu’aucun membre n’a été ajouté, perdu ou modifié dans cette extraction.
- Les classes de suivi Page, Watcher et RamWatcher sont séparées des spécialisations VRAM/AICA/ELAN. Les liaisons machine restantes ne sont pas présentées comme déjà découplées.
- Compilations ciblées SegaEmu et dépendances en Debug et Release réussies : zéro erreur dans les deux configurations. Les avertissements existants ne sont pas traités dans ce lot.
- Pas de mesure de performance ni de validation fonctionnelle globale à ce stade. Aucune conclusion de neutralité de performance et aucune revendication d’autonomie complète de Holly/PowerVR2/SH-4.
- Aucun commit créé.


## Avancement vérifié — raccordement de la cartographie

- `Sh4AddressSpace` ne construit plus de `HollySystemBus` : la machine fournit `ISh4MemoryMap`.
- Le décodage Area 0, les choix Dreamcast/Naomi/Atomiswave/System SP, le raccordement des ROM/flash et le registre des périphériques arcade résident dans SegaEmu.
- Les initialisations, resets et terminaisons des identifiants Naomi et des périphériques arcade sont à nouveau déclenchés aux mêmes points de la séquence qu’avant extraction, via les raccordements de la machine.
- Les délégués des lectures/écritures mappées ciblent directement les méthodes matérielles existantes. L’interface de cartographie intervient à l’installation des mappings, dans leur cycle de vie et lors de la lecture de code sans effets matériels pour la compilation.
- Le choix et l’allocation des régions RAM/VRAM/AICA/ELAN sont déplacés dans `Dreamcast.Memory.Mappings.cs`. Les primitives hôtes de réservation, de mapping et de contexte natif restent auprès de l’infrastructure SH-4.
- Compilation ciblée Debug réussie après ces déplacements : zéro erreur. La validation Release, les contrôles fonctionnels et les mesures de ce nouvel état restent à effectuer.
- Les notifications d’écriture, protections et suivis VRAM/AICA/ELAN restent à extraire avant de considérer le premier groupe terminé. Les DMA PowerVR2 et Maple n’ont pas encore été déplacés.


### Classement des fonctions PowerVR2 examinées

`PvrSystemBusRegisters.cs` ne contient que les handlers des registres SB_PD*, SB_C2* et SB_SD*, les copies DMA système et le parcours de tri. Ces fonctions appartiennent à Holly. Les fonctions de rendu, le Tile Accelerator, le YUV et les transferts internes de `Pvr.Memory.cs` restent dans PowerVR2. Le déplacement des handlers système n’est donc pas un déplacement du moteur graphique.


## Avancement vérifié — protections et séparation des DMA système

- Les protections et suivis VRAM/AICA/ELAN sont dans les fichiers `Dreamcast.Memory.Protection.cs` et `Dreamcast.Memory.Watch.*.cs`. Les écritures RAM conservent le chemin SH-4 ; les écritures dans la région externe protégée conservent le verrou et les notifications du cache graphique. Les callbacks hôtes du GPU sont détachés dans le `finally` de libération des régions mémoire.
- Les handlers SB_PD*, SB_SD* et SB_C2* sont dans `Holly.Pvr.Dma.*.cs`. Les trois fonctions de pilotage système du canal 2 ont quitté `Sh4.Dma.Registers.cs`. Le DMAC conserve ses registres, son identifiant d’événement et son état d’arrêt ; le callback fourni par Holly est enregistré au même point de son initialisation. La disposition des données sauvegardées du canal 2 n’est pas changée.
- Les registres SB_MD*, le parcours des descripteurs, l’accumulation et la publication des réponses DMA sont dans `Holly.Maple.Dma.*.cs`. `Maple.Interface.cs` conserve le registre des périphériques, la sélection d’adresse Maple et les reconnexions. Ces fonctions de protocole ne référencent plus Holly ni ses registres SB.
- SegaEmu fournit explicitement les callbacks de sauvegarde/restauration DMA à la couche Maple. Ces callbacks restent aux mêmes positions dans le flux binaire, notamment après la destruction des périphériques et les champs historiques EEPROM lors de la restauration.
- Les compilations Debug ciblées ont réussi après la séparation PVR, puis après la séparation Maple : zéro erreur. Les validations fonctionnelles et Release de l’ensemble restent à exécuter après l’organisation restante. Aucun gain de performance n’est revendiqué à ce stade.
- La réorganisation n’est pas terminée : les liaisons directes CPU/GPU encore présentes dans Holly doivent être remplacées par les interfaces matérielles du lot ; l’autonomie complète ne se déduit pas de ces seules compilations.


## Avancement vérifié — raccordements matériels

- La banque de registres et son accès matériel générique ont été extraits vers `Common/Registers`, sans seconde implémentation. Le délégué d’échéance conserve sa signature dans `Common/Timing`.
- La représentation binaire InlineArray de 32 octets est partagée sous `MemoryBurst32`. Le nombre d’octets, le stockage contigu et les opérations sur les paquets ne changent pas ; PowerVR2 n’a plus besoin d’un type de paquet nommé SH-4 pour ces échanges.
- Les contrôleurs Holly utilisent désormais `IHollyHost` (mémoire, horloge, IRQ et contrôle d’intégration), `IHollyCpuDma`, `IHollyPvrDevice` et le contrat G1 existant. Leurs implémentations réelles sont dans `Dreamcast.Holly.Bindings.cs` ; les registres DMAC sont exposés par référence à leur tableau existant, sans copie.
- Les accès directs aux singletons SH-4, au moteur PowerVR2, à AICA et au modem ont été retirés des traitements Holly concernés. Les expressions de contrôle et les transferts demeurent ceux du moteur existant.
- Compilation ciblée Debug réussie après branchement de ces raccordements : zéro erreur.
- Point encore indispensable : l’état Holly est toujours statique dans cet état intermédiaire. Il reste à créer l’instance autonome `Holly`, à raccorder les consommateurs aux signaux fournis par leur machine, puis à terminer le rangement, la validation fonctionnelle et les mesures. Les interfaces seules ne prouvent pas cette autonomie.


## Avancement vérifié — état par instance

- La classe `Holly` compose sa propre banque de registres et ses propres contrôleurs d’interruptions, G1, G2, PVR DMA et Maple DMA. Aucun de ces états mutables n’est statique. L’ancienne façade `HollyFirmware` a été supprimée.
- SegaEmu possède l’instance et la fournit à sa cartographie. Les accès au GD-ROM HLE et les callbacks de sauvegarde désignent cette instance.
- La sélection des périphériques et la préparation des entrées Maple passent par `IMapleBus`, fourni par la machine. Holly ne choisit plus implicitement le registre de périphériques global du protocole.
- PowerVR2 émet ses propres notifications `PvrInterrupt` ; leur traduction vers les entrées Holly appartient aux raccordements SegaEmu. Les ports modem/BBA publient aussi leurs lignes d’interruption sans référence au contrôleur Holly.
- Le scheduler SH-4 reçoit les identifiants externes depuis SegaEmu et n’accède plus aux statiques Holly. L’ordre de lecture et d’écriture des événements sauvegardés est conservé.
- `Holly` libère ses événements et détache ses callbacks et la vue de registres GPU. La libération tente tous les nettoyages en cas d’erreur et conserve la première exception. La terminaison est idempotente ; une autre instance ayant remplacé la vue GPU n’est pas détachée par erreur.
- Les sources du système bus, des contrôles, du contexte, des interruptions et de G2 sont réparties par responsabilité. Les adresses de registres et les énumérations ont leurs fichiers dédiés.
- Compilation ciblée Debug réussie après la conversion par instance, puis après le premier découpage : zéro erreur. Les validations d’exécution, Release, fidélité et performances ne sont pas encore acquises.
- Restent le classement des diagnostics et constantes, les namespaces et noms résiduels, les validations finales, puis le traitement des avertissements ajouté à la suite.

### Inventaire de reconstruction Debug

Reconstruction complète Sega et dépendances : 162 avertissements, zéro erreur. Les 126 précédents ne couvraient pas tous les projets reconstruits. Aucun diagnostic désactivé.

| Code | Nombre |
| --- | ---: |
| CA1418 | 6 |
| CA2014 | 1 |
| CA2022 | 1 |
| CA2255 | 3 |
| CS0105 | 1 |
| CS0108 | 3 |
| CS0162 | 1 |
| CS0169 | 1 |
| CS0414 | 2 |
| CS0649 | 34 |
| CS0675 | 26 |
| CS8600 | 12 |
| CS8601 | 5 |
| CS8602 | 1 |
| CS8603 | 1 |
| CS8604 | 40 |
| CS8620 | 6 |
| CS8625 | 9 |
| CS8763 | 1 |
| CS8826 | 4 |
| CS9124 | 1 |
| CS9192 | 1 |
| CS9193 | 1 |
| CS9195 | 1 |

Sources concernées, regroupées par projet :

- `src\RetroMediaLab.Chips\Audio\Yamaha\YM2413\Cycle\Services\Synthesis\Ym2413.Cycle.Instrument.cs`
- `src\RetroMediaLab.Chips\Audio\Yamaha\YM2413\Sample\Services\Generators\Ym2413.Sample.Envelope.cs`
- `src\RetroMediaLab.Chips\Audio\Yamaha\YM2413\Sample\Services\Generators\Ym2413.Sample.Rhythm.cs`
- `src\RetroMediaLab.Chips\Audio\Yamaha\YM2413\Sample\Services\Registers\Ym2413.Sample.Registers.cs`
- `src\RetroMediaLab.Chips\Audio\Yamaha\YM2413\Sample\Services\Synthesis\Ym2413.Sample.Channel.cs`
- `src\RetroMediaLab.Chips\Audio\Yamaha\YM2612\Services\Registers\Ym2612.Mode.cs`
- `src\RetroMediaLab.Chips\Audio\Yamaha\YM2612\Services\Registers\Ym2612.Registers.cs`
- `src\RetroMediaLab.Chips\CPU\ARM\ARMv3\ARM7\Arm7Di.Interpreter.cs`
- `src\RetroMediaLab.Chips\CPU\ARM\ARMv3\ARM7\Arm7Di.Recompiler.Contracts.cs`
- `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.MmuCore.cs`
- `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.UnwindInfo.Posix.cs`
- `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Virtual.Memory.Contracts.cs`
- `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Virtual.Memory.Posix.cs`
- `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.X64Recompiler.cs`
- `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.X86Compiler.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11Context.Contracts.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11Context.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11OitBuffers.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11OitRenderer.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11Overlay.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11Quad.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11Renderer.Contracts.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11Renderer.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Direct3D11\PvrDx11Shaders.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\PowerVr2Ta.Context.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\PvrTransformMatrix.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Vulkan\PvrSwappyVk.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Vulkan\PvrVk.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Vulkan\PvrVulkanContext.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Vulkan\PvrVulkanOitBuffers.cs`
- `src\RetroMediaLab.Chips\Video\NEC\PowerVr2\Vulkan\PvrVulkanOitRenderer.cs`
- `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.Network.Identity.cs`
- `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Dreamcast\Dreamcast.State.Serializer.Contracts.cs`
- `src\RetroMediaLab.Emulation.Sega\Emulators\SegaEmu\Machines\Saturn\Hardware\CD\Drive\Services\Saturn.Cd.Drive.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoArp.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoDevice.Contracts.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoDhcpServer.Contracts.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoIcmp4.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoMulticast.Contracts.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoQueue.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoSocket.Contracts.cs`
- `src\RetroMediaLab.Network\Backends\PicoTcp\PicoTcp.cs`

### Corrections ciblées des consommateurs déjà concernés

- [x] Corriger les avertissements des fichiers de raccordement déjà modifiés.
  - [x] Modifier `Dreamcast.State.Serializer.Contracts.cs` : calculer Size depuis Buffer, sans seconde capture du paramètre, et demander une lecture complète explicite pour la désérialisation.
  - [x] Modifier `Saturn.Cd.Drive.cs` : supprimer uniquement le second import du namespace Memory.
  - [x] Compléter ce document avec le résultat de compilation ciblée après ces modifications.

  - [x] Modifier `Dreamcast.Network.Identity.cs` : vérifier la présence du texte avant TryParse, conserver le rejet existant des valeurs absentes ou invalides et le même message.

Validation des premières corrections : compilation Debug Sega réussie, zéro erreur et zéro avertissement dans le projet recompilé. Quatre diagnostics ont été corrigés : CS0105 (import dupliqué), CS9124 (double stockage du paramètre), CA2022 (lecture complète explicitée), CS8604 (texte absent avant TryParse). Les dépendances non recompilées conservent leurs 158 diagnostics inventoriés : le zéro incrémental ne vaut pas zéro global. Aucun avertissement masqué ; nettoyage complet et validation Release restent à terminer.

### Avertissements — déclarations et conversions sans changement d’algorithme

- [x] Corriger les temporaires assignés avant lecture.
  - [x] Modifier `YM2413/{Cycle/Services/Synthesis/Ym2413.Cycle.Instrument.cs,Sample/Services/Generators/Ym2413.Sample.Envelope.cs,Sample/Services/Generators/Ym2413.Sample.Rhythm.cs,Sample/Services/Registers/Ym2413.Sample.Registers.cs,Sample/Services/Synthesis/Ym2413.Sample.Channel.cs}` : retirer uniquement les initialisations nulles inutiles des références locales ; laisser le compilateur vérifier leur affectation certaine.
  - [x] Modifier `YM2612/Services/Registers/{Ym2612.Mode.cs,Ym2612.Registers.cs}` selon le même principe, sans modifier les calculs.
- [x] Expliciter les conversions des rotations ARM et de l’en-tête TCP.
  - [x] Modifier `CPU/ARM/ARMv3/ARM7/Arm7Di.Interpreter.cs` : effectuer le décalage du bit de retenue sur uint, en conservant exactement les 32 bits du résultat.
  - [x] Modifier `Network/Backends/PicoTcp/PicoTcp.cs` : utiliser le champ Jumbo non signé avant la troncature finale en octet.
- [x] Harmoniser les signatures partielles.
  - [x] Modifier `CPU/Hitachi/SH4/Sh4.X64Recompiler.cs` : nommer guestRegister comme dans les déclarations des quatre opérations de chargement/sauvegarde, sans toucher au code émis.
- [x] Compléter ce document avec la validation de compilation et l’oracle des conversions.

### Avertissements — configuration hôte et métadonnées

- [x] Rendre explicite la configuration mémoire de l’hôte.
  - [x] Modifier `ARM7/Arm7Di.Recompiler.cs` : fixer RxOffset à zéro dans le chemin RWX qui ne possède qu’une adresse ; conserver le calcul du décalage dans le chemin à double mapping.
  - [x] Créer `SH4/Constants/Sh4.Virtual.Memory.Constants.cs` avec les identifiants OSPlatform des plateformes personnalisées ; modifier `Sh4.Virtual.Memory.Contracts.cs` et `Sh4.Virtual.Memory.Posix.cs` pour les interroger via RuntimeInformation, sans changer les branches ni les identifiants.
- [x] Corriger les métadonnées sans modifier le contrôle d’exécution.
  - [x] Modifier `SH4/Sh4.MmuCore.cs` : retirer l’annotation DoesNotReturn de RaiseException, qui appelle un diagnostic pouvant retourner ; ne pas ajouter d’exception ou modifier le mécanisme existant.

### Avertissements — données privées sans consommateur

- [x] Supprimer les seules données mortes confirmées par recherche des consommateurs, sans supprimer les groupes multicast réellement utilisés.
  - [x] Modifier `Network/Backends/PicoTcp/PicoMulticast.Contracts.cs` : retirer PicoMulticastParameters, PicoMulticastFilterParameters et leur délégué, non consommés dans les sources et tests ; conserver les constantes et PicoMulticastGroup.
  - [x] Modifier `Network/Backends/PicoTcp/PicoSocket.Contracts.cs` : retirer les champs Backlog, Next, Id et Private sans aucun consommateur ; conserver Parent et les compteurs des connexions réellement utilisés.
  - [x] Modifier `Network/Backends/PicoTcp/PicoTcp.cs` : retirer ScaleEnabled et DuplicateAcknowledgements, jamais lus ni écrits.
  - [x] Modifier `Network/Backends/PicoTcp/PicoDhcpServer.Contracts.cs` : retirer Flags, sans consommateur.
  - [x] Modifier `Network/Backends/PicoTcp/PicoIcmp4.cs` : retirer _firstPacket et son affectation, jamais lus.

### Finalisation des noms des consommateurs

- [x] Harmoniser les noms des fichiers déjà concernés, sans renommer les types dont la responsabilité ne change pas.
  - [x] Renommer `PowerVr2Ta*.cs` en `PowerVr2.Ta*.cs`, `PvrFrameOutput.cs` en `Pvr.Frame.Output.cs`, `PvrRenderer.cs` en `Pvr.Renderer.cs` et `MapleDevices*.cs` en `Maple.Devices*.cs`.
  - [x] Renommer les fichiers SH-4 concernés : `Sh4.CacheAndTlbController.Contracts.cs` en `Sh4.Cache.Tlb.Controller.Contracts.cs`, `Sh4.FaultHandler.Windows.cs` en `Sh4.Fault.Handler.Windows.cs`, `Sh4.HostRuntime.Posix.cs` en `Sh4.Host.Runtime.Posix.cs`, `Sh4.ModuleRegisters.Contracts.cs` en `Sh4.Module.Registers.Contracts.cs`, `Sh4.StoreQueueWriteback.cs` en `Sh4.Store.Queue.Writeback.cs`, `Sh4.SsaOptimizer.cs` en `Sh4.Ssa.Optimizer.cs`, `Sh4.X64Recompiler.cs` en `Sh4.X64.Recompiler.cs`, `Sh4.MmuCore.cs` en `Sh4.Mmu.Core.cs`.
  - [x] Renommer les fichiers réseau modifiés : `ModemBbaNetwork.cs` en `Modem.Bba.Network.cs`, `PicoDhcpServer.Contracts.cs` en `Pico.Dhcp.Server.Contracts.cs`, `PicoIcmp4.cs` en `Pico.Icmp4.cs`, `PicoMulticast.Contracts.cs` en `Pico.Multicast.Contracts.cs`, `PicoSocket.Contracts.cs` en `Pico.Socket.Contracts.cs`, `PicoTcp.cs` en `Pico.Tcp.cs` ; actualiser les références de fichiers liées dans les projets et scripts.

### Avertissements restants — contrats des appels Direct3D

- [x] Exprimer les pointeurs COM nuls permis par Direct3D sans tableaux managés non-nullables fictifs.
  - [x] Créer `PowerVr2/Direct3D11/Pvr.Dx11.Bindings.cs` : appels directs aux surcharges natives existantes pour une cible de rendu, une ressource pixel et un vertex buffer, avec pointeur zéro pour une ressource absente ; méthodes statiques inline, sans allocation ni propriété des ressources empruntées.
  - [x] Modifier `PvrDx11{Renderer,Context,OitRenderer,Quad}.cs` : utiliser ces appels aux mêmes emplacements ; vider les 128 ressources de shaders par un tableau de pointeurs nuls et fournir les deux constant buffers par pointeurs, sans modifier l’ordre des appels.
  - [x] Modifier `PvrDx11Quad.cs` : annoter comme optionnels les shaders, la vue et le sampler qui peuvent déjà être nuls, puis transmettre les handles de sampler à l’API native existante.
- [x] Corriger les contrats de durée de vie et les données inutilisées.
  - [x] Modifier `PvrDx11Context.Contracts.cs` : rendre explicite l’exigence d’un contexte courant du bon type et supprimer _swapOnVSync, jamais utilisé ; renommer le nettoyage privé de `PvrDx11Context.cs` en TerminateResources pour le distinguer de la terminaison globale héritée.
  - [x] Modifier `PvrDx11Renderer.Contracts.cs` et `PvrDx11Renderer.cs` : supprimer _scissorEnable et les seules affectations mortes, conserver le calcul du rectangle et RSSetScissorRect.
  - [x] Modifier `PvrDx11Renderer.cs` : ne programmer la destruction différée que d’une texture existante ; modifier `PvrDx11OitBuffers.cs` pour vérifier l’initialisation du device avant son utilisation dans Resize.
  - [x] Modifier `PvrDx11Shaders.cs` : hacher une définition de macro seulement lorsqu’elle est présente, le nom restant toujours inclus.

  - [x] Modifier `Pvr.Dx11.Bindings.cs` et les appels concernés : accéder aux surcharges natives non publiques réellement présentes dans Vortice 3.8.3 par UnsafeAccessor, plutôt que réimplémenter sa vtable ou forcer des références COM non-nullables ; vérifier leur résolution en exécution.

### Derniers avertissements de compilation

- [x] Corriger les contrats et les emprunts Vulkan.
  - [x] Modifier `Vulkan/PvrSwappyVk.cs` et `Vulkan/PvrVulkanContext.cs` : passer PresentInfoKHR explicitement avec in, conserver l’ordre des appels et déplacer la réservation de deux indices hors de la boucle en conservant leurs affectations à chaque passage.
  - [x] Modifier `Vulkan/PvrVk.cs` : rejeter aussi une extension retournée nulle ; renommer le nettoyage privé de `PvrVulkanContext.cs` en TerminateResources.
  - [x] Modifier `Vulkan/PvrVulkanOitBuffers.cs` : stocker BufferDeviceAddressInfo dans une variable transmise par in ; marquer explicitement new sur la fabrique statique de `PvrVulkanOitRenderer.cs`.
  - [x] Modifier `PowerVr2.Ta.Context.cs` : valider la référence context après le diagnostic existant ; modifier `PvrTransformMatrix.cs` et `PvrConfiguration.cs` pour retirer la branche inaccessible correspondant à Clipping, constante toujours vraie.
- [x] Initialiser les services SH-4 lors de la première utilisation de leur propriétaire.
  - [x] Modifier `Sh4.NativeBackend.Contracts.cs`, `Sh4.X64.Recompiler.cs` et `Sh4.X86Compiler.cs` : enregistrer le même backend depuis le constructeur statique de Sh4NativeBackend, selon la même architecture ; retirer les attributs d’initialisation de module et conserver le contrôle d’architecture x86 existant.
  - [x] Modifier `Sh4.UnwindInfo.Contracts.cs` et `Sh4.UnwindInfo.Posix.cs` : enregistrer le même shim depuis le constructeur statique de Sh4UnwindInfo, avant toute opération d’unwind, sans modifier le callback natif.
- [x] Clarifier les contrats réseau managés.
  - [x] Modifier `PicoArp.cs` : copier l’adresse MAC dans une valeur locale PicoEth puis réaffecter explicitement le champ, en préservant les octets de padding.
  - [x] Modifier `PicoDevice.Contracts.cs` et `PicoQueue.cs` : représenter les options et callbacks managés par des propriétés, conserver les noms et valeurs par défaut ; supprimer EventCount sans consommateur.

### Validation ciblée des appels natifs corrigés

- [x] Vérifier les appels Direct3D et l’initialisation SH-4, puis retirer le banc temporaire.
  - [x] Créer `artifacts/Tests_Chips/Controllers/Sega/Holly/Temporary/Holly.Validation.csproj` et `Holly.Validation.cs` : instancier un device logiciel WARP, appeler les raccordements réellement compilés par délégués typés, vérifier les ressources nulles et présentes, puis libérer contexte et device dans finally ; contrôler le backend SH-4 sélectionné et l’initialisation de l’unwind.
  - [x] Compléter ce document avec les résultats Debug/Release de cette validation.
  - [x] Supprimer `artifacts/Tests_Chips/Controllers/Sega/Holly/Temporary` après les validations, y compris les binaires et fichiers de restauration produits.

### Nommage des fichiers corrigés pendant le nettoyage

- [x] Harmoniser les noms sans changer les types ni les algorithmes.
  - [x] Renommer les fichiers `Direct3D11/PvrDx11*.cs` en `Direct3D11/Pvr.Dx11.*.cs`, et les fichiers Vulkan concernés en `Pvr.Vulkan.*.cs`, `Pvr.Vk.cs` et `Pvr.Swappy.Vk.cs` ; renommer `PvrTransformMatrix*.cs` et `PvrConfiguration*.cs` avec des points.
  - [x] Renommer les fichiers SH-4 concernés `Sh4.UnwindInfo*.cs`, `Sh4.NativeBackend.Contracts.cs` et `Sh4.X86Compiler.cs` avec des points ; renommer les fichiers réseau corrigés `PicoArp.cs`, `PicoDevice.Contracts.cs` et `PicoQueue.cs` avec des points et actualiser les références de fichiers des projets et scripts.

### Tests affectés par le passage à des instances

- [x] Raccorder les tests existants à leurs nouveaux propriétaires, sans changer les résultats attendus.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Test.Context.cs` : raccordements mémoire, horloge, IRQ, GPU et Maple en mémoire pour instancier Holly sans SH-4 ni machine ; libérer les callbacks dans Dispose.
  - [x] Modifier `SegaEmu/Aica.State.Tests.cs` et `SegaEmu/Dreamcast.Memory.Tests.cs` : remplacer les accès statiques par une instance propre au test, cibler les champs DMA Maple dans HollyMapleDma, utiliser MemoryBurst32 et raccorder explicitement les signaux YUV ; conserver les assertions.
  - [x] Déplacer les deux tests d’allocations et de cartographie machine de `Dreamcast.Memory.Tests.cs` vers `LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Memory.Mapping.Tests.cs`, avec DreamcastMemoryMap réel ; actualiser le callback d’interruption GD-ROM dans `Dreamcast.Boot.Tests.Current.Core.cs`.
- [x] Vérifier les garanties d’isolation nouvellement demandées.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.Instance.Tests.cs` : isolation des registres/IRQ/événements entre deux instances, contexte par instance et nettoyage après échec d’initialisation, sans fichier ni machine externe.
- [x] Compléter ce document avec les tests ciblés Debug/Release réellement exécutés et les validations machine.

### Avertissements des tests et état initial de la fixture

- [x] Corriger les avertissements du projet de tests sans affaiblir ses assertions.
  - [x] Modifier `Holly.Test.Context.cs` : représenter explicitement les trois lignes IRQ initialement désactivées dans le faux hôte ; conserver l’attente false du test d’isolation.
  - [x] Modifier `Aica.State.Tests.cs` pour effectuer l’assemblage du pitch avec des opérandes non signés ; modifier `Dreamcast.Memory.Tests.cs` pour vérifier explicitement les références RAM et thread nécessaires au nettoyage.
  - [x] Modifier `Aic250.Write.Encoder.Tests.cs` pour supprimer la variable locale inutilisée ; modifier `Mos.6502.Clock.Phase.Tests.cs` pour exprimer le callback de configuration comme une propriété.
  - [x] Modifier `Shared/ArchitectureTests.cs` et `Sh7095.Tests.Shared.cs` pour utiliser le prédicat de Assert.Single directement, puis renommer `Shared/ArchitectureTests.cs` en `Shared/Architecture.Tests.cs`.

### Validation demandée avant clôture architecturale

- [x] Achever l’intégration machine.
  - [x] Modifier `Dreamcast.Boot.Tests.cs` : prendre SchedulerId sur le port G1 de l’instance possédée par la machine, au lieu de l’ancien accès statique.
  - [x] Compléter ce document avec les tests machine ciblés Debug/Release réellement exécutés.
- [x] Vérifier le coût de la conversion aux instances, sans optimisation fonctionnelle.
  - [x] Compléter ce document avec les performances intrinsèques Holly avant/après, Debug/Release, le protocole et les allocations.
  - [x] Compléter ce document avec les FPS Taxi 2 PAL avant/après, interpréteur et dynarec en Debug/Release, et les signatures cycles/vidéo/PCM, en utilisant le même état et les mêmes entrées.

## Résultats vérifiés du nettoyage et des premiers tests

- Reconstructions complètes SegaEmu et dépendances : Debug **0 avertissement / 0 erreur**, Release **0 avertissement / 0 erreur**. Référence de code : worktree issu de `aace0b6f8`, aucun commit créé.
- Projet Chips.Tests : **189/189 contrôles réussis en Debug et 189/189 en Release**, sans avertissement à la compilation. Filtre : HollyInstanceTests, DreamcastMemoryTests et MainInterruptRemainsALevel. Sont notamment couverts : isolation des registres, IRQ et événements, restauration de contexte sans partage d’état, nettoyage après échec d’initialisation, états des réponses Maple, interruptions AICA, mémoire SH-4, YUV et limites VRAM.
- Un faux hôte de test omettait de représenter les lignes IRQ initialement basses : son initialisation a été complétée, sans modifier l’attente false du test ni le code de production.
- Contrôle WARP du binaire réellement compilé : appels Direct3D à ressources nulles et présentes, six étages de shaders, vertex buffers, constant buffers et sampler, initialisation du backend SH-4 et de l’unwind : **réussi en Debug et Release**. Les ressources graphiques sont détachées puis libérées dans finally.
- Les surcharges natives Vortice utilisées par les raccordements sont non publiques dans la version 3.8.3 installée. Les accès UnsafeAccessor visent leurs signatures vérifiées ; aucun numéro de vtable ni comportement graphique n’a été inventé.
- Les mesures intrinsèques, FPS et tests machine restent à terminer. Ces tests fonctionnels ne prouvent pas la neutralité des performances.

Validation des avertissements terminée sur la production : **162 → 0** dans les reconstructions complètes Debug et Release de SegaEmu et de ses dépendances. Les huit avertissements propres au projet Chips.Tests ont également été corrigés ; la compilation des 189 contrôles ciblés n’en émet plus. Aucun réglage NoWarn, pragma ou désactivation d’analyse ajouté. Aucun commit créé.

### Référence avant modification pour les mesures

- [x] Préparer une référence ciblée, sans copie complète du dépôt.
  - [x] Créer `artifacts/Tests_Machines/Sega/Dreamcast/Baseline/Source/src/{RetroMediaLab.Chips,RetroMediaLab.Emulation,RetroMediaLab.Emulation.Sega}` depuis les fichiers Git exacts de `aace0b6f8` ; adapter uniquement les chemins de projets externes et du fichier PCM partagé vers les sources inchangées du workspace.
  - [x] Compléter ce document avec les identités des binaires Debug/Release de référence et les paramètres de construction.
  - [x] Supprimer ces sources et binaires temporaires après consolidation des mesures, en conservant la référence Git et les résultats dans ce document.

### Référence de mesure identifiée

Les trois projets Chips, SDK Emulation et SegaEmu ont été reconstruits depuis `aace0b6f8`, en Debug et Release, sans changement de leur code : seuls les chemins des dépendances communes et du fichier PCM partagé ont été adaptés. Les dépendances non concernées proviennent du même workspace que pour la version courante. Les 126 avertissements des sources historiques sont conservés dans cette référence ; ils ne concernent pas les binaires courants désormais sans avertissement.

| Version | Build | Assembly | SHA-256 |
| --- | --- | --- | --- |
| aace0b6f8 | Debug | `retromedialab.chips.dll` | `11720E8524F847F60727348E3FD2615674E2663F6A0D18A1049C32AE665A5249` |
| aace0b6f8 | Debug | `retromedialab.emulation.dll` | `806D51D1CFB1B9C4B19BB9D1974CE315797E208C05453AAEC2F306D1E7221749` |
| aace0b6f8 | Debug | `retromedialab.emulation.sega.dll` | `9AA6A13771D5375AF8813243157DAA5155DA97BD25688598DC75A6AFFEF95DA4` |
| aace0b6f8 | Release | `retromedialab.chips.dll` | `4A071517AE61326A7A10CF07A27E617FDB9BB21837834ED7E0CA2704BD8DED7F` |
| aace0b6f8 | Release | `retromedialab.emulation.dll` | `F5829E1DB590646BC1AB69626269E9FEDF35F5CA32A544D33C3AC0A41696EB60` |
| aace0b6f8 | Release | `retromedialab.emulation.sega.dll` | `76F21206C087FD14D8F78B4B0DCF223545A177F463C460C93EFF328A165783DF` |
| Worktree | Debug | `retromedialab.chips.dll` | `E6381E74A44432A416CE834D1A54E5AAE9C2265FD774A783E5FABAB03A53595A` |
| Worktree | Debug | `retromedialab.emulation.dll` | `A18D4FC4C9B3EF2D3EC2F8FA9EB469A3EFF2CD4330ADE68E12C52DD8D4021CA2` |
| Worktree | Debug | `retromedialab.emulation.sega.dll` | `EDEF662C1CBE129962988E8FCC32D62E54895710F46EBDE8745AF2871CFEEE29` |
| Worktree | Release | `retromedialab.chips.dll` | `69329069FA7568D87299701FCB78AD6CA2443033B0B4FBF5E5DA04CEDDEE452D` |
| Worktree | Release | `retromedialab.emulation.dll` | `ECFE646E9C3393E2DB6B83D43B65707B1F18224F266198CE9A1D09468C123F4A` |
| Worktree | Release | `retromedialab.emulation.sega.dll` | `57EFA28439179F6F831EB638756FF76CEE18F830E9FF3D0CB86396BE9BED255B` |

Tests d’intégration Dreamcast Debug : **500/500 réussis**, aucun ignoré, durée 8 min 32 s. Le filtre couvre DreamcastBootTests et DreamcastMemoryMappingTests ; les sources des deux tests de cartographie ont rejoint le projet d’intégration tout en conservant leurs assertions. Passage Release en cours.

### Nouvelle référence Taxi 2 PAL — décision utilisateur

L’ancienne sauvegarde n’est plus recherchée. Une nouvelle sauvegarde sera produite puis utilisée à l’identique avant/après. Ses FPS ne seront pas directement comparables aux mesures historiques. Elle est conservée **dans le dossier de tests de la machine**, pas à l’extérieur d’artifacts, et ne doit plus être supprimée pendant les nettoyages.

- [x] Conserver une référence permanente pour les prochains audits Dreamcast.
  - [x] Créer `artifacts/Tests_Machines/Sega/Dreamcast/References/Taxi2.Pal.Reference.md` avec la protection contre les nettoyages et le protocole de référence.
  - [x] Créer `artifacts/Tests_Machines/Sega/Dreamcast/References/Taxi2.Pal.Reference.state` depuis une scène jouable Taxi 2 PAL ; compléter `docs/machines/Sega/Dreamcast/dreamcast-reference-taxi-2.md` avec son SHA-256, le média, les paramètres, la scène et les entrées.
  - [x] Compléter ce document avec l’identité de cette référence et les mesures avant/après depuis ses mêmes octets : 50 images de chauffe, 200 mesurées, mêmes paramètres dans chaque paire.

### Tests machines terminés

Les **500/500 contrôles d’intégration Dreamcast réussissent aussi en Release**, aucun ignoré, durée 6 min 10 s. Avec les 189/189 contrôles Chips.Tests dans chaque build, les matrices fonctionnelles demandées sont validées pour les scénarios exécutés. Aucun résultat attendu n’a été assoupli. Restent les mesures intrinsèques et les FPS appariés ; aucune neutralité de performance n’est encore revendiquée.

### Emplacement de la documentation de référence

- [x] Ranger le Markdown hors des résultats temporaires, conformément à la correction utilisateur.
  - [x] Ajouter les consignes utiles de `artifacts/Tests_Machines/Sega/Dreamcast/References/Taxi2.Pal.Reference.md` au document existant `docs/machines/Sega/Dreamcast/dreamcast-reference-taxi-2.md`, puis supprimer le Markdown du dossier de tests ; conserver les données de référence dans le dossier machine.

### Classement des fichiers de mesure Dreamcast

- [x] Appliquer les sous-dossiers de tests prévus par AGENTS.md, sans toucher aux références permanentes.
  - [x] Déplacer les fichiers DLL/PDB de référence vers `artifacts/Tests_Machines/Sega/Dreamcast/Baseline/{Debug,Release}` et leurs sources de construction vers `Temporary/Source`, en restant strictement dans ce dossier machine.
  - [x] Créer `Baseline/{Debug,Release}/Dreamcast.Assemblies.json` et `Current/{Debug,Release}/Dreamcast.Assemblies.json` avec les chemins et SHA-256 réels des trois assemblies ; réutiliser les binaires courants déjà construits plutôt que les dupliquer.
  - [x] Créer les fichiers de banc sous `Benchmarks/`, les captures sous `Captures/` et les résultats de mesure sous `Results/`, au fur et à mesure de leur production ; conserver la sauvegarde permanente sous `References/` et sa documentation dans docs.

### Banc intrinsèque apparié

- [x] Mesurer les chemins existants sans modifier le code de production.
  - [x] Créer `artifacts/Tests_Chips/Controllers/Sega/Holly/Benchmarks/Holly.Benchmark.csproj` et `Holly.Benchmark.cs` : réutiliser l’initialisation synthétique des tests machine, charger les trois binaires identifiés avant/après dans le contexte .NET par défaut, puis mesurer lectures, écritures et transfert G2 complet de 2 048 octets avec sa terminaison et son IRQ ; vérifier les données, compteurs, état final et allocations, libérer le cœur et ses fichiers synthétiques dans finally.
  - [x] Créer les résultats sous `artifacts/Tests_Chips/Controllers/Sega/Holly/Results/` pour Debug et Release, en ordre alterné A/B/B/A, puis consigner min/moyenne/médiane/max et écarts dans ce document.
  - [x] Supprimer le banc temporaire et ses fichiers après consolidation, en conservant uniquement les résultats utiles dans la documentation.

  - [x] Créer `Benchmarks/Holly.Run.ps1` : installer uniquement les trois assemblies sélectionnées dans le même pack d’exécution du banc avant son lancement, vérifier leurs empreintes et attendre/fermer le processus dans finally ; conserver le même contexte de chargement .NET pour les deux versions.

Le premier passage intrinsèque court a révélé une forte dispersion (notamment 6,9 à 12,8 ns sur la lecture courante), malgré un état final strictement identique et zéro allocation en Release. Les fenêtres sont allongées à dix millions de lectures/écritures et cent mille DMA complets par échantillon, cinq échantillons, après une chauffe de même longueur ; protocole identique avant/après en A/B/B/A. Les résultats courts ne servent pas à conclure à un gain ou à une régression. Aucune modification de production pour ajuster le banc.

### Mesures intrinsèques consolidées

Référence `aace0b6f8`, version courante worktree. Deux passages par version et build en A/B/B/A, cinq échantillons par passage. Le même pack d’exécution reçoit les trois assemblies sélectionnées avant chaque lancement ; contexte .NET par défaut identique. Hôte du banc Release, bibliothèques réellement Debug ou Release, tiering désactivé pour ce banc uniquement. Dix millions de lectures/écritures ou cent mille DMA de 2 048 octets par échantillon, après une chauffe de même longueur. Le transfert inclut programmation, copie complète, terminaison et IRQ ; le délai émulé du callback est franchi directement par le banc.

| Build / opération | Avant : min / moyenne / médiane / max (ns) | Après : min / moyenne / médiane / max (ns) | Écart du coût médian |
| --- | --- | --- | --- |
| Debug lecture | 57,57 / 59,93 / 58,69 / 65,11 | 66,83 / 69,81 / 68,36 / 77,42 | +16,48 % |
| Debug écriture | 28,34 / 29,63 / 28,92 / 35,90 | 28,64 / 29,92 / 29,60 / 32,57 | +2,34 % |
| Debug DMA 2 048 octets | 23 631 / 24 215 / 23 817 / 26 476 | 25 285 / 25 705 / 25 614 / 26 742 | +7,54 % |
| Release lecture | 9,57 / 9,97 / 9,79 / 10,96 | 6,95 / 7,40 / 7,22 / 8,58 | −26,24 % |
| Release écriture | 6,68 / 7,00 / 6,91 / 7,97 | 6,97 / 7,08 / 7,08 / 7,18 | +2,54 % |
| Release DMA 2 048 octets | 2 438 / 2 646 / 2 476 / 3 253 | 2 745 / 2 856 / 2 841 / 3 212 | +14,73 % |

Allocations inchangées : lecture/écriture zéro ; DMA 368 octets par transfert en Debug, zéro en Release. Les 2 048 octets, compteurs finaux et sommes de contrôle sont vérifiés. Les huit empreintes de l’état du bus Holly sont identiques : `EF13D932651AC4B198DEDDCD5ED7470FF0BD926ACF9547967E4EF03B6907E6CE`. Cette empreinte ne prétend pas couvrir tout l’état invité. La dernière référence Release DMA présente une dispersion notable ; les surcoûts observés restent à confronter à la machine complète, sans revendication de neutralité.

### Suite de la validation Taxi 2

- [x] Produire les données et mesures de la nouvelle référence commune.
  - [x] Créer `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Taxi2.Benchmark.csproj`, `Dreamcast.Taxi2.Benchmark.cs` et `Dreamcast.Taxi2.Run.ps1` : utiliser les API existantes du cœur et la surface WPF, charger les assemblies sélectionnées avant lancement, libérer tous les objets possédés dans finally.
  - [x] Créer `References/Taxi2.Pal.Reference.state` et les entrées associées sous le dossier de tests Dreamcast ; ajouter le protocole et les empreintes au document de référence existant dans docs.
  - [x] Créer les captures natives sous `Captures/` et les résultats des quatre modes avant/après sous `Results/`, puis consigner les comparaisons fonctionnelles et FPS dans ce document.
  - [x] Supprimer les sources et outils temporaires du banc après consolidation, en préservant la sauvegarde et ses entrées.

### Dernier contrôle des noms de fichiers

- [x] Terminer les segments fonctionnels encore accolés, sans modifier le contenu C#.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.AddressSpace.Machine.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Address.Space.Machine.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Allocation.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Allocation.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Compilation.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Compilation.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Contracts.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Handlers.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Handlers.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Managed.Write.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Managed.Write.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Mapping.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Mapping.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Read.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Read.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.Write.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Write.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.AddressSpace.cs` en `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.ImGuiTexture.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.ImGui.Texture.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.OitShaders.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.Oit.Shaders.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.OitShaders.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.Oit.Shaders.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.RenderState.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.Render.State.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.RenderState.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/Pvr.Dx11.Render.State.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.CommandPool.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Command.Pool.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.CommandPool.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Command.Pool.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.DescriptorSets.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Descriptor.Sets.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.MemoryAllocator.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Memory.Allocator.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.MemoryAllocator.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Memory.Allocator.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.MemoryNative.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Memory.Native.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitDrawer.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Drawer.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitDrawer.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Drawer.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitPipeline.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Pipeline.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitPipeline.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Pipeline.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitRenderPass.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Render.Pass.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitRenderPass.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Render.Pass.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitShaders.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Shaders.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.OitShaders.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Oit.Shaders.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.ShaderCompiler.Contracts.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Shader.Compiler.Contracts.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.ShaderCompiler.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Shader.Compiler.cs`, contenu inchangé.
  - [x] Renommer `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.SharedFrame.cs` en `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/Pvr.Vulkan.Shared.Frame.cs`, contenu inchangé.
  - [x] Modifier les références explicites de fichiers dans les projets de `src/` et `tests/` pour ces nouveaux noms, puis compléter ce document avec la vérification de compilation et de diff.

La première campagne Taxi 2 est invalidée : la capture de fin révèle un écran Game Over. Ses chiffres ne sont pas retenus comme FPS de gameplay. La sauvegarde sera reculée et la scène contrôlée à la fin de la fenêtre complète de 250 images avant de reprendre les mesures. Aucun changement de production.

Les 32 derniers renommages conservent exactement le SHA-256 du contenu de chaque source. Aucun projet ne contenait de référence explicite à ces noms : inclusion C# par glob. Les builds SegaEmu et dépendances après renommage réussissent en Debug et Release avec zéro avertissement et zéro erreur ; git diff --check ne signale aucun défaut. Les nouveaux binaires sont utilisés pour la campagne Taxi 2 finale. GdRom reste le nom du composant ; les autres segments fonctionnels accolés repérés ont été séparés.

### Identité finale des binaires mesurés après renommage

| Build | Assembly | SHA-256 |
| --- | --- | --- |
| Debug | `retromedialab.chips.dll` | `52C10AB2D3DB7D330BF7DC9C0631164268ABA12368F185F5A5E97C1ED6E554B2` |
| Debug | `retromedialab.emulation.dll` | `E99E3B456BF69FD1692C4BB5C04E9460DDE17AE86B0D791D1C2DD838DFB5DB9C` |
| Debug | `retromedialab.emulation.sega.dll` | `8ECBBEEE77A6862F12E951AB03802CF89E17709B5A9C62521F886878F3048C7F` |
| Release | `retromedialab.chips.dll` | `06D5584BED0B1135CC9082387803DA8A549F0A0EB53AA52BD391E1EFE573A12A` |
| Release | `retromedialab.emulation.dll` | `FD08652F0DD8676F5DB88CA8EAE812EAD6119953305A8A2E553F08F9E74F16DA` |
| Release | `retromedialab.emulation.sega.dll` | `5D0EF9C6C5DE30126AB395EEFE7634A1FD7697540F54B5B347DDB36B698DC054` |

Le contrôle architectural confirme : aucune référence de projet sortante dans Chips ; aucun appel vers Emulation ou MediaEngine dans Holly ; aucun accès concret à SH-4 ou PowerVR2 dans les services Holly. Les tests à deux instances utilisent des hôtes et GPU distincts, sans CPU réel, et vérifient les registres, IRQ, événements, contextes et détachement des ressources. Les DMA PVR et Maple système appartiennent à Holly ; les traitements graphiques et le protocole restent dans leurs composants respectifs. Cette validation ne prétend pas auditer toutes les dépendances préexistantes PowerVR2/SH-4, ni rendre le moteur graphique global multi-instance.

### Nettoyage final prévu

- [x] Retirer les fichiers temporaires de ce chantier après consolidation.
  - [x] Supprimer `artifacts/Tests_Chips/Controllers/Sega/Holly/Benchmarks/`, `Results/` et `Temporary/` produits pour ce banc après report des mesures ; ne toucher à aucun autre composant.
  - [x] Supprimer `artifacts/Tests_Machines/Sega/Dreamcast/Temporary/Source/`, les binaires/manifests `Baseline/` et `Current/`, les fichiers du banc `Benchmarks/`, les résultats intermédiaires `Results/` et les captures de préparation ; conserver `References/Taxi2.Pal.Reference.state`, son JSON d’entrées et les captures utiles de référence et de fin de fenêtre dans `Captures/`. Préserver les dossiers de classement demandés.
  - [x] Compléter ce document avec le bilan final et la vérification que Git ne contient aucun artifacts, sans commit.

Validation des conversions : les rotations ARM conservent les 32 bits du résultat et le bit de retenue ; le byte final TCP conserve sa troncature pour les 16 777 216 combinaisons vérifiées. Les variables locales retirées sont affectées avant lecture, contrôle assuré par les builds Debug et Release. Aucun diagnostic compilateur ou analyseur n’est désactivé.

### Taxi 2 — campagne finale de gameplay

Sauvegarde SHA-256 `AAE776AD054A3BE7EE3827A11D1A1197B2C385F29F746AFE583787649656F580`, mêmes octets et entrées avant/après, 50 images de chauffe puis 200 mesurées. Deux processus par version en A/B/B/A, tiering .NET par défaut identique. BIOS d’origine, D3D11 avec surface WPF, sans OIT, rendu du cœur synchrone. Pas de limiteur hôte : sans fenêtre native D3D11, Present retourne avant la swapchain et sa VSync. Fenêtre WPF hors écran identique dans les deux versions. La scène et sa fin de fenêtre ont été ouvertes : jeu 3D présent, sans Game Over. Les chiffres de la première campagne invalide sont écartés.

| Configuration | Avant : min / moyenne / médiane / max FPS | Après : min / moyenne / médiane / max FPS | Écart des médianes |
| --- | --- | --- | --- |
| Debug Interpreter | 5.45 / 5.48 / 5.48 / 5.51 | 5.53 / 5.59 / 5.59 / 5.65 | +1.93 % |
| Debug Dynarec | 25.52 / 25.88 / 25.88 / 26.24 | 25.40 / 26.24 / 26.24 / 27.07 | +1.38 % |
| Release Interpreter | 37.40 / 38.34 / 38.34 / 39.27 | 38.44 / 38.87 / 38.87 / 39.30 | +1.39 % |
| Release Dynarec | 53.77 / 68.75 / 68.75 / 83.72 | 62.57 / 73.44 / 73.44 / 84.31 | +6.83 % |

La forte dispersion Release dynarec ne démontre pas de gain reproductible. Les autres écarts sont modestes. Aucune nouvelle campagne de stabilisation ni optimisation à l’aveugle. Ces FPS ne sont pas directement comparables aux références historiques : sauvegarde et cadence vidéo différentes.

| Configuration | Cycles SH-4 pour 200 images | SHA-256 PCM cumulé | SHA-256 vidéo cumulée |
| --- | --- | --- | --- |
| Debug Interpreter | 667274944 | `F22435425A986B3C913D0BE1276E692DC2CF1D88757E493963612EFF1F536B3D` | Variable, y compris entre les deux références |
| Debug Dynarec | 667274944 | `CDBF2CD7D1FA793DEDEDC33FABE2DF7B4DFAF5C6862D0FD7A5F81FFF794F0794` | `44AC5550C915B058703E9439AC03564ED1BD4DC3F94DEA5DDBAD3EC101822A03` |
| Release Interpreter | 667274944 | `F22435425A986B3C913D0BE1276E692DC2CF1D88757E493963612EFF1F536B3D` | `7D647865C69B6DB4D3E13518CFEC54B14B15C14A408585338B0D6908E499CA57` |
| Release Dynarec | 667274944 | `CDBF2CD7D1FA793DEDEDC33FABE2DF7B4DFAF5C6862D0FD7A5F81FFF794F0794` | `44AC5550C915B058703E9439AC03564ED1BD4DC3F94DEA5DDBAD3EC101822A03` |

Les images finales RGB et les flux cumulés sont strictement identiques dans trois configurations. En Debug interpréteur, un seul pixel final (x=75, y=157) varie entre deux passages avant modification, et la même variation apparaît après modification. Le flux vidéo cumulé varie également. Cette non-détermination préexistante empêche de revendiquer l’identité de toutes les images dans ce mode ; cause graphique non établie, aucun résultat attendu modifié ni correction du rendu introduite.

Les seize états finaux ont une taille identique dans chaque configuration et sont identiques octet par octet sauf au plus trois octets de StoreQueueWriter, une adresse de fonction native hôte incluse dans le contexte SH-4 brut. L’emplacement est contrôlé avec Sh4ContextLayout : pointeur à +376, PC à +328 ; aucun registre invité normalisé. Les empreintes binaires intégrales ne sont donc pas annoncées comme identiques.

Moteurs identifiés dans les binaires chargés : SH-4 Sh4Interpreter ou Sh4X64Recompiler suivant GetSh4Executor ; ARM7 UseDynarec activé (chemin ArmMainLoop natif x64) ; DSP UseDynarec activé, backend X64 ; rendu réel PvrDx11Renderer. Les empreintes des trois assemblies sont vérifiées avant chaque lancement. Processus, cœur, surface et fenêtre sont libérés dans finally ; la destruction de la fenêtre est contrôlée.

### Bilan de clôture de la phase architecturale

Réorganisation et raccordement Holly terminés pour le périmètre décrit. Builds Debug et Release : zéro erreur, zéro avertissement. Tests permanents concernés : 189/189 puces et 500/500 intégration Dreamcast dans chaque build, sans modification des résultats attendus ; les seuls renommages ultérieurs conservent le contenu source, les builds et les mesures finales les couvrent. Aucun nouveau chantier fonctionnel Holly engagé.

Le coût local reste visible : lecture Debug +16,48 %, DMA complet Debug +7,54 % et Release +14,73 % dans le banc intrinsèque ; aucune neutralité générale revendiquée. Les FPS ne démontrent pas de régression globale sur cette référence, mais la dispersion Release dynarec limite la conclusion. Le défaut de déterminisme d’un pixel Debug interpréteur existe aussi avant modification et reste signalé.

Les sources/bancs temporaires, DLL de référence, manifests, résultats bruts et captures de préparation de ce chantier ont été supprimés après consolidation. Restent la sauvegarde permanente, son JSON d’entrées et six captures utiles ; les dossiers de classement Dreamcast sont préservés, y compris Profiling/{AMD,PerfMon,EventPipe,JIT}. La sauvegarde a été recontrôlée après nettoyage. Aucun artifacts suivi ou ajouté à Git, aucune modification de gitignore et aucun commit. git diff --check passe ; seuls les avertissements Git de normalisation LF/CRLF de fichiers déjà concernés sont affichés.
