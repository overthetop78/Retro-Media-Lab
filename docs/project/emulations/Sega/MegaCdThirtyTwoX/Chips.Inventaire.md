# MegaCdThirtyTwoX — inventaire des puces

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
| CPU | Deux Sh7095 — Hitachi SH-2 | Cœur SH-2 et périphériques internes de chaque processeur. |
| Video | Vdp32X — bloc vidéo 32X ; référence de l’ASIC non établie ici | Framebuffer, palette et arbitrage vidéo. |
| Audio | Sega3155818 — bloc PWM intégré au MARS I/F Sega 315-5818 / 315-5818A | FIFOs et génération PWM. |

## Corrections à effectuer

Réduire les chemins auxiliaires non utilisés repris de l’ancien assemblage général et distinguer les combinaisons matérielles supplémentaires encore sélectionnées par les options.

Les mappings de cartouche restent dans SegaEmu. Ne pas attribuer une intégration au YM3438 sur la seule sélection d’un algorithme audio.

## Relecture des appartenances et raccordements

- Le cœur SSP1601 appartient au SVP. Le SVP possède ses registres internes ; les mappings de cartouche restent dans SegaEmu.
- Le PSG intégré est possédé par le VDP ; SoundUnit passe par son API publique. Le PSG discret des anciennes machines reste un circuit distinct.

## Corrections effectuées

- Le contexte Z80 est sauvegardé et restauré par le CPU, avec le format historique de la board. Les registres nécessaires au raccordement passent par son API ; son état brut et ses paires de registres sont internes. Le CPU détache lui-même ses liaisons IRQ et daisy lors de sa destruction effective.

- Les compteurs et signaux d’exécution 68000 utilisés par cette board passent par les propriétés publiques de contrôle du CPU. L’état interne et les tableaux de registres ne sont plus exposés. Les compteurs historiques des chemins 8 bits restent des données privées de la board, sans création d’un CPU pour les représenter.

