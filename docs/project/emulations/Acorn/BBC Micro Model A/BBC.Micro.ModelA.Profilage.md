# BBC Micro Model A — profilage Debug dynarec

## Scénario et collecte

Elite Acornsoft 1984, scène du state existant, build Current/Debug du commit `4d582fea6`. Chauffe de 10 secondes puis fenêtre de 30 secondes. AMD μProf collecte les échantillons CPU et les piles ; PerfMon relève le CPU du processus et des threads, la mémoire et les défauts de page. dotnet-trace collecte les événements GC, les contentions et les ticks d’allocation échantillonnés. Le suivi exhaustif des allocations est exclu. dotnet-counters est absent : aucun compteur runtime agrégé n’est annoncé comme mesuré par cet outil.

Les résultats du profilage restent séparés de la ligne FPS de référence. Les échantillons ne représentent pas des nombres exacts d’appels. Le profilage ne modifie pas les sources de la machine ou du dynarec.

## Compteurs dynarec existants

Le banc peut lire les instructions natives terminées, les blocs et instructions capturés et les divergences d’opcode. Il ne dispose pas de compteurs dédiés d’entrées natives, d’échecs Capacity ou d’évictions dans le nouveau runtime. Ces valeurs ne seront pas inventées ; les captures ne sont pas assimilées automatiquement à des publications natives réussies.

## Résultats

Les résultats historiques et le nouveau passage après corrections sont consolidés dans les tableaux suivants.

### Première fenêtre Debug dynarec

| Indicateur | Valeur | Après copies IR | Écart | Après corrections Common + 6502 | Écart / copies IR | Après retrait ciblé | Écart / précédent | Après FIFO et budget compact | Écart / retrait ciblé |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Images CRTC | 479 | 463 | -3.34 % | 17 | -96.33 % | 16 | -5.88 % | 299 | +1768.75 % |
| Durée mesurée | 31.380 s | 30.453 s | -2.95 % | 30.103 s | -1.15 % | 30.324 s | +0.73 % | 30.452 s | +0.42 % |
| FPS sous profilage | 15.264 | 15.204 | -0.40 % | 0.565 | -96.29 % | 0.528 | -6.57 % | 9.819 | +1760.85 % |
| Instructions natives terminées | 6190363 | 5983409 | -3.34 % | 220130 | -96.32 % | 207024 | -5.95 % | 3862022 | +1765.49 % |
| Blocs capturés pendant la fenêtre | 5401 | 3675 | -31.96 % | 7433 | +102.26 % | 7400 | -0.44 % | 3828 | -48.27 % |
| Instructions capturées | 5726 | 3998 | -30.18 % | 18097 | +352.65 % | 18026 | -0.39 % | 10855 | -39.78 % |
| Divergences d’opcode | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

Les captures représentent 1.060 instruction par bloc capturé en moyenne. Ce ratio ne mesure ni les instructions exécutées par entrée native, ni le nombre exact de recompilations ou de publications. State, image vidéo initiale, ROM et média correspondent au passage FPS précédent. Aucun échec Capacity pendant cette fenêtre. Les FPS sous profilage ne remplacent pas la référence.

### Premier rapport AMD μProf

Échantillonnage temporel de 1 ms, piles jusqu’à 128 cadres avec unwind, processus du banc uniquement. Le rapport couvre 46,606 s, y compris les attentes autour des 31,380 s de mesure.

| Module | Part des échantillons CPU | Après copies IR | Écart | Après corrections Common + 6502 | Écart / copies IR | Après retrait ciblé | Écart / précédent | Après FIFO et budget compact | Écart / retrait ciblé |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| coreclr.dll | 61,19 % | 57.18 % | -4.01 points | 60.07 % | +2.89 points | 59.37 % | -0.70 points | 60.66 % | +1.29 points |
| ntoskrnl.exe | 12,60 % | 29.94 % | +17.34 points | 26.37 % | -3.57 points | 26.11 % | -0.26 points | 26.91 % | +0.80 points |
| ntdll.dll | 11,88 % | 9.13 % | -2.75 points | 9.98 % | +0.85 points | 10.00 % | +0.02 points | 8.77 % | -1.23 points |
| bcryptprimitives.dll | 9,84 % | 1.42 % | -8.42 points | 1.79 % | +0.37 points | 2.43 % | +0.64 points | 1.65 % | -0.78 points |
| bcrypt.dll | 2,04 % | 0.35 % | -1.69 points | Hors top 10 | — | 0.04 % | — | Hors top 10 | — |
| clrjit.dll | 1,31 % | 0.25 % | -1.06 points | 0.11 % | -0.14 points | 0.12 % | +0.01 points | 0.12 % | +0.00 points |

Le thread 47148 représente 84,43 % des échantillons et le thread 50664, 10,88 %. Ces parts ne sont pas un pourcentage d’utilisation d’un cœur ni des comptes d’appels. Le rapport initial ne résout pas les noms des fonctions .NET : il ne permet donc pas encore de séparer callbacks, compilation et cache. La présence de bcrypt ne suffit pas à attribuer un coût au fingerprint du dynarec. La résolution des symboles et les événements runtime restent à analyser avant de proposer une correction.

### Allocations et GC — première trace runtime

| Indicateur | Valeur | Après copies IR | Écart | Après corrections Common + 6502 | Écart / copies IR | Après retrait ciblé | Écart / précédent | Après FIFO et budget compact | Écart / retrait ciblé |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Ticks d’allocation échantillonnés | 44140 | 29641 | -32.85 % | 111189 | +275.12 % | 110721 | -0.42 % | 68923 | -37.75 % |
| Volume estimé alloué | 4.648 Gio | 3.198 Gio | -31.19 % | 11.211 Gio | +250.57 % | 11.164 Gio | -0.42 % | 7.034 Gio | -37.00 % |
| Volume estimé par image | 9.936 Mio | 7.073 Mio | -28.81 % | 675.291 Mio | +9447.81 % | 714.479 Mio | +5.80 % | 24.088 Mio | -96.63 % |
| Collectes GC démarrées et terminées | 320 | 227 | -29.06 % | 734 | +223.35 % | 731 | -0.41 % | 464 | -36.53 % |
| Événements de contention observés | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

Ces volumes sont des estimations issues des ticks d’allocation, pas un suivi exhaustif objet par objet. Le champ TypeName désigne le type échantillonné au franchissement du seuil : la répartition par type est indicative. IrInstruction[] représente environ 2,392 Go dans cette estimation, devant Int32[], Byte[] et les structures HashSet/Dictionary. Cette trace établit une forte pression d’allocation liée aux structures IR pendant l’exécution du scénario ; elle ne permet pas encore de répartir précisément le temps entre traduction, optimisation et publication. Zéro événement de contention ne prouve pas l’absence de toute attente native.

