# SH7095 — profilage de fb36c32

## Résultats — 9 décembre 2026

**Production inchangée. Aucune optimisation appliquée.** Les rapports et traces sont conservés dans `artifacts/sh7095-profile-fb36c32/`.

### FPS sans instrumentation

| Configuration | Ancienne référence | Minimum | Moyenne (2 passages) | Maximum |
|---|---:|---:|---:|---:|
| Debug interpréteur | 24,61 | 23,221 | 23,494 | 23,767 |
| Debug dynarec x64 | 17,81 | 17,022 | 17,084 | 17,146 |
| Release interpréteur | 135,27 | 118,116 | 122,114 | 126,113 |
| Release dynarec x64 | 58,97 | 55,691 | 55,755 | 55,819 |

Écarts historiques : −4,54 / −4,08 / −9,72 / −5,45 %. Ils ne démontrent pas une régression : aucune comparaison A/B contemporaine des versions, dispersion notable en Release interpréteur. Les FPS des passages profilés ne sont pas utilisés.

### Protocole et intégrité

Space Harrier (USA), même checkpoint et entrées, machine complète sans interface, JIT tieré/PGO désactivés ; 120 images de chauffe, recharge, 30 images de chauffe, puis 600 mesurées en 30 fenêtres. Surface active 320 × 224, stride respecté.

Le checkpoint original `artifacts/sh7095-review-5f02770/game.state` reste intact. La copie de travail convertit seulement les deux contextes SH7095 v15/6520 octets en v16/6524 : signature 0x70950010 et ajout CPG `[6,1,0,0]`, aux anciens offsets 650607 et 657127. Chargement par le chargeur actuel.

**26 exécutions contrôlées** : 8 FPS, 12 captures, 4 comptages, 2 diagnostics TSC. Empreintes images, PCM, état et cycles identiques. Le PCM est silencieux : cela ne valide pas une scène audio non silencieuse.

- Images : `6636E10A268D795A1CE4F797B2A5548841FEC92B84D537E4CD77467573E5660C`.
- PCM : `C7B82D265703EB11DCAC479A2326B613EACE64A5C700B05164F3778A00F34295`.
- État v16 : `D76D24BDE90EF8B1D6DA09D9417BBD8E836004E6E97A6A206B45F29FC917079F`.
- Ticks maître/esclave : 470859556 / 470859552.

### Rapports exhaustifs et limites

`results/method-counts-<mode>.csv` couvre **410 définitions** SH7095 avec corps, hors initialiseurs statiques, CpuBus et classes imbriquées inclus. `functions-<mode>.csv` regroupe les surcharges en **401 fonctions** : appels, propre/cumul disponible, pourcentages, piles EventPipe et coût moyen calculable. `all-functions-*`, `categories-*`, `summary.json` et `native-timing-summary.csv` complètent la répartition globale. Les traces originales, métadonnées et journaux restent dans `profiles/`.

Les appels sont comptés séparément sur des copies instrumentées : entrées logiques managées, copies spécialisées comprises, pas nombre de CALL après inlining. Aucun temps instrumenté utilisé comme FPS ou CPU de référence. Les 456 correspondances par build dans `helper-map-*` permettent de rattacher les Nxxx aux méthodes originales ; ces helpers sont managés, pas du x64 invité.

AMD : couverture observée / CPU processus **60,60 / 54,46 / 75,54 / 62,63 %**, dans l'ordre du tableau FPS. Pas de redressement artificiel. `AMD_SelfSamplePercent` utilise les échantillons observés ; `AMD_SelfPercentProcessCpu` utilise le CPU processus. Le coût propre/appel est une estimation partielle, sensible à l'inlining. Une absence d'échantillon ne signifie pas un coût nul.

Cumuls AMD disponibles pour les interpréteurs. Si plusieurs alias correspondent à une fonction, le cumul regroupé est le maximum des composantes : **borne inférieure**, pas somme exacte. Les exports de graphes natifs AMD plantent, même sans modules système. L'inspection en lecture seule des bases ne permet pas une reconstruction fiable ; les cumuls natifs restent absents.

PerfView fournit les événements CLR/JIT mais **aucun échantillon CPU noyau** dans ces captures. EventPipe fournit 2439 / 3403 / 765 / 1096 piles : propres/cumulés en échantillons et pourcentages, sans millisecondes inventées depuis l'intervalle nominal. Les appels viennent du comptage distinct.

### CPU propre AMD observé (ms échantillonnées)

