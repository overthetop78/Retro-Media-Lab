# Acorn System 5 — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — 6502A, carte rapide ; MOS Technology / seconde source selon carte | ALU, registres et interruptions. |
| Controller | Via6522 — MOS Technology 6522 | Ports, timers et registre à décalage. |
| Video | Crtc6845 (Hitachi HD6845S dans SystemVideo) | CRTC et synchronisations. |
| Memory | MM52116 — National Semiconductor, générateur de caractères selon carte | ROM de caractères. |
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

## Corrections à effectuer

Ne pas déplacer les composants des cartes Eurocard dans le CPU : les cartes assemblent des circuits distincts. La carte CPU Motorola 6809 est une variante configurable du montage, pas un module contenu dans le 6502. Les fonctions de RamIo8154 appartiennent à un même INS8154.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Common/Services/AcornSystemMachine.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Common/Services/SystemVideo.cs`
- `src/RetroMediaLab.Emulation.Acorn/Common/Machines/AcornSystem/Dictionaries/ModelCatalog.cs`

