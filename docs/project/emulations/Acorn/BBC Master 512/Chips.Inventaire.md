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

## Appartenance matérielle

Les coprocesseurs Turbo/512, lorsqu’ils sont présents, sont des puces distinctes du CPU hôte, reliées par le Tube. Le Tube ne doit pas être déplacé dans le CPU. Les périphériques intégrés du 80186 restent dans le 80186. Aucun déplacement de module externe établi ici.

## Relecture des appartenances et raccordements

- `BbcMicroMachine.cs` possède le CPU, les VIA et les assemblages vidéo/disquette ; les routes restent dans cette machine.
- Les callbacks CRTC/ULA/SAA5050 se trouvent dans le montage Video de la machine, et non dans l’une des puces. Les périphériques intégrés du 80186, lorsqu’il est présent, restent dans le CPU.

## Corrections effectuées

- Le HD146818 configure ses diviseurs et encode son calendrier par son API publique ; le Master fournit la date et sa sélection d’oscillateur. Les constantes de registres et de calendrier restent internes ; l’ordre des écritures de calendrier est conservé.

- Les paramètres du signal RGB (nombre de bits, masque et délai de sortie télétexte) sont exposés explicitement par les API BbcVideoUla et TeletextSaa5050. Les cartes ne dépendent plus de leurs classes de constantes internes.

- La valeur optionnelle de cadence ADLC est obtenue par Mc6854.DefaultCyclesPerByte, dans son API ; ses constantes de décodage, FIFO et trames restent internes.

- Les paramètres de ROM, RAM, horloge et contexte Turbo/Master 512 appartiennent aux constantes des cartes dans Emulation.Acorn. TubeUla ne conserve que ses constantes internes ; les cartes utilisent son masque de registre public RegisterAddressMask.

- La lecture du SERPROC passe par BbcSerialUla.Read ; le transport cassette conserve ses notifications de moteur et de latence. Les constantes ULA série sont internes.

- Le lecteur accède au rapport de demi-horloges par le contrat public Wd177x.HalfClocksPerClock ; les classes de constantes WD177x sont internes. Les valeurs et l’arithmétique restent identiques. Aucun test ni build exécuté.

- VIA6522 et CRTC6845 : les broches de contrôle, le choix du modèle CRTC et les données de sauvegarde existantes sont classés dans leurs contrats publics. Les consommateurs importent ces contrats plutôt que des namespaces d’enums internes.

- Le montage est porté dans BbcMaster512Board, avec son fichier BbcMaster.512.Board.cs à la racine de la famille et ses partials propres. La fabrique de firmware sélectionne cette board ; aucun paramètre ne la transforme en une autre variante Master ou en BBC Micro. Le source du banc cible ce type. Les états et limites de sauvegarde existants sont conservés ; aucun build ni test exécuté.

- Les sept partials de BbcMicroMachine partagés sont supprimés après réaffectation des consommateurs de production et des sources de tests aux neuf boards BBC. Aucun ancien assemblage parallèle ne reste dans BbcMicro/Common/Services.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/BbcMaster.512.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/`