### Attribution des piles .NET — thread principal

Second passage de la même scène : 465 images en 31.922 s. Le processus consomme 32.172 s CPU sur cette fenêtre, soit 69.187 ms CPU par image. Le thread principal 22132 consomme 30,688 s CPU. Ces deltas viennent des compteurs Process/ProcessThread ; la requête PDH globale par joker a échoué et n’est pas assimilée à un relevé PerfMon valide.

Échantillonnage des piles .NET : 20657 échantillons du thread principal, après chauffe. Les échantillons sont du temps de thread et non un compteur exact d’appels ou de cycles CPU.

| Catégorie exclusive par pile | Part des échantillons du thread principal | Après copies IR | Écart | Après corrections Common + 6502 | Écart / copies IR | Après retrait ciblé | Écart / précédent | Après FIFO et budget compact | Écart / retrait ciblé |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Session native, détail non résolu | 58.85 % | 64.09 % | +5.24 points | 2.35 % | -61.74 points | 2.47 % | +0.13 points | 34.30 % | +31.82 points |
| Traduction et compilation | 32.04 % | 27.19 % | -4.85 points | 86.67 % | +59.48 points | 85.76 % | -0.90 points | 56.77 % | -29.00 points |
| Calcul d’empreinte du cache | 4.93 % | 4.01 % | -0.92 points | 7.56 % | +3.55 points | 8.00 % | +0.44 points | 5.14 % | -2.86 points |
| Publication et retrait | 3.64 % | 2.67 % | -0.97 points | 3.19 % | +0.52 points | 3.60 % | +0.41 points | 2.74 % | -0.85 points |
| Autres | 0.51 % | 1.00 % | +0.49 points | 0.13 % | -0.87 points | 0.13 % | -0.01 points | 0.35 % | +0.23 points |
| Callback géré identifié | 0.04 % | 1.04 % | +1.00 points | 0.11 % | -0.93 points | 0.04 % | -0.07 points | 0.70 % | +0.66 points |

Les catégories sont exclusives : une pile avec une publication est classée publication avant ses parents, puis empreinte, puis compilation. La catégorie session native contient les portions non déroulées sous Invoke : elle ne représente pas uniquement les instructions invitées et peut contenir des callbacks non résolus. Il serait faux de conclure que les callbacks ne coûtent que la petite part identifiée. La compilation et le calcul d’empreinte occupent néanmoins une part importante directement visible dans les piles.

### PerfMon ciblé — premiers échantillons

16 relevés valides du seul PID du banc, après chauffe. CPU moyen provisoire : 97.99 % (100 % correspond à un cœur). Octets privés observés : 52.17 à 57.20 Mio. Ces valeurs seront consolidées à la fin de la fenêtre. La requête ciblée remplace la requête PDH globale par joker, qui avait échoué par débordement de tampon.

### PerfMon ciblé — fenêtre complète

16 relevés du PID 42372, après chauffe ; 464 images en 30.171 s.

| Compteur | Minimum | Moyenne | Maximum | Après copies IR | Écart | Après corrections Common + 6502 | Écart / copies IR | Après retrait ciblé | Écart / précédent | Après FIFO et budget compact | Écart / retrait ciblé |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| % temps processeur | 85.76 | 97.99 | 101.04 | 97.44 (min 81.74 ; max 103.84) | -0.56 % | 99.15 (min 86.88 ; max 108.38) | +1.75 % | 98.93 (min 67.58 ; max 105.50) | -0.22 % | 98.50 (min 89.93 ; max 103.89) | -0.43 % |
| octets privés (Mio) | 52.17 | 55.09 | 57.20 | 55.40 (min 53.27 ; max 58.80) | +0.56 % | 52.64 (min 50.84 ; max 53.75) | -4.98 % | 50.70 (min 48.70 ; max 52.76) | -3.68 % | 56.66 (min 54.14 ; max 58.45) | +11.76 % |
| défauts de page/s | 7.91 | 320.76 | 788.67 | 656.05 (min 442.05 ; max 1416.80) | +104.53 % | 737.06 (min 502.95 ; max 1111.08) | +12.35 % | 1192.50 (min 487.59 ; max 1931.30) | +61.79 % | 638.91 (min 408.12 ; max 1253.23) | -46.42 % |

Le processus consomme 29.797 s CPU, soit 64.217 ms CPU par image. Le relevé final est effectué environ une seconde après la fin des images : ce délai explique une moyenne PDH légèrement différente du ratio par durée.

| Thread | CPU sur la fenêtre (s) | Source | Après copies IR | Écart | Après corrections Common + 6502 | Écart / copies IR | Après retrait ciblé | Écart / précédent | Après FIFO et budget compact | Écart / retrait ciblé |
|---|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 46260 | 29.578125 | Delta ProcessThread.TotalProcessorTime | 7424 : 28.625 s | Autre thread, même rôle | 9252 : 28.093750 s | -1.86 % | 5324 : 28.890625 s | +2.84 % | 30468 : 28.531250 s | -1.24 % |
| 40900 | 0.125000 | Delta ProcessThread.TotalProcessorTime | — | — | — | Autre thread | — | Autre thread | — | Autre thread |
| 8308 | 0.000000 | Delta ProcessThread.TotalProcessorTime | — | — | — | Autre thread | — | Autre thread | — | Autre thread |
| 50728 | 0.000000 | Delta ProcessThread.TotalProcessorTime | — | — | — | Autre thread | — | Autre thread | — | Autre thread |

Les temps par thread proviennent des compteurs ProcessThread, distincts des relevés PDH processus. Les threads terminés avant le relevé final ne sont plus énumérables ; la somme des threads n’est donc pas annoncée égale au total processus. Le CPU se concentre nettement sur le thread principal.

## Problèmes établis et pistes

- La traduction/compilation et ses allocations sont coûteuses dans les piles observées. Les doubles copies de tableaux intermédiaires sont confirmées dans RegionBuilder.Finish et RegionOptimizer ; leur remplacement, appliqué ensuite sur demande utilisateur, est écrit dans le document Common.
- L’empreinte du cache est visible à 4,93 % des échantillons du thread principal ; le code effectue un appel de hash par entier de huit octets. Le regroupement des octets est une piste, sans modification de l’algorithme ou des empreintes.
- La récupération de capacité fonctionne sur ces fenêtres sans exception, mais aucun compteur dédié ne chiffre ses évictions. Les 3,64 % regroupent toute la publication et les retraits visibles, pas uniquement les échecs Capacity.
- La session native reste partiellement opaque dans les piles .NET : la part de 58,85 % n’isole pas les callbacks des instructions invitées. Ces relevés ne permettent pas d’affirmer que le problème se limite aux allocations ou au cache.

