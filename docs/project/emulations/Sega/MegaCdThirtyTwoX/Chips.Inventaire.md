# MegaCdThirtyTwoX — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu68000 — Motorola 68000 ; seconde source/révision selon carte | ALU, registres et interruptions. |
| CPU | CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | ALU, registres, interruptions et contrôle du bus. |
| Video | Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Plans vidéo, sprites, palette, registres, interruptions et DMA selon génération. |
| Audio | SegaPsg — PSG intégré au VDP pour les profils Integrated | Tonalités et bruit ; module audio interne, pas un SN76489 externe. |
| Audio | YM2612 / YM3438 — Yamaha, modèle sélectionné dans SoundUnit | Synthèse FM et DAC ; niveau d’intégration dépendant de la révision. |
| DSP | Ssp1601 (cœur Samsung SSP1601 du SVP), cartouche Virtua Racing | Calcul DSP ; cœur actuellement rangé comme CPU autonome. |
| Memory | EepromI2c / Eeprom93c / EepromSpi / FlashCfi, selon cartouche | Mémoire de sauvegarde et protocole série ; références physiques non établies par ces types génériques. |
| CPU | Cpu68000 — Motorola 68000 du sous-système CD | ALU, registres et interruptions ; CPU distinct de celui de la console. |
| Controller | Mce — Fujitsu MCE1 / MCE2 / MCE3 selon MceRevision | Arbitrage mémoire, registres de communication, transfert et fonctions graphiques intégrées. |
| Controller | Lc8951 — Sanyo LC8951 ; profil de contrôleur sélectionné | Contrôle des secteurs et transferts CD. |
| Audio | Rf5c164 — Ricoh RF5C164 | Canaux PCM et accès RAM audio. |
| CPU | Deux Sh7095 — Hitachi SH-2 | Cœur SH-2 et périphériques internes de chaque processeur. |
| Video | Vdp32X — bloc vidéo 32X ; référence de l’ASIC non établie ici | Framebuffer, palette et arbitrage vidéo. |
| Audio | Pwm32X — bloc PWM 32X ; référence du propriétaire physique à établir | FIFOs et génération PWM. |

## Corrections à effectuer

Le PSG Integrated doit appartenir au VDP concerné ; conserver le PSG discret utilisé ailleurs. `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/Svp.cs` assemble actuellement le cœur `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/` et les registres SVP. Le cœur doit être identifié comme module du SVP ; distinguer les registres intrinsèques du SVP des mappings de cartouche qui restent dans SegaEmu. Ne pas attribuer une intégration au YM3438 sur la seule sélection d’un algorithme audio. Les deux CPU SH-2 et le CPU CD restent des composants distincts. L’appartenance physique des blocs vidéo/PWM 32X reste à établir avant déplacement.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/SoundUnit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.cs`

