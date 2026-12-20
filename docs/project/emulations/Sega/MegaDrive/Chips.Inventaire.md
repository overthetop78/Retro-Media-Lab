# MegaDrive — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

Le Z80 utilisé par ce montage conserve son frontend `Instruction`. Les tables de flags, la classification des opcodes et la traduction ALU native sont partagées sous `CPU/Zilog/Z80/Common/` avec le frontend `Bus`. Les états, transactions et continuations restent propres à chaque mode d’exécution. Le moteur natif est celui de `Chips/Common/Dynarec` ; aucun worker n’est créé par le CPU. Reprise des sources non compilée et non testée.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu68000 — Motorola 68000 ; seconde source/révision selon carte | ALU, registres et interruptions. |
| CPU | CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | ALU, registres, interruptions et contrôle du bus. |
| Video | Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Plans vidéo, sprites, palette, registres, interruptions et DMA selon génération. |
| Audio | PSG — module interne du VDP Sega | Tonalités et bruit ; module audio interne, pas un SN76489 externe. |
| Audio | YM2612 / YM3438 — Yamaha, modèle sélectionné dans SoundUnit | Synthèse FM et DAC ; niveau d’intégration dépendant de la révision. |
| DSP | SVP — Sega Virtua Processor, cartouche Virtua Racing | Cœur Samsung SSP1601 interne ; registres de communication et interface mémoire du SVP. |
| Memory | EepromI2c / Eeprom93c / EepromSpi / FlashCfi, selon cartouche | Mémoire de sauvegarde et protocole série ; références physiques non établies par ces types génériques. |

## Corrections à effectuer

Séparer les extensions encore sélectionnées par les options et réduire les chemins auxiliaires non utilisés de l’ancien assemblage général.

Les mappings de cartouche restent dans SegaEmu. Ne pas attribuer une intégration au YM3438 sur la seule sélection d’un algorithme audio.

## Relecture des appartenances et raccordements

- Le cœur SSP1601 appartient au SVP. Le SVP possède ses registres internes ; les mappings de cartouche restent dans SegaEmu.
- `Svp.ReleaseExecutionResources()` libère le runtime du SSP1601 inactif sur son propriétaire, sans réinitialiser les registres ni exposer le module interne. Cette API ne crée aucun worker ; le raccordement reste à la charge de la machine. Aucune compilation ni exécution de validation effectuée.
- Le PSG intégré est possédé par le VDP ; SoundUnit passe par son API publique. Le PSG discret des anciennes machines reste un circuit distinct.

## Corrections effectuées

- Le contexte Z80 est sauvegardé et restauré par le CPU, avec le format historique de la board. Les registres nécessaires au raccordement passent par son API ; son état brut et ses paires de registres sont internes. Le CPU détache lui-même ses liaisons IRQ et daisy lors de sa destruction effective.

- Les compteurs et signaux d’exécution 68000 utilisés par cette board passent par les propriétés publiques de contrôle du CPU. L’état interne et les tableaux de registres ne sont plus exposés. Les compteurs historiques des chemins 8 bits restent des données privées de la board, sans création d’un CPU pour les représenter.

- La board `MegaDrive.Board.cs` et ses partials possèdent les instances, mappings, ordonnancement et états sous `Machines/MegaDrive/`, sans héritage SegaBoard. Les algorithmes et formats existants sont conservés. Le banc existant utilise son type propre.

- Le SVP et ses registres sont placés sous Controllers/Sega/SVP ; son SSP1601 est interne sous Modules/Samsung/SSP1601. Les accès machine passent par Svp. Les sauvegardes utilisent son API sans changement de disposition des octets.


- Moteur PSG intégré placé sous Video/Sega/VDP/Modules/PSG, avec types internes distincts du PSG discret. Le VDP possède son instance et expose les opérations audio et de contexte par son API publique. Les blocs de sauvegarde existants sont conservés.
- Aucun test ni build exécuté.

- Le traducteur SSP1601 interne au SVP utilise `RegionBuilder` et `NativeRuntime`, avec RAM interne mappée et services matériels typés. Les branches et les cycles sont portés depuis les opérations existantes ; une instruction peut consommer son dernier cycle au-delà du budget demandé, comme dans l’interpréteur. Les écritures du programme pendant un helper provoquent une sortie en fin d’instruction puis le retrait des régions concernées. L’activation reste fournie par `Svp.UseDynarec`. Aucun build, test ou gain de performance validé.
- La machine peut demander la sortie de SVP par `RequestExecutionStop()`. Le module SSP1601 termine son instruction en cours, en mode interpreteur comme en mode natif ; la puce ne cree ni ne choisit de thread. Aucun build ni test execute.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu68000 — Motorola 68000 ; seconde source/révision selon carte | Intérêt potentiel, selon les échanges | CPU distinct des autres unités ; regrouper le travail entre rendez-vous de bus, de mémoire et d’interruption. La présence d’un second CPU ne démontre pas à elle seule un gain. |
| CpuZ80 — Zilog Z80 ; seconde source/révision physique selon carte | Intérêt potentiel, selon les échanges | CPU distinct des autres unités ; regrouper le travail entre rendez-vous de bus, de mémoire et d’interruption. La présence d’un second CPU ne démontre pas à elle seule un gain. |
| Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Intérêt potentiel pour le rendu par lots | Rendu sur snapshots de VRAM, palette et registres ; garder les effets de registres, interruptions et DMA aux rendez-vous machine. Gain à mesurer. |
| PSG — module interne du VDP Sega | Aucun intérêt identifié comme worker seul | Peu de générateurs et mises à jour courtes ; l’intégrer à un lot audio avec d’autres traitements plutôt qu’un thread par PSG. |
| YM2612 / YM3438 — Yamaha, modèle sélectionné dans SoundUnit | Intérêt potentiel en lot audio | Synthèse ou décodage regroupé en blocs d’échantillons ; éviter un rendez-vous par échantillon ou par registre. Gain isolé non mesuré. |
| SVP — Sega Virtua Processor, cartouche Virtua Racing | Intérêt potentiel fort sur programme actif | Calcul programmable par blocs ; synchroniser les commandes, la mémoire et le résultat. Un DSP intégré reste commandé par l’API de sa puce propriétaire. |
| EepromI2c / Eeprom93c / EepromSpi / FlashCfi, selon cartouche | Aucun intérêt isolé identifié | Stockage et petits protocoles de registres ; un thread par mémoire ajouterait des échanges sans calcul indépendant. |

## Sources du montage

- `Cpu68000<TBus>` utilise désormais `RegionBuilder` et `NativeRuntime` dans les sources, avec ses services matériels typés et ses fenêtres mémoire propriétaires. Les changements de fenêtres sont adoptés entre les corps d’instructions ; les fautes d’adresse sont rendues au traitement existant du CPU. Les fichiers de compilation et d’exécution suivent les noms `M68000.Compilation.*` et `M68000.Dynarec.*`.
- Les compteurs d’entrée sont incrémentés par le code natif. Le temps d’exécution du frontend comprend le natif, les services et le dispatch du runtime ; il ne représente pas uniquement le temps passé dans les instructions hôtes. Le raccordement de la machine reste à reprendre. Aucune compilation, aucun test ni gain de performance validé.


- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaDrive/MegaDrive.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Services/Svp.cs`

## État source du raccordement dynarec et des propriétaires

### Unités programmables

68000 et Z80 : leurs frontends restent distincts et utilisent le même moteur natif commun. Le SSP1601 est atteint par SVP quand la cartouche SVP est présente.

### Boards

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaDrive/MegaDrive.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
