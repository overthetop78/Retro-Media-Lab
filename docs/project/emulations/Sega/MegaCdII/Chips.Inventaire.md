# MegaCdII — inventaire des puces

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
| CPU | Cpu68000 — Motorola 68000 du sous-système CD | ALU, registres et interruptions ; CPU distinct de celui de la console. |
| Controller | Mce — Fujitsu MCE1 / MCE2 / MCE3 selon MceRevision | Arbitrage mémoire, registres de communication, transfert et fonctions graphiques intégrées. |
| Controller | Lc8951 — Sanyo LC8951 ; profil de contrôleur sélectionné | Contrôle des secteurs et transferts CD. |
| Audio | Rf5c164 — Ricoh RF5C164 | Canaux PCM et accès RAM audio. |

## Corrections à effectuer

Réduire les chemins auxiliaires non utilisés repris de l’ancien assemblage général et distinguer les combinaisons matérielles supplémentaires encore sélectionnées par les options.

Les mappings de cartouche restent dans SegaEmu. Ne pas attribuer une intégration au YM3438 sur la seule sélection d’un algorithme audio.

## Relecture des appartenances et raccordements

- Le cœur SSP1601 appartient au SVP. Le SVP possède ses registres internes ; les mappings de cartouche restent dans SegaEmu.
- Le PSG intégré est possédé par le VDP ; SoundUnit passe par son API publique. Le PSG discret des anciennes machines reste un circuit distinct.

## Corrections effectuées

- Le contexte Z80 est sauvegardé et restauré par le CPU, avec le format historique de la board. Les registres nécessaires au raccordement passent par son API ; son état brut et ses paires de registres sont internes. Le CPU détache lui-même ses liaisons IRQ et daisy lors de sa destruction effective.

- Les compteurs et signaux d’exécution 68000 utilisés par cette board passent par les propriétés publiques de contrôle du CPU. L’état interne et les tableaux de registres ne sont plus exposés. Les compteurs historiques des chemins 8 bits restent des données privées de la board, sans création d’un CPU pour les représenter.

- La board `MegaCdII.Board.cs` et ses partials possèdent les instances, mappings, ordonnancement et états de cette variante sous `Machines/MegaCd/`, sans héritage SegaBoard. Les constructeurs de variantes sont distincts et la fabrique les sélectionne par type.

- Le SVP et ses registres sont placés sous Controllers/Sega/SVP ; son SSP1601 est interne sous Modules/Samsung/SSP1601. Les accès machine passent par Svp. Les sauvegardes utilisent son API sans changement de disposition des octets.


