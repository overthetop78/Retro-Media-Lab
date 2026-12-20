# Acorn Electron — inventaire des puces

Montage AcornEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | ALU, registres et interruptions. |
| Controller | Electron ULA — Acorn ; référence de silicium non établie ici | Vidéo, palette, arbitrage RAM, son, cassette, interruptions et sélection ROM. |

## Corrections à effectuer

Conserver les fonctions vidéo, audio et cassette dans l’ULA. Aucun déplacement supplémentaire établi par la lecture du montage.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornElectron/Common/Services/ElectronMachine.cs`

