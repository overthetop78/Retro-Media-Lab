# BBC Master 512 — inventaire des puces

Montage AcornEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu65C12 — famille 65C12 ; fabricant de la révision montée à confirmer | Cœur CMOS 6502, registres et interruptions. |
| Video | Crtc6845 (Hitachi HD6845S sélectionné dans Video.cs) | Adressage vidéo et synchronisations. |
| Video | VideoUla — Acorn Video ULA ; référence exacte à préciser selon modèle | Palette, sérialisation des pixels et horloges vidéo. |
| Video | TeletextSaa5050 — Philips SAA5050 | Caractères et attributs télétexte. |
| Audio | SN76489A — Texas Instruments | Trois générateurs de tonalité et un générateur de bruit. |
| Controller | Via6522 — MOS Technology 6522, système et port utilisateur selon configuration | Ports parallèles, timers et registre à décalage. |
| Controller | Acia6850 — Motorola MC6850, selon équipement du modèle | Émission et réception série. |
| Controller | BbcSerialUla — Acorn Serial ULA, selon équipement du modèle | Horloges série, cassette et moteur. |
| Controller | Adc7002 — NEC µPD7002, selon interface analogique | Conversion analogique et multiplexage. |
| Network | MC6854 — Motorola, extension Econet | ADLC, émission et réception. |
| Controller | WD1770 — Western Digital, interface disquette | Séquenceur disquette et transferts. |
| Timer | MasterClock (Hitachi HD146818) | RTC, alarmes et RAM CMOS. |
| Controller | TubeUla — Acorn Tube ULA | FIFOs et interruptions hôte/parasite. |
| CPU | Cpu80186 — Intel 80186 du coprocesseur 512 | Cœur x86, DMA, timers et contrôle des interruptions intégrés. |

## Corrections à effectuer

Les coprocesseurs Turbo/512, lorsqu’ils sont présents, sont des puces distinctes du CPU hôte, reliées par le Tube. Le Tube ne doit pas être déplacé dans le CPU. Les périphériques intégrés du 80186 restent dans le 80186. Aucun déplacement de module externe établi ici.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/`

