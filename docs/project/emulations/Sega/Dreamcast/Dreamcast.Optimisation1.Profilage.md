# Dreamcast — Optimisation 1 : profilage

## Référence réellement exécutée

- Code : `7192486ef + worktree`, configuration Debug dynarec.
- Banc : `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs`.
- Build : `artifacts/Tests_Machines/Sega/Dreamcast/Current/Debug`.
- DLL Chips du dernier passage dynarec : `B8E1FF8139FC708AFAA3D39F2EE05996BC77B198A5FE95612302460E6300B34B`.
- Scénario : Mortal Kombat Gold PAL, Practice, Cyrax/Baraka, Church ; même sauvegarde et même préparation que le banc FPS.
- Protocole existant : 10 s de chauffe, puis 30 s de mesure.
- Dernier passage sans profileur : 597 images en 30,0167682 s, soit **19,888883 FPS**. Debug interpréteur : 299 images en 30,0257909 s, soit **9,958106 FPS**.
- La campagne FPS des autres configurations a été interrompue à la demande utilisateur pour rechercher le défaut.

Le tableau FPS historique conserve 20,292 FPS en Debug dynarec. Le JSON préexistant `Dreamcast.Blocs16.Debug.Dynarec.json` contient toutefois un autre passage à 19,470324 FPS. Ces références ne sont donc pas interchangeables pour attribuer une variation précise au dernier lot. Le problème de faible débit reste entier.

## Informations déjà présentes dans le dernier résultat

| Observation | Valeur | Portée |
| --- | ---: | --- |
| Images avec dernière exécution SH-4 native positive | 597 | Échantillonnage à chaque image, pas un nombre d'entrées natives |
| Images avec dernière exécution ARM7 native positive | 597 | Même limite |
| Images avec dernière exécution DSP native positive | 0 | DSP arrêté au dernier relevé ; ne prouve pas une absence d'activité pendant tout le passage |
| Bindings SH-4 après chauffe | 2 347 | Cardinalité de `_compiled` |
| Bindings SH-4 en fin de mesure | 2 385 | +38 pendant le passage ; pas un compteur exhaustif de compilations/évictions |
| Domaines SH-4 | 7 | À la chauffe et en fin de mesure |
| Dernière exécution SH-4 | 11 883 | Compteur invité du dernier appel, pas des instructions x64 |
| Dernière exécution ARM7 | 1 172 | Compteur invité du dernier appel |

## Collectes demandées

| Source | Données recherchées | État |
| --- | --- | --- |
| PerfMon | CPU processus et threads, mémoire, fautes de pages, changements de contexte et attentes disponibles | Préparation |
| dotnet-trace / EventPipe | Piles CPU gérées, GC, allocations échantillonnées, contention, événements runtime | Préparation |
| AMD μProf | Piles CPU et code natif, répartition hôte/JIT/code généré selon les symboles disponibles | Préparation |
| Lecture et relevés ciblés | Instructions invitées, blocs, services, reprises, invalidations et routes matérielles | Inventaire des points existants |

## Première collecte synchronisée reçue

- Processus testé : PID 48064 ; début de la mesure : `2026-12-22T01:01:46.2723395Z`.
- Passage instrumenté : **478 images en 30,0021166 s**, soit **15,932209 FPS**. Le résultat sans profileur reste 19,888883 FPS ; les deux valeurs ne sont pas assimilées.
- SHA Chips identique au passage sans profileur : `B8E1FF8139FC708AFAA3D39F2EE05996BC77B198A5FE95612302460E6300B34B`.
- État et image initiaux identiques au banc de référence.
- Exécution native SH-4 et ARM7 observée sur les 478 images ; dernière observation DSP nulle et DSP arrêté au terme du passage.
- μProf : commande de collecte terminée avec succès, statut administrateur `Done`.
- EventPipe : collecte terminée ; profil Windows `dotnet-sampled-thread-time`, runtime GC/contention/threading/JIT/loader et compteurs `System.Runtime`, tampon de 512 Mio.
- Données : `artifacts/Tests_Machines/Sega/Dreamcast/Profiling/Surcouts/Dynarec/Optimisation1/` (`Cpu.nettrace`, `PerfMon.json`, `Bench.Result.json`, `AMD/`).

Les synthèses de piles et les compteurs détaillés seront ajoutés à partir de ces données. La présence des fichiers n'est pas encore une validation de leur qualité ni de la résolution des régions natives générées.

Outils trouvés : `C:\Users\overt\.dotnet\tools\dotnet-trace.exe`, `C:\Program Files\AMD\AMDuProf\bin\AMDuProfCLI.exe`, `logman.exe`, `typeperf.exe`. Le banc dispose déjà de la synchronisation `RML_PROFILE_DIRECTORY` avec les jalons `Ready`, `Go`, `Measured` et `Stopped`, pour démarrer la collecte après chauffe.

Deux PowerShell administrateur sont démarrés et leur jeton élevé est confirmé : PID 41848 pour AMD μProf et PID 54348 pour les compteurs. Leurs commandes et états sont dans `Temporary/Admin.Native` et `Temporary/Admin.Counters`. À la demande utilisateur, ces deux processus restent disponibles entre les tests ; chaque processus de collecte enfant reste borné à sa mesure et est libéré à son terme.

Premier essai de collecte non exploitable : `dotnet-trace` 10.0.750501 refuse `cpu-sampling` avec la commande Windows `collect` (ce profil est réservé à `collect-linux`). Le profil fourni pour Windows est `dotnet-sampled-thread-time`. L'arrêt de cet essai a précédé l'attachement μProf ; son erreur d'attachement ne constitue donc pas une preuve d'indisponibilité du profileur. La synchronisation est corrigée pour attendre un premier relevé de compteurs avant d'armer les deux collecteurs de piles. Les fichiers de compteurs incomplets de cet essai ne sont pas utilisés comme mesures.

## Attribution des temps

Les temps inclusifs et exclusifs seront distingués : le temps d'AICA appelé depuis le SH-4 ne doit pas être additionné une seconde fois au total SH-4 inclusif. Un échantillon de pile n'est pas un nombre exact d'appels. Une instruction ou un bloc non résolu par les symboles ne recevra pas une durée inventée ; les compteurs ou chronométrages ciblés seront distingués de l'échantillonnage, ainsi que leur perturbation.

Les unités à suivre sont le SH-4, l'ARM7DI et le DSP intégrés à AICA, la synthèse AICA hors dynarec, Holly/PowerVR2, les transferts mémoire/DMA, le scheduler, les médias et les sorties hôte. Leur présence dans ce périmètre ne signifie pas qu'elles ont toutes un coût établi.
