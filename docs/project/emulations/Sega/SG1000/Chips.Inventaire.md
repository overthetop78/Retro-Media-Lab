# SG1000 — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

Le Z80 utilisé par ce montage conserve son frontend `Instruction`. Les tables de flags, la classification des opcodes et la traduction ALU native sont partagées sous `CPU/Zilog/Z80/Common/` avec le frontend `Bus`. Les états, transactions et continuations restent propres à chaque mode d’exécution. Le moteur natif est celui de `Chips/Common/Dynarec` ; aucun worker n’est créé par le CPU. Reprise des sources non compilée et non testée.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | ALU, registres, interruptions et contrôle du bus. |
| Video | Vdp en mode TMS (Texas Instruments TMS9918/TMS9928/TMS9929 selon variante) | Plans et sprites, adressage VRAM et synchronisations. |
| Audio | SegaPsg, profil Discrete (Texas Instruments SN76489, variante à préciser selon carte) | Tonalités et bruit ; puce séparée du VDP. |

## Appartenance matérielle

Conserver le PSG discret séparé du VDP. Le moteur commun Vdp ne doit pas faire passer une variante TMS pour une nouvelle puce Sega.

## Relecture des appartenances et raccordements

- Les assemblages et callbacks de carte restent dans le dossier machine cité ci-dessous. Les portes logiques, contrôleurs et périphériques représentés comme composants de carte ne doivent pas être absorbés dans le CPU.

## Corrections effectuées

- Le contexte Z80 est sauvegardé et restauré par le CPU, avec le format historique de la board. Les registres nécessaires au raccordement passent par son API ; son état brut et ses paires de registres sont internes. Le CPU détache lui-même ses liaisons IRQ et daisy lors de sa destruction effective.

- Les compteurs et signaux d’exécution 68000 utilisés par cette board passent par les propriétés publiques de contrôle du CPU. L’état interne et les tableaux de registres ne sont plus exposés. Les compteurs historiques des chemins 8 bits restent des données privées de la board, sans création d’un CPU pour les représenter.

- La board possède ses instances, mappings, ordonnancement et états sous `Machines/Sg1000/`, sans hériter de SegaBoard. Le PSG discret reste extérieur au VDP. Les paramètres d’exécution et formats existants sont conservés ; les chemins auxiliaires non utilisés restent à réduire.
- Le banc existant est raccordé au type propre de la board. Aucun test ni build exécuté.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| Vdp en mode TMS (Texas Instruments TMS9918/TMS9928/TMS9929 selon variante) | Intérêt potentiel pour le rendu par lots | Rendu sur snapshots de VRAM, palette et registres ; garder les effets de registres, interruptions et DMA aux rendez-vous machine. Gain à mesurer. |
| SegaPsg, profil Discrete (Texas Instruments SN76489, variante à préciser selon carte) | Aucun intérêt identifié comme worker seul | Peu de générateurs et mises à jour courtes ; l’intégrer à un lot audio avec d’autres traitements plutôt qu’un thread par PSG. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Sg1000/SG1000.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Sg1000/`


- Les schedulers MegaDriveFrameScheduler et MegaCdFrameScheduler copiés dans cette board, ainsi que leurs fabriques privées sans appelant, sont supprimés. La board conserve son propre EightBitFrameScheduler et sa sélection existante. Aucun changement de cycles, de code du scheduler 8 bits, de build ou de résultat FPS.

- Les méthodes privées d’assemblage Mega Drive, Mega-CD et Pico, sans appelant hors de cet ensemble de méthodes, sont retirées du partial Initialization. Le montage et le scheduler 8 bits conservent leurs routes et temporisations existantes. Aucune compilation ni exécution de test.

- Le partial de raccordement 32X, ses champs de mapping, son compositeur et les appels vers cet adaptateur sont supprimés de cette board 8 bits. Has32X vaut false. Les contextes ne contenaient aucun bloc adaptateur ; leurs longueurs et les données propres aux SC3000/SF7000 sont conservées. Les finally des ressources restantes sont maintenus. Les vraies boards 32X restent inchangées. Aucun build ni test exécuté.

- SaveState, LoadState et LegacyStateSize utilisent leurs chemins8bits existants. Les branches 68000/Mega-CD impossibles après la sélection de cette board sont retirées. La signature SEGAEMU 00000005, les octets de RAM 8 bits, vidéo, audio, Z80, cartouche et entrées ainsi que les contextes propres de la machine gardent leur disposition ; aucun nouveau format d’état n’est introduit. Aucun build ni test exécuté.

- Les options existantes sélectionnent trois assemblages autonomes : SG1000.Board.cs (Sg1000Machine), SG1000II.Board.cs (Sg1000IIMachine) et SG1000II.Ram.Expansion.Board.cs (Sg1000IIRamExpansionMachine), chacun avec ses propres partials dans Machines/Sg1000. BoardFactory choisit le type avant le chargement à partir du montage déjà enregistré. Chaque board accepte uniquement son propre identifiant matériel. Les options, mappings et octets de contexte de chaque montage sont conservés. Le banc SG1000 existant et ses binaires restent en place. Aucun build ni test exécuté.

- Les interfaces IMdCartridgeBus, IScdHost, IMegaSdBus et IYx5200MediaProvider et leurs implémentations copiées sont retirées de cette board. Aucun champ ni création de 68000, Mega-CD, SVP, MegaSD ou YX5200 ne subsiste dans ce montage 8 bits. Les partials Main.Memory, Z80.Bank.Window, Media et Yx5200 sans route active sont supprimés. Les six ports ISmsCartridgeBus, les fenêtres mémoire Z80 et les signaux IRQ Z80 sont conservés. Les sorties IRQ68000 ne sont pas câblées ; les opérations CD et DMA68000 sont explicitement non prises en charge. La lecture des ROM cartouches et des BIOS 8 bits reste dans la board ; aucun matériel CD n’est créé pour sonder un fichier. Le compteur de cycles garde ses accès et valeurs ; les buffers68000 absents et leur effacement sont retirés. Les finally ferment les ressources effectivement possédées par la machine. Lecture et édition des sources uniquement : aucune compilation, aucun test ni mesure exécuté.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

Z80 Instruction : la board transmet le choix natif à CpuConfigurationFunctions.CreateZ80, qui renseigne UseDynarec.

### Boards

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Sg1000/SG1000.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Sg1000/SG1000II.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Sg1000/SG1000II.Ram.Expansion.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