Cette première phase de profilage a été effectuée sans modification de production. La correction des copies IR a ensuite été appliquée sur demande utilisateur ; son profilage de comparaison figure ci-dessous.

## Après correction des copies IR

Rebuild Debug effectué, sans erreur ni avertissement. Source : `4d582fea6 + worktree`, suppression des tableaux intermédiaires uniquement. 16 échantillons PerfMon après correction consolidés : CPU moyen 97.44 %, mémoire privée de 53.27 à 58.80 Mio. Les colonnes après correction et écart ci-dessus sont maintenant consolidées. Pour la suite : rebuild puis profilage Debug dynarec après chaque correction, sans campagne FPS.

### Comparaison normalisée et limites

| Indicateur | Avant | Après copies IR | Écart | Après corrections Common + 6502 | Écart / copies IR | Après retrait ciblé | Écart / précédent | Après FIFO et budget compact | Écart / retrait ciblé |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| CPU processus par image, fenêtres PerfMon | 64.217 ms | 64.997 ms | +1.21 % | 1764.706 ms | +2615.04 % | 1896.484 ms | +7.47 % | 100.805 ms | -94.68 % |
| Volume alloué estimé par bloc capturé | 902.31 Kio | 912.45 Kio | +1.12 % | 1581.52 Kio | +73.33 % | 1581.90 Kio | +0.02 % | 1926.66 Kio | +21.79 % |

Les allocations estimées par image et la part des piles de compilation diminuent, mais le nombre de captures diminue aussi. Le volume estimé par bloc capturé ne diminue pas ; il serait donc faux d’attribuer toute la baisse d’allocation à la suppression des copies. Les copies intermédiaires sont effectivement supprimées dans les sources, mais cette collecte ne démontre pas à elle seule un gain de vitesse.

Les colonnes après/écart rapprochent les relevés disponibles : avant, μProf+GC et piles .NET/PerfMon ont été collectés sur des passages distincts ; après, les trois outils sont simultanés. La chauffe utilise la même durée réelle mais n’atteint pas forcément la même position émulée au début de la mesure. La charge hôte n’est pas maîtrisée. Les écarts de pourcentage de piles et de modules ne sont pas assimilés à des gains CPU absolus. Aucun gain FPS n’est validé par ces relevés.

Build Debug après correction : zéro erreur, zéro avertissement. Les marqueurs initiaux state/vidéo, ROM, média et mode RealTime sont identiques. Les divergences d’opcode observées restent nulles. Cela ne constitue pas un contrôle exhaustif de l’état invité.

## Localisation des retours au runtime et des verrous

Le dépouillement complémentaire des piles du thread principal 7424 sur la trace complète, hors restriction à la fenêtre de mesure, trouve 1 190 échantillons `Monitor.Enter_Slowpath → ArenaOwner.Enter → NativeRuntime.Invoke` et 322 `Monitor.Enter_Slowpath → ArenaOwner.Leave → NativeRuntime.Invoke`. Ces valeurs localisent les verrous ; elles ne sont ni des appels comptés ni des durées de contention et ne se divisent pas par le total des seuls échantillons de la fenêtre mesurée.

L’inspection des backends identifie un défaut concret dans EmitExit : un champ de domaine dynamique force un retour CodeMissing, même lorsque sa valeur calculée est identique au domaine courant. Le frontend 6502 fournit Mode / Variant de cette façon. Le remplacement complet x64, x86 et ARM64 est proposé dans le document Common. Son coût propre et le gain de sa correction ne sont pas encore mesurés.

Les autres remplacements proposés concernent exclusivement le raccordement dynarec du 6502 : frontières de capture historiques, registres SSA publiés aux sorties, branchements conditionnels traduits dans le chemin direct. L’interpréteur et la logique matérielle de la machine restent hors de ces propositions. Le minimum acceptable évoqué est d’environ deux fois les 52,932 FPS Debug interpréteur, soit environ 106 FPS ; aucune proposition n’est présentée comme atteignant déjà ce niveau.

## Après corrections Common et raccordement 6502

Rebuild Debug du banc Current/Debug terminé : zéro erreur, zéro avertissement. Sources : `4d582fea6 + worktree`, corrections Common et raccordement 6502. Les nouvelles colonnes contiennent ce passage ; les valeurs précédentes sont conservées. Collecte terminée avec les trois outils simultanés, comme le passage Après copies IR.

### Consolidation du passage après corrections Common et 6502

Collecte terminée : 17 images en 30,103 s, 0,565 FPS sous profilage, 30,000 s CPU processus, soit 1 764,706 ms CPU par image. Le passage précédent donnait 15,204 FPS sous les trois outils : régression de 96,29 %. Les empreintes initiales du state, de la vidéo, des ROM et du média sont identiques. Les divergences d’opcode comptées restent à zéro ; cela ne prouve pas l’équivalence complète de l’état invité.

Les piles du thread principal 9252 attribuent 86.67 % des 19869 échantillons à la traduction/compilation. La trace estime 11.211 Gio alloués et 734 collectes GC. Le nombre de captures passe de 3675 à 7433, pour beaucoup moins d’instructions invitées exécutées. Le coût dominant visible dans ce passage est donc désormais la compilation répétée et ses structures temporaires.

Les feuilles chaudes comprennent MemmoveInternal (1 925 échantillons), Monitor.Enter_Slowpath (1 576), IncrementalHash.AppendData (1 097), ControlFlow.VerifyValues (1 081), RegisterAllocation (1 040), ControlFlow constructeur (886), puis RegionBudgetPlan (532). Ce sont des échantillons, pas des nombres d’appels. Aucun échantillon de Monitor.Enter sous ArenaOwner.Enter/Leave n’est retrouvé par le filtre du thread principal dans la fenêtre mesurée. Les 1 576 échantillons Monitor ne sont donc pas attribués aux anciens verrous d’entrée/sortie.

Les trois outils ont collecté simultanément, après la même durée de chauffe réelle. La nouvelle version parcourt beaucoup moins de temps émulé : elle ne commence donc pas la mesure au même instant du jeu malgré un state initial identique. Ce lot combine les corrections Common et frontend 6502 ; il ne permet pas d’attribuer la régression à une seule modification. Les échantillons μProf couvrent environ 46 secondes, incluant les attentes qui entourent la mesure de 30 secondes. Les modules hors top 10 ne sont pas assimilés à zéro.

Le retrait ciblé Retire / RetireBinding / Track a été appliqué après cette collecte. Il n’est inclus ni dans le build mesuré ni dans les colonnes Après corrections Common + 6502 de ce passage. Son code avant/après et son état non recompilé/non profilé sont conservés dans les documents Common et 6502. Le manifeste Current/Debug signale ces modifications postérieures au build.

