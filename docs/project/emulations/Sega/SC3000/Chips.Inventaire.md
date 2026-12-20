# SC3000 — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | ALU, registres, interruptions et contrôle du bus. |
| Video | Vdp en mode TMS (Texas Instruments TMS9918/TMS9928/TMS9929 selon variante) | Plans et sprites, adressage VRAM et synchronisations. |
| Audio | SegaPsg, profil Discrete (Texas Instruments SN76489, variante à préciser selon carte) | Tonalités et bruit ; puce séparée du VDP. |
| Controller | Ppi8255 — Intel 8255 | Ports clavier, cassette et entrées/sorties. |

## Corrections à effectuer

Conserver le PSG discret séparé du VDP. Le moteur commun Vdp ne doit pas faire passer une variante TMS pour une nouvelle puce Sega.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Sc3000/`

