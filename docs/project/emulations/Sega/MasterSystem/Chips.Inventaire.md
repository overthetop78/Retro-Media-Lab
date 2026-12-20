# MasterSystem — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | ALU, registres, interruptions et contrôle du bus. |
| Video | Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Plans vidéo, sprites, palette, registres, interruptions et DMA selon génération. |
| Audio | SegaPsg — PSG intégré au VDP pour les profils Integrated | Tonalités et bruit ; module audio interne, pas un SN76489 externe. |
| Audio | YM2413 — Yamaha, module FM selon équipement/configuration | Synthèse OPLL ; circuit distinct du VDP. |

## Corrections à effectuer

Le profil Integrated du PSG représente un module du VDP. Réunir la propriété et les accès de ce module sous le VDP correspondant, sans déplacer le profil Discrete utilisé par SG-1000/SC-3000. La référence de l’ASIC est à identifier par révision avant de lui attribuer un nom physique.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MasterSystem/`

