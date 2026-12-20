# MegaCdThirtyTwoX — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu68000 — Motorola 68000 ; seconde source/révision selon carte | ALU, registres et interruptions. |
| CPU | CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | ALU, registres, interruptions et contrôle du bus. |
| Video | Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Plans vidéo, sprites, palette, registres, interruptions et DMA selon génération. |
| Audio | PSG — module interne du VDP Sega | Tonalités et bruit ; module audio interne, pas un SN76489 externe. |
| Audio | YM2612 / YM3438 — Yamaha, modèle sélectionné dans SoundUnit | Synthèse FM et DAC ; niveau d’intégration dépendant de la révision. |
| DSP | SVP — Sega Virtua Processor, cartouche Virtua Racing | Cœur Samsung SSP1601 interne ; registres de communication et interface mémoire du SVP. |
| Memory | EepromI2c / Eeprom93c / EepromSpi / FlashCfi, selon cartouche | Mémoire de sauvegarde et protocole série ; références physiques non établies par ces types génériques. |
| CPU | Cpu68000 — Motorola 68000 du sous-système CD | ALU, registres et interruptions ; CPU distinct de celui de la console. |
| Controller | Mce — Fujitsu MCE1 / MCE2 / MCE3 selon MceRevision | Arbitrage mémoire, registres de communication, transfert et fonctions graphiques intégrées. |
| Controller | Lc8951 — Sanyo LC8951 ; profil de contrôleur sélectionné | Contrôle des secteurs et transferts CD. |
| Audio | Rf5c164 — Ricoh RF5C164 | Canaux PCM et accès RAM audio. |
| CPU | Deux Sh7095 — Hitachi SH-2 | Cœur SH-2 et périphériques internes de chaque processeur. |
| Video | Vdp32X — bloc vidéo 32X ; référence de l’ASIC non établie ici | Framebuffer, palette et arbitrage vidéo. |
| Audio | Pwm32X — bloc PWM 32X ; référence du propriétaire physique à établir | FIFOs et génération PWM. |

## Corrections à effectuer

Réduire les chemins auxiliaires non utilisés repris de l’ancien assemblage général et distinguer les combinaisons matérielles supplémentaires encore sélectionnées par les options.

Les mappings de cartouche restent dans SegaEmu. Ne pas attribuer une intégration au YM3438 sur la seule sélection d’un algorithme audio.

## Relecture des appartenances et raccordements

- Le cœur SSP1601 appartient au SVP. Le SVP possède ses registres internes ; les mappings de cartouche restent dans SegaEmu.
- Le PSG intégré est possédé par le VDP ; SoundUnit passe par son API publique. Le PSG discret des anciennes machines reste un circuit distinct.

## Corrections effectuées

- Le contexte Z80 est sauvegardé et restauré par le CPU, avec le format historique de la board. Les registres nécessaires au raccordement passent par son API ; son état brut et ses paires de registres sont internes. Le CPU détache lui-même ses liaisons IRQ et daisy lors de sa destruction effective.

- Les compteurs et signaux d’exécution 68000 utilisés par cette board passent par les propriétés publiques de contrôle du CPU. L’état interne et les tableaux de registres ne sont plus exposés. Les compteurs historiques des chemins 8 bits restent des données privées de la board, sans création d’un CPU pour les représenter.

- La board `MegaCdThirtyTwoX.Board.cs` et ses partials possèdent les instances, mappings, ordonnancement et états de cette variante sous `Machines/MegaCd/`, sans héritage SegaBoard. Les constructeurs de variantes sont distincts et la fabrique les sélectionne par type.

- Le SVP et ses registres sont placés sous Controllers/Sega/SVP ; son SSP1601 est interne sous Modules/Samsung/SSP1601. Les accès machine passent par Svp. Les sauvegardes utilisent son API sans changement de disposition des octets.


- Moteur PSG intégré placé sous Video/Sega/VDP/Modules/PSG, avec types internes distincts du PSG discret. Le VDP possède son instance et expose les opérations audio et de contexte par son API publique. Les blocs de sauvegarde existants sont conservés.
- Aucun test ni build exécuté.

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/MegaCdThirtyTwoX.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.cs`