- Moteur PSG intégré placé sous Video/Sega/VDP/Modules/PSG, avec types internes distincts du PSG discret. Le VDP possède son instance et expose les opérations audio et de contexte par son API publique. Les blocs de sauvegarde existants sont conservés.
- Aucun test ni build exécuté.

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
| Cpu68000 — Motorola 68000 du sous-système CD | Intérêt potentiel, selon les échanges | CPU distinct des autres unités ; regrouper le travail entre rendez-vous de bus, de mémoire et d’interruption. La présence d’un second CPU ne démontre pas à elle seule un gain. |
| Mce — Fujitsu MCE1 / MCE2 / MCE3 selon MceRevision | Intérêt potentiel pour les lots graphiques | Calcul graphique et transferts volumineux ; résultats et propriété de Word RAM à coordonner avec les 68000. Les registres seuls restent courts. |
| Lc8951 — Sanyo LC8951 ; profil de contrôleur sélectionné | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |
| Rf5c164 — Ricoh RF5C164 | Intérêt potentiel en lot audio | Synthèse ou décodage regroupé en blocs d’échantillons ; éviter un rendez-vous par échantillon ou par registre. Gain isolé non mesuré. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/MegaCdII.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.cs`

## Raccordement du propriétaire du CPU secondaire

Les trois boards Mega-CD utilisent `Scd.RunSubCpu()` pour le chemin interprété ou natif configuré. L’option `segaemu_megacd_sub_cpu_thread` sélectionne un propriétaire secondaire distinct ; elle est désactivée par défaut et requiert un redémarrage. Elle est indépendante du choix interpréteur/dynarec et du réglage des deux SH-2 de l’extension 32X.

`Hardware/Scd.Cpu.Worker.cs` raccorde le worker de `Common/Multithreading`. Les commandes reset, halt, libération de halt/wait, initialisation, IRQ et accès aux registres du CPU secondaire passent par son propriétaire. Les demandes de reprise du CPU principal et les accès à ses registres repassent par le propriétaire principal. Pendant une attente, chaque propriétaire traite les demandes réciproques imbriquées ; les exceptions sont rendues à l’appelant.

Le worker libère ses ressources natives dans son traitement de fermeture. La fermeture attend sa terminaison avant de détruire les événements de coordination. Sauvegarde, restauration et reset ferment le worker avant de réutiliser l’état sur le propriétaire principal ; il est recréé au prochain passage si l’option reste active.

Cette étape fournit un propriétaire distinct et conserve les rendez-vous de l’ordonnanceur existant. Le CPU principal attend encore la tranche secondaire : elle ne fournit donc pas encore un chevauchement de leurs calculs. Le parallélisme effectif entre tranches indépendantes reste à réaliser après la coordination des accès partagés. Aucun gain de performances n’est établi. Les sources ne sont pas compilées ni exécutées.

La vérification de la fenêtre de rafraîchissement dans `Buses/MegaCdCpuBus.cs` passe également par `Scd.IsMainRefreshWindowElapsed()` : les deux compteurs du CPU principal sont lus ensemble sur son propriétaire lorsque le worker secondaire est actif. Le bus conserve son calcul direct lorsque le contrôleur n’est pas fourni.
L’instance du CPU secondaire n’est plus exposée par `Scd.Cpu`. `ConfigureSubCpuExecution()` applique les choix interpréteur/dynarec et propriétaire après fermeture du worker précédent. Les anciens consommateurs Scd présents dans les boards Mega Drive, Mega Drive II, 32X et Pico utilisent aussi ces points d’entrée au lieu d’accéder directement aux registres ou aux méthodes du CPU.

## Sortie coopérative du CPU secondaire

Le worker secondaire appelle désormais `Cpu68000.RequestExecutionExit()` au lieu d’une demande vide. La demande appartient à chaque instance ; elle est publiée sans prendre le verrou d’exécution du CPU. La boucle observe cette demande avant son entrée puis après une instruction complète, avec la même frontière pour l’interpréteur et la traduction native. Elle ne modifie pas les cycles restants pour simuler leur consommation et ne coupe pas un helper au milieu de ses effets. Les appels imbriqués conservent la demande jusqu’au retour extérieur. Le reset la remet à zéro ; elle ne fait pas partie du contexte matériel sauvegardé.

Les fichiers concernés sont `Execution/Services/Dynarec/M68000.Dynarec.Lifecycle.cs`, `Execution/Services/Cpu68000.cs` et `MegaCd/Hardware/Scd.Cpu.Worker.cs`. Le raccordement est écrit dans les sources ; aucune exécution ou mesure ne permet encore de valider la pause et la fermeture. Le transfert secondaire reste séquentiel avec le travail hôte, comme décrit précédemment.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

68000 et Z80 : leurs frontends restent distincts et utilisent le même moteur natif commun. Le sous-CPU 68000 possède son propre contexte et son propre frontend. Le SSP1601 est atteint par SVP quand la cartouche SVP est présente.

### Boards

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/MegaCdII.Board.cs`

### Propriétaires et workers

La configuration `UseMegaCdSubCpuThread` choisit le propriétaire du sous-CPU 68000. Le montage Mega-CD fournit les budgets et traite les requêtes entre propriétaires ; le choix du frontend natif est distinct du choix de worker.

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Cpu.Worker.cs`

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
