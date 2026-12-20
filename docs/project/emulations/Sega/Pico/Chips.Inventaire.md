# Pico — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu68000 — Motorola 68000 ; seconde source/révision selon carte | ALU, registres et interruptions. |
| Video | Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Plans vidéo, sprites, palette, registres, interruptions et DMA selon génération. |
| Audio | SegaPsg — PSG intégré au VDP pour les profils Integrated | Tonalités et bruit ; module audio interne, pas un SN76489 externe. |
| Audio | PicoAdpcm — nom fonctionnel ; référence et fabricant du circuit à confirmer | Décodage ADPCM et FIFO audio. |

## Corrections à effectuer

Le PSG Integrated relève du VDP. Ne pas ajouter un Z80 ou un YM2612 au montage Pico parce que la classe SegaBoard possède leurs chemins pour d’autres machines.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Pico/PicoMachine.cs`