- La board `MegaCdThirtyTwoX.Board.cs` et ses partials possèdent les instances, mappings, ordonnancement et états de cette variante sous `Machines/MegaCd/`, sans héritage SegaBoard. Les constructeurs de variantes sont distincts et la fabrique les sélectionne par type.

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
| Deux Sh7095 — Hitachi SH-2 | Intérêt potentiel fort | Charge programmable distincte ; prévoir un propriétaire dédié et coordonner RAM partagée, interruptions, DMA et échéances avant exécution simultanée. |
| Vdp32X — bloc vidéo 32X ; référence de l’ASIC non établie ici | Intérêt potentiel pour le rendu par lots | Rendu sur snapshots de VRAM, palette et registres ; garder les effets de registres, interruptions et DMA aux rendez-vous machine. Gain à mesurer. |
| Sega3155818 — bloc PWM intégré au MARS I/F Sega 315-5818 / 315-5818A | Intérêt potentiel en lot audio | Synthèse ou décodage regroupé en blocs d’échantillons ; éviter un rendez-vous par échantillon ou par registre. Gain isolé non mesuré. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/MegaCdThirtyTwoX.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.cs`
## Raccordement du SH-2 générique au dynarec

- `Sh2<TBus>` utilise `RegionBuilder` et `NativeRuntime`. Les registres et l’accumulateur restent ceux du cœur ; le bus continue de gérer ses cycles et échéances. Les douze services matériels typés et les cinq services internes de mémoire sont raccordés par un pont SH-2 non générique, nécessaire pour les points d’entrée natifs C#. Les accès aux registres conservent leur chemin lent ; une vue interne manquante produit une erreur explicite.
- Les vues de lecture directe et les métadonnées du cache conservent leurs contrôles, leur ordre des octets et leurs pins. Un changement de pointeur de page est demandé pendant l’instruction et appliqué après son retour ; la lecture de bus existante termine cette instruction avant le nouveau mapping.
- La capacité `CompiledBlockCacheCapacity` reste appliquée par le frontend. Les anciennes adresses sont retirées avec l’API générique d’invalidation. Les paramètres et la politique SH-2 restent dans la puce.
- Les ressources du runtime sont libérées sur le propriétaire. L’état scalaire reste emprunté pendant le batch épinglé par le CPU. Le frontend ne crée aucun worker ; la répartition des processeurs par la machine reste à raccorder.
- Les fichiers du chemin générique portent les noms `Sh2.Generic.Compilation.*` et `Sh2.Generic.Dynarec.*`.
- Portage source effectué sans compilation, test ni mesure de performances ; fonctionnement natif à valider sur instruction utilisateur.

## Signaux des instances SH7095

Mega32X.Cpu.Signals.cs route les données série, DREQ et interruptions vers le propriétaire de chaque instance. Les appels provenant d'un autre thread sont conservés dans sa file et appliqués avant sa tranche ; le reset vide ces files. Le scheduler actuel peut encore exécuter récursivement l'autre CPU depuis SynchronizeOther : cette synchronisation et les accès mémoire directs restent à adapter avant le lancement des deux CPU sur des workers distincts. Modifications source non compilées et non testées.

Le changement de vue cartouche route aussi ClearCodeCache vers chaque propriétaire. La restauration d'un contexte valide vide les signaux de l'ancien état avant de charger le nouvel état. Une commande de mapping partagée doit encore être coordonnée avec l'arrêt des exécutions avant l'utilisation simultanée de workers.

## Propriétaires CPU distincts : étape intermédiaire

Mega32X.Cpu.Workers.cs fournit un ExecutionWorker par instance SH7095, sélectionnable par le paramètre machine useCpuOwnerWorkers. Le scheduler conserve actuellement ses rendez-vous imbriqués : le CPU appelant attend la progression du CPU destinataire. Les deux états ont des propriétaires distincts, mais cette étape ne fait pas tourner simultanément leurs calculs et ne démontre aucun gain de performances. Le choix utilisateur des boards reste à raccorder après le travail sur cet ordonnancement.

Les ressources natives sont libérées sur chaque propriétaire. La machine ferme et rejoint les workers avant changement de vue cartouche, reset, capture, restauration ou destruction. Le mode mono conserve ses appels directs. Cette adaptation source reste non compilée et non testée ; le parallélisme effectif et la coordination temporelle restent à réaliser.

Le rendez-vous avec un propriétaire CPU est omis lorsque ce CPU inactif a déjà atteint la cible et que sa file de signaux est vide. Une file non vide impose toujours un passage sur le propriétaire pour appliquer les entrées. Aucun gain chiffré n'est attribué à cette condition source.

La fermeture tente de rejoindre les deux propriétaires CPU même si la première libération échoue. Si les deux fermetures échouent, leurs exceptions sont conservées ensemble au lieu de masquer la première.

## Exécution des deux propriétaires sur un intervalle commun

L'option segaemu_32x_cpu_threads est transmise par la configuration aux boards 32X et Mega-CD/32X. Elle réutilise le libellé traduit dans tous les catalogues Sega et reste indépendante du choix interpréteur/dynarec. Les deux workers reçoivent le même intervalle ; la machine attend leurs résultats avant de poursuivre ses événements vidéo et audio.

Mega32X.Cpu.Arbitration.cs publie la progression des CPU et ordonne les transactions partagées. Les registres, FIFO, accès SDRAM et DMA passent par cet arbitrage ; les vues immuables des ROM restent directes. Les accès natifs directs à la SDRAM sont exclus de ce mode pour éviter de contourner la coordination. Les marqueurs de code sont protégés et les échéances PWM sont calculées sur la progression commune.

Les signaux étrangers sont triés par échéance et ordre de soumission. Les instructions pouvant dépasser la fin d'un intervalle, leurs signaux sont rattachés au plus tard à cette fin d'intervalle : c'est une quantification du scheduler, pas une temporisation matérielle mesurée. Les signaux dus sont consommés sur leur propriétaire avant la poursuite de la machine. Les transactions au même instant sont départagées par l'ordre des indices CPU du scheduler ; ce choix ne prétend pas reproduire une priorité électrique du bus.

Cette section remplace l'état intermédiaire précédent où les CPU se rendaient la main. Le raccordement est écrit dans les sources, mais reste non compilé, non testé et non mesuré. Aucune fidélité temporelle ou amélioration de performances n'est démontrée pour cette nouvelle exécution parallèle.

## Raccordement du propriétaire du CPU secondaire

Les trois boards Mega-CD utilisent `Scd.RunSubCpu()` pour le chemin interprété ou natif configuré. L’option `segaemu_megacd_sub_cpu_thread` sélectionne un propriétaire secondaire distinct ; elle est désactivée par défaut et requiert un redémarrage. Elle est indépendante du choix interpréteur/dynarec et du réglage des deux SH-2 de l’extension 32X.

`Hardware/Scd.Cpu.Worker.cs` raccorde le worker de `Common/Multithreading`. Les commandes reset, halt, libération de halt/wait, initialisation, IRQ et accès aux registres du CPU secondaire passent par son propriétaire. Les demandes de reprise du CPU principal et les accès à ses registres repassent par le propriétaire principal. Pendant une attente, chaque propriétaire traite les demandes réciproques imbriquées ; les exceptions sont rendues à l’appelant.

Le worker libère ses ressources natives dans son traitement de fermeture. La fermeture attend sa terminaison avant de détruire les événements de coordination. Sauvegarde, restauration et reset ferment le worker avant de réutiliser l’état sur le propriétaire principal ; il est recréé au prochain passage si l’option reste active.

Cette étape fournit un propriétaire distinct et conserve les rendez-vous de l’ordonnanceur existant. Le CPU principal attend encore la tranche secondaire : elle ne fournit donc pas encore un chevauchement de leurs calculs. Le parallélisme effectif entre tranches indépendantes reste à réaliser après la coordination des accès partagés. Aucun gain de performances n’est établi. Les sources ne sont pas compilées ni exécutées.

La vérification de la fenêtre de rafraîchissement dans `Buses/MegaCdCpuBus.cs` passe également par `Scd.IsMainRefreshWindowElapsed()` : les deux compteurs du CPU principal sont lus ensemble sur son propriétaire lorsque le worker secondaire est actif. Le bus conserve son calcul direct lorsque le contrôleur n’est pas fourni.
L’instance du CPU secondaire n’est plus exposée par `Scd.Cpu`. `ConfigureSubCpuExecution()` applique les choix interpréteur/dynarec et propriétaire après fermeture du worker précédent. Les anciens consommateurs Scd présents dans les boards Mega Drive, Mega Drive II, 32X et Pico utilisent aussi ces points d’entrée au lieu d’accéder directement aux registres ou aux méthodes du CPU.
## Cœur SH-2 partagé et API de la puce

Le moteur interne auparavant placé dans `CPU/Hitachi/SH7095/Modules/SH2/` est déplacé dans `CPU/Hitachi/SH2/Common/` : interpréteur, décodage, table d’opcodes, traduction native, contexte et vues mémoire. Le type `Sh2<TBus>` reste interne. La puce complète `Sh7095` possède son instance de ce moteur et reste le point d’entrée public utilisé par la machine ; aucun accès machine à un sous-module SH-2 n’est ajouté.

La géométrie du profil de cache natif optionnel est exprimée par son contrat `Sh2NativeReadCache` : 4 voies, 64 ensembles, lignes de 16 octets, soit les mêmes 4096 octets qu’auparavant. Le moteur ne lit plus les constantes privées de SH7095. Ce profil précis reste optionnel et validé par ses vues ; il n’est pas présenté comme la géométrie de toutes les variantes SH-2. Les modes et algorithmes existants sont conservés. Les consommateurs internes et les références des tests sont actualisés ; aucune compilation ni exécution effectuée.

La vue native contenant les registres IO et la politique de cache de SH7095 n’est plus exposée publiquement : `GetNativeReadMap()` est privé et la puce ne déclare plus `ISh2NativeMappedBus`. Son `CpuBus` interne conserve ce contrat pour raccorder le moteur partagé. Les vues retournées et leur utilisation interne sont identiques ; les consommateurs extérieurs utilisent les opérations publiques de la puce et les contrats de leur propre bus.


`Sh7095.RequestExecutionExit()` publie désormais une demande indépendante du rendement matériel `YieldExecution()`. Le propriétaire la consomme à une frontière d’instruction complète, dans les chemins interprété et natif. Elle ne force pas de retour au milieu d’un helper natif et ne charge pas les cycles restants comme si la tranche avait été exécutée. Le rendement matériel conserve son ancien comportement de consommation du reliquat.

La demande d’arrêt reste publiée pendant les appels d’exécution imbriqués jusqu’au retour extérieur. Une demande présente avant l’entrée empêche cette entrée. La boucle de la puce ne relance pas le cœur après une sortie coopérative. La lecture normale réutilise le contrôle de fin d’instruction ; les opérations atomiques de modification concernent les demandes et leur consommation, sans verrou de durée de vie dans le chemin normal. Aucun appel de signalement au moteur Dynarec commun n’est ajouté. Ce raccordement est écrit mais non exécuté ; les workers utilisent cette demande et interrompent les nouvelles tranches lorsque leur jeton est annulé.


Les workers CPU 32X utilisent maintenant `Sh7095.RequestExecutionExit()` comme demande de sortie de `ManagedExecution`. Leur jeton d’annulation est transmis à `RunProcessorCore()` ; après le retour de la puce, la boucle ne redemande pas de nouvelle tranche si l’annulation est présente. Le résultat du travail indique cette interruption. Le compteur CPU n’est pas placé artificiellement à la cible ; les horloges réellement effectuées restent dans la puce. Le `finally` existant publie toujours la fin du participant parallèle et la fermeture conserve la libération native sur son propriétaire. Les appels mono utilisent le jeton par défaut et le même ordonnanceur.

L’exécution et la pause/fermeture de ce raccordement ne sont pas encore validées. La demande termine une instruction complète ou une opération déjà regroupée ; elle ne suspend pas un helper au milieu de ses effets.


La fermeture demande l’arrêt des deux workers SH7095 avant de rejoindre le premier. Chaque demande et chaque libération est tentée même si une autre échoue ; les exceptions sont conservées ensemble. Chaque worker conserve la libération de ses ressources natives sur son propriétaire avant sa terminaison. Cet ordre de fermeture est écrit dans `Mega32X.Cpu.Workers.cs` ; son comportement en exécution reste à valider.


## Sortie coopérative du CPU secondaire

Le worker secondaire appelle désormais `Cpu68000.RequestExecutionExit()` au lieu d’une demande vide. La demande appartient à chaque instance ; elle est publiée sans prendre le verrou d’exécution du CPU. La boucle observe cette demande avant son entrée puis après une instruction complète, avec la même frontière pour l’interpréteur et la traduction native. Elle ne modifie pas les cycles restants pour simuler leur consommation et ne coupe pas un helper au milieu de ses effets. Les appels imbriqués conservent la demande jusqu’au retour extérieur. Le reset la remet à zéro ; elle ne fait pas partie du contexte matériel sauvegardé.

Les fichiers concernés sont `Execution/Services/Dynarec/M68000.Dynarec.Lifecycle.cs`, `Execution/Services/Cpu68000.cs` et `MegaCd/Hardware/Scd.Cpu.Worker.cs`. Le raccordement est écrit dans les sources ; aucune exécution ou mesure ne permet encore de valider la pause et la fermeture. Le transfert secondaire reste séquentiel avec le travail hôte, comme décrit précédemment.

### Retour des propriétaires SH7095

Les deux instances SH7095 possèdent leurs workers distincts lorsque l’option machine active ce raccordement. La boucle propriétaire rend maintenant la main dès que `Execute` annonce `ExecutionStopped` ou retourne zéro cycle, au lieu de recommencer immédiatement une exécution interrompue. Le résultat du worker compte sa tranche matérielle seulement lorsque la cible de temps est atteinte et transmet l’arrêt de la puce. Le mode mono conserve le même appel à l’API du SH7095.

Modification écrite dans les sources, sans compilation ni exécution.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

68000 et Z80 : leurs frontends restent distincts et utilisent le même moteur natif commun. Le sous-CPU 68000 possède son propre contexte et son propre frontend. Les deux SH7095 passent chacun par le frontend SH2/Common de leur cœur interne. Le SSP1601 est atteint par SVP quand la cartouche SVP est présente.

### Boards

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/MegaCdThirtyTwoX.Board.cs`

### Propriétaires et workers

La configuration du montage distingue le worker du sous-CPU Mega-CD et les deux propriétaires SH7095 du 32X. Les budgets, commandes et rendez-vous de mémoire partagée restent dans ces raccordements de machine. Chaque propriétaire conserve son contexte natif.

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Cpu.Worker.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Cpu.Workers.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.Cpu.Arbitration.cs`

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.

## Identité du propriétaire du PWM

Le PWM appartient au MARS I/F : le manuel matériel Sega décrit le PWM comme intégré à la puce I/F ; le manuel de service identifie IC4 comme 315-5818 / 315-5818A. Le type `Sega3155818` représente actuellement uniquement ce bloc PWM, pas tous les registres de cet ASIC. Le raccordement machine utilise `MarsInterface` ; les autres fonctions de l’adaptateur restent à examiner séparément.

- [Sega 32X Hardware Manual 1994, §2 et §3.4](https://consolemods.org/wiki/images/e/e9/32X_Hardware_Manual_1994_Sega_text.pdf).
- [Sega 32X Service Manual, liste des composants IC4](https://manuals.plus/m/430842c5761d32c28fca8a2720c8df5e0bbac4e42bfae25a968f1fd662824c1c).
