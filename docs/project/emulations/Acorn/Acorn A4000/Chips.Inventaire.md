# Acorn A4000 — inventaire des puces

Montage AcornEmu. Les variantes et extensions sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Arm250 — ARM250 | Cœur ARM2as, MEMC1a, IOC et VIDC1a ; modules internes appartenant tous à l’ARM250. |
| Controller | ArchimedesKeyboard — contrôleur de clavier ; référence physique non identifiée par ce nom logiciel | Protocole clavier et souris ; pas un module du CPU. |
| Timer | Pcf8583 — Philips PCF8583 | RTC et RAM CMOS. |
| Controller | Upc82C711 — Chips and Technologies 82C711 | Contrôleur disquette compatible 765, série, parallèle, interface IDE et configuration. |
| Controller | Ns16450 (fonction UART du 82C711 dans ce montage) | UART actuellement instancié par la carte ; à intégrer sous le propriétaire 82C711. |
| Controller | AtaPio (fonction d’interface IDE du 82C711 ; modèle logiciel, pas référence de silicium) | Accès IDE actuellement raccordés par la carte, selon modèle. |

## Corrections à effectuer

`src/RetroMediaLab.Chips/CPU/ARM/ARM250/` contient déjà les modules CPU/MEMC/IOC/VIDC. Conserver les appels de la carte par Arm250. Dans `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A4000/Board/Hardware/Arm250/`, le UART et les fonctions d’interface IDE/parallèle sont pilotés autour de Upc82C711 : réintégrer la responsabilité interne de ces fonctions dans `src/RetroMediaLab.Chips/IO/ChipsAndTechnologies/SuperIO/82C711/`, et passer par le 82C711. Le composant compatible µPD72065B instancié dans Upc82C711 représente son module disquette ; lui donner un emplacement et une identité de module, sans déplacer les vrais contrôleurs NEC externes utilisés ailleurs.

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A4000/Board/Services/A4000.Board.cs`
- `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Services/Arm250.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A4000/Board/Hardware/Arm250/Services/Arm250.Board.cs`
- `src/RetroMediaLab.Chips/IO/ChipsAndTechnologies/SuperIO/82C711/Services/Upc82C711.cs`

