# BBC Micro Model A — inventaire des puces

Montage AcornEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | ALU, registres et interruptions. |
| Video | Crtc6845 (Hitachi HD6845S sélectionné dans Video.cs) | Adressage vidéo et synchronisations. |
| Video | VideoUla — Acorn Video ULA ; référence exacte à préciser selon modèle | Palette, sérialisation des pixels et horloges vidéo. |
| Video | TeletextSaa5050 — Philips SAA5050 | Caractères et attributs télétexte. |
| Audio | SN76489A — Texas Instruments | Trois générateurs de tonalité et un générateur de bruit. |
| Controller | Via6522 — MOS Technology 6522, système et port utilisateur selon configuration | Ports parallèles, timers et registre à décalage. |
| Controller | Acia6850 — Motorola MC6850, selon équipement du modèle | Émission et réception série. |
| Controller | BbcSerialUla — Acorn Serial ULA, selon équipement du modèle | Horloges série, cassette et moteur. |
| Controller | Adc7002 — NEC µPD7002, selon interface analogique | Conversion analogique et multiplexage. |
| Network | MC6854 — Motorola, extension Econet | ADLC, émission et réception. |
| Controller | Intel8271 — Intel 8271, interface disquette optionnelle | Commandes et transferts disquette. |

## Appartenance matérielle

Les coprocesseurs Turbo/512, lorsqu’ils sont présents, sont des puces distinctes du CPU hôte, reliées par le Tube. Le Tube ne doit pas être déplacé dans le CPU. Les périphériques intégrés du 80186 restent dans le 80186. Aucun déplacement de module externe établi ici.

## Relecture des appartenances et raccordements

- `BbcMicroMachine.cs` possède le CPU, les VIA et les assemblages vidéo/disquette ; les routes restent dans cette machine.
- Les callbacks CRTC/ULA/SAA5050 se trouvent dans le montage Video de la machine, et non dans l’une des puces. Les périphériques intégrés du 80186, lorsqu’il est présent, restent dans le CPU.

- VIA6522 et CRTC6845 : les broches de contrôle, le choix du modèle CRTC et les données de sauvegarde existantes sont classés dans leurs contrats publics. Les consommateurs importent ces contrats plutôt que des namespaces d’enums internes.

- Le catalogue construit maintenant BbcMicroModelABoard depuis Machines/BbcMicro/BbcMicro.ModelA.Board.cs. Ses partials de bus, interruptions, exécution et sauvegarde sont rangés sous ModelA/Services. Le constructeur ne choisit plus un montage Master ou B+ ; leurs composants et routes sont absents de cette board. Les extensions déjà proposées au Model A restent raccordées et le contrat de sauvegarde existant est conservé. Le source du banc Model A utilise cette board ; aucun build ni test exécuté.

- Les sept partials de BbcMicroMachine partagés sont supprimés après réaffectation des consommateurs de production et des sources de tests aux neuf boards BBC. Aucun ancien assemblage parallèle ne reste dans BbcMicro/Common/Services.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| Crtc6845 (Hitachi HD6845S sélectionné dans Video.cs) | Aucun intérêt isolé pour les compteurs | Le CRTC fournit les adresses et synchronisations ; paralléliser éventuellement le rendu des pixels, pas chaque transition de compteur. |
| VideoUla — Acorn Video ULA ; référence exacte à préciser selon modèle | Intérêt éventuel pour le rendu groupé | Palette et sérialisation dépendent des écritures CPU et du CRTC ; des snapshots de ligne sont nécessaires. Aucun bénéfice de worker isolé démontré. |
| TeletextSaa5050 — Philips SAA5050 | Pas de worker par caractère | Travail court lié au rendu ; intégrer un éventuel lot télétexte au worker vidéo plutôt que créer un worker SAA5050 dédié. |
| SN76489A — Texas Instruments | Aucun intérêt identifié comme worker seul | Peu de générateurs et mises à jour courtes ; l’intégrer à un lot audio avec d’autres traitements plutôt qu’un thread par PSG. |
| Via6522 — MOS Technology 6522, système et port utilisateur selon configuration | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Acia6850 — Motorola MC6850, selon équipement du modèle | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| BbcSerialUla — Acorn Serial ULA, selon équipement du modèle | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Adc7002 — NEC µPD7002, selon interface analogique | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Intel8271 — Intel 8271, interface disquette optionnelle | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/BbcMicro.ModelA.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/`


## Corrections effectuées

- Les paramètres du signal RGB (nombre de bits, masque et délai de sortie télétexte) sont exposés explicitement par les API BbcVideoUla et TeletextSaa5050. Les cartes ne dépendent plus de leurs classes de constantes internes.

- La valeur optionnelle de cadence ADLC est obtenue par Mc6854.DefaultCyclesPerByte, dans son API ; ses constantes de décodage, FIFO et trames restent internes.

- Les sorties du 8271 passent par le contrat matériel Intel8271DrivePins et les paramètres sélectionnés de son API. Les neuf classes partielles de constantes sont internes ; la fréquence de référence du séparateur externe reste dans le raccordement des lecteurs.

- La lecture du SERPROC passe par BbcSerialUla.Read ; le transport cassette conserve ses notifications de moteur et de latence. Les constantes ULA série sont internes.

- Le raccordement source du 6502 utilise `RegionBuilder` et `NativeRuntime`, avec quinze services typés, sa table NMOS/CMOS mappée et ses fenêtres de lecture propriétaires. Les instructions, les lectures et écritures de bus, les interruptions et les routines d’horloge existantes sont conservées. Un défaut de lecture directe marque l’instruction concernée pour le chemin précis et retire les régions qui en dépendent.
- Les fichiers correspondants suivent les noms `Mos.6502.Compilation.*` et `Mos.6502.Dynarec.*`. L’instance et ses ressources natives restent attachées à leur thread propriétaire. La board appelle `RunInstructionsWhile()` par l’API publique du 6502 et son contrat `ICpu6502`, avec la même frontière d’instruction que `Step()`. Le raccordement aux workers reste à effectuer. Aucune compilation, aucun test ni gain de performance validé.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

MOS/65Cxx : frontend 6502 commun ; sélection par l’API UseDynarec du CPU.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/BbcMicro.ModelA.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
