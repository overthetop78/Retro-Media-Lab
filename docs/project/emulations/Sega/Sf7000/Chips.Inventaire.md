# Sf7000 — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | ALU, registres, interruptions et contrôle du bus. |
| Video | VDP TMS du SC-3000, variante dépendante de la carte | Vidéo et sprites. |
| Audio | PSG discret du SC-3000, famille Texas Instruments SN76489 | Tonalités et bruit. |
| Controller | Ppi8255 — Intel 8255, SC-3000 et extension SF-7000 | Ports parallèles. |
| Controller | Upd765A — NEC µPD765A | Séquenceur et transferts disquette. |
| Controller | USART SF-7000 — contrat ISf7000Usart ; implémentation/référence à préciser | Interface série ; le contrat n’est pas à lui seul une puce. |

## Corrections à effectuer

Le SF-7000 est une extension externe au SC-3000 ; ses contrôleurs ne sont pas des modules du Z80. Aucun déplacement de module intégré établi ici.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Sf7000/Services/Sf7000.Machine.cs`

