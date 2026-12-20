# Acorn System 3 — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — MOS Technology 6502 | ALU, registres et interruptions. |
| Controller | RamIo8154 (INS8154 ; National Semiconductor) | RAM et ports d’entrée/sortie de la carte CPU, selon carte sélectionnée. |
| Video | Crtc6845 (Hitachi HD6845S dans SystemVideo) | CRTC et synchronisations. |
| Video | TeletextSaa5050 — Philips SAA5050 | Caractères et attributs télétexte. |
| Controller | Intel8271 — Intel 8271, carte disquette selon configuration | Séquenceur et transferts. |
| Logic | CD4013B — Texas Instruments dans le modèle | Deux bascules ; carte cassette/horloge selon configuration. |
| Logic | CD4020B — Texas Instruments dans le modèle | Compteur ; carte cassette/horloge selon configuration. |
| Logic | SN7438 — Texas Instruments dans le modèle, selon carte installée | Portes NAND à collecteur ouvert. |
| Logic | SN74LS00 — Texas Instruments dans le modèle, selon carte installée | Portes NAND. |
| Logic | SN74LS138 — Texas Instruments dans le modèle, selon carte installée | Décodeur. |
| Logic | SN74LS165 — Texas Instruments dans le modèle, selon carte installée | Registre à décalage. |
| Logic | SN74LS374 — Texas Instruments dans le modèle, selon carte installée | Registre. |
| Logic | SN74LS393 — Texas Instruments dans le modèle, selon carte installée | Compteurs. |
| Logic | SN74LS74A — Texas Instruments dans le modèle, selon carte installée | Bascules. |
| Logic | SN74LS93 — Texas Instruments dans le modèle, selon carte installée | Compteur. |
| Logic | SN74S163 — Texas Instruments dans le modèle, selon carte installée | Compteur synchrone. |

## Appartenance matérielle

Ne pas déplacer les composants des cartes Eurocard dans le CPU : les cartes assemblent des circuits distincts. La variante System 3 avec CPU Motorola 6809 possède sa propre board ; ce CPU ne constitue pas un module du 6502. Les fonctions de RamIo8154 appartiennent à un même INS8154.

## Relecture des appartenances et raccordements

- Les assemblages et callbacks de carte restent dans le dossier machine cité ci-dessous. Les portes logiques, contrôleurs et périphériques représentés comme composants de carte ne doivent pas être absorbés dans le CPU.

- VIA6522 et CRTC6845 : les broches de contrôle, le choix du modèle CRTC et les données de sauvegarde existantes sont classés dans leurs contrats publics. Les consommateurs importent ces contrats plutôt que des namespaces d’enums internes.

- Le montage est porté dans AcornSystem3Board, sans paramètre de sélection CPU. La fabrique sélectionne la board du modèle ; les horloges, fréquences et routes du montage existant sont conservées. Les niveaux de l’afficheur passent par le contrat IAcornMachine, sans cast vers un assemblage commun. Aucun build ni test exécuté.
- La variante 6809 possède AcornSystem3M6809Board dans Acorn.System3.M6809.Board.cs et ses partials propres ; elle reste proposée par le catalogue matériel existant.

- Les cinq partials AcornSystemMachine et le SystemFastCpuBus partagés sont supprimés après réaffectation des consommateurs et des sources de tests. Le bus rapide restant est propre au System 5.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu6502 — MOS Technology 6502 | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| RamIo8154 (INS8154 ; National Semiconductor) | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Crtc6845 (Hitachi HD6845S dans SystemVideo) | Aucun intérêt isolé pour les compteurs | Le CRTC fournit les adresses et synchronisations ; paralléliser éventuellement le rendu des pixels, pas chaque transition de compteur. |
| TeletextSaa5050 — Philips SAA5050 | Pas de worker par caractère | Travail court lié au rendu ; intégrer un éventuel lot télétexte au worker vidéo plutôt que créer un worker SAA5050 dédié. |
| Intel8271 — Intel 8271, carte disquette selon configuration | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Acorn.System3.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/System3/Hardware/Video/Services/Acorn.System3.Video.cs`
- `src/RetroMediaLab.Emulation.Acorn/Common/Machines/AcornSystem/Dictionaries/Model.Catalog.cs`


## Corrections effectuées

- Les paramètres du signal RGB (nombre de bits, masque et délai de sortie télétexte) sont exposés explicitement par les API BbcVideoUla et TeletextSaa5050. Les cartes ne dépendent plus de leurs classes de constantes internes.

- Les sorties du 8271 passent par le contrat matériel Intel8271DrivePins et les paramètres sélectionnés de son API. Les neuf classes partielles de constantes sont internes ; la fréquence de référence du séparateur externe reste dans le raccordement des lecteurs.

- La carte vidéo 40 colonnes possède son assemblage et ses constantes dans System3/Hardware/Video. Aucun sélecteur commun 40/80 colonnes ne choisit ses puces. Les accès CRTC, mémoire et signaux existants sont conservés. Aucun build ni test exécuté.
- Le montage System 3 Motorola 6809 possède également sa copie de la carte 40 colonnes dans System3/M6809/Hardware/Video.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

MOS/65Cxx : frontend 6502 commun ; sélection par l’API UseDynarec du CPU. La board Motorola 6809 distincte sélectionne le frontend Motorola.6809.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Acorn.System3.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Acorn.System3.M6809.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
