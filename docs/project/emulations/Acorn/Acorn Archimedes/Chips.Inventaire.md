# Acorn Archimedes — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | CpuArm26 (ARM2 ou ARM3 selon modèle Archimedes ; ARM2 pour A3000) | ALU, registres, interruptions ; cache pour ARM3. |
| Memory | Vl86C110 — VLSI Technology MEMC ; révision choisie par le montage | Translation/adressage RAM, arbitrage et DMA vidéo/audio. |
| Controller | Vl86C410 — VLSI Technology IOC | Ports, timers, clavier et interruptions. |
| Video | Vl86C310 — VLSI Technology VIDC | Vidéo, palette, curseur et audio. |
| Controller | ArchimedesKeyboard — contrôleur de clavier ; référence physique non identifiée par ce nom logiciel | Protocole clavier et souris ; pas un module du CPU. |
| Timer | Pcf8583 — Philips PCF8583 | RTC et RAM CMOS. |
| Controller | Wd1770Drive (Western Digital WD1772 sélectionné) | Contrôleur disquette ; le lecteur mécanique reste un périphérique de la carte. |
| Controller | Mos6551 (Rockwell 65C51 sélectionné), selon port série | UART. |
| Controller | Hd63463 — Hitachi HD63463, option ST506 | Contrôle disque dur. |

## Corrections à effectuer

Les vrais MEMC, IOC et VIDC externes sont actuellement rangés sous `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/`. Déplacer uniquement les façades `MEMC/VL86C110`, `IOC/VL86C410` et `VIDC/VL86C310` vers les catégories Memory, IO et Video de VLSI ; actualiser les raccordements de Archimedes. Conserver les modules réellement intégrés de l’ARM250 à l’intérieur de l’ARM250. Le moteur commun réutilisé ne doit pas imposer l’identité d’une puce intégrée aux composants externes.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Board/Services/Archimedes.Board.cs`
- `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Services/Arm250.cs`