## Profilage après retrait ciblé des bindings

Rebuild Debug terminé : zéro erreur, zéro avertissement. Sources `4d582fea6 + worktree`, retrait ciblé inclus. Même state Elite, chauffe de 10 s et mesure de 30 s avec PerfMon, AMD μProf et dotnet-trace simultanés. Les deux nouvelles colonnes sont entièrement renseignées ; les traces et synthèses sont conservées dans Profiling/Debug.Dynarec.TargetedRetirement.

### Résultat après retrait ciblé

16 images en 30.324 s : **0.528 FPS sous profilage**, contre 0.565 (-6.57 %). CPU processus : 30.344 s, soit 1896.484 ms par image. Même state initial, mêmes empreintes vidéo, ROM et média. Zéro divergence d’opcode comptée. La mesure porte seulement sur 16 images : l’écart d’une image représente déjà 6,25 % ; ce passage ne démontre aucun gain du retrait ciblé.

La traduction/compilation reste à **85.76 %** des échantillons du thread principal ; l’empreinte à 8.00 %. Allocations estimées : 11.164 Gio ; 731 GC. Les captures restent nombreuses : 7400 blocs et 18026 instructions capturées pour 207024 instructions natives terminées.

Les piles inclusives retrouvent NativeRuntime.Install dans 19423 des 19941 échantillons, et TryRetireForCapacity dans 306 échantillons. Ces valeurs ne comptent pas les appels. Elles confirment la présence du chemin de récupération de capacité et la domination du travail d’installation/compilation. Aucun compte d’évictions ni volume exact de code natif vivant n’est disponible. Le retrait ciblé frontend ne supprime donc pas le problème dominant de ce scénario.

Les modules AMD couvrent environ 46 s, incluant l’attente autour de la fenêtre de mesure. Le prélèvement dotnet-trace reste échantillonné. La chauffe est identique en durée réelle, mais l’instant émulé atteint peut varier. Les anciennes colonnes sont conservées ; les écarts de cette nouvelle colonne comparent le passage précédent à celui avec retrait ciblé.

## Profilage après FIFO global et budget compact

Rebuild Debug terminé : zéro erreur, zéro avertissement. Sources `4d582fea6 + worktree`, FIFO global et budget compact inclus. Même state Elite, chauffe de 10 s et mesure de 30 s ; PerfMon, AMD μProf et dotnet-trace simultanés. Les nouvelles colonnes sont entièrement renseignées ; traces et synthèses conservées dans Profiling/Debug.Dynarec.FifoBudget.

### Résultat du passage FIFO et budget compact

Build Debug : zéro erreur, zéro avertissement. 299 images en 30.452 s : **9.819 FPS sous profilage**, contre 0.528, soit ×18.61. CPU processus : 30.141 s, 100.805 ms par image. Même state initial et mêmes empreintes vidéo, ROM et média ; zéro divergence d’opcode comptée.

La traduction/compilation représente encore **56.77 %** des échantillons du thread principal, contre 85,76 % auparavant ; le calcul d’empreinte reste à 5.14 %. Allocations estimées : 7.034 Gio, soit 24.088 Mio par image ; 464 collectes GC.

Captures : 3828 blocs et 10855 instructions, pour 3862022 instructions natives terminées. Les piles inclusives retrouvent NativeRuntime.Install dans 13001 des 20125 échantillons et TryRetireForCapacity dans 217 échantillons ; ces nombres ne sont pas des comptes d’appels ou d’évictions.

Le passage reste sous les 15,204 FPS après copies IR (-35.42 %), avec un coût CPU par image supérieur de +55.09 %. Le rétablissement par rapport au passage catastrophique à 0,528 FPS ne constitue donc pas une validation des performances globales. La chauffe conserve la même durée réelle mais atteint une autre position émulée ; les deux corrections FIFO et budget ont été appliquées ensemble. Ces limites empêchent de répartir leur gain respectif à partir de ce seul passage.

## Campagne de corrections du chemin dynarec

Scène Elite conservée, Debug dynarec, chauffe de 10 s puis mesure de 30 s. Les remplacements et chaque passage sont renseignés dans `docs/chips/CPU/MOS/Mos6502/Mos6502.Profilage.md` ; le code avant/après reste dans les documents de corrections MOS6502 et Dynarec commun.

Les premiers lots ont fait passer la mesure de 15,657 FPS à 40,873 FPS après correction de la frontière d’instruction. Un contrôle ultérieur avec exactement la même DLL Chips a donné 31,958 FPS : la charge hôte a varié et les valeurs ne doivent pas être comparées comme si les conditions étaient identiques. Le lot JSR/PHA/PHP est soumis ensuite à un contrôle alterné B/A/A/B.

Le relevé EventPipe classe 81,17 % des échantillons sous Invoke sans résoudre les transitions. Les chronomètres ajoutés temporairement ont ensuite mesuré 22,29 s dans les services pour 24,10 s dans les appels natifs. Un second relevé décompose 16,85 s dans bus.Tick pour 24,43 s dans les appels natifs (68,99 %). Ces durées sont imbriquées, écoulées et sensibles à la préemption ; elles ne s’additionnent pas et ne sont pas des temps CPU exclusifs.

Ce constat localise un coût majeur dans l’avancement matériel cycle par cycle demandé par le raccordement du dynarec. Il ne prouve pas une erreur dans les instructions du MOS et ne justifie pas de sauter des événements matériels. Le contrat actuel ne fournit pas d’échéance permettant de regrouper ce travail sans risque. Les chronomètres ont été retirés après le relevé.

Le lot JSR/PHA/PHP a été comparé à l’interpréteur sur 32 images : aucune différence dans la RAM, les registres, les cycles, le PC, les états IRQ/NMI, les frontières d’instruction et les empreintes vidéo/PCM contrôlées. Cette comparaison porte sur cette scène ; elle n’est pas une validation exhaustive du jeu d’instructions.

Contrôle rapproché après les remplacements conservés : Debug interpréteur 40,942 FPS ; Debug dynarec 34,145 FPS (-16,60 %). La version conservée ne remplit donc pas l’objectif de dépassement de l’interpréteur. Le contrôle alterné du lot JSR/PHA/PHP confirme +4,93 %. Le chaînage commun améliore les deux charges CPU synthétiques de 17,94 % et 18,19 % ; ces gains ne sont pas assimilés aux FPS de la machine.


Build final du banc existant dans Current/Debug : 0 erreur, 0 avertissement. Les chronomètres, le banc CPU plat et les ajouts temporaires au banc BBC sont retirés. Les résultats compacts et les codes de correction sont conservés dans les documents. Le tableau global Référence reste inchangé pendant cette campagne d’optimisation.