| Unité | Debug interpréteur | Debug dynarec | Release interpréteur | Release dynarec |
|---|---:|---:|---:|---:|
| SH7095 | 2771 | 2565 | 793 | 1187 |
| SH-2 générique | 1603 | 889 | 1276 | 701 |
| Bus 32X | 425 | 662 | 308 | 545 |
| Orchestration 32X | 3277 | 3417 | 545 | 767 |
| Vidéo/composition | 4213 | 4118 | 686 | 913 |
| Total, toutes catégories | 16163 | 19819 | 4072 | 7428 |

Le total inclut aussi compilation, dispatch mixte, autres composants Sega, runtime et symboles non résolus : détails dans les CSV. SH7095 représente **17,14 / 12,94 / 19,47 / 15,98 %** des échantillons observés.

### Principaux postes SH7095

| Fonction | Appels interpréteur | Appels dynarec | Propre Release interpréteur | Propre Release dynarec |
|---|---:|---:|---:|---:|
| TryMapFetch | 12 707 552 | 51 694 446 | 70 ms | 234 ms |
| CpuBus.CodeEpoch | voir CSV | 41 883 674 | voir CSV | 119 ms |
| CpuBus.CodeVersion | voir CSV | 23 049 633 | voir CSV | 95 ms |
| WaitStates | 45 893 828 | 26 425 901 | 158 ms | 130 ms |
| Execute | 12 707 552 | 12 707 552 | 63 ms | 102 ms |
| FindLine | 10 443 992 | 10 443 992 | 54 ms | 56 ms |
| SetDreq | 33 469 472 | 33 469 472 | 59 ms | 70 ms |

En Debug, `CpuBus.get_InstructionObservationEnabled` : **243 428 857 / 77 335 274 appels**, **783 / 367 ms** propres interpréteur/dynarec ; `get_UbcEnabled` : **347 / 104 ms**. `TryMapFetch` : **266 ms** en Debug dynarec.

Le groupe lent `AdvanceCyclesCore`, `SynchronizePeripherals`, `FRTSteps`, `NextFRT`, `Schedule`, `AdvanceDma` représente **119 ms** en Debug dynarec, contre 69 ms historiquement. Cette différence entre profils ne prouve pas une régression ; le groupe reste environ **0,33 % du CPU processus**. `AdvanceCycles` : 19 177 037 entrées, 36 ms propres, plus 14 ms dans son relais CpuBus.

### Dynarec et callbacks

**18 072 546 entrées de blocs**, **98 092 908 instructions natives**, soit **5,43 instructions/entrée**, et **5573 nouvelles compilations** sur 600 images. Le rapport entrées/nouvelles compilations vaut environ 3243 ; il ne constitue pas un taux exact de réutilisation.

Durée écoulée du compteur existant de construction des blocs : **2891,12 ms Debug / 1666,83 ms Release**, distincte du CPU propre et du JIT CLR. PerfView mesure seulement **1,82 / 1,79 / 0,87 / 1,17 ms** de JIT CLR dans les quatre modes.

Diagnostic TSC séparé avec `UseNativeTimingProfile` existant :

| Poste dans le payload instrumenté | Appels | Part Debug | Part Release |
|---|---:|---:|---:|
| Payload hors callbacks chronométrés | 18 072 546 entrées | 44,41 % | 55,02 % |
| Lecture | 9 420 049 | 20,18 % | 16,21 % |
| Écriture | 10 284 274 | 22,70 % | 20,94 % |
| Clock | 407 773 | 7,11 % | 2,57 % |
| Idle | 2 947 435 | 5,34 % | 5,03 % |
| Autres | 229 565 | 0,26 % | 0,23 % |

Callbacks : **55,59 % / 44,98 % du payload instrumenté**. Ticks TSC, instrumentation et préemptions incluses : ni cycles invités, ni ms CPU, ni pourcentage de toute la machine. Données brutes conservées.

EventPipe place environ 57 % / 70 % des feuilles natives dans `InvokeLeasedNativePayload` en Debug/Release : **poste mixte**, pas coût propre du x64 généré. Les plages relevées en fin de passage ne couvrent pas exhaustivement tous les blocs ayant vécu pendant la mesure. **Le coût propre complet du code généré et celui des seules transitions C#/x64 restent non isolables avec fiabilité.**

### Prochain lot proposé, non exécuté

1. Examiner les validations répétées TryMapFetch/CodeEpoch/CodeVersion et les contrôles d'observation UBC, sans retirer leurs garanties.
2. Pour le futur chantier SH-2, autorisé séparément : construction des blocs, granularité du dispatch, callbacks lecture/écriture, avec distinction compilation/exécution.
3. Le scheduler/FRT reste marginal ; aucun nouveau chantier à l'aveugle justifié.

Ce profil porte sur une scène, sans couverture de tous les modes matériels ni activité DMA/SCI représentative. Aucun changement Hyper-V ni compteur matériel requis. Aucun test fonctionnel général ou commit ajouté.

