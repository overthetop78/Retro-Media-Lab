# Acorn System 5 — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — 6502A, carte rapide ; MOS Technology / seconde source selon carte | ALU, registres et interruptions. |
| Controller | Via6522 — MOS Technology 6522 | Ports, timers et registre à décalage. |
| Video | Crtc6845 (Hitachi HD6845S dans SystemVideo) | CRTC et synchronisations. |
| Memory | MM52116 — National Semiconductor, générateur de caractères selon carte | ROM de caractères. |
| Controller | Intel8271 — Intel 8271, carte disquette selon configuration | Séquenceur et transferts. |
| Logic | CD4013B — Texas Instruments dans le modèle | Deux bascules ; carte cassette/horloge selon configuration. |
| Logic | CD4020B — Texas Instruments dans le modèle | Compteur ; carte cassette/horloge selon configuration. |
| Logic | SN7438 — Texas Instruments dans le modèle, selon carte installée | Portes NAND à collecteur ouvert. |
| Logic | SN74LS00 — Texas Instruments dans le modèle, selon carte installée | Portes NAND. |
| Logic | SN74LS138 — Texas Instruments dans le modèle, selon carte installée | Décodeur. |
| Logic | SN74LS165 — Texas Instruments dans le modèle, selon carte installée | Registre à décalage. |
| Logic | SN74LS374 — Texas Instruments dans le modèle, selon carte installée | Registre. |
| Logic | SN74LS393 — Texas Instruments dans le modèle, selon carte installée | Compteurs. |
| Logic | SN74LS74A — Texas Instruments dans le modèle, selon carte installée | Bascules. |
| Logic | SN74LS93 — Texas Instruments dans le modèle, selon carte installée | Compteur. |
| Logic | SN74S163 — Texas Instruments dans le modèle, selon carte installée | Compteur synchrone. |

## Appartenance matérielle

Ne pas déplacer les composants des cartes Eurocard dans le CPU : les cartes assemblent des circuits distincts. La variante System 3 avec CPU Motorola 6809 possède sa propre board ; ce CPU ne constitue pas un module du 6502. Les fonctions de RamIo8154 appartiennent à un même INS8154.

## Relecture des appartenances et raccordements

- Les assemblages et callbacks de carte restent dans le dossier machine cité ci-dessous. Les portes logiques, contrôleurs et périphériques représentés comme composants de carte ne doivent pas être absorbés dans le CPU.

- VIA6522 et CRTC6845 : les broches de contrôle, le choix du modèle CRTC et les données de sauvegarde existantes sont classés dans leurs contrats publics. Les consommateurs importent ces contrats plutôt que des namespaces d’enums internes.

- Le montage est porté dans AcornSystem5Board, sans paramètre de sélection CPU. La fabrique sélectionne la board du modèle ; les horloges, fréquences et routes du montage existant sont conservées. Les niveaux de l’afficheur passent par le contrat IAcornMachine, sans cast vers un assemblage commun. Aucun build ni test exécuté.
- Le bus CPU et les partials Clock/PrivateClock du montage rapide appartiennent uniquement au System 5.

- Les cinq partials AcornSystemMachine et le SystemFastCpuBus partagés sont supprimés après réaffectation des consommateurs et des sources de tests. Le bus rapide restant est propre au System 5.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Acorn.System5.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/System5/Hardware/Video/Services/Acorn.System5.Video.cs`
- `src/RetroMediaLab.Emulation.Acorn/Common/Machines/AcornSystem/Dictionaries/ModelCatalog.cs`


## Corrections effectuées

- Les sorties du 8271 passent par le contrat matériel Intel8271DrivePins et les paramètres sélectionnés de son API. Les neuf classes partielles de constantes sont internes ; la fréquence de référence du séparateur externe reste dans le raccordement des lecteurs.

- La qualification des lectures du port A utilise Via6522.PortARegister, valeur sélectionnée de son API publique ; les constantes VIA sont internes.

- Le générateur 24 MHz et le contrôle WAIT/READY de la carte CPU 400,005 appartiennent à System5/Hardware/SystemClock et SystemCpuClock. Leurs compteurs et bascules restent raccordés par cette carte. Les deux contrats génériques de réception des périodes sont rangés dans AcornEmu/Interfaces ; ils ne possèdent aucun assemblage matériel. Déplacement effectué sans modification des temporisations et sans compilation ni exécution de tests.

- La carte vidéo 80 colonnes possède son assemblage et ses constantes dans System5/Hardware/Video. Aucun sélecteur commun 40/80 colonnes ne choisit ses puces. Les accès CRTC, mémoire et signaux existants sont conservés. Aucun build ni test exécuté.
- Le circuit de caractères VDU80 (carte 400,019) et ses sources de tests sont reclassés sous System5/Hardware/Vdu80 ; l’ancien assemblage SystemVideo partagé est supprimé.

- La carte disquette 400,004 raccordée au 4 MHz du System 5, ses lignes de lecteur et son adaptateur de média appartiennent à System5/Hardware/Floppy. Le contrôleur Intel8271 reste une puce externe empruntée par ce câblage. Les sources sont déplacées sans changer les signaux, les échéances ni les opérations de média ; la source de tests existante est classée avec le System 5, sans exécution.