Recettes de phase conservées : moyenne B 47.682 FPS contre A 44.119 FPS, soit +8.08 %. La charge a encore varié depuis le contrôle précédent à 34,145 FPS : seul le contrôle rapproché B/A/B est utilisé pour attribuer ce gain. Les 32 images concordent avec le comparateur interpréteur. La réduction des bindings connus n’est pas assimilée à un comptage exhaustif des compilations.


### Raccordement complet conservé

Moyenne B 49.718 FPS contre A 47.331 FPS, soit +5.04 %. 32 images sans différence sur les données contrôlées face au comparateur interpréteur.

| Passage | Instructions natives terminées | Instructions de raccordement | Part du raccordement parmi ces instructions comptées |
| --- | ---: | ---: | ---: |
| B1 | 19312868 | 6417 | 0.0332 % |
| B2 | 19390880 | 6429 | 0.0331 % |

Ce ratio porte sur les deux compteurs présentés, pas sur les replis précis préexistants. Le gain ne repose pas sur une présentation de ces étapes interprétées comme du code natif. Le test isolé sans retour RTI avait été insuffisant ; seule la version complète est conservée. Le compteur ajouté et la lecture temporaire du banc sont retirés après le relevé, le mécanisme de raccordement reste en place.


Contrôle rapproché : interpréteur 54.161 FPS ; dynarec 48.991 FPS (-9.55 %). Le dépassement demandé reste non atteint. Les gains attribués aux deux lots reposent sur leurs B/A/B respectifs, pas sur les variations entre les contrôles historiques sous charges différentes.


Sources conservées après retrait des essais sans gain : recettes de phase réutilisables (+8,08 % au B/A/B) et raccordement borné après RTI (+5,04 %). Build final vérifié : 0 erreur, 0 avertissement, assembly Chips identique au contrôle Checkpoint2 (SHA-256 `B5019609A661E843B664B8DC9F19BAAE677851D59CC44D3C4D3F1BD22CCFC688`). Les adaptations temporaires du banc et le compteur de raccordement sont retirés. Aucun commit effectué.


## Profil après recettes de phase réutilisables et raccordement RTI

Debug dynarec, Elite depuis le même état : 1 322 images en 30,000 s, soit 44,066 FPS sous instrumentation. Cette valeur ne sert pas à comparer les optimisations aux passages sans instrumentation.

| Poste inclusif | Durée enregistrée | Part de l'appel natif |
| --- | ---: | ---: |
| Appel natif | 28 679,932 ms | 100 % |
| Services du frontend | 26 529,967 ms | 92,50 % |
| CommitReadCycles | 15 307,148 ms | 53,37 % |
| CommitStore | 4 790,210 ms | 16,70 % |
| CommitModify | 3 415,588 ms | 11,91 % |
| CommitStack | 775,744 ms | 2,70 % |

Ces services comprennent les ticks du bus et les synchronisations : ne pas additionner leurs durées aux postes imbriqués. Import CPU : 510,048 ms ; export CPU : 980,282 ms. La compilation frontend ne représente que 98,296 ms dans ce passage. Les ticks restent nécessaires au déroulement matériel ; leur coût n'est pas entièrement un surcoût propre au moteur natif. L'essai suivant regroupe les appels de service des lectures pures, avec conservation des frontières d'interruption et des cycles.

## Sauts et dépilages traduits directement

Debug dynarec, même état Elite, chauffe 10 s et mesure 30 s. Version A : corrections conservées précédentes ; version B : JMP, RTS, RTI, PLA et PLP traduits par le chemin direct.

| Passage | Version | FPS | Écart / moyenne A |
| --- | --- | ---: | ---: |
| B1 | Nouvelle | 50,325 | +4,74 % |
| A1 | Précédente | 48,748 | — |
| B2 | Nouvelle | 52,071 | +8,37 % |
| A2 | Précédente | 47,351 | — |
| Moyenne | A | 48,049 | — |
| Moyenne | B | 51,198 | +6,55 % |

Lot conservé. Les 32 états complets correspondent à la version précédente ; registres, cycles, RAM, vidéo et PCM correspondent à l'interpréteur indépendant. La charge hôte varie entre passages ; les valeurs ne constituent pas une garantie de débit constant. Le niveau demandé, largement au-dessus de l'interpréteur Debug, reste non atteint.

Deux essais sont retirés faute de bénéfice démontré : regroupement de lectures avec checkpoints et prédécodage avec garde de mot. Leurs codes et leurs résultats restent dans la documentation du CPU jusqu'au commit.

### Résultats de la collecte conservée

Fenêtre : 30,039 s ; processus : 30,297 s CPU ; thread principal : 29,109 s CPU (96,91 % de un coeur). PerfMon : 27 relevés. Allocation estimée par événements échantillonnés : 1 193 961 720 octets ; 148 GC ; contention observée : 0,000 ms.

| Catégorie de piles | Échantillons | Part |
| --- | ---: | ---: |
| NativeSessionUnresolved | 18808 | 95,26 % |
| Other | 283 | 1,43 % |
| BusAndHardware | 143 | 0,72 % |
| IrOptimization | 109 | 0,55 % |
| RegisterAllocation | 98 | 0,50 % |
| CacheLocksPublication | 76 | 0,38 % |
| X64EmissionOther | 72 | 0,36 % |
| IrValidationBudget | 57 | 0,29 % |
| Fingerprint | 47 | 0,24 % |
| ManagedCallbacks | 31 | 0,16 % |
| FrontendTranslation | 14 | 0,07 % |
| StateSynchronization | 5 | 0,03 % |

| Type alloué échantillonné | Octets estimés |
| --- | ---: |
| System.Byte[] | 968 301 864 |
| IrInstruction[] | 115 315 048 |
| Entry[System.Int32][] | 24 005 104 |
| System.Int32[] | 23 183 920 |
| System.Collections.Generic.HashSet`1[System.Int32] | 9 793 376 |
| System.Nullable`1[RetroMediaLab.Chips.Common.Dynarec.Dynarec+IrInstruction][] | 8 912 112 |
| Entry[RetroMediaLab.Chips.Common.Dynarec.Dynarec+RegionOptimizer+Expression,RetroMediaLab.Chips.Common.Dynarec.Dynarec+Value][] | 8 187 336 |
| System.Int16[] | 3 298 592 |

| Compteur PerfMon | Minimum | Moyenne | Maximum |
| --- | ---: | ---: | ---: |
| CpuPercent | 34,065 | 98,674 | 107,797 |
| PrivateBytes | 40636416,000 | 46302094,222 | 57348096,000 |
| PageFaultsPerSecond | 329,948 | 927,207 | 3609,316 |