Production strictement inchangée. Quatre configurations Space Harrier : Debug/Release × interpréteur/dynarec x64. Même ROM, même scène et entrées, chauffe 120 images, recharge puis 30 images, 600 images mesurées, JIT tieré/PGO désactivés.

## Actions

- [x] Préparer le banc et les références
  - [x] Créer `artifacts/sh7095-profile-fb36c32/game/Game.csproj` et `Program.cs` : machine complète libérée en finally, empreintes des flux complets, temps CPU/QPC, marqueurs EventSource, compteurs existants et inventaire des plages x64 disponibles.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/game.state` : copie de la référence historique adaptée explicitement aux deux contextes CPG, après lecture des structures ; conserver l’original, vérifier le chargement actuel et les empreintes historiques des images/cycles.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/plain-Debug/Release` et `results/` : deux passages sans profileur par configuration, fenêtres, FPS et empreintes.
- [x] Captures séparées
  - [x] Créer `artifacts/sh7095-profile-fb36c32/Collect.ps1` et `profiles/AMD/` : quatre captures TBP avec métadonnées CLR/JIT et rapports propres/cumulés filtrés sur les 600 images ; aucune manipulation Hyper-V.
  - [x] Créer `game/Run.ps1` pour imposer les variables JIT au processus cible même après élévation et ajouter à `Collect.ps1` les quatre captures PerfView ETW dans `profiles/PerfView/` : attendre le processus élevé, CPU lorsque disponible, CLR/JIT, événements de bornage ; conserver les limites si les échantillons noyau ne sont pas fournis.
  - [x] Ajouter à `Collect.ps1` les quatre captures EventPipe dans `profiles/EventPipe/` : piles CPU et événements CLR/JIT avec bornage explicite.
- [x] Comptages distincts des profils
  - [x] Ajouter au banc deux passages dynarec séparés Debug/Release avec le diagnostic existant `UseNativeTimingProfile`, exporter payload/callbacks read/write/clock/idle en ticks TSC dans `results/native-timing-*` ; ne pas utiliser leurs FPS comme référence ni leurs ticks comme temps CPU propre.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/instrument/Instrument.csproj` et `Program.cs` : inventaire exhaustif des méthodes SH7095 et compteurs d’entrée sur copies d’assemblies uniquement, incluant CpuBus ; jamais dans les mesures FPS/CPU.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/counted-Debug/Release` et `results/counts-*` : quatre comptages, contrôle des empreintes, export de toutes les fonctions et limites de l’instrumentation.
- [x] Analyse complète
  - [x] Créer `artifacts/sh7095-profile-fb36c32/query/Query.csproj` et `Program.cs` : lecture seule des bases AMD via le DuckDB déjà installé, tentative de récupération des piles et temps cumulés lorsque l’export natif CLI plante ; exporter les requêtes/résultats utiles dans `results/` sans nouvelle capture.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/metadata/Metadata.csproj` et `Program.cs` : instanciation temporaire du même type de machine, export Debug/Release de NativeHelperMaps vers `results/helper-map-*`, sans rejouer les benchmarks ; relier les Nxxx aux méthodes d’origine avant d’attribuer les temps aux unités.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/analyze/Analyze.csproj` et `Program.cs` : extraire les piles EventPipe/ETW et durées JIT dans la zone mesurée ; exporter temps propres/cumulés et pourcentages sans confondre échantillons et appels.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/analyze/Summarize.ps1` : relier symboles dynamiques et abrégés aux origines vérifiées, joindre inventaires et comptages, expliciter les temps non isolables ; écrire les CSV et JSON de synthèse.
  - [x] Créer `artifacts/sh7095-profile-fb36c32/results/functions-*.csv`, `categories-*.csv` et `summary.json` : toutes les méthodes SH7095, appels réels disponibles, temps propres/cumulés, pourcentages et coût moyen calculable ; séparation SH7095, SH-2, bus 32X, callbacks et x64 natif avec attribution explicite ou limite documentée.
  - [x] Modifier ce document avec les quatre FPS, principaux postes CPU, comparaison historique, coûts non isolables et propositions pour le prochain lot, sans appliquer d’optimisation.
- [x] Nettoyage
  - [x] Supprimer `artifacts/sh7095-profile-fb36c32/game/`, `instrument/`, `analyze/`, `metadata/`, `query/`, `plain-Debug/Release`, `counted-Debug/Release` et `Collect.ps1` après exploitation ; conserver checkpoint, rapports, inventaires, plages natives, traces et journaux utiles.
  - [x] Modifier ce document avec la clôture et vérifier que le diff de production est vide, sans commit ni nouveaux tests fonctionnels.
