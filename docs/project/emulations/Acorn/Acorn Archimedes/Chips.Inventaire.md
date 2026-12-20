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

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| CpuArm26 (ARM2 ou ARM3 selon modèle Archimedes ; ARM2 pour A3000) | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| Vl86C110 — VLSI Technology MEMC ; révision choisie par le montage | Pas de worker mémoire isolé | La translation et l’arbitrage doivent répondre au bus ; les lots vidéo/audio peuvent être préparés séparément avec leurs échéances. |
| Vl86C410 — VLSI Technology IOC | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Vl86C310 — VLSI Technology VIDC | Intérêt potentiel pour le rendu par lots | Rendu sur snapshots de VRAM, palette et registres ; garder les effets de registres, interruptions et DMA aux rendez-vous machine. Gain à mesurer. |
| ArchimedesKeyboard — contrôleur de clavier ; référence physique non identifiée par ce nom logiciel | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Pcf8583 — Philips PCF8583 | Aucun intérêt isolé identifié | Compteurs, alarmes et registres : traiter les échéances dans l’ordonnanceur, sans worker par timer. |
| Wd1770Drive (Western Digital WD1772 sélectionné) | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |
| Mos6551 (Rockwell 65C51 sélectionné), selon port série | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Hd63463 — Hitachi HD63463, option ST506 | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Arm3.Board.cs`
## Raccordement ARM26 au dynarec

- Le frontend ARM26 utilise `IRegionFrontend`, `RegionBuilder` et `NativeRuntime`. Les quinze services typés conservent les accès au bus, les exceptions et les temporisations du cœur. Le budget du moteur compte les instructions ; les cycles matériels restent avancés par le CPU et son bus.
- La première traduction utilise les mots déjà présents dans le pipeline ; les observations permettent de capturer les séquences suivantes. Aucun accès au bus n’est ajouté pour lire le code à compiler.
- Les invalidations demandées par un helper sont appliquées après le retour de l’instruction native. Le prochain début d’instruction restitue la main avant d’exécuter davantage de code invalidé.
- Le frontend possède les ressources du runtime et les libère sur son thread propriétaire. Le stockage des registres reste celui de la puce. Aucun worker n’est créé par le CPU ; le raccordement multithreading de la machine reste à traiter.
- Portage source effectué, sans compilation, test ni mesure de performances. Son fonctionnement natif reste à valider sur instruction utilisateur.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

ARM2 ou ARM3 selon la board sélectionnée : frontend ARM26 commun ; UseDynarec et RunWhile restent exposés par l’API du CPU.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Arm3.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