Les catégories sont exclusives selon leur priorité de classement ; les inclusifs ci-dessous se recouvrent : `NativeRuntime.Install` 413 échantillons, allocation de registres 98, optimisation IR 109, émission x64 313, vérification des valeurs 72. Les échantillons ne sont pas des nombres d'appels. Le profil sous collecte donne 48,873 FPS ; il ne remplace pas la comparaison alternée sans collecte.

La limite décisive de cette collecte est le déroulement des piles à travers le code natif généré : 18 808 échantillons restent sous Invoke sans détail fiable, soit 95,26 %. Ce pourcentage ne peut être attribué ni au code x64 lui-même, ni aux callbacks, ni au bus. La compilation et le cache ne dominent pas les piles visibles. Les tableaux d'allocation ne mesurent pas le temps CPU : les grandes allocations Byte[] comprennent les images produites par le banc, et les tableaux IR les compilations restantes. Aucune conclusion « tout le coût est le bus » n'est déduite de cette trace.

La prochaine mesure doit décomposer ce domaine natif non résolu avec des sondes CPU échantillonnées sur le thread propriétaire, en distinguant les services, les ticks et leurs coûts imbriqués. Le chronométrage écoulé précédent et les piles EventPipe ne suffisent pas à quantifier seuls cette décomposition. Les outils de collecte ont quitté normalement ; le banc original et la DLL validée BFAB3CF3… sont conservés sans instrumentation de production.

Fenêtre UTC : 2026-12-21T07:37:06.5526436+00:00 à 2026-12-21T07:37:36.5911485+00:00 ; thread analysé : 53412 ; total : 19 743 échantillons de piles valides. Les traces brutes et le lecteur temporaire sont supprimés après cette synthèse.


### Relevé des cycles CPU échantillonnés

Cycles du thread dans la fenêtre : 101 203 020 361. Calibration début : 1282,218 cycles ; fin : 1030,891 cycles. FPS sous instrumentation : 51,802, non utilisé comme comparaison de gain.

| Poste inclusif | Appels ou ticks | Échantillons | Cycles estimés après calibration | Part estimée du thread |
| --- | ---: | ---: | ---: | ---: |
| CommitRead | 15311000 | 59575 | 65 245 481 596 | 64,47 % |
| CommitStore | 2883443 | 11219 | 17 473 825 870 | 17,27 % |
| CommitModify | 1586306 | 6172 | 12 719 125 671 | 12,57 % |
| CommitStack | 301353 | 1172 | 2 941 943 645 | 2,91 % |
| BusTick | 62220287 | 60349 | 86 641 579 654 | 85,61 % |
| Execute | 9397 | 9397 | 99 890 241 648 | 98,70 % |

Execute inclut les services ; les services incluent bus.Tick. Ne pas additionner ces lignes. Le sondage ajoute son propre coût au total. Ces parts ne sont pas un plafond de performance du build normal.

Sensibilité à la calibration seule : bus.Tick représente 77,90 à 93,33 % selon que la calibration du début ou de la fin est utilisée. Cette plage ne constitue pas un intervalle de confiance statistique. Les quatre services directs totalisent environ 97,21 % inclusifs ; Execute environ 98,70 %. Le bus est imbriqué dans ces services.
Identité de la collecte : Chips instrumenté SHA256 FBD368CC2954A77BB2F708986F92B8ACDBF43FCBD2273CCF260CD86B89D48702 ; état Elite SHA256 5E14300954766197B60077DE63BB8EB183E5230547579E146575638443225B6C ; instructions invitées natives terminées 20185315.

Le poste dominant mesuré est donc le travail demandé au bus par les cycles du frontend, et pas une nouvelle preuve de coût dominant dans le compilateur ou le cache Common. Le point d'appel est `CommitReadCycles()` dans `Mos.6502.Dynarec.Direct.Memory.cs`, ainsi que les boucles analogues des services de stockage, modification et pile. Chaque instruction demande encore plusieurs `Tick()` canoniques au bus. Supprimer des snapshots ou regrouper uniquement l'entrée de service ne supprime pas ce travail, comme l'ont montré les essais retirés.

La prochaine recherche doit porter sur un avancement du temps émulé par échéances/segments, avec conservation des événements et des accès observables. Le contrat actuel `ICpuBus` expose `Tick()` et les pages de lecture différables, sans horizon temporel ni avancement groupé fourni par la machine. Introduire ce mécanisme concerne le raccordement temporel CPU/bus et son propriétaire ; déplacer une politique BBC dans Common/Dynarec serait incorrect. Aucun tick, interruption ou travail vidéo n'est supprimé arbitrairement pour obtenir un chiffre de FPS. Le profil sous sondes ne permet pas de promettre le gain de cette future modification.

### Regroupement natif : contrôle après optimisation des copies

| Debug dynarec Elite | FPS | Écart au contrôle |
| --- | ---: | ---: |
| Contrôle conservé A1 | 53,014273 | — |
| Regroupement D1 | 52,750863 | −0,497 % |

Le candidat exécute effectivement 5 167 551 instructions groupées, mais ne démontre aucun gain. Il est retiré. Les 32 états complets et les 12 contrôles SMC avaient concordé. La reconstruction après retrait réussit sans erreur ni avertissement et retrouve exactement la DLL conservée `BFAB3CF3D00212863C09979296CB05054F28A556FF61F15BD0CB4E2D9D29E56D`. Le banc préexistant est restauré. Les codes des essais et leurs résultats restent dans la documentation de correction jusqu’au commit.

## Où passent les cycles CPU dans le bus appelé par le dynarec ?

Une sonde temporaire décompose un appel `BbcMicroModelABoard.Tick()` sur 1 031, sur le thread d’émulation, avec `QueryThreadCycleTime` (sans UAC). Le corps normal reste inchangé pour les autres cycles. Le corps échantillonné conserve exactement l’ordre des appels matériels. Les frontières relevées sont : fermeture du cycle VIA/réseau, audio, cassette/série, ADC/pointeur, disquette, Winchester/Econet, vidéo, VIA/clavier. Les sondes sont calibrées par 10 000 lectures consécutives avant et après la fenêtre. Une lecture de compteur par intervalle est retranchée dans les estimations. Les cycles CPU sont des unités du compteur, pas des secondes ; la variance et le coût des sondes limitent la précision. Les FPS sous ces sondes servent uniquement à décrire la collecte, pas à prouver un gain.

Scène Elite conservée, Debug dynarec, chauffe de 10 s puis mesure de 30 s. Aucun travail matériel n’est supprimé. Les instruments seront retirés après écriture des résultats dans ce document. Cette décomposition sert à choisir une correction réelle du raccordement temporel, plutôt qu’à accumuler des modifications non mesurées du moteur commun.

### Décomposition CPU du bus après chauffe

