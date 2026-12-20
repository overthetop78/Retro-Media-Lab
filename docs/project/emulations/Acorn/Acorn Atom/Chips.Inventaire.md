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

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Hardware/Video/Services/Atom.Video.cs`
- `src/RetroMediaLab.Chips/Video/Motorola/M6847/6847/Services/Mc6847.cs`

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Common/Services/AtomMachine.cs`

