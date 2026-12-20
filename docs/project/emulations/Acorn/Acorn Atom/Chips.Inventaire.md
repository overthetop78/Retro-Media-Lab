# Acorn Atom — inventaire des puces

Montage AcornEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | ALU, registres et interruptions. |
| Controller | Ppi8255 (Intel 8255) | Trois ports parallèles et contrôle des modes. |
| Controller | Via6522 — MOS Technology 6522 | Ports, timers et registre à décalage. |
| Video | Motorola MC6847 | Génération vidéo, synchronisation et ROM de caractères interne. Le récepteur RGB Atom appartient à la machine. |
| Controller | Intel8271 — Intel 8271, extension Disc Pack | Commandes et transferts disquette. |

## Appartenance matérielle

Aucun module programmable externe à réintégrer n’est établi dans ce montage.

## Relecture des appartenances et raccordements

- Les assemblages et callbacks de carte restent dans le dossier machine cité ci-dessous. Les portes logiques, contrôleurs et périphériques représentés comme composants de carte ne doivent pas être absorbés dans le CPU.

## Corrections effectuées

- Les sorties du 8271 passent par le contrat matériel Intel8271DrivePins et les paramètres sélectionnés de son API. Les neuf classes partielles de constantes sont internes ; la fréquence de référence du séparateur externe reste dans le raccordement des lecteurs.

- Le récepteur RGB Atom, ses connexions et ses constantes sont déplacés dans la machine. Le MC6847 conserve son moteur, ses signaux et le décodage de sa ROM interne, renommé sans préfixe Atom.
- Le récepteur utilise le contrat public `Mc6847.SignalLayout` ; les constantes internes de la puce ne sont plus importées dans ce raccordement.
- Les tests existants du récepteur sont déplacés vers LocalEmulationTests ; les tests du MC6847 restent dans Chips.Tests. Aucun test ni build exécuté.

- MC6847 : les niveaux de sélection et les codes de sortie font partie des contrats matériels publics Mc6847Mode et Mc6847Colour. Les moteurs et constantes restent internes ; la machine utilise les points d’entrée de Mc6847.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| Ppi8255 (Intel 8255) | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Via6522 — MOS Technology 6522 | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Motorola MC6847 | Intérêt potentiel pour le rendu par lots | Rendu sur snapshots de VRAM, palette et registres ; garder les effets de registres, interruptions et DMA aux rendez-vous machine. Gain à mesurer. |
| Intel8271 — Intel 8271, extension Disc Pack | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Hardware/Video/Services/Atom.Video.cs`
- `src/RetroMediaLab.Chips/Video/Motorola/M6847/6847/Services/Mc6847.cs`

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Atom.Board.cs`



## Carte Atom et propriétaire des instances

Le dossier machine ne contient plus le sous-dossier `Common`. Le fichier principal est `AcornAtom/Atom.Board.cs`, avec ses partials `Services/Atom.Board.Bus.cs`, `Atom.Board.Clock.cs`, `Atom.Board.Execution.cs` et `Atom.Board.Media.cs`. Le type interne `AtomMachine` et ses algorithmes sont conservés.

Les fichiers auxiliaires suivent la même nomenclature : `Services/Atom.Keyboard.cs`, `Dictionaries/Atom.Keyboard.Map.cs`, `Atom.Floppy.Drive.Models.cs`, `Acorn.Emu.Atom.Model.Catalog.cs`, `Constants/Atom.Constants.cs` et `Atom.Drive.Constants.cs`. Les consommateurs, fixtures, banc et chemins documentés suivent les nouveaux emplacements.

Ancien préfixe de namespace :
```csharp
RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Common
```
Nouveau préfixe :
```csharp
RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom
```

La board conserve ses instances de CPU et de périphériques. Le raccordement natif 6502 existant, sélectionné par `Cpu6502.UseDynarec`, reste celui de `CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Frontend.cs`. Les contrôleurs à logique fixe et le MC6847 ne sont pas des unités exécutant un programme à traduire. Le récepteur vidéo spécifique à Atom reste dans `Hardware/Video`, distinct de la puce MC6847.

Le rangement ne modifie ni la boucle d'image, ni l'horloge, ni les modes cassette/disquette, ni la destruction propriétaire du CPU. Il ne crée pas de worker ; ce montage conserve son exécution sur le thread appelant. La propriété autonome des puces ne signifie pas que la machine les exécute déjà en parallèle.

Modifications de chemins et de namespaces appliquées ; aucune compilation ni exécution effectuée.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

MOS/65Cxx : frontend 6502 commun ; sélection par l’API UseDynarec du CPU.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Atom.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
