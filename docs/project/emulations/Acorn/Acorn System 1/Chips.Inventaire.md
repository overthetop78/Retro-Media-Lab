# Acorn System 1 — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — MOS Technology 6502 | ALU, registres et interruptions. |
| Controller | RamIo8154 (INS8154 ; National Semiconductor) | RAM et ports d’entrée/sortie de la carte CPU, selon carte sélectionnée. |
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

- Le montage est porté dans AcornSystem1Board, sans paramètre de sélection CPU. La fabrique sélectionne la board du modèle ; les horloges, fréquences et routes du montage existant sont conservées. Les niveaux de l’afficheur passent par le contrat IAcornMachine, sans cast vers un assemblage commun. Aucun build ni test exécuté.

- Les cinq partials AcornSystemMachine et le SystemFastCpuBus partagés sont supprimés après réaffectation des consommateurs et des sources de tests. Le bus rapide restant est propre au System 5.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu6502 — MOS Technology 6502 | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| RamIo8154 (INS8154 ; National Semiconductor) | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Acorn.System1.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Common/Machines/AcornSystem/Dictionaries/Model.Catalog.cs`


- Le System 1 conserve son afficheur à segments. Le champ vidéo toujours nul et les routes inaccessibles vers l’ancien SystemVideo sont retirés ; le même intervalle de présentation reste utilisé.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

MOS/65Cxx : frontend 6502 commun ; sélection par l’API UseDynarec du CPU.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Acorn.System1.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
