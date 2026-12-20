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

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Common/Services/AtomMachine.cs`

