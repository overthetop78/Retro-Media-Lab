# Dynarec commun — gains, pertes et corrections

[Code du moteur](../../../../src/RetroMediaLab.Chips/Common/Dynarec/) · [Détail des mesures et des contrôles](../../../Asrta6.3-correction.md#references) · [Mesures par machine](../../emulations/Tests.Machines.FPS.Reference.md)

Les essais portent sur le code commun x64. La base Git est `40bec9730f` avec les changements locaux de chaque série. Les temps sont des médianes. Une variation négative indique un coût plus faible. Les lignes en octets mesurent la mémoire et ne prédisent pas le débit en jeu.

- **Compilation** — construction et optimisation de la même région. Neuf séries après chauffe, quatre graphes vérifiés avant et après. Les colonnes de mémoire portent sur les allocations par région.
- **Liaison** — un million de transitions par série. La cible provient de l’état. Le témoin utilise les pages, la variante une table indexée avec contrôle des bornes.
- **Entrée** — 32 768 passages par série. La protection des propriétaires est conservée entre deux passages et l’adresse courante est relue à chaque entrée.
- **Lecture** — 262 144 tours de 32 lectures de mots. Les deux versions vérifient le résultat, les bornes, les changements de page et les permissions.

Les séries de liaison et d’entrée suivent 13 alternances A/B/B/A. Les lectures comportent 18 séries par version. La compilation par niveaux de .NET est désactivée sur ces bancs. Les écarts marqués « à confirmer » ont des distributions qui se chevauchent.

**Instructions synthétiques sans puce.** Sur x64, la première série du 28 décembre 2026 utilise trois passages de chauffe puis neuf mesures. Chaque passage traite 1 048 560 valeurs de 32 bits. Le calcul répète une addition de 0x9E37 suivie d’un XOR avec 0x33221188. Le service C# incrémente un compteur indépendant. Le test de largeur applique le même masque aux 64 octets du bloc, 65 535 fois. Les résultats, le budget écoulé, le nombre d’appels et l’unique compilation sont vérifiés après chaque passage. Zéro octet alloué pendant les mesures. Les écarts comparent les formes de code d’un même moteur. Ils n’impliquent aucun changement de fréquence ni gain de FPS.

**Wide — retour des services x64.** [Émission des sorties](../../../../src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Emitters/Dynarec.X64.Control.cs) et [comparaison mémoire](../../../../src/RetroMediaLab.Chips/Common/Dynarec/Intel/Services/Assembly/Dynarec.Intel.Assembler.cs). Une comparaison de 64 bits teste les deux champs contigus. La sortie distingue ensuite la faute, le motif fourni par le service et le signal en attente. [Six cas de contrôle](../../../../tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Dynarec.Cache.Corrections.Tests.cs) vérifient la reprise avec l’état attendu, y compris si plusieurs motifs arrivent ensemble. Les 32 cas du banc passent dans chaque configuration.

Les colonnes Avant et Après de `Wide` utilisent la médiane de huit séries de neuf passages par version dans un même processus, en alternant A/B/B/A et B/A/A/B deux fois. La dernière colonne rappelle le premier essai en processus séparés, deux séries de neuf passages par version. Une variation sur un témoin sans appel révèle la dispersion. Cette modification est retenue pour la réduction reproductible du code émis. Aucune accélération générale démontrée. [Elite sur BBC Micro Model A](../../emulations/Acorn/BBC%20Micro%20Model%20A/BBC.Micro.ModelA.Tests.FPS.md) donne −1,70 % puis +0,24 % selon la phase.

**Destinations calculées sur x64.** Un XOR alterne entre la première et la dernière adresse valide de deux blocs compilés. Chaque passage enchaîne un million de sauts. La destination reste en registre après publication de l’adresse de reprise. Une rotation place les bits de mauvais alignement en tête de l’index pour les rejeter avec le contrôle des bornes. Le chargement indexé tient compte de la taille des pointeurs. Les tables paginées gardent un accès par niveau.

Même protocole alterné que pour `Wide`, trois passages de chauffe par série. Les colonnes de temps donnent les médianes de huit séries, puis le bilan indique le nombre de paires favorables, la taille du second bloc en octets et les durées minimale, moyenne et maximale des séries en ns. Aucun octet alloué sur le thread mesuré. Les 37 cas du banc passent en Debug et en Release, dont cinq contrôles des adresses, des changements de mode et des rejets hors limites ou mal alignés. Préfixes SHA-256 de Chips avant et après en Release `7F7F35ED750C` → `35F8E10CF657` et en Debug `3F454D98DFF2` → `FD0828FEDAD5`. La baisse du coût des sauts est locale. La dispersion sur 32 bits en Release empêche de conclure pour cette table.

**Sorties encore présentes sur les CPU de Saturn.** Dans `Sh2.Compilation.Builder.cs`, `Complete` utilise la continuation native seulement si `ChainedReadProfile` et `ChainEnabled` sont actifs avant l’échéance. `Sh2.Compilation.Advance.cs` vérifie ensuite IRQ, branche retardée, adresse du plan, marge temporelle et opcodes vivants. Le premier refus rejoint `AdvanceThroughBus`, qui appelle le service C# `AdvanceInstruction`. Le 68000 sonore de Saturn suit `SaturnScspHost` → `Mc68000` → `C68kInterface` → `C68k`. Les conditions de `M68000.Compilation.Advance.cs` concernent un autre moteur, `Cpu68000<TBus>`, et ne permettent pas d’expliquer son coût. Dans le moteur réellement raccordé, `C68k.Compilation.Builder.cs`, `Ret` débite les cycles puis appelle `DispatchNext` tant que le budget reste positif. `Complete` produit la sortie Stop. `C68k.Dynarec.Frontend.cs` conserve la session native pour la tranche entière et vérifie le résultat après son retour. Il faut relever les sorties propres à C68k et les refus des continuations SH‑2 avant d’attribuer leur fréquence au ralentissement Saturn.

**C68k, parcours des accès sur Saturn.** `C68k.Dynarec.Memory.cs` mappe directement le tampon courant des instructions et les tableaux de registres. `C68k.Compilation.Fetch.cs` lit ce tampon lorsque `FetchReady` est actif et utilise le service seulement quand cette vue est indisponible. Les données sonores suivent un autre parcours. Les services `ReadByte`, `ReadWord`, `ReadLong` et les écritures de `C68k.Dynarec.Services.cs` appellent les accès du CPU, puis `AfterService` vérifie le tampon et republie la position. Leur contrat déclare tous les champs lus et modifiés et la mémoire observable. Les callbacks de `Saturn.Scsp.Host.Sound.Cpu.cs` aboutissent à `Chip.ReadSoundBusByte/Word` et `Chip.WriteSoundBusByte/Word`. Il faut donc mesurer séparément les accès aux données et les lectures d’opcodes. L’absence de service à chaque fin d’instruction n’exclut pas un coût élevé des services mémoire. Aucune fréquence d’appel ni durée n’est déduite de cette lecture.

**Lecture de RAM sonore à reprendre.** `C68k.Compilation.Addressing.cs` émet un `CallValue` pour chaque lecture de données, même quand l’adresse appartient à la RAM. Dans `Scsp.Sound.Memory.Bus.cs`, les adresses de données masquées sur 24 bits et inférieures à `0x100000` lisent seulement `_soundRam`, avec le masque `SoundDataRamMask` et l’ordre des octets du tampon. Le cas au dernier octet du tableau reboucle au début. Les adresses suivantes passent par les registres SCSP. Le contrat public `ScspSoundMemory` fournit déjà la mémoire et distingue `FetchMask` de `DataMask`. Un chemin natif de lecture RAM doit être raccordé par la machine, appliquer le masque de données, préserver les mots à cheval et garder les registres sur le service. C68k ne doit acquérir aucune dépendance vers SCSP. Ce chemin direct de données n’existe pas actuellement. Sa présence potentielle dans la charge et son gain restent à mesurer avant conservation.

**Témoin C68k avant lecture RAM native.** Les dix cas de `C68k.Dynarec.Cache.Tests.cs` passent en Debug et Release. Le cas ajouté exécute `MOVE.L (A0),D0` sur deux mots séparés par la fin d’une RAM masquée. Les deux moteurs lisent les adresses 254 puis 256, conservent les 12 cycles attendus et retrouvent les nouvelles valeurs après modification de la RAM. Les autres cas contrôlent le changement de banque, le fetch externe, l’interruption pendant une lecture et l’opcode modifié pendant un accès. Ce résultat valide le témoin. Le raccordement des lectures RAM natives reste à implémenter.

**Tranches C68k déjà observées.** Le diagnostic historique `BoundRun`, Chips `1C7F0150DF27`, couvre 120 trames après le démarrage interprété. Le compteur sonore part de null, puis compte 373 841 entrées et autant de sorties Stop, pour 2 723 090 unités natives. Cela représente 3115,34 entrées par trame et 7,28 unités par entrée. Les 440 compilations et 373 sorties CodeMissing appartiennent à cette phase froide. Ce comptage quantifie des tranches courtes, pas des appels mémoire : le champ Service à zéro ne signifie pas que les callbacks de lecture n’ont pas été exécutés. Ce témoin précède les derniers changements. Il fournit une raison supplémentaire de mesurer séparément l’entrée native, les accès RAM et les callbacks avant de modifier leur raccordement.

**Entrées C68k et cache de disposition.** Le constructeur de `C68k.Dynarec.Frontend.cs` fournit déjà `boundState` et `boundServiceOwner` au runtime. La protection des propriétaires est donc conservée entre les tranches. En revanche, `ExecutePortable` appelle `NativeScalarLayout.For(this)` à chaque appel positif exécuté. `For`, dans `C68k.Dynarec.State.cs`, prend systématiquement le verrou statique `CacheGate`, même quand `_cached` est créé. La disposition est immuable après construction. Ce point justifie une comparaison ciblée d’un accès publié sans verrou sur le chemin chaud, avec conservation du verrou d’initialisation. Le comptage historique des entrées natives ne constitue pas un comptage exact de ces appels, car un appel externe peut exécuter plusieurs tranches. Aucune attente de verrou ni durée n’est démontrée par cette lecture.

**Cache de disposition C68k, mesure du témoin.** Appel réel de `NativeScalarLayout.For` par un délégué typé créé avant le chronométrage. Trois séries de chauffe, puis neuf séries. Les 11 contrôles passent en Debug et Release. Le résultat inclut le délégué et l’accès au cache avec son verrou. En appliquant, à titre d’estimation haute, les 3 115 entrées natives par trame du relevé historique à la médiane Release, on obtient environ 0,042 ms/trame. Ce calcul ne constitue pas un temps mesuré par trame et ne prouve aucune attente de verrou. Ce poste seul ne peut expliquer l’écart sonore historique de 1,440 ms/trame. Priorité aux accès de données et au coût complet des tranches.

**C68k, boucles de données avant raccordement RAM natif.** Les deux boucles exécutent MOVE.L puis BRA vers leur début. Le transfert entre registres consomme 14 cycles par tour, la lecture RAM 22 cycles. Le banc donne à chaque variante le budget correspondant pour comparer exactement 32 768 tours, trois fois pour chauffer puis neuf mesures. La lecture RAM appelle deux fois le callback de mot par tour et vérifie leur nombre. Les 14 cas du banc passent dans chaque configuration. Les colonnes comparent les moteurs courants et ne représentent pas une modification avant/après. Le callback RAM du banc est simple et ne reproduit pas tout le bus SCSP. Ces mesures ne sont pas des FPS.

**C68k, durée des tranches.** Même boucle MOVE.L entre registres puis BRA que le témoin précédent. Une mesure exécute 32 768 appels de trois tours (six instructions) ou trois appels de 32 768 tours. Le programme continue au même PC entre appels. Trois séries de chauffe et neuf mesures. Les 14 cas passent dans chaque configuration. Zéro allocation dans les séries chronométrées. L’unité est le temps par tour, y compris les entrées et sorties. Le cas court représente le coût de tranche, sans reproduire les accès matériels de Saturn. Ces lignes comparent les deux moteurs, pas une optimisation.

**Coût fixe des tranches courtes.** Le parcours courant est `C68k.ExecutePortable` → `PortableFrontend.ExecuteSlice` → `NativeRuntime.RunCore` → `Invoke`. Chaque tranche vérifie les propriétaires, la session, l’identité et les dimensions de l’état, entre dans le groupe d’exécution, trouve le domaine et l’entrée, vérifie la capacité des spills, protège la mémoire et l’arène, initialise le contexte natif puis appelle l’entrée du backend. Le retour vérifie le motif, récupère les signaux, ferme la session et libère les protections. Les références SafeHandle sont déjà conservées. `CollectRetired` parcourt la liste des pages retirées, sans verrou dans la méthode examinée. Les 81,005 ns/tour du témoin court incluent toutes ces étapes et six instructions par appel. Ils ne mesurent pas une attente de verrou. Un travail sur l’entrée commune doit conserver l’arrêt, la révocation des mappings, la durée de vie du code et la validité des propriétaires. Le contrôle de disposition à 13,48 ns n’explique qu’une fraction du surcoût. Aucun de ces garde-fous n’a été supprimé.

**Recherche d’entrée directement dans la table, expérience retirée.** Deux passages par version dans l’ordre B/A/A/B, neuf séries après trois chauffes. Les colonnes donnent les médianes de chaque passage et comparent la recherche par dictionnaire à la lecture de la table indexée. Les vérifications supplémentaires et les appels de cette lecture pénalisent les petites tranches en Debug. Les témoins longs varient aussi en Release. Les deux sources ont été rétablies exactement à leur contenu d’avant cette expérience. Aucun gain de FPS n’est attribué à cette variante.

**Origine des tranches courtes sur Saturn Legacy.** Dans `Saturn.Machine.cs`, en mode déciligne PAL et moteur SCSP Legacy, chaque itération donne 72 cycles au 68000, plus le report de 20 centicycles. Les SH‑2, le SCU, le SMPC et le CD s’exécutent entre deux de ces appels. Le mélangeur Legacy est appelé à la fin de chaque ligne. Les quelque 3 115 entrées par trame du témoin sont cohérentes avec ce découpage en dix parties par ligne. Le chemin `ExecuteSoundCycles`, limité par `CyclesUntilSample`, appartient à un autre parcours sonore et ne doit pas servir à expliquer le témoin Legacy. `C68kInterface.Sync` est vide ; le passage `SynchronizeSoundCpu` ne fournit donc pas une synchronisation supplémentaire du 68000 dans ce mode. Regrouper aveuglément les dix tranches déplacerait les observations de RAM partagée et les interruptions. Une réduction des entrées exige de traiter explicitement ces observations ou de réduire le coût de la session native.

**Lecture préalable du champ d’erreur, essai retiré.** Le témoin appelle réellement FaultSink.Take par un délégué créé hors mesure et vérifie aussi capture puis consommation unique. Trois chauffes et neuf séries d’un million. La variante évite Interlocked.Exchange quand Volatile.Read voit null. Les deux paires Release baissent, mais la seconde paire Debug augmente. Les coûts absolus restent de quelques ns. Le champ d’erreur a été rétabli à sa version antérieure pour ne pas accumuler cette optimisation mineure à effet incertain. Aucun gain machine annoncé.

**Limite des anciens profils Saturn.** `Profiling/Surcouts/Dynarec/Profile.Summary.json` date du 19 décembre 2026, en Debug, Chips `B986F6066E11`, avec 41 trames et 1,358 FPS. Le tableau associé classe `Jit.ExecutionEngine.RunNative`, qui appartient à l’ancien moteur, et `Monitor.Enter_Slowpath`. Le runtime courant s’appelle `NativeRuntime` et les passages Release `Dispatch` utilisent Chips `35F8E10CF657`. Les 52,08 % historiques sous Monitor ne permettent donc pas d’attribuer le coût courant à une attente de verrou. Les sondes `Routes`, déjà inscrites dans la fiche Saturn, restent l’attribution par unité disponible ; elles précèdent également les derniers changements. Un nouveau profil doit préciser l’empreinte des DLL, sa fenêtre après chauffe et la résolution du code natif avant toute conclusion sur le runtime actuel.

**Profil courant du 28 décembre.** Chips `35F8E10CF657`, état initial `94E420AEB745`, collecte EventPipe de 35 s démarrée après rejeu et chauffe. Le banc mesure 30 s puis attend la fin de la collecte. Le rapport global `topN` est dominé par `ExecutionWorker.MainLoop` (62,76 % exclusif) et les attentes du pool. `NativeRuntime.Invoke` représente 2,46 % exclusif de ce rapport global. Ces parts couvrent tous les threads et les attentes échantillonnées ; elles ne sont pas la répartition du CPU de l’émulation. Il reste à isoler le thread qui produit les trames et à vérifier la résolution du code natif. Trace et résumé conservés sous `artifacts/Tests_Machines/Sega/Saturn/Profiling/CurrentRuntime` pour cette exploitation.

**Piles du thread producteur courant.** La conversion Speedscope isole le thread 62920, seul porteur de `ManagedCore.RunFrame` dans cette trace. Les piles sous RunFrame représentent 30 000,784 ms échantillonnées ; `NativeRuntime.Invoke` y apparaît sur 21 135,555 ms, et le couple SH‑2 sur 20 854,769 ms. Ces durées sont inclusives et se recouvrent. Les marqueurs `CPU_TIME` et `UNMANAGED_CODE_TIME` dominent les feuilles. `Monitor.Enter_Slowpath` apparaît notamment sous Invoke pour les deux SH‑2. Ces piles ne prouvent pas une attente effective : le code natif généré n’a pas de méthodes .NET et peut interrompre la résolution. Le rapport `Threads.json` conserve les détails par thread. La prochaine vérification doit mesurer séparément l’entrée et la sortie d’arène, sans attribuer les 10 396 ms de piles sous Monitor à une contention réelle.

**Arène réelle, coût intrinsèque d’entrée et sortie.** Une arène de 64 Kio reste possédée pendant la mesure. Chaque paire Enter/Leave utilise les contrôles de propriétaire et les verrous courants ; aucune instruction invitée ni retrait de code n’intervient. Trois séries de chauffe et neuf séries mesurées. En Release, 32,480 ns par paire correspondraient à environ 0,101 ms/trame pour 3 115 entrées. Ce calcul rapproche deux protocoles différents et ne mesure aucune contention Saturn. Il ne justifie pas d’attribuer plusieurs millisecondes d’attente aux piles Monitor de la trace.

**Découpage du calcul dans le runtime commun.** Même frontend sans puce, même addition puis XOR, même état et même code compilé une fois. Le propriétaire est protégé pendant la durée du runtime. 98 304 opérations sont exécutées soit dans un seul Run, soit dans 16 384 Run de six opérations. Trois chauffes et neuf mesures ; les 33 contrôles passent dans les deux configurations. La différence divisée par le nombre d’entrées supplémentaires estime le coût fixe global, sans en attribuer la cause à une protection particulière. Les résultats restent locaux au banc.

**Lecture RAM C68k, variante en validation.** La fenêtre empruntée est fournie par Saturn via le contrat du bus. Le premier relevé isolé passe de 40,5365 à 15,7440 ns/tour en Release, de 109,0393 à 23,3185 en Debug. Les 24 cas passent dans les deux configurations. Le module Sega compile, et les neuf champs des 120 trames concordent avec les témoins historiques de chaque moteur. Le premier relevé machine `ReadRam`, Chips `9B0BAA9F06C4`, produit 2 673 trames en 30,0050 s. La comparaison appariée et les cas de mapping en cours de tranche restent à terminer.

Les prochains essais locaux du dynarec utilisent DebugOptimized. Les configurations des relevés historiques sont conservées et précisées au-dessus de chaque tableau.

## Compilation

Unité : µs/région.

- **Compilation · 1 simple** : Relevé 1 (Release, -6,31 %) : Réutilisation des blocs immuables et des segments de prédicats. Relevé 2 (Debug, -4,20 %) : Réutilisation des blocs immuables et des segments de prédicats.
- **Compilation · 96 simples** : Relevé 1 (Release, **+6,44 %**) : Hausse à confirmer. Chronométrer séparément les parcours du graphe simple et la reconstruction des listes. Relevé 2 (Debug, -3,17 %) : Réutilisation des blocs immuables et des segments de prédicats.
- **Compilation · 16 avec sorties** : Relevé 1 (Release, -0,77 %) : Faible écart. La diminution des allocations est mieux établie. Relevé 2 (Debug, **+4,27 %**) : Hausse à confirmer. Isoler la fusion des prédicats et les vérifications de sorties sur ce graphe.
- **Compilation · 96 avec sorties** : Relevé 1 (Release, -19,86 %) : Réutilisation des blocs immuables et des segments de prédicats. Relevé 2 (Debug, -12,40 %) : Réutilisation des blocs immuables et des segments de prédicats.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Compilation · 1 simple | 5,92 | 5,55 | 28,90 | 27,68 |
| Compilation · 96 simples | 263,11 | 280,05 | 1429,85 | 1384,57 |
| Compilation · 16 avec sorties | 147,86 | 146,71 | 703,04 | 733,05 |
| Compilation · 96 avec sorties | 1375,19 | 1102,05 | 5087,48 | 4456,55 |

## Liaison

Unité : ns/liaison.

- **Liaison · 65 536 cases** : Relevé 1 (Release, −52,93 %) : Table indexée plus rapide sur 26/26 paires. Conserver les pages pour les domaines dispersés. Relevé 2 (Debug, −56,13 %) : Table indexée plus rapide sur 26/26 paires. Conserver les pages pour les domaines dispersés.
- **Liaison · 131 073 cases** : Relevé 1 (Release, −53,59 %) : Table indexée plus rapide sur 25/26 paires. Conserver les pages pour les domaines dispersés. Relevé 2 (Debug, −51,05 %) : Table indexée plus rapide sur 26/26 paires. Conserver les pages pour les domaines dispersés.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Liaison · 65 536 cases | 1,840 | 0,866 | 1,712 | 0,751 |
| Liaison · 131 073 cases | 1,868 | 0,867 | 1,763 | 0,863 |

## Entrée native

Unité : ns/entrée.

- **Entrée native** : Relevé 1 (Release, −12,20 %) : 20/26 paires plus rapides. Utiliser uniquement avec des propriétaires stables. Relevé 2 (Debug, −4,99 %) : 16/26 paires plus rapides. Utiliser uniquement avec des propriétaires stables.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Entrée native | 184,29 | 161,81 | 819,72 | 778,82 |

## Lecture

Unité : ns/mot.

- **Lecture · adresse constante** : Relevé 1 (Release, -37,67 %) : Déplacement intégré et page relue à chaque accès. Relevé 2 (Debug, -38,37 %) : Déplacement intégré et page relue à chaque accès.
- **Lecture · adresse calculée** : Relevé 1 (Release, -12,75 %) : Contrôle direct de la longueur autorisée. Relevé 2 (Debug, -9,57 %) : Contrôle direct de la longueur autorisée.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Lecture · adresse constante | 0,93 | 0,58 | 0,94 | 0,58 |
| Lecture · adresse calculée | 1,23 | 1,08 | 1,25 | 1,13 |

## Calcul

Unité : ns/pas.

- **Calcul · 1 à 16 pas par bloc** : Relevé 1 (Release, -50,03 %) : Code de 168 à 378 octets. Réutiliser le code du bloc jusqu’à une échéance observable. Relevé 2 (Debug, -37,40 %) : Code de 168 à 378 octets. Réutiliser le code du bloc jusqu’à une échéance observable.
- **Calcul · appel à chaque pas** : Relevé 1 (Release, +866,42 %) : Code de 378 à 3312 octets. Le service incrémente un compteur. Sortir les traitements d’exception du chemin fréquent. Relevé 2 (Debug, +1057,02 %) : Code de 378 à 3312 octets. Le service incrémente un compteur. Sortir les traitements d’exception du chemin fréquent.
- **Calcul · 16 appels à 1 par bloc** : Relevé 1 (Release, -89,58 %) : Code de 3312 à 552 octets. Applicable si les résultats intermédiaires ne sont pas observables. Relevé 2 (Debug, -89,65 %) : Code de 3312 à 552 octets. Applicable si les résultats intermédiaires ne sont pas observables.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Calcul · 1 à 16 pas par bloc | 0,8692 | 0,4343 | 0,6926 | 0,4335 |
| Calcul · appel à chaque pas | 0,4343 | 4,1973 | 0,4335 | 5,0162 |
| Calcul · 16 appels à 1 par bloc | 4,1973 | 0,4374 | 5,0162 | 0,5192 |

## XOR

Unité : ns/mot de 32 bits.

- **XOR · 16 mots de 32 bits à 8 de 64** : Relevé 1 (Release, -36,11 %) : Code de 356 à 316 octets. Préserver les frontières d’accès et vérifier que les deux mots sont indépendants. Relevé 2 (Debug, -37,53 %) : Code de 356 à 316 octets. Préserver les frontières d’accès et vérifier que les deux mots sont indépendants.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| XOR · 16 mots de 32 bits à 8 de 64 | 0,1754 | 0,1121 | 0,1759 | 0,1099 |

## Wide

Unité : ns/pas.

- **Wide · 16 appels** : Relevé 1 (Release, -4,75 %) : 6/8 paires plus rapides. Code de 3312 à 2784 octets. Processus séparés 4,1219 à 4,6699 (+13,29 %). Relevé 2 (Debug, -1,18 %) : 2/8 paires plus rapides. Code de 3312 à 2784 octets. Processus séparés 4,8921 à 5,7448 (+17,43 %).
- **Wide · 1 appel** : Relevé 1 (Release, +0,99 %) : 4/8 paires plus rapides. Code de 552 à 519 octets. Processus séparés 0,4480 à 0,6386 (+42,55 %). Relevé 2 (Debug, -22,18 %) : 4/8 paires plus rapides. Code de 552 à 519 octets. Processus séparés 0,4976 à 0,5502 (+10,58 %).
- **Wide · 16 pas sans appel** : Relevé 1 (Release, +0,57 %) : 3/8 paires plus rapides. Témoin inchangé. Processus séparés 0,4348 à 0,4378 (+0,69 %). Relevé 2 (Debug, +1,11 %) : 3/8 paires plus rapides. Témoin inchangé. Processus séparés 0,4347 à 0,4393 (+1,04 %).
- **Wide · 1 pas sans appel** : Relevé 1 (Release, -2,07 %) : 5/8 paires plus rapides. Témoin inchangé. Processus séparés 0,8519 à 0,7012 (-17,69 %). Relevé 2 (Debug, +0,32 %) : 4/8 paires plus rapides. Témoin inchangé. Processus séparés 0,6928 à 0,7016 (+1,27 %).
- **Wide · XOR sur 32 bits** : Relevé 1 (Release, -4,26 %) : 6/8 paires plus rapides. Témoin inchangé. Processus séparés 0,1796 à 0,2092 (+16,49 %). Pic de 272 octets. Relevé 2 (Debug, +0,19 %) : 4/8 paires plus rapides. Témoin inchangé. Processus séparés 0,1760 à 0,2247 (+27,69 %).
- **Wide · XOR sur 64 bits** : Relevé 1 (Release, +32,00 %) : 3/8 paires plus rapides. Témoin inchangé. Processus séparés 0,1082 à 0,1649 (+52,33 %). Pic de 272 octets. Relevé 2 (Debug, -7,62 %) : 6/8 paires plus rapides. Témoin inchangé. Processus séparés 0,1275 à 0,1097 (-13,95 %).

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Wide · 16 appels | 4,3796 | 4,1714 | 5,0268 | 4,9673 |
| Wide · 1 appel | 0,5115 | 0,5165 | 0,6327 | 0,4924 |
| Wide · 16 pas sans appel | 0,4347 | 0,4372 | 0,4346 | 0,4394 |
| Wide · 1 pas sans appel | 1,1800 | 1,1556 | 0,6572 | 0,6593 |
| Wide · XOR sur 32 bits | 0,2897 | 0,2773 | 0,1761 | 0,1764 |
| Wide · XOR sur 64 bits | 0,1216 | 0,1605 | 0,1176 | 0,1087 |

## Saut calculé

Unité : ns/saut.

- **Saut calculé · index de 1 701 cases · pas 2** : Relevé 1 (Release, -34,54 %) : 7/8, 241 à 204 octets. 0,866 / 1,114 / 1,513 à 0,647 / 0,760 / 0,981. Relevé 2 (Debug, -20,24 %) : 7/8, 241 à 204 octets. 0,876 / 1,308 / 1,694 à 0,649 / 0,949 / 1,210.
- **Saut calculé · index de 65 536 cases · pas 2** : Relevé 1 (Release, -37,04 %) : 7/8, 228 à 204 octets. 0,901 / 1,166 / 1,919 à 0,647 / 0,795 / 1,281. Relevé 2 (Debug, -47,56 %) : 8/8, 228 à 204 octets. 0,869 / 1,331 / 1,738 à 0,652 / 0,790 / 1,108.
- **Saut calculé · index de 131 073 cases · pas 2** : Relevé 1 (Release, -32,44 %) : 8/8, 241 à 204 octets. 0,868 / 0,978 / 1,105 à 0,647 / 0,650 / 0,655. Relevé 2 (Debug, -38,43 %) : 6/8, 241 à 204 octets. 0,920 / 1,203 / 1,627 à 0,652 / 0,845 / 1,251.
- **Saut calculé · pages sur 16 bits · pas 1** : Relevé 1 (Release, -17,41 %) : 8/8, 244 à 228 octets. 1,102 / 1,349 / 1,648 à 0,870 / 1,066 / 1,211. Relevé 2 (Debug, -19,39 %) : 8/8, 244 à 228 octets. 1,081 / 1,101 / 1,191 à 0,866 / 0,896 / 1,040.
- **Saut calculé · pages sur 32 bits · pas 2** : Relevé 1 (Release, -2,44 %) : 6/8, 312 à 268 octets. 1,849 / 2,220 / 3,047 à 1,356 / 1,775 / 2,046. Écart à confirmer. Relevé 2 (Debug, -38,71 %) : 8/8, 312 à 268 octets. 1,828 / 1,881 / 2,018 à 1,109 / 1,148 / 1,203.
- **Saut calculé · pages sur 64 bits · pas 1** : Relevé 1 (Release, -28,29 %) : 8/8, 372 à 323 octets. 3,116 / 3,229 / 3,452 à 2,107 / 2,335 / 2,927. Relevé 2 (Debug, -28,72 %) : 8/8, 372 à 323 octets. 3,131 / 3,275 / 3,463 à 2,183 / 2,333 / 2,492.
- **Saut calculé · [NiGHTS, Saturn](../../emulations/Sega/Saturn/Saturn.Tests.FPS.md)** : Relevé 1 (Release, −5,39 %) : B/A/A/B, deux passages de 30 s par version. Les 120 trames contrôlées concordent. L’écart de 4,9641 ms/trame face à l’interpréteur demeure.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Saut calculé · index de 1 701 cases · pas 2 | 1,07795 | 0,70565 | 1,28335 | 1,02355 |
| Saut calculé · index de 65 536 cases · pas 2 | 1,08220 | 0,68140 | 1,42895 | 0,74930 |
| Saut calculé · index de 131 073 cases · pas 2 | 0,96230 | 0,65015 | 1,15860 | 0,71330 |
| Saut calculé · pages sur 16 bits · pas 1 | 1,31795 | 1,08845 | 1,08700 | 0,87620 |
| Saut calculé · pages sur 32 bits · pas 2 | 2,00245 | 1,95360 | 1,84955 | 1,13355 |
| Saut calculé · pages sur 64 bits · pas 1 | 3,19410 | 2,29045 | 3,26670 | 2,32855 |
| Saut calculé · [NiGHTS, Saturn](../../emulations/Sega/Saturn/Saturn.Tests.FPS.md) | 12,6014 | 11,9221 | — | — |

## Cache de disposition C68k

Unité : ns/appel.

- **Cache de disposition C68k · témoin** : Relevé 1 (Release) : 9 séries de 1 000 000 appels, min 8,3633, max 16,0565. Identité contrôlée, zéro allocation. Relevé 2 (Debug) : 9 séries de 1 000 000 appels, min 16,6268, max 22,9007. Identité contrôlée, zéro allocation.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Cache de disposition C68k · témoin | 13,4804 | — | 19,4368 | — |

## C68k

Unité : ns/tour.

- **C68k · MOVE.L registre + BRA** : Relevé 1 (Release, -20,009 %) : Avant = interpréteur, après = dynarec. 9 séries de 32 768 tours. Relevé 2 (Debug, -93,651 %) : Avant = interpréteur, après = dynarec. 9 séries de 32 768 tours.
- **C68k · MOVE.L RAM + BRA** : Relevé 1 (Release, -10,602 %) : Avant = interpréteur, après = dynarec. 9 séries de 32 768 tours. Relevé 2 (Debug, -25,568 %) : Avant = interpréteur, après = dynarec. 9 séries de 32 768 tours.
- **C68k · tranches de 3 tours** : Relevé 1 (Release, 465,479 %) : MOVE.L registre puis BRA. Avant = interpréteur, après = dynarec. Identité des cycles et du PC vérifiée. Relevé 2 (Debug, 241,894 %) : MOVE.L registre puis BRA. Avant = interpréteur, après = dynarec. Identité des cycles et du PC vérifiée.
- **C68k · tranches de 32768 tours** : Relevé 1 (Release, 59,719 %) : MOVE.L registre puis BRA. Avant = interpréteur, après = dynarec. Identité des cycles et du PC vérifiée. Relevé 2 (Debug, -92,612 %) : MOVE.L registre puis BRA. Avant = interpréteur, après = dynarec. Identité des cycles et du PC vérifiée.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| C68k · MOVE.L registre + BRA | 14,627 | 11,700 | 123,956 | 7,870 |
| C68k · MOVE.L RAM + BRA | 20,639 | 18,451 | 119,070 | 88,626 |
| C68k · tranches de 3 tours | 14,325 | 81,005 | 116,225 | 397,367 |
| C68k · tranches de 32768 tours | 7,579 | 12,104 | 96,514 | 7,131 |

## Recherche directe

Unité : ns/tour.

- **Recherche directe · 3 tours/tranche · retirée** : Relevé 1 (Release, -4,532 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug. Relevé 2 (Release, -16,330 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug. Relevé 3 (Debug, 6,584 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug. Relevé 4 (Debug, 27,918 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug.
- **Recherche directe · 32768 tours/tranche · retirée** : Relevé 1 (Release, 0,837 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug. Relevé 2 (Release, -25,533 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug. Relevé 3 (Debug, 5,173 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug. Relevé 4 (Debug, -17,544 %) : 33 contrôles réussis. Variante supprimée à cause de la régression des tranches courtes en Debug.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 | Référence 3 | Résultat 3 | Référence 4 | Résultat 4 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Recherche directe · 3 tours/tranche · retirée | 92,212 | 88,033 | 116,283 | 97,294 | 381,342 | 406,450 | 377,805 | 483,279 |
| Recherche directe · 32768 tours/tranche · retirée | 7,050 | 7,109 | 10,773 | 8,022 | 7,197 | 7,569 | 8,593 | 7,085 |

## Lecture du champ d’erreur vide

Unité : ns/appel.

- **Lecture du champ d’erreur vide · retirée** : Relevé 1 (Release, -27,3382 %) : A/B/B/A, 9 millions d’appels mesurés par passage. 32 contrôles réussis, reprise de faute incluse. Relevé 2 (Release, -46,0648 %) : A/B/B/A, 9 millions d’appels mesurés par passage. 32 contrôles réussis, reprise de faute incluse. Relevé 3 (Debug, -27,8043 %) : A/B/B/A, 9 millions d’appels mesurés par passage. 32 contrôles réussis, reprise de faute incluse. Relevé 4 (Debug, 17,7147 %) : A/B/B/A, 9 millions d’appels mesurés par passage. 32 contrôles réussis, reprise de faute incluse.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 | Référence 3 | Résultat 3 | Référence 4 | Résultat 4 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Lecture du champ d’erreur vide · retirée | 2,1929 | 1,5934 | 2,5234 | 1,3610 | 6,5238 | 4,7099 | 5,0811 | 5,9812 |

## Entrée et sortie d’arène

Unité : ns/paire.

- **Entrée et sortie d’arène · aucune retraite** : Relevé 1 (Release) : 9 séries de 1 000 000 paires, min 26.0604, max 37.2481. 32 contrôles réussis. Relevé 2 (Debug) : 9 séries de 1 000 000 paires, min 48.9129, max 67.5416. 32 contrôles réussis.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Entrée et sortie d’arène · aucune retraite | 32,4800 | — | 50,6943 | — |

## Runtime commun

Unité : ns/opération.

- **Runtime commun · 1 entrée à 16 384 entrées** : Relevé 1 (Release, +2757,6587 %) : Même résultat sur 98 304 opérations. Surcoût estimé 205,51 ns par entrée supplémentaire. Relevé 2 (Debug, +11964,5571 %) : Même résultat sur 98 304 opérations. Surcoût estimé 945,68 ns par entrée supplémentaire.

| Élément mesuré | Référence 1 | Résultat 1 | Référence 2 | Résultat 2 |
|---|---:|---:|---:|---:|
| Runtime commun · 1 entrée à 16 384 entrées | 1,2421 | 35,4940 | 1,3173 | 158,9315 |


## Mémoire et taille du code

- **Allocations · 1 simple (Debug et Release)** : avant 17,1, après 14,4 ko/région (-15,46 %). Même graphe optimisé. Les blocs inchangés restent partagés.
- **Allocations · 96 simples (Debug et Release)** : avant 997,4, après 643,9 ko/région (-35,44 %). Même graphe optimisé. Les blocs inchangés restent partagés.
- **Allocations · 16 avec sorties (Debug et Release)** : avant 574,0, après 299,6 ko/région (-47,80 %). Même graphe optimisé. Les blocs inchangés restent partagés.
- **Allocations · 96 avec sorties (Debug et Release)** : avant 3383,9, après 1710,1 ko/région (-49,46 %). Même graphe optimisé. Les blocs inchangés restent partagés.
- **Tables · trois domaines (Release)** : avant 1 077 248, après 2 621 456 octets (+143,35 %). Limiter la table dense aux domaines où les indices sont bornés et suffisamment occupés.
- **Corps natifs · trois domaines (Release)** : avant 9 504 844, après 8 850 340 octets (-6,89 %). La réduction du code compense une partie de la table.
- **Tables et corps · trois domaines (Release)** : avant 10 582 092, après 11 471 796 octets (+8,41 %). Surcoût net de 889 704 octets sur les trois domaines mesurés. Vérifier l’occupation avant toute extension.
- **Descripteur de lecture (x64)** : avant 24, après 32 octets/page (**+33,33 %**). Huit octets de plus par page. Mesurer la mémoire résidente des grandes cartographies avant de généraliser la vue.
- **Wide · 16 appels (Debug et Release)** : avant 3312, après 2784 octets de code (-15,94 %). Un contrôle de retour commun économise 33 octets par appel sur ces blocs.
- **Wide · 1 appel (Debug et Release)** : avant 552, après 519 octets de code (-5,98 %). Un contrôle de retour commun économise 33 octets par appel sur ces blocs.

## ARM26 / A3000 — Lemmings, niveau complet

Commit `c943e2b9bd`. Un seul rejeu dynarec DebugOptimized depuis `A3000.Lemmings.Scene.context`, mêmes 40 commandes, cadence 99, quatre creuseurs, 100 % sauvés. Les 2 840 trames retrouvent le contexte final `9827B9D2A6405B5B85141DDFBDD953776BD8E692F7982B0C06F9C3E3607123DF`. Le script unique `artifacts/Tests_Machines/Acorn/Acorn A3000/Benchmarks/A3000.Lemmings.Profile.ps1` collecte simultanément le circuit entier ; aucune mesure isolée de puce ni nouveau rejeu par ligne. Synthèse dans `Results/A3000.Lemmings.Profile.json` du banc A3000.

Temps estimés par échantillonnage EventPipe, 2 054 intervalles de piles pendant les actions du niveau. Les lignes « pile » se recouvrent et ne s'additionnent pas. Le point d'entrée natif visible masque environ 22,904 s : cette durée ne prouve pas que le moteur commun consomme seul ce temps, ni que les rappels matériels sont gratuits. Les temps non isolés restent absents. Ce passage instrumenté ne démontre aucun gain ou recul par rapport aux FPS sans profilage.

**Relevé natif en administrateur.** Même contexte, mêmes actions et mêmes 2 840 trames, contexte final identique. Un échantillonneur externe relève le PC Windows x64 du seul thread propriétaire, avec reprise immédiate garantie en `finally`. Les bornes de l'arène native ARM26 et les modules chargés permettent d'identifier le code généré et le CLR ; WPR collecte uniquement les noms et plages des méthodes JIT. Les premières collectes d'échantillons noyau, ayant perdu des événements, ont été rejetées. La collecte finale compte **1 928 adresses**, **aucun événement ETW perdu**, **2,96 % d'adresses non résolues**. Script : `A3000.Lemmings.Profile.ps1 -Native`, lancé en administrateur depuis le banc ; synthèse : `Results/A3000.Lemmings.Native.Profile.json`.

La nouvelle colonne estime le temps **exclusif** à partir de la part des adresses relevées et de la durée du niveau. L'intervalle moyen observé est 12,175 ms ; les petites catégories sont peu échantillonnées. L'inlining attribue les instructions au corps JIT contenant le code intégré. La fenêtre de collecte déborde d'environ 33 ms de synchronisation et d'export hors chronomètre sur l'ensemble du niveau. Cette méthode diffère des piles inclusives du relevé 1 : les différences ne représentent pas des gains de performances. Les catégories exclusives globales s'additionnent, leurs détails de fonctions ne doivent pas être ajoutés une seconde fois.

Le travail auparavant masqué se trouve principalement dans **la carte et ses bus (34,0 %)**, **l'ARM26 C# (22,9 %)** et **le VIDC (16,7 %)**. Le code généré occupe environ **5,3 %**, le runtime CLR **4,3 %** ; la fonction `AdvanceMasterTicks` seule représente **21,3 %**, `BeginInstruction` **11,6 %**. Ces parts désignent les postes de ce passage dynarec ; elles ne mesurent pas encore leur contribution à l'écart avec l'interpréteur.

Les compteurs existants activés avec `RmlDynarecCounters=true` donnent **4 255 installations, 4 255 compilations, 53 188 entrées runtime et 60 157 sorties `CodeMissing`**, dont 55 972 reprises vers du code déjà installé. Pas d'invalidation ni d'éviction supplémentaire sur le niveau. Le chemin `NativeRuntime.Install` calcule l'empreinte exactement une fois avant l'accès au cache, soit **4 255 empreintes de région** ; la recherche d'une liaison existante n'en recalcule pas. Le SHA-256 reçoit les valeurs par appels de huit octets dans `FingerprintWriter.Number`. Aucun changement du moteur ni gain mesuré à ce stade.

| Élément | Mesure initiale | Lemmings · relevé 1 | Lemmings · relevé natif exclusif | IOC + VIDC · relevé natif |
|---|---|---:|---:| ---: |
| Niveau entier | Durée écoulée · s | 24,381 | 23,440 | 21,707 |
| Niveau entier | Durée écoulée · ms/trame | 8,585 | 8,253 | 7,643 |
| Exécution native et rappels non résolus | `NativeRuntime.Invoke`, fonction visible seule · ms/trame | ≈ 8,065 | — | — |
| Carte et bus | ms/trame | — | ≈ 2,808 | ≈ 2,829 |
| ARM26 C# | Pile complète initialement · ms/trame | ≈ 8,576 | ≈ 1,888 | ≈ 1,698 |
| Début d'instruction | `BeginInstructionService`, pile initialement · ms/trame | ≈ 0,035 | ≈ 0,274 | ≈ 0,279 |
| Traitement du début d'instruction | `BeginInstruction` seul · ms/trame | — | ≈ 0,959 | ≈ 0,866 |
| Code généré ARM26 | ms/trame | — | ≈ 0,437 | ≈ 0,401 |
| Gestion C# du dynarec | Hors empreintes et IR · ms/trame | — | ≈ 0,086 | ≈ 0,068 |
| Empreintes des régions | Pile initialement · ms/trame | ≈ 0,386 | ≈ 0,060 | ≈ 0,021 |
| Optimisation IR | Pile initialement · ms/trame | ≈ 0,060 | ≈ 0,030 | ≈ 0,034 |
| Horloge machine | `AdvanceMasterTicks`, pile initialement · ms/trame | ≈ 0,055 | ≈ 1,759 | ≈ 1,921 |
| DMA machine | `StartDma` seul · ms/trame | — | ≈ 0,342 | ≈ 0,220 |
| VIDC | Pile initialement · ms/trame | ≈ 0,026 | ≈ 1,378 | ≈ 0,946 |
| MEMC | Pile initialement · ms/trame | ≈ 0,0005 | ≈ 0,094 | ≈ 0,101 |
| IOC | Pile initialement · ms/trame | ≈ 0,004 | ≈ 0,390 | ≈ 0,393 |
| Clavier | Pile initialement · ms/trame | ≈ 0,002 | ≈ 0,034 | ≈ 0,025 |
| Lecteur disquette | ms/trame | — | ≈ 0,390 | ≈ 0,384 |
| Contrôleur WD177x | ms/trame | — | ≈ 0,026 | ≈ 0,017 |
| CMOS | Temps individuel | Non isolé | Non isolé | Non isolé |
| Runtime CLR | ms/trame | — | ≈ 0,351 | ≈ 0,422 |
| Autres méthodes identifiées | ms/trame | — | ≈ 0,039 | ≈ 0,055 |
| Non résolu | ms/trame | — | ≈ 0,244 | ≈ 0,249 |

Relevé après IOC/couleur VIDC : DebugOptimized sans compteurs, même rejeu complet, 2 840 trames en 21,707 s, contexte final identique. 1 810 adresses du thread propriétaire, aucun événement ETW perdu, 3,26 % non résolus. Les catégories exclusives globales s'additionnent ; les détails de fonctions en sont des sous-ensembles. Le relevé natif précédent utilisait les compteurs diagnostiques : ne pas en déduire un gain global par simple comparaison des durées profilées. Les gains sont calculés séparément sur les passages non instrumentés alternés. Synthèse après : `Results/A3000.Lemmings.Native.Profile.json` ; synthèse avant et passages de comparaison conservés dans `Results/A3000.Lemmings.Optimisations.json` du banc.

Comparaison VIDC A/B/B/A sans instrumentation : IOC seul, puis IOC + couleur directe, deux passages par moteur. Durées moyennes par niveau : interpréteur 18,332674 s et 18,401689 s (−0,38 % de cadence, non concluant face à la dispersion) ; dynarec 22,254133 s et 20,406048 s (+9,06 %). Même état final à chaque passage. FullOpts sans PGO : `PixelClock` inchangé, 488 octets, appelant toujours `DrawPixel` ; ce dernier passe de 428 à 154 octets avec séparation du monochrome. Cela ne démontre pas une identité du comportement PGO. L'essai de compteurs d'horloge est retiré faute de gain reproductible ; MEMC n'est pas modifié.
