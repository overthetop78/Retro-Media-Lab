# Acorn Atom — inventaire des puces

Montage AcornEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | ALU, registres et interruptions. |
| Controller | Ppi8255 (Intel 8255) | Trois ports parallèles et contrôle des modes. |
| Controller | Via6522 — MOS Technology 6522 | Ports, timers et registre à décalage. |
| Video | AtomVideo (Motorola MC6847 ; nom logiciel propre à Atom) | Génération vidéo et synchronisation. |
| Controller | Intel8271 — Intel 8271, extension Disc Pack | Commandes et transferts disquette. |

## Corrections à effectuer

Aucun module programmable externe à réintégrer n’est établi dans ce montage. Le nom logiciel AtomVideo ne fournit pas une nouvelle identité de silicium.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Common/Services/AtomMachine.cs`