Collecte : 49,714 FPS sous sondes ; 59 664 384 ticks, 57 871 ticks échantillonnés. Calibration avant/après : 1175,069 / 1145,068 cycles CPU par lecture. Fenêtre du thread : 99 987 538 870 cycles CPU.

| Travail appelé par le dynarec | Cycles CPU échantillonnés bruts | Estimation corrigée sur tous les ticks | Part du thread estimée |
| --- | ---: | ---: | ---: |
| Fin VIA et réseau | 86253385 | 19711574856 | 19.71 % |
| Audio | 68836351 | 1754798496 | 1.76 % |
| Cassette / série | 72653306 | 5690038406 | 5.69 % |
| ADC / pointeur | 63278065 | 0 | 0.00 % |
| Disquette | 71594745 | 4598673301 | 4.60 % |
| Winchester / Econet | 62908177 | 0 | 0.00 % |
| Vidéo | 112621331 | 46896646056 | 46.90 % |
| VIA / clavier | 70135390 | 3094093855 | 3.09 % |

Somme estimée des composants : 81,76 % du thread. La calibration est une approximation : ces parts ne sont ni des chronométrages exacts ni une preuve de gain possible.

Les sondes par composant sont retirées après cette collecte. Les petits intervalles dont le coût brut est inférieur à la calibration sont affichés à zéro par convention de calcul ; cela ne signifie pas que les composants sont gratuits. La somme estimée est indicative, et ne suffit pas à démontrer à elle seule une limite absolue des FPS.


## Quel est le coût des appels matériels sans exécution du CPU ?

Contrôle temporaire : enregistrer la séquence réelle d’Elite (`Tick`, `Read`, `Write`, fermeture des lectures directes, fin de frame et récupération audio), puis la rejouer depuis le même état. Le rejeu effectue les mêmes opérations dans le même ordre, sans décodage, compilation, dispatch natif ni calcul des instructions invitées. Les données lues, l’état matériel complet hors CPU, la vidéo et le PCM doivent correspondre avant de considérer sa durée exploitable. Le CPU reste présent pour recevoir les lignes d’interruption ; ses registres et son compteur ne sont pas exécutés pendant le rejeu. La boucle du lecteur et ses appels supplémentaires coûtent aussi du temps : ce contrôle ne constitue pas un nouveau mode d’émulation, ni une borne mathématique parfaite. Il doit déterminer si les appels matériels imposés par le raccordement actuel consomment déjà une grande partie du temps disponible pour environ 106 FPS.

| Rejeu matériel sans CPU | Images CRTC | Durée murale (s) | ms CPU par image | Équivalent images/s |
| --- | ---: | ---: | ---: | ---: |
| 1 | 32 | 0,494605 | 17,090 | 64,698 |
| 2 | 32 | 0,492747 | 19,531 | 64,942 |
| 3 | 32 | 0,523697 | 19,043 | 61,104 |
| 4 | 32 | 0,506639 | 16,602 | 63,161 |
| 5 | 32 | 0,474447 | 16,113 | 67,447 |
| 6 | 32 | 0,482674 | 15,137 | 66,297 |
| 7 | 32 | 0,507782 | 17,090 | 63,019 |
| 8 | 32 | 0,493579 | 16,113 | 64,833 |

Le contrôle a rejoué 2 555 970 opérations, dont 1 277 953 ticks, par passage de 32 images. Huit passages concordent : toutes les lectures, l'état matériel complet hors CPU, chaque image et chaque bloc PCM. Les instructions invitées, la compilation, le dispatcher natif et la synchronisation des registres CPU ne sont pas exécutés pendant le rejeu.

La boucle du lecteur, les validations de lecture et les listes de sortie ajoutent aussi du coût ; le résultat n'est donc pas une borne absolue de performance. Il démontre néanmoins que le parcours matériel demandé par le dynarec reste coûteux même après retrait du calcul des instructions. Les 61-67 images/s de ce contrôle ne sont pas un gain d'émulation et ne sont pas reportées dans le tableau FPS.

Les références consultées séparent ces responsabilités : `beebjit/timing.c`, `timing_advance_time()` et `timing_do_advance_time()`, décrémentent le compte à rebours puis ne traitent les timers qu'à leur échéance exacte ; `86Box/src/cpu/386_dynarec.c`, `exec386_common()`, borne son travail par `timer_target - tsc`. Cela ne permet pas de supprimer les effets vidéo ou VIA : le raccordement RML doit fournir un avancement matériel groupé respectant les mêmes observations. Ajouter une boucle de ticks à une nouvelle méthode ne reproduirait pas cette économie de travail.

Les instruments de rejeu sont temporaires. Aucun mode d'émulation sans CPU n'est conservé. Aucune correction matérielle, approximation vidéo ou modification du moteur commun n'a été appliquée pour produire ce contrôle.
Durée cumulée : 3.9761693 s pour 256 images, soit 64.3835764236699 images/s équivalentes ; coût CPU processus moyen 17.08984375 ms/image. La cible indicative de 106 FPS correspond à 9,434 ms/image.


Sources et banc restaurés après le contrôle ; reconstruction Debug sans erreur ni avertissement. Empreintes retrouvées : Chips BFAB3CF3D00212863C09979296CB05054F28A556FF61F15BD0CB4E2D9D29E56D ; Acorn BF39AF3A1842A3E37D8285BA14BD77169F36E63F375CFAC4E903816C3A9CECBC. Les instruments temporaires sont supprimés.


CRTC linéaire : 64 états complets concordent avec la version antérieure, dont 32 dynarec et 32 interpréteur, modes cassette RealTime/Direct. Vidéo, PCM et frontières CPU concordent. Les lectures de registre avant certaines captures vérifient le flush. Fenêtres réellement en attente avant capture : {"Dynarec":32,"Interpreter":32}.


### CRTC : comparaison après regroupement des caractères stables

| Passage | Moteur Debug | FPS | Ecart au controle A1 |
| --- | --- | ---: | ---: |
| B1 | Dynarec | 46.698 | -4.47 % |
| A1 | Dynarec | 48.885 | — |
| B2 | Dynarec | 48.782 | -0.21 % |
| C1 | Dynarec | 49.248 | 0.74 % |

### Décision du lot CRTC linéaire : retrait

| Version Debug dynarec | FPS | Écart au contrôle A1 |
| --- | ---: | ---: |
| A1 : contrôle conservé | 48,885 | — |
| B1 : qualification à chaque caractère | 46,698 | −4,47 % |
| B2 : répétition du même candidat | 48,782 | −0,21 % |
| C1 : qualification limitée aux caractères affichés sans curseur | 49,248 | +0,74 % |

