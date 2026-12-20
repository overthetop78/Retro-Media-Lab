# Acorn A3020 — inventaire des puces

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

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Arm250 — ARM250 | Intérêt potentiel CPU / rendu | Le CPU reste dans l’ARM250 ; un rendu différé exige des snapshots fournis par son API. Ne pas exposer ni séparer ses modules comme des puces externes. |
| ArchimedesKeyboard — contrôleur de clavier ; référence physique non identifiée par ce nom logiciel | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Pcf8583 — Philips PCF8583 | Aucun intérêt isolé identifié | Compteurs, alarmes et registres : traiter les échéances dans l’ordonnanceur, sans worker par timer. |
| Upc82C711 — Chips and Technologies 82C711 | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |
| Module série compatible 16450, intégré au 82C711 | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3020/A3020.Board.cs`
- `src/RetroMediaLab.Chips/CPU/ARM/ARM250/Services/Arm250.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3020/Board/Hardware/Arm250/Services/Arm250.Board.cs`
- `src/RetroMediaLab.Chips/IO/ChipsAndTechnologies/SuperIO/82C711/Services/Upc82C711.cs`


- La board A3020.Board.cs est rangée à la racine de sa machine. Elle instancie uniquement son ARM250 ; le paramètre de sélection ARM2/ARM3 est retiré. Les deux horloges ARM250 transmises par A3020Machine sont conservées et servent aussi de valeurs par défaut au constructeur. Le comportement d’étirement ARM2 est absent de ce montage. Aucun build ni test exécuté.
## Raccordement ARM26 au dynarec

- Le frontend ARM26 utilise `IRegionFrontend`, `RegionBuilder` et `NativeRuntime`. Les quinze services typés conservent les accès au bus, les exceptions et les temporisations du cœur. Le budget du moteur compte les instructions ; les cycles matériels restent avancés par le CPU et son bus.
- La première traduction utilise les mots déjà présents dans le pipeline ; les observations permettent de capturer les séquences suivantes. Aucun accès au bus n’est ajouté pour lire le code à compiler.
- Les invalidations demandées par un helper sont appliquées après le retour de l’instruction native. Le prochain début d’instruction restitue la main avant d’exécuter davantage de code invalidé.
- Le frontend possède les ressources du runtime et les libère sur son thread propriétaire. Le stockage des registres reste celui de la puce. Aucun worker n’est créé par le CPU ; le raccordement multithreading de la machine reste à traiter.
- Portage source effectué, sans compilation, test ni mesure de performances. Son fonctionnement natif reste à valider sur instruction utilisateur.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

ARM250 : le frontend ARM26 est atteint par l’API CPU de l’ARM250. IOC, MEMC et VIDC intégrés restent internes à cette puce et ne sont pas des cibles dynarec.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3020/A3020.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
