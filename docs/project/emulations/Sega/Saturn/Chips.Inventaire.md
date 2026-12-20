# Saturn — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Deux Sh2Core — Hitachi SH-2 ; référence physique SH7095 à distinguer du nom logiciel SH2 | CPU et périphériques internes de chaque SH-2. |
| CPU | Sh2Core utilisé pour le SH-1 (Hitachi SH7034) dans le chemin CD LLE | Cœur SH-1 et périphériques SH7034 ; à exposer comme SH-1, pas comme un troisième SH-2 matériel. |
| CPU | Mc68000 — Motorola 68000 audio | CPU externe au SCSP, possédé par le montage Saturn. |
| Controller | Scu — Yamaha SCU | DMA, interruptions et DSP programmable intégré. |
| Audio | Scsp — Yamaha YMF292-F / SCSP | Synthèse PCM/FM, DSP audio, timers et interruptions ; aucun 68000 intégré. |
| Controller | Smpc — Hitachi SMPC | Contrôle système, horloge et interfaces périphériques ; implémentation fonctionnelle des commandes. |
| Controller | Ygr019a — Hitachi YGR019A / Sega 315-5873 | Registres OCU, FIFO, transferts, signaux DMA/interruptions et interfaces MPEG propres au YGR. |
| Video | Vdp1 — VDP1 Sega ; référence de révision à préciser | Commandes graphiques, sprites/polygones et framebuffer. |
| Video | Vdp2 — VDP2 Sega ; référence de révision à préciser | Plans vidéo, rotation, fenêtres, composition et palette. |

## Appartenance matérielle

Le DSP SCU appartient au SCU et le DSP SCSP au SCSP. Le 68000 audio est une puce externe possédée et raccordée par la Saturn. Le SH7034 du CD est externe au YGR019A ; les composants de la carte MPEG restent distincts.

## Relecture des appartenances et raccordements

- Le DSP SCSP est interne au SCSP, et le DSP SCU interne au SCU : aucun déplacement de ces DSP vers un CPU autonome.
- `Saturn.Machine.cs` assemble les SH-2, le SH7034, le YGR et le SCU : conserver ce rôle de raccordement dans SegaEmu.

## Corrections effectuées

- Les routes de remplissage du cache et de DMA passent par `Sh2ExternalBusConnections`, fourni par la Saturn. Le bus ne conserve plus le bus master ni une instance du CPU slave. La capture DMA et la lecture de priorité de division passent par les signaux et ports publics raccordés par la machine. Le choix de priorité master existant et les plages d’attente sont conservés ; aucune correction fonctionnelle de ces choix n’est revendiquée. Les sources de tests existantes sont adaptées aux signatures ; aucun build ni test exécuté.
- Le moteur SH ne conserve plus d’instance `ISh7034` dans son bus. `Sh1BusConnections` décrit les accès mémoire et les avances DMA/périphériques fournis par la machine ; `Saturn.Machine.cs` raccorde ces callbacks au SH7034. Les points d’appel et l’ordre des opérations sont conservés. Aucun build ni test exécuté.
- Le 68000 audio est retiré du SCSP. Le montage `Saturn.Scsp.Host.Sound.Cpu.cs` possède son instance et son exécution ; `Saturn.Scsp.Host.cs` gère sa fermeture après l’arrêt du traitement audio.
- Le montage utilise l’API publique `Mc68000` et son contrat `M68000MemoryBus`. Le moteur C68k et son adaptateur restent internes à la puce CPU.
- Le SCSP expose ses signaux IRQ/RAM par `RegisterConnections`, et sa fenêtre mémoire par `ScspSoundMemory`. Son DSP reste interne.
- Le découpage aux frontières d’échantillon est piloté par le montage Saturn. Le test d’intégration 68000–SCSP existant est déplacé dans `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Saturn.Sound.Cpu.Tests.cs`, avec ses assertions conservées.
- Aucun test ni build exécuté ; les adaptations au nouveau dynarec et au module multithreading restent une étape distincte.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs`
- `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Scsp.cs`