Le lot n'apporte pas de gain significatif démontré et est retiré. Le premier candidat avait 64 états complets concordants et des fenêtres différées observées sur les 32 captures de chaque moteur. La version filtrée possède aussi 64 états complets concordants ; son assertion de couverture a cependant échoué parce que les observations étaient effectuées seulement en fin de frame, hors de ses fenêtres affichées. Ce relevé nul ne prouve pas une absence d'exécution de ce chemin. Aucune couverture en milieu de ligne de cette variante n'a été mesurée : le candidat n'est donc pas présenté comme validé exhaustivement. Aucune nouvelle variante de détail n'est poursuivie pour un écart inférieur à 1 %.

Les sources vidéo, la board et le banc antérieurs sont restaurés. Tous les codes proposés restent dans le document jusqu'au commit. Les chiffres ci-dessus ne modifient pas le tableau FPS de référence.

VIA par segments : 64 etats complets concordent, dont 32 dynarec et 32 interpreteur, cassette RealTime/Direct. Video, PCM, interruptions, phases et compteurs VIA concordent. Fenetres en attente avant capture : {"Dynarec":32,"Interpreter":32}.


### VIA : comparaison apres regroupement des periodes stables

| Passage Debug dynarec | Version | FPS | Ecart au controle associe |
| --- | --- | ---: | ---: |
| B1 | Candidat | 53.356 | 2.28 % |
| A1 | Controle | 52.166 | — |
| B2 | Candidat | 53.498 | 0.12 % |
| A2 | Controle | 53.436 | — |

Moyenne controle : 52.8010322009991 FPS ; candidat : 53.4268053967643 FPS ; ecart : 1.18515333825873 %. Variation entre A1 et A2 : 2.43436355648619 %. Le second candidat et le second controle sont pratiquement egaux. Le lot ne demontre pas de gain reproductible et est retire.

Les 64 etats complets concordent dans les deux moteurs CPU et les deux modes cassette, avec fenetres VIA effectivement en attente avant toutes les captures. Un second controle de 64 etats incluant la touche A appuyee au passage 3 puis relachee au passage 7 concorde aussi. Les lectures, ecritures, captures, changements d'entree, interruptions et phases de ces scenarios restent conformes ; ce resultat fonctionnel ne justifie pas de conserver un lot sans gain de vitesse demontre.

La qualification non mutante GetStableClockLimit, ses raccordements et les clocks differees sont retires des sources. Le code avant/apres reste dans les documents de correction jusqu'au commit. Cette experience ne modifie pas le tableau FPS de reference.
Retrait verifie : reconstruction Debug sans erreur ni avertissement ; DLL Chips et Acorn identiques aux binaires conserves avant les essais CRTC/VIA. Le banc preexistant est restaure et les instruments temporaires sont supprimes.


## Les cycles factures par l'IR correspondent-ils aux cycles du CPU ?

Une collecte temporaire compare, pour chaque appel NativeRuntime.Run, la difference du compteur Cpu.Cycles aux champs Executed et Committed retournes. Les instructions interpretees de rejonction, executees avant cet appel, ne sont pas incluses dans cette comparaison. Les compteurs CompilePhase et RunOnePhase completent les captures de blocs : une capture de phase ne passe pas par le compteur CapturedInstructionBlocks. Configuration : Debug dynarec, scene Elite conservee, chauffe de 10 s puis mesure de 30 s. La board d'origine est utilisee ; aucun budget limite n'est encore active et aucune correction de Common/Dynarec n'est appliquee.

La lecture du traducteur montre notamment que les branchements transmettent 2/3/4 cycles au helper mais ajoutent deux cycles a `_completedCycles`, et que les lectures indexees transmettent leur cycle supplementaire au helper. La collecte verifie la comptabilite effective avant d'utiliser un budget natif fini.
| Accounting | 52.308 | 333 | 1625 |

### Comptabilite native : releve avant correction

| Indicateur Debug dynarec | Valeur | Ecart / precision |
| --- | ---: | --- |
| Cycles CPU reels dans NativeRuntime.Run | 62797971 | reference |
| Cycles IR Executed | 59359212 | -3438759 cycles ; -5.476 % |
| Cycles IR Committed | 0 | champ releve, sans attribution de cause |
| Sessions natives | 9480 | appels Run, pas instructions x64 |
| Sessions avec ecart | 7849 | comparaison de chaque delta CPU a Executed |
| Deficit maximal sur une session | 2017 | depuis le demarrage, chauffe comprise |
| Surfacturation maximale observee | 0 | depuis le demarrage, chauffe comprise |
| Instructions invitees terminees en natif | 20379428 | instructions 6502, pas x64 |
| Captures de blocs d'instructions | 29 | pendant la mesure |
| Captures CompilePhase | 333 | pendant la mesure |
| Entrees RunOnePhase | 1625 | pendant la mesure |

Collecte sous compteurs : 52.3082375845482 FPS en 30.014393 s. Ce chiffre n'est pas un gain de performance. DLL Chips instrumentee : C317805DA3781A7E0B73AB63CF3162776F95564D2C50257DA4F7ECE3D959F8B6 ; Acorn : BF39AF3A1842A3E37D8285BA14BD77169F36E63F375CFAC4E903816C3A9CECBC.

Le relevé confirme une sous-facturation des cycles. Le budget actuel est quasi illimité ; les échéances physiques restent surveillées par les callbacks du frontend. Cette anomalie n'est donc pas présentée comme la cause mesurée de toute la lenteur, mais elle doit être corrigée avant de remplacer ces surveillances par le budget natif. Aucun défaut du moteur commun n'est établi par ce relevé. Les 333 captures de phase montrent aussi que compter seulement les 29 captures de blocs ne suffisait pas à décrire toute la traduction.

## Version conservee sur demande utilisateur

La version retenue est celle mesuree a 53,435988 FPS en Debug dynarec (controle Optimisation.Via.A2), frontend21, avec Chips BFAB3CF3D00212863C09979296CB05054F28A556FF61F15BD0CB4E2D9D29E56D et Acorn BF39AF3A1842A3E37D8285BA14BD77169F36E63F375CFAC4E903816C3A9CECBC.

La revision29 de comptabilite des cycles avait ete ecrite et compilee, mais n'avait pas encore ete validee fonctionnellement ni mesuree. Elle est retiree des sources sur la demande de conserver la version validee. Son code complet reste dans ce document jusqu'au commit, avec le releve de sous-facturation qui avait motive sa preparation. Les compteurs temporaires et le banc modifies sont egalement restaures. Les essais CRTC, VIA et fin de frame restent retires. Aucun commit n'est cree.

Conservation verifiee apres reconstruction : empreintes Chips et Acorn strictement identiques aux DLL du passage Optimisation.Via.A2 a 53,435988 FPS. Build sans erreur ni avertissement. Instruments de Frame.Current et captures temporaires supprimes ; documents et resultats compacts conserves.

