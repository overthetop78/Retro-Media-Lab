# Saturn — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Deux Sh2Core — Hitachi SH-2 ; référence physique SH7095 à distinguer du nom logiciel SH2 | CPU et périphériques internes de chaque SH-2. |
| CPU | Sh2Core utilisé pour le SH-1 (Hitachi SH7034) dans le chemin CD LLE | Cœur SH-1 et périphériques SH7034 ; à exposer comme SH-1, pas comme un troisième SH-2 matériel. |
| CPU | C68kInterface — Motorola 68000 audio | CPU externe au SCSP. |
| Controller | Scu — Yamaha SCU | DMA, interruptions et DSP programmable intégré. |
| Audio | Scsp — Yamaha YMF292-F / SCSP | Synthèse PCM/FM, DSP audio, timers et interruptions ; aucun 68000 intégré. |
| Controller | Smpc — Hitachi SMPC | Contrôle système, horloge et interfaces périphériques ; implémentation fonctionnelle des commandes. |
| Controller | Ygr019a — Hitachi YGR019A / Sega 315-5873 | Registres OCU, FIFO, transferts, signaux DMA/interruptions et interfaces MPEG propres au YGR. |
| Video | Vdp1 — VDP1 Sega ; référence de révision à préciser | Commandes graphiques, sprites/polygones et framebuffer. |
| Video | Vdp2 — VDP2 Sega ; référence de révision à préciser | Plans vidéo, rotation, fenêtres, composition et palette. |

## Corrections à effectuer

Le DSP SCU est déjà dans SCU et le DSP SCSP dans SCSP : les conserver. `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Scsp.cs` possède actuellement `_soundCpu` : le 68000 audio est externe, donc rendre sa propriété et son raccordement à la machine, en conservant dans SCSP uniquement son interface matérielle. Le SH7034 du CD est externe au YGR019A ; ne pas le déplacer dans ce YGR. Les composants de la carte MPEG optionnelle restent distincts et ne sont pas identifiés par la seule présence de ses fenêtres mémoire.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs`
- `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Scsp.cs`

