# Acorn A4000 — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Arm250 — ARM250 | Cœur ARM2as, MEMC1a, IOC et VIDC1a ; modules internes appartenant tous à l’ARM250. |
| Controller | ArchimedesKeyboard — contrôleur de clavier ; référence physique non identifiée par ce nom logiciel | Protocole clavier et souris ; pas un module du CPU. |
| Timer | Pcf8583 — Philips PCF8583 | RTC et RAM CMOS ; constantes et état de bus internes. La carte utilise les propriétés publiques NonvolatileRamStart et NonvolatileRamLength. |
| Controller | Upc82C711 — Chips and Technologies 82C711 | Contrôleur disquette compatible 765, série, parallèle, interface IDE et configuration. |
| Controller | Module série compatible 16450, intégré au 82C711 | Implémentation interne au SuperIO, distincte du NS16450 externe ; accès par Upc82C711. |

## Relecture des appartenances et raccordements

- `Arm250.cs` possède ses contrôleurs internes et raccorde leurs signaux : ces liaisons restent internes à l’ARM250.
- `Upc82C711.cs` possède son module disquette compatible 765 sous `82C711/Modules/Floppy/`. Les vrais contrôleurs NEC externes restent indépendants.
- La carte ne possède plus de NS16450 externe : le module série appartient au 82C711. Les registres parallèles et le décodage de l’interface IDE appartiennent également au SuperIO. La machine raccorde le périphérique ATA et ses médias ; le traitement ATA ne représente pas un module interne du SuperIO.

## Corrections effectuées

- Module série copié sous `82C711/Modules/Serial/` avec types internes et noms à points. Le NS16450 externe reste indépendant.
- Les registres Serial1 sont traités dans le 82C711. La carte utilise son API pour les interruptions, l’avancement, le reset et les états série. Les blocs de sauvegarde existants et l’ordre d’avancement sont conservés.
- Les registres de données et de contrôle parallèles sont déplacés dans le 82C711. La machine fournit seulement les entrées/sorties du connecteur par callbacks. La sauvegarde conserve les mêmes deux octets aux mêmes positions.
- Le moteur disquette est repris dans un module interne distinct, avec les mêmes commandes, canaux série, temporisations et états. Les cartes utilisent les ports publics du 82C711 pour ses signaux et statistiques, sans atteindre le module. Aucun changement de format de sauvegarde.
- Le transfert IDE 16 bits est décodé par `ReadWord/WriteWord` du 82C711 ; la machine fournit les callbacks du périphérique ATA. Les constantes, le décodeur de configuration et les instances de modules sont internes. Les échanges nécessaires utilisent les contrats publics.
- Aucun test ni build exécuté.

- MOS6551 : le choix du fabricant et de la variante utilise le contrat public Mos6551Variant du constructeur. Les registres de traitement et les constantes restent internes. Les enums NS16450 et PCF8583 inutilises ne sont plus importes par AcornEmu. Aucun test ni build execute.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A4000/A4000.Board.cs`
- `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Services/Arm250.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A4000/Board/Hardware/Arm250/Services/Arm250.Board.cs`
- `src/RetroMediaLab.Chips/IO/ChipsAndTechnologies/SuperIO/82C711/Services/Upc82C711.cs`


- La board A4000.Board.cs est rangée à la racine de sa machine. Elle instancie uniquement son ARM250 ; le paramètre de sélection ARM2/ARM3 est retiré. Les deux horloges ARM250 transmises par A4000Machine sont conservées et servent aussi de valeurs par défaut au constructeur. Le comportement d’étirement ARM2 est absent de ce montage. Aucun build ni test exécuté.
