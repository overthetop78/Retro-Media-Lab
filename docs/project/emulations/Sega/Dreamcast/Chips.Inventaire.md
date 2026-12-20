# Dreamcast — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Sh4 — Hitachi SH-4 | CPU, FPU, MMU, caches, DMA, timers et interruptions internes. |
| GPU | Holly — NEC / VideoLogic | PowerVR2, Tile Accelerator, bus système, DMA, interruptions et interfaces intégrées. |
| GPU | PowerVr2 — module graphique de Holly, actuellement sous Video/NEC/PowerVr2 | Rasterisation, textures et traitement des commandes graphiques. |
| Audio | AICA — Yamaha | ARM7, DSP audio, synthèse PCM/ADPCM, timers et interruptions. |
| CPU | Arm7Di (module ARM7 intégré à AICA) | Cœur ARM7 actuellement rangé sous CPU/ARM/ARM7/ARM7DI. |
| Controller | Chip3156137 — Sega 315-6137 | Interface d’accès aux registres du modem et signal de réinitialisation du modem. |
| Controller | GAPS — Sega, extension BBA | Pont G2 vers PCI ; fabricant du silicium non identifié. |
| Network | RTL8139 — Realtek, extension BBA | MAC Ethernet, DMA et registres PCI. |
| Network | R6785 — Rockwell, modem selon équipement | Contrôle du modem et interface de communication. |
| Memory | Flash — modèle générique de flash BIOS/configuration | Commandes flash et stockage non volatil ; référence dépendante de la carte. |

## Corrections à effectuer

Déplacer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/` sous `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/ARM/ARM7DI/`, actualiser namespaces et consommateurs, et accéder au module depuis AICA. Déplacer le bloc `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/` sous `src/RetroMediaLab.Chips/Controllers/NEC/Holly/Modules/PowerVR2/` ; les raccordements passent par Holly. Conserver les backends de rendu hôte à leur responsabilité, sans les confondre avec un circuit externe. Le DSP AICA est déjà dans AICA.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs`
- `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/AicaMachine.cs`
- `src/RetroMediaLab.Chips/Controllers/NEC/Holly/Services/Holly.cs`

