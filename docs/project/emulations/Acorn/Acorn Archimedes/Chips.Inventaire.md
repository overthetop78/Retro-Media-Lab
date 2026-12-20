# Acorn Archimedes — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | CpuArm26 (ARM2 ou ARM3 selon modèle Archimedes ; ARM2 pour A3000) | ALU, registres, interruptions ; cache pour ARM3. |
| Memory | Vl86C110 — VLSI Technology MEMC ; révision choisie par le montage | Translation/adressage RAM, arbitrage et DMA vidéo/audio. |
| Controller | Vl86C410 — VLSI Technology IOC | Ports, timers, clavier et interruptions. |
| Video | Vl86C310 — VLSI Technology VIDC | Vidéo, palette, curseur et audio. |
| Controller | ArchimedesKeyboard — contrôleur de clavier ; référence physique non identifiée par ce nom logiciel | Protocole clavier et souris ; pas un module du CPU. |
| Timer | Pcf8583 — Philips PCF8583 | RTC et RAM CMOS ; constantes et état de bus internes. La carte utilise les propriétés publiques NonvolatileRamStart et NonvolatileRamLength. |
| Controller | Wd1770Drive (Western Digital WD1772 sélectionné) | Contrôleur disquette ; le lecteur mécanique reste un périphérique de la carte. |
| Controller | Mos6551 (Rockwell 65C51 sélectionné), selon port série | UART. |
| Controller | Hd63463 — Hitachi HD63463, option ST506 | Contrôle disque dur. |

## Corrections effectuées

- Le lecteur accède au rapport de demi-horloges par le contrat public Wd177x.HalfClocksPerClock ; les classes de constantes WD177x sont internes. Les valeurs et l’arithmétique restent identiques. Aucun test ni build exécuté.


- Les implémentations externes indépendantes sont créées dans `Memory/VLSI/VL86C110/`, `IO/VLSI/VL86C410/` et `Video/VLSI/VL86C310/` sous `src/RetroMediaLab.Chips/`.
- La carte Archimedes utilise leurs types concrets et leurs propres identités ; elle ne dépend plus des interfaces ni des moteurs de modules ARM250.
- Les anciennes façades et leurs moteurs inutilisés sous ARM250 sont supprimés. Les modules privés réellement utilisés par Arm250 sont conservés.
- Les tests existants des trois circuits externes sont déplacés dans leurs catégories matérielles ; aucun test ni build n’a été exécuté.

- MOS6551 : le choix du fabricant et de la variante utilise le contrat public Mos6551Variant du constructeur. Les registres de traitement et les constantes restent internes. Les enums NS16450 et PCF8583 inutilises ne sont plus importes par AcornEmu. Aucun test ni build execute.

- HD63463 : les constantes, enums de décodage/phases et fonctions de contrôle des erreurs sont internes. La carte conserve les opérations publiques du contrôleur et ses contrats de média ; aucun algorithme ni paramètre matériel ne change.

- Les montages ARM2 et ARM3 possèdent chacun leur board et leurs raccordements. La factory conserve le choix CPU existant et sélectionne la board correspondante ; aucun modèle CPU n’est sélectionné à l’intérieur de la board. La ligne audio MEMC → IOC utilise le masque IRQB propre à la board. Aucun build ni test exécuté.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Arm3.Board.cs`

