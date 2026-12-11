# Références Mega Drive — révisions, FM et coûts CPU

But : valider la restitution FM dans la machine complète, repérer des coûts à examiner dans de futurs audits et conserver les références. Aucun correctif ni variante supplémentaire de CPU, PSG, VDP, bus, I/O ou circuit analogique ne fait partie de ce lot. Les identifiants physiques du document fourni sont des indications documentaires, pas des variantes effectivement émulées ni une validation matérielle indépendante.

## Travail demandé

- [x] Réaliser les quatre campagnes séquentielles, sans tests par révision.
  - [x] Conserver le document fourni dans `MegaDrive-revisions-audit.md` et définir ici le périmètre et le protocole.
  - [x] Modifier temporairement `AudioStateSourceTests.cs` : une seule méthode de test parcourt les 18 révisions × 2 moteurs ; configuration obtenue via le véritable ManagedCore, variante FM automatique ; machine neuve et Dispose en finally pour chaque configuration ; sauvegardes Green Hill existantes par moteur.
  - [x] Ajouter à cette méthode une phase de profilage distincte des mesures FPS : un représentant de chaque profil réellement distinct, marqueurs EventSource, capture dotnet-trace externe fermée et attendue en finally. Aucun changement de production.
  - [x] Exécuter Debug interpréteur puis Debug dynarec x64, Release interpréteur puis Release dynarec x64 : 36 résultats par processus, quatre lancements de tests au total ; compilation initiale pour chaque build, puis réutilisation des assemblies.
  - [x] Modifier ce document et `MegaDrive-revisions-mesures.jsonl` dès chaque résultat : FPS min/moy/max, compteur PCM/images/cycles, variante FM et paramètres effectifs, mode CPU et CPU total du thread. Ne pas inventer d’attribution par puce à partir des FPS.
  - [x] Créer temporairement `artifacts/megadrive-revisions/analyse-profils.ps1` pour convertir les captures en résultats CPU propres/inclusifs par composant et fonctions, avec nombres d’échantillons, parts non attribuées et limites des dynarecs natifs ; conserver les résultats utiles dans la documentation.
  - [x] Retirer la méthode de test, les outils/captures temporaires après consolidation ; conserver les références et les résultats nécessaires aux prochains audits. Ne pas relancer une campagne générale après nettoyage.

## Protocole

Sonic USA/Europe, scène Green Hill déjà conservée, PAL commun 49,701 Hz. Le PAL est ici une condition commune de comparaison, pas une affirmation de fréquence historique de chaque révision physique. CPU 68000 et Z80 tous deux interprétés ou natifs x64. FM automatique NMOS/CMOS selon modèle/révision ; moteurs Sample et Cycle séparés.

Chaque configuration est mesurée directement : aucune valeur FPS copiée d’une révision équivalente. Un passage de référence par configuration : JIT chaud avant la fenêtre, 50 images de chauffe, puis 200 mesurées en dix fenêtres de vingt. Les répétitions entre profils identiques renseignent la dispersion ; il ne s’agit pas d’une validation de micro-optimisation. Aucun limiteur ni présentation RML/WPF. Les sauvegardes sont propres aux deux moteurs, avec une préparation identique de 900 trames et les mêmes entrées. Aucun mélange de savestate Sample/Cycle.

Profilage séparé : mêmes scènes, hors des fenêtres FPS, représentants des profils logiciels réellement distincts. Temps CPU du thread mesuré ; ventilation par échantillonnage, donc estimation. Temps propre et inclusif séparés ; les inclusifs ne doivent pas être additionnés. Les appels natifs non résolus restent identifiés comme tels. Les petites contributions avec trop peu d’échantillons ne permettent pas de conclure.

Les révisions sélectionnent aujourd’hui la FM, le TMSS et le port d’extension. Les moteurs VDP, PSG, CPU et bus restent communs ; aucune des puces physiques citées ci-dessous n’est annoncée comme nouvellement émulée. TMSS configuré ne signifie pas que ce relevé d’une scène déjà démarrée valide son boot.

## Résultats progressifs

<!--RESULTS-->
Configurations mesurées : **144/144**. Chaque cellule est un résultat individuel ; min/max et signatures sont conservés dans le JSONL.

| Modèle | Révision | Puces physiques citées (non différenciées hors FM) | FM réellement exécutée | TMSS / EXT configurés | Moteur | Debug interp. | Debug dyn. | Release interp. | Release dyn. |
| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: |
| MD1 | VA0 | YM2612 ; 315-5313 ; 74LS74/74161 | YM2612 NMOS | False / True | Sample | 37.808 | 48.979 | 114.116 | 192.905 |
| MD1 | VA0 | YM2612 ; 315-5313 ; 74LS74/74161 | YM2612 NMOS | False / True | Cycle | 25.594 | 30.392 | 277.198 | 273.109 |
| MD1 | VA1 | YM2612 ; 315-5313 ; 315-5339 | YM2612 NMOS | False / True | Sample | 35.656 | 51.185 | 844.082 | 843.668 |
| MD1 | VA1 | YM2612 ; 315-5313 ; 315-5339 | YM2612 NMOS | False / True | Cycle | 24.856 | 31.524 | 334.901 | 333.080 |
| MD1 | VA2 | YM2612 ; 315-5313 ; 315-5345 | YM2612 NMOS | False / True | Sample | 36.506 | 49.959 | 792.932 | 863.673 |
| MD1 | VA2 | YM2612 ; 315-5313 ; 315-5345 | YM2612 NMOS | False / True | Cycle | 26.627 | 32.346 | 329.770 | 264.048 |
| MD1 | VA3 | YM2612 ; 315-5313 ; 315-5364 | YM2612 NMOS | False / True | Sample | 35.821 | 47.890 | 854.159 | 741.807 |
| MD1 | VA3 | YM2612 ; 315-5313 ; 315-5364 | YM2612 NMOS | False / True | Cycle | 25.334 | 30.842 | 299.096 | 278.003 |
| MD1 | VA4 | YM2612 ; 315-5313/A ; 315-5364 | YM2612 NMOS | False / True | Sample | 39.662 | 49.472 | 886.224 | 859.025 |
| MD1 | VA4 | YM2612 ; 315-5313/A ; 315-5364 | YM2612 NMOS | False / True | Cycle | 27.542 | 31.593 | 303.606 | 312.544 |
| MD1 | VA5 | YM2612 ; 315-5313/A ; 315-5402 | YM2612 NMOS | False / True | Sample | 40.464 | 48.237 | 744.482 | 741.885 |
| MD1 | VA5 | YM2612 ; 315-5313/A ; 315-5402 | YM2612 NMOS | False / True | Cycle | 26.860 | 31.119 | 313.136 | 305.452 |
| MD1 | VA5 (TMSS) | YM2612 ; 315-5313/A ; I/O TMSS à identifier | YM2612 NMOS | True / True | Sample | 39.440 | 45.722 | 828.684 | 851.863 |
| MD1 | VA5 (TMSS) | YM2612 ; 315-5313/A ; I/O TMSS à identifier | YM2612 NMOS | True / True | Cycle | 27.311 | 29.634 | 320.849 | 311.926 |
| MD1 | VA6 | YM2612 ; 315-5313/A ; 315-5433 | YM2612 NMOS | True / True | Sample | 37.957 | 47.218 | 770.310 | 829.050 |
| MD1 | VA6 | YM2612 ; 315-5313/A ; 315-5433 | YM2612 NMOS | True / True | Cycle | 27.658 | 30.238 | 339.914 | 315.694 |
| MD1 | VA6.5 | YM2612 ; 315-5313/A ; 315-5433 | YM2612 NMOS | True / False | Sample | 39.015 | 48.640 | 830.917 | 872.158 |
| MD1 | VA6.5 | YM2612 ; 315-5313/A ; 315-5433 | YM2612 NMOS | True / False | Cycle | 25.633 | 31.249 | 339.209 | 327.380 |
| MD1 | VA6.8 | YM2612 ; 315-5313/A ; 315-5433 ; MB3514 | YM2612 NMOS | True / False | Sample | 35.185 | 49.034 | 901.112 | 860.625 |
| MD1 | VA6.8 | YM2612 ; 315-5313/A ; 315-5433 ; MB3514 | YM2612 NMOS | True / False | Cycle | 27.550 | 31.810 | 294.192 | 313.327 |
| MD1 | VA7 | YM3438 ; FC1004 ; CXA1145M | YM3438 CMOS | True / False | Sample | 38.973 | 44.442 | 888.602 | 897.301 |
| MD1 | VA7 | YM3438 ; FC1004 ; CXA1145M | YM3438 CMOS | True / False | Cycle | 26.999 | 31.378 | 349.013 | 345.665 |
| MD2 | VA0 | YM3438 ; 315-5487/5660/5708 ; LM324/BA10324AF | YM3438 CMOS | True / False | Sample | 40.278 | 48.218 | 876.554 | 862.204 |
| MD2 | VA0 | YM3438 ; 315-5487/5660/5708 ; LM324/BA10324AF | YM3438 CMOS | True / False | Cycle | 27.557 | 31.486 | 341.502 | 332.014 |
| MD2 | VA1 | YM3438 ; 315-5660 ; LM324/BA10324AF | YM3438 CMOS | True / False | Sample | 38.865 | 46.804 | 855.199 | 740.575 |
| MD2 | VA1 | YM3438 ; 315-5660 ; LM324/BA10324AF | YM3438 CMOS | True / False | Cycle | 28.151 | 31.602 | 297.237 | 269.435 |
| MD2 | VA1.8 | YM3438 ; 315-5660 et variantes ; LM324/BA10324AF | YM3438 CMOS | True / False | Sample | 39.380 | 48.871 | 838.883 | 747.740 |
| MD2 | VA1.8 | YM3438 ; 315-5660 et variantes ; LM324/BA10324AF | YM3438 CMOS | True / False | Cycle | 27.709 | 30.162 | 309.951 | 310.320 |
| MD2 | VA2 | YM2612 ; 315-5786 ; 315-5684 | YM2612 NMOS | True / False | Sample | 40.005 | 48.684 | 831.131 | 880.092 |
| MD2 | VA2 | YM2612 ; 315-5786 ; 315-5684 | YM2612 NMOS | True / False | Cycle | 27.475 | 30.250 | 326.390 | 291.844 |
| MD2 | VA2.3 | YM2612 ; 315-5786 ou 315-5685 ; 315-5684 | YM2612 NMOS | True / False | Sample | 40.134 | 45.250 | 860.498 | 733.538 |
| MD2 | VA2.3 | YM2612 ; 315-5786 ou 315-5685 ; 315-5684 | YM2612 NMOS | True / False | Cycle | 27.839 | 29.264 | 291.102 | 274.978 |
| MD2 | VA3 | YM3438 ; 315-5660/5700 ; 315-5684 | YM3438 CMOS | True / False | Sample | 39.957 | 48.478 | 846.137 | 887.404 |
| MD2 | VA3 | YM3438 ; 315-5660/5700 ; 315-5684 | YM3438 CMOS | True / False | Cycle | 27.642 | 29.506 | 293.057 | 330.262 |
| MD2 | VA4 | YM3438 ; 315-5960 ; 315-5684 | YM3438 CMOS | True / False | Sample | 39.718 | 44.881 | 900.136 | 887.392 |
| MD2 | VA4 | YM3438 ; 315-5960 ; 315-5684 | YM3438 CMOS | True / False | Cycle | 28.242 | 29.566 | 354.057 | 324.662 |
<!--/RESULTS-->

## Temps CPU par composant — profilage séparé

Le CPU total du thread est mesuré par GetThreadTimes. La ventilation est une estimation : les échantillons de temps de thread .NET sont pondérés par ce CPU total, séparément pour chaque fenêtre. Ce ne sont pas des compteurs matériels par puce. Les temps inclusifs ne sont pas additionnables. Le code inliné peut être attribué à son appelant ; le code natif non résolu reste explicite. Les fenêtres profilées (100 images, répétées depuis le même état si nécessaire) sont distinctes des 200 images FPS. Les résultats représentent les profils logiciels réellement distincts, pas 18 implémentations de circuits physiques.

[Données CPU et fonctions complètes](MegaDrive-revisions-profils-cpu.json). Les contributions de moins de 20 échantillons sont fragiles ; zéro échantillon ne prouve pas un coût nul.


### Debug-Interpreter — Cycle|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 100 images ; 2559 échantillons ; CPU total du thread 3875 ms ; occupation CPU/temps mural 93.4 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 16.4903 ms | 38.75 ms | 1089 |
| Bus / mémoire / cartouche | 11.0541 ms | 11.4933 ms | 730 |
| VDP | 7.7227 ms | 18.0046 ms | 510 |
| 68000 | 2.0897 ms | 3.6797 ms | 138 |
| Z80 | 1.1206 ms | 10.7058 ms | 74 |
| FM Cycle | 0.1211 ms | 15.5212 ms | 8 |
| Scheduler / intégration machine | 0.0909 ms | 38.75 ms | 6 |
| I/O / manettes | 0.0151 ms | 0.0151 ms | 1 |
| Rééchantillonnage audio | 0.0151 ms | 0.742 ms | 1 |
| PSG | 0.0151 ms | 0.3634 ms | 1 |
| Intégration / mixage audio | 0.0151 ms | 16.2026 ms | 1 |
| Autre / banc | 0 ms | 38.75 ms | 0 |

### Debug-Interpreter — Cycle|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 100 images ; 337 échantillons ; CPU total du thread 3937.5 ms ; occupation CPU/temps mural 94.8 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 17.2923 ms | 39.375 ms | 148 |
| Bus / mémoire / cartouche | 10.0482 ms | 10.7493 ms | 86 |
| VDP | 7.1272 ms | 16.3576 ms | 61 |
| 68000 | 3.3884 ms | 5.0241 ms | 29 |
| Z80 | 0.8179 ms | 11.3335 ms | 7 |
| FM Cycle | 0.5842 ms | 17.1754 ms | 5 |
| Scheduler / intégration machine | 0.1168 ms | 39.375 ms | 1 |
| Autre / banc | 0 ms | 39.375 ms | 0 |
| Rééchantillonnage audio | 0 ms | 0.5842 ms | 0 |
| PSG | 0 ms | 0.2337 ms | 0 |
| Intégration / mixage audio | 0 ms | 17.6428 ms | 0 |

### Debug-Interpreter — Cycle|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 100 images ; 1773 échantillons ; CPU total du thread 4109.375 ms ; occupation CPU/temps mural 94.7 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 17.2673 ms | 41.0938 ms | 745 |
| Bus / mémoire / cartouche | 12.3073 ms | 12.8867 ms | 531 |
| VDP | 7.9267 ms | 19.3532 ms | 342 |
| 68000 | 2.4105 ms | 4.172 ms | 104 |
| Z80 | 1.043 ms | 11.0789 ms | 45 |
| FM Cycle | 0.0927 ms | 16.4329 ms | 4 |
| Scheduler / intégration machine | 0.0232 ms | 41.0938 ms | 1 |
| I/O / manettes | 0.0232 ms | 0.0232 ms | 1 |
| Rééchantillonnage audio | 0 ms | 0.7185 ms | 0 |
| Autre / banc | 0 ms | 41.0938 ms | 0 |
| PSG | 0 ms | 0.3013 ms | 0 |
| Intégration / mixage audio | 0 ms | 17.0818 ms | 0 |

### Debug-Interpreter — Cycle|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 100 images ; 341 échantillons ; CPU total du thread 3906.25 ms ; occupation CPU/temps mural 95.8 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 15.6937 ms | 39.0625 ms | 137 |
| Bus / mémoire / cartouche | 12.4863 ms | 12.7154 ms | 109 |
| VDP | 6.3004 ms | 17.412 ms | 55 |
| 68000 | 2.6347 ms | 4.4676 ms | 23 |
| Z80 | 1.2601 ms | 10.6534 ms | 11 |
| FM Cycle | 0.4582 ms | 14.7773 ms | 4 |
| Scheduler / intégration machine | 0.2291 ms | 39.0625 ms | 2 |
| Autre / banc | 0 ms | 39.0625 ms | 0 |
| Rééchantillonnage audio | 0 ms | 1.1455 ms | 0 |
| PSG | 0 ms | 0.4582 ms | 0 |
| Intégration / mixage audio | 0 ms | 15.8083 ms | 0 |

### Debug-Interpreter — Sample|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 100 images ; 1787 échantillons ; CPU total du thread 2640.625 ms ; occupation CPU/temps mural 91.9 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 12.1909 ms | 12.3535 ms | 825 |
| VDP | 8.0829 ms | 19.136 ms | 547 |
| 68000 | 2.6598 ms | 4.2114 ms | 180 |
| Z80 | 1.5663 ms | 2.187 ms | 106 |
| FM Sample | 1.1378 ms | 1.1378 ms | 77 |
| Runtime / bibliothèques | 0.6502 ms | 26.4062 ms | 44 |
| Scheduler / intégration machine | 0.0887 ms | 26.4062 ms | 6 |
| PSG | 0.0148 ms | 0.2955 ms | 1 |
| I/O / manettes | 0.0148 ms | 0.0148 ms | 1 |
| Autre / banc | 0 ms | 26.4062 ms | 0 |
| Rééchantillonnage audio | 0 ms | 0.399 ms | 0 |
| Intégration / mixage audio | 0 ms | 1.4925 ms | 0 |

### Debug-Interpreter — Sample|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 100 images ; 229 échantillons ; CPU total du thread 2718.75 ms ; occupation CPU/temps mural 99.9 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 14.128 ms | 14.3654 ms | 119 |
| VDP | 8.3106 ms | 22.2011 ms | 70 |
| 68000 | 1.8996 ms | 2.9681 ms | 16 |
| FM Sample | 0.9498 ms | 0.9498 ms | 8 |
| Runtime / bibliothèques | 0.9498 ms | 27.1875 ms | 8 |
| Z80 | 0.8311 ms | 1.1872 ms | 7 |
| PSG | 0.1187 ms | 0.3562 ms | 1 |
| Scheduler / intégration machine | 0 ms | 27.1875 ms | 0 |
| Autre / banc | 0 ms | 27.1875 ms | 0 |
| Rééchantillonnage audio | 0 ms | 0.2374 ms | 0 |
| Intégration / mixage audio | 0 ms | 1.3059 ms | 0 |

### Debug-Interpreter — Sample|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 100 images ; 1863 échantillons ; CPU total du thread 2609.375 ms ; occupation CPU/temps mural 85.3 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 12.1014 ms | 12.3676 ms | 864 |
| VDP | 7.8856 ms | 19.2026 ms | 563 |
| 68000 | 2.4231 ms | 3.7957 ms | 173 |
| Z80 | 1.6527 ms | 2.227 ms | 118 |
| FM Sample | 0.9664 ms | 0.9664 ms | 69 |
| Runtime / bibliothèques | 0.9524 ms | 26.0938 ms | 68 |
| Scheduler / intégration machine | 0.042 ms | 26.0938 ms | 3 |
| Intégration / mixage audio | 0.042 ms | 1.5127 ms | 3 |
| Rééchantillonnage audio | 0.014 ms | 0.5743 ms | 1 |
| I/O / manettes | 0.014 ms | 0.014 ms | 1 |
| PSG | 0 ms | 0.2801 ms | 0 |
| Autre / banc | 0 ms | 26.0938 ms | 0 |

### Debug-Interpreter — Sample|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 100 images ; 234 échantillons ; CPU total du thread 2687.5 ms ; occupation CPU/temps mural 97.9 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 12.4038 ms | 12.6335 ms | 108 |
| VDP | 8.4989 ms | 20.2137 ms | 74 |
| 68000 | 2.1822 ms | 3.2158 ms | 19 |
| Z80 | 1.7228 ms | 2.5267 ms | 15 |
| FM Sample | 1.1485 ms | 1.1485 ms | 10 |
| Runtime / bibliothèques | 0.5743 ms | 26.875 ms | 5 |
| Scheduler / intégration machine | 0.2297 ms | 26.875 ms | 2 |
| Intégration / mixage audio | 0.1149 ms | 1.6079 ms | 1 |
| PSG | 0 ms | 0.2297 ms | 0 |
| Autre / banc | 0 ms | 26.875 ms | 0 |
| Rééchantillonnage audio | 0 ms | 0.4594 ms | 0 |

### Debug-Native — Cycle|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 100 images ; 267 échantillons ; CPU total du thread 3265.625 ms ; occupation CPU/temps mural 90.6 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 14.5547 ms | 32.6562 ms | 119 |
| Bus / mémoire / cartouche | 7.95 ms | 8.1946 ms | 65 |
| VDP | 5.8708 ms | 13.8208 ms | 48 |
| FM Cycle | 2.4462 ms | 11.3746 ms | 20 |
| Autre / banc | 0.8562 ms | 32.6562 ms | 7 |
| Intégration / mixage audio | 0.3669 ms | 12.4754 ms | 3 |
| 68000 | 0.2446 ms | 5.9931 ms | 2 |
| Rééchantillonnage audio | 0.2446 ms | 0.8562 ms | 2 |
| Z80 | 0.1223 ms | 6.7269 ms | 1 |
| Scheduler / intégration machine | 0 ms | 32.6562 ms | 0 |
| PSG | 0 ms | 0.2446 ms | 0 |

### Debug-Native — Cycle|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 100 images ; 258 échantillons ; CPU total du thread 3218.75 ms ; occupation CPU/temps mural 93.4 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 15.969 ms | 32.1875 ms | 128 |
| Bus / mémoire / cartouche | 8.3588 ms | 8.733 ms | 67 |
| VDP | 5.8636 ms | 14.2224 ms | 47 |
| FM Cycle | 1.1228 ms | 10.9787 ms | 9 |
| Autre / banc | 0.7485 ms | 32.1875 ms | 6 |
| 68000 | 0.1248 ms | 6.4874 ms | 1 |
| Rééchantillonnage audio | 0 ms | 0.6238 ms | 0 |
| Z80 | 0 ms | 5.1151 ms | 0 |
| Scheduler / intégration machine | 0 ms | 32.1875 ms | 0 |
| PSG | 0 ms | 0.1248 ms | 0 |
| Intégration / mixage audio | 0 ms | 11.6025 ms | 0 |

### Debug-Native — Cycle|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 100 images ; 288 échantillons ; CPU total du thread 3671.875 ms ; occupation CPU/temps mural 95.7 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 21.5468 ms | 36.7188 ms | 169 |
| Bus / mémoire / cartouche | 7.1398 ms | 7.6497 ms | 56 |
| VDP | 4.9723 ms | 12.2396 ms | 39 |
| FM Cycle | 1.4025 ms | 15.172 ms | 11 |
| Autre / banc | 1.4025 ms | 36.7188 ms | 11 |
| Rééchantillonnage audio | 0.255 ms | 1.275 ms | 2 |
| Z80 | 0 ms | 8.7972 ms | 0 |
| Scheduler / intégration machine | 0 ms | 36.7188 ms | 0 |
| 68000 | 0 ms | 8.1597 ms | 0 |
| PSG | 0 ms | 0.6375 ms | 0 |
| Intégration / mixage audio | 0 ms | 16.4469 ms | 0 |

### Debug-Native — Cycle|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 100 images ; 251 échantillons ; CPU total du thread 3046.875 ms ; occupation CPU/temps mural 88.1 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 9.9539 ms | 9.9539 ms | 82 |
| Runtime / bibliothèques | 9.4684 ms | 30.4688 ms | 78 |
| VDP | 5.5839 ms | 15.5378 ms | 46 |
| FM Cycle | 4.1272 ms | 10.8037 ms | 34 |
| Autre / banc | 0.7283 ms | 30.4688 ms | 6 |
| Intégration / mixage audio | 0.4856 ms | 11.532 ms | 4 |
| Rééchantillonnage audio | 0.1214 ms | 0.2428 ms | 1 |
| Z80 | 0 ms | 5.5839 ms | 0 |
| Scheduler / intégration machine | 0 ms | 30.4688 ms | 0 |
| 68000 | 0 ms | 3.1561 ms | 0 |
| PSG | 0 ms | 0.1214 ms | 0 |

### Debug-Native — Sample|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 100 images ; 155 échantillons ; CPU total du thread 2203.125 ms ; occupation CPU/temps mural 99 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 7.6754 ms | 7.6754 ms | 54 |
| VDP | 6.254 ms | 13.9294 ms | 44 |
| Runtime / bibliothèques | 5.5433 ms | 22.0312 ms | 39 |
| Autre / banc | 1.4214 ms | 22.0312 ms | 10 |
| FM Sample | 0.7107 ms | 0.7107 ms | 5 |
| 68000 | 0.2843 ms | 6.6804 ms | 2 |
| Rééchantillonnage audio | 0.1421 ms | 0.5685 ms | 1 |
| Z80 | 0 ms | 0.4264 ms | 0 |
| Scheduler / intégration machine | 0 ms | 22.0312 ms | 0 |
| PSG | 0 ms | 0.1421 ms | 0 |
| Intégration / mixage audio | 0 ms | 1.2792 ms | 0 |

### Debug-Native — Sample|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 100 images ; 160 échantillons ; CPU total du thread 2062.5 ms ; occupation CPU/temps mural 87.4 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 8.5078 ms | 8.7656 ms | 66 |
| VDP | 6.9609 ms | 15.3398 ms | 54 |
| Runtime / bibliothèques | 2.9648 ms | 20.625 ms | 23 |
| FM Sample | 0.9023 ms | 0.9023 ms | 7 |
| 68000 | 0.5156 ms | 3.6094 ms | 4 |
| Autre / banc | 0.5156 ms | 20.625 ms | 4 |
| PSG | 0.1289 ms | 0.2578 ms | 1 |
| Rééchantillonnage audio | 0.1289 ms | 0.5156 ms | 1 |
| Z80 | 0 ms | 0.9023 ms | 0 |
| Scheduler / intégration machine | 0 ms | 20.625 ms | 0 |
| Intégration / mixage audio | 0 ms | 1.418 ms | 0 |

### Debug-Native — Sample|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 100 images ; 161 échantillons ; CPU total du thread 1921.875 ms ; occupation CPU/temps mural 80.9 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 8.1172 ms | 8.356 ms | 68 |
| VDP | 7.1623 ms | 15.2795 ms | 60 |
| Runtime / bibliothèques | 2.6262 ms | 19.2188 ms | 22 |
| FM Sample | 0.4775 ms | 0.4775 ms | 4 |
| Z80 | 0.3581 ms | 0.5969 ms | 3 |
| 68000 | 0.2387 ms | 3.1036 ms | 2 |
| Autre / banc | 0.2387 ms | 19.2188 ms | 2 |
| Rééchantillonnage audio | 0 ms | 0.1194 ms | 0 |
| Scheduler / intégration machine | 0 ms | 19.2188 ms | 0 |
| Intégration / mixage audio | 0 ms | 0.5969 ms | 0 |

### Debug-Native — Sample|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 100 images ; 160 échantillons ; CPU total du thread 1843.75 ms ; occupation CPU/temps mural 78.2 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Bus / mémoire / cartouche | 7.7207 ms | 8.0664 ms | 67 |
| VDP | 5.877 ms | 13.4824 ms | 51 |
| Runtime / bibliothèques | 2.6504 ms | 18.4375 ms | 23 |
| Autre / banc | 1.0371 ms | 18.4375 ms | 9 |
| FM Sample | 0.9219 ms | 0.9219 ms | 8 |
| 68000 | 0.1152 ms | 3.3418 ms | 1 |
| Rééchantillonnage audio | 0.1152 ms | 0.1152 ms | 1 |
| Scheduler / intégration machine | 0 ms | 18.4375 ms | 0 |
| Z80 | 0 ms | 1.2676 ms | 0 |
| Intégration / mixage audio | 0 ms | 1.0371 ms | 0 |

### Release-Interpreter — Cycle|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 700 images ; 183 échantillons ; CPU total du thread 2125 ms ; occupation CPU/temps mural 99.5 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| FM Cycle | 1.5709 ms | 1.5709 ms | 95 |
| VDP | 0.5176 ms | 0.5176 ms | 31 |
| 68000 | 0.3956 ms | 0.4262 ms | 24 |
| Intégration / mixage audio | 0.3384 ms | 1.9405 ms | 20 |
| Scheduler / intégration machine | 0.1314 ms | 3.0357 ms | 8 |
| Runtime / bibliothèques | 0.0343 ms | 3.0357 ms | 2 |
| PSG | 0.0312 ms | 0.0312 ms | 2 |
| Z80 | 0.0163 ms | 0.0163 ms | 1 |
| Autre / banc | 0 ms | 3.0357 ms | 0 |

### Release-Interpreter — Cycle|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 600 images ; 169 échantillons ; CPU total du thread 1968.75 ms ; occupation CPU/temps mural 95.6 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| FM Cycle | 1.9249 ms | 1.9249 ms | 99 |
| VDP | 0.5062 ms | 0.5062 ms | 27 |
| 68000 | 0.3018 ms | 0.3832 ms | 15 |
| Intégration / mixage audio | 0.2327 ms | 2.1981 ms | 12 |
| Scheduler / intégration machine | 0.1386 ms | 3.261 ms | 7 |
| PSG | 0.0612 ms | 0.0612 ms | 3 |
| Runtime / bibliothèques | 0.0552 ms | 3.2812 ms | 3 |
| Bus / mémoire / cartouche | 0.0405 ms | 0.0405 ms | 2 |
| Z80 | 0.0203 ms | 0.0409 ms | 1 |
| Autre / banc | 0 ms | 3.2812 ms | 0 |

### Release-Interpreter — Cycle|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 700 images ; 179 échantillons ; CPU total du thread 2093.75 ms ; occupation CPU/temps mural 97 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| FM Cycle | 1.8045 ms | 1.8045 ms | 108 |
| VDP | 0.6544 ms | 0.6544 ms | 39 |
| 68000 | 0.2523 ms | 0.3039 ms | 15 |
| Intégration / mixage audio | 0.1443 ms | 1.9488 ms | 9 |
| Scheduler / intégration machine | 0.0854 ms | 2.9911 ms | 5 |
| Runtime / bibliothèques | 0.0502 ms | 2.9911 ms | 3 |
| Autre / banc | 0 ms | 2.9911 ms | 0 |

### Release-Interpreter — Cycle|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 700 images ; 168 échantillons ; CPU total du thread 2078.125 ms ; occupation CPU/temps mural 99.3 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| FM Cycle | 1.7261 ms | 1.7261 ms | 98 |
| VDP | 0.4376 ms | 0.4376 ms | 25 |
| Intégration / mixage audio | 0.3375 ms | 2.0992 ms | 19 |
| 68000 | 0.2831 ms | 0.3386 ms | 16 |
| Scheduler / intégration machine | 0.0934 ms | 2.9688 ms | 5 |
| Z80 | 0.0555 ms | 0.0555 ms | 3 |
| PSG | 0.0356 ms | 0.0356 ms | 2 |
| Runtime / bibliothèques | 0 ms | 2.9688 ms | 0 |
| Autre / banc | 0 ms | 2.9688 ms | 0 |

### Release-Interpreter — Sample|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 800 images ; 71 échantillons ; CPU total du thread 859.375 ms ; occupation CPU/temps mural 94.9 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| VDP | 0.4646 ms | 0.4646 ms | 31 |
| 68000 | 0.2069 ms | 0.2499 ms | 13 |
| Scheduler / intégration machine | 0.1196 ms | 1.0742 ms | 8 |
| PSG | 0.1139 ms | 0.1139 ms | 8 |
| FM Sample | 0.0712 ms | 0.0712 ms | 5 |
| Intégration / mixage audio | 0.0347 ms | 0.1905 ms | 2 |
| Z80 | 0.0326 ms | 0.0496 ms | 2 |
| Runtime / bibliothèques | 0.0171 ms | 1.0742 ms | 1 |
| Bus / mémoire / cartouche | 0.0137 ms | 0.0137 ms | 1 |
| Autre / banc | 0 ms | 1.0742 ms | 0 |

### Release-Interpreter — Sample|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 800 images ; 82 échantillons ; CPU total du thread 906.25 ms ; occupation CPU/temps mural 99.4 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| VDP | 0.5367 ms | 0.5367 ms | 39 |
| 68000 | 0.2518 ms | 0.2807 ms | 18 |
| FM Sample | 0.1659 ms | 0.1659 ms | 12 |
| Scheduler / intégration machine | 0.0801 ms | 1.1328 ms | 6 |
| Z80 | 0.0279 ms | 0.0279 ms | 2 |
| Intégration / mixage audio | 0.0279 ms | 0.2075 ms | 2 |
| Bus / mémoire / cartouche | 0.0152 ms | 0.0152 ms | 1 |
| PSG | 0.0137 ms | 0.0137 ms | 1 |
| Runtime / bibliothèques | 0.0137 ms | 1.1328 ms | 1 |
| Autre / banc | 0 ms | 1.1328 ms | 0 |

### Release-Interpreter — Sample|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 800 images ; 75 échantillons ; CPU total du thread 906.25 ms ; occupation CPU/temps mural 100.6 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| VDP | 0.5215 ms | 0.5215 ms | 35 |
| FM Sample | 0.2137 ms | 0.2137 ms | 14 |
| 68000 | 0.1953 ms | 0.209 ms | 13 |
| PSG | 0.0623 ms | 0.0623 ms | 4 |
| Scheduler / intégration machine | 0.0611 ms | 1.1328 ms | 4 |
| Intégration / mixage audio | 0.0501 ms | 0.3123 ms | 3 |
| Runtime / bibliothèques | 0.0152 ms | 1.1328 ms | 1 |
| Z80 | 0.0137 ms | 0.0137 ms | 1 |
| Autre / banc | 0 ms | 1.1328 ms | 0 |

### Release-Interpreter — Sample|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 800 images ; 88 échantillons ; CPU total du thread 984.375 ms ; occupation CPU/temps mural 88.6 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| VDP | 0.6528 ms | 0.6528 ms | 46 |
| 68000 | 0.2853 ms | 0.3027 ms | 22 |
| FM Sample | 0.1543 ms | 0.1543 ms | 10 |
| Scheduler / intégration machine | 0.0558 ms | 1.2305 ms | 4 |
| Runtime / bibliothèques | 0.0406 ms | 1.2305 ms | 3 |
| Intégration / mixage audio | 0.0297 ms | 0.184 ms | 2 |
| Z80 | 0.012 ms | 0.021 ms | 1 |
| Autre / banc | 0 ms | 1.2305 ms | 0 |

### Release-Native — Cycle|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 700 images ; 172 échantillons ; CPU total du thread 2125 ms ; occupation CPU/temps mural 96.3 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Z80 | 1.0384 ms | 1.1366 ms | 59 |
| FM Cycle | 0.9073 ms | 0.9073 ms | 52 |
| Runtime / bibliothèques | 0.615 ms | 3.0357 ms | 34 |
| Intégration / mixage audio | 0.226 ms | 1.1519 ms | 13 |
| 68000 | 0.1974 ms | 0.8461 ms | 11 |
| VDP | 0.033 ms | 0.033 ms | 2 |
| PSG | 0.0186 ms | 0.0186 ms | 1 |
| Bus / mémoire / cartouche | 0 ms | 0.0516 ms | 0 |
| Autre / banc | 0 ms | 3.0357 ms | 0 |
| Scheduler / intégration machine | 0 ms | 3.0357 ms | 0 |

### Release-Native — Cycle|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 600 images ; 170 échantillons ; CPU total du thread 2015.625 ms ; occupation CPU/temps mural 98.2 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| FM Cycle | 1.0811 ms | 1.0811 ms | 55 |
| Z80 | 0.9213 ms | 1.1234 ms | 46 |
| Runtime / bibliothèques | 0.884 ms | 3.3594 ms | 45 |
| Intégration / mixage audio | 0.2317 ms | 1.3128 ms | 12 |
| 68000 | 0.2213 ms | 1.0039 ms | 11 |
| VDP | 0.02 ms | 0.02 ms | 1 |
| Autre / banc | 0 ms | 3.3594 ms | 0 |
| Scheduler / intégration machine | 0 ms | 3.3594 ms | 0 |

### Release-Native — Cycle|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 700 images ; 191 échantillons ; CPU total du thread 2296.875 ms ; occupation CPU/temps mural 99.3 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Z80 | 0.9992 ms | 1.1208 ms | 58 |
| FM Cycle | 0.9678 ms | 0.9678 ms | 56 |
| Runtime / bibliothèques | 0.7324 ms | 3.2812 ms | 43 |
| 68000 | 0.2913 ms | 0.9705 ms | 17 |
| Intégration / mixage audio | 0.2229 ms | 1.1906 ms | 13 |
| VDP | 0.0678 ms | 0.0678 ms | 4 |
| Autre / banc | 0 ms | 3.2812 ms | 0 |
| Scheduler / intégration machine | 0 ms | 3.2812 ms | 0 |
| Bus / mémoire / cartouche | 0 ms | 0.0163 ms | 0 |

### Release-Native — Cycle|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 600 images ; 162 échantillons ; CPU total du thread 1953.125 ms ; occupation CPU/temps mural 96.9 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| FM Cycle | 1.0825 ms | 1.0825 ms | 54 |
| Z80 | 1.0561 ms | 1.1826 ms | 53 |
| Runtime / bibliothèques | 0.6567 ms | 3.2552 ms | 33 |
| 68000 | 0.3143 ms | 0.8908 ms | 15 |
| Intégration / mixage audio | 0.1456 ms | 1.2281 ms | 7 |
| Scheduler / intégration machine | 0 ms | 3.2552 ms | 0 |
| Autre / banc | 0 ms | 3.2552 ms | 0 |

### Release-Native — Sample|YM2612 NMOS|TMSS=False|EXT=True

Représentant : MegaDrive VA0. 800 images ; 79 échantillons ; CPU total du thread 937.5 ms ; occupation CPU/temps mural 96.3 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 0.7926 ms | 1.1719 ms | 54 |
| Z80 | 0.1943 ms | 0.229 ms | 13 |
| 68000 | 0.0654 ms | 0.8058 ms | 5 |
| VDP | 0.0523 ms | 0.0523 ms | 3 |
| FM Sample | 0.0347 ms | 0.0347 ms | 2 |
| PSG | 0.0174 ms | 0.0174 ms | 1 |
| Intégration / mixage audio | 0.0152 ms | 0.0673 ms | 1 |
| Scheduler / intégration machine | 0 ms | 1.1719 ms | 0 |
| Autre / banc | 0 ms | 1.1719 ms | 0 |

### Release-Native — Sample|YM2612 NMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA6.5. 800 images ; 82 échantillons ; CPU total du thread 984.375 ms ; occupation CPU/temps mural 93.9 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 0.8498 ms | 1.2305 ms | 57 |
| Z80 | 0.1378 ms | 0.1554 ms | 9 |
| FM Sample | 0.1074 ms | 0.1074 ms | 7 |
| 68000 | 0.1026 ms | 0.9349 ms | 7 |
| VDP | 0.0328 ms | 0.0328 ms | 2 |
| Autre / banc | 0 ms | 1.2305 ms | 0 |
| Scheduler / intégration machine | 0 ms | 1.2305 ms | 0 |
| Intégration / mixage audio | 0 ms | 0.1074 ms | 0 |

### Release-Native — Sample|YM2612 NMOS|TMSS=True|EXT=True

Représentant : MegaDrive VA5 (TMSS). 800 images ; 79 échantillons ; CPU total du thread 1000 ms ; occupation CPU/temps mural 102.4 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 0.7585 ms | 1.25 ms | 48 |
| Z80 | 0.2183 ms | 0.2806 ms | 14 |
| 68000 | 0.127 ms | 0.8405 ms | 8 |
| FM Sample | 0.0799 ms | 0.0799 ms | 5 |
| Intégration / mixage audio | 0.0664 ms | 0.1463 ms | 4 |
| Scheduler / intégration machine | 0 ms | 1.25 ms | 0 |
| Autre / banc | 0 ms | 1.25 ms | 0 |

### Release-Native — Sample|YM3438 CMOS|TMSS=True|EXT=False

Représentant : MegaDrive VA7. 800 images ; 77 échantillons ; CPU total du thread 937.5 ms ; occupation CPU/temps mural 98 %.

| Composant | CPU propre estimé / image | CPU inclusif estimé / image | Échantillons propres |
| --- | ---: | ---: | ---: |
| Runtime / bibliothèques | 0.6838 ms | 1.1719 ms | 45 |
| 68000 | 0.2545 ms | 0.9227 ms | 17 |
| Z80 | 0.1595 ms | 0.1907 ms | 10 |
| Intégration / mixage audio | 0.0465 ms | 0.0621 ms | 3 |
| FM Sample | 0.0156 ms | 0.0156 ms | 1 |
| VDP | 0.012 ms | 0.012 ms | 1 |
| Scheduler / intégration machine | 0 ms | 1.1719 ms | 0 |
| Autre / banc | 0 ms | 1.1719 ms | 0 |


## Validation et limites du relevé

- 144 configurations individuelles, 144 clés uniques ; quatre campagnes de 36 dans quatre processus de test, sans recompilation entre interpréteur et dynarec d’un même build. Deux compilations de préparation au total (Debug et Release), aucun build global.
- Pour chacun des 36 couples révision/moteur, les quatre modes ont exactement les mêmes PCM, images, cycles, échantillons, horloges et états sauvegardés. Cela valide la stabilité sur cette scène Sonic, pas la fidélité exhaustive au silicium ni la compatibilité de tous les jeux.
- Les 144 cas exécutent le PSG `Integrated` et le même moteur VDP. Les différences de FM, TMSS et port d’extension sont réellement configurées ; les identifiants de VDP/bus/encodeurs analogiques de la colonne documentaire ne correspondent pas à des variantes nouvellement implémentées.
- Huit profils logiciels distincts sont profilés séparément par campagne, soit 32 relevés CPU. Réutiliser leurs données pour les révisions partageant le même profil est explicite ; les 144 valeurs FPS, elles, ont toutes été mesurées directement.
- Les échantillons Release sont parfois peu nombreux. La ventilation du CPU réel du thread par ces piles de temps de thread est une estimation, susceptible de biais d’observation et d’inlining, notamment dans le code natif. Elle sert à choisir les futures investigations, pas à affirmer des temps matériels exacts par puce. Les coûts propres attribués au runtime peuvent appartenir à des helpers appelés par une puce ; consulter ses inclusifs et les fonctions détaillées plutôt que les lui soustraire.
- Le profilage est hors des fenêtres FPS, mais possède sa propre surcharge : les millisecondes par image profilées ne remplacent pas les débits de la matrice FPS. Les CPU mesurés concernent le thread d’émulation, pas une somme de tous les threads GC/outils de l’hôte.

## Pistes conservées pour les prochains audits — aucune correction dans ce lot

1. VDP et accès mémoire : `Vdp.merge`, `render_bg_m5`, `remap_line_32` et les opérations/indexeurs `ArrayPointer` apparaissent dans les piles Debug. L’attribution aux helpers mémoire communs doit être rapprochée du VDP inclusif avant de choisir une correction.
2. Construction de spans constants : `RuntimeHelpers.CreateSpan` est fortement représenté en Debug. Les inclusifs et les piles détaillées doivent identifier les appelants, dont la FM Cycle ; ne pas assimiler tout ce coût au seul YM3438 sans cette analyse.
3. Chemins natifs : `Monitor.Enter_Slowpath`, `CpuZ80.RunNative` et `Cpu68000.TryExecuteNativeBlock` apparaissent dans les échantillons. L’attente, l’exécution native non résolue et le code géré doivent être distingués avant toute conclusion ou changement.
4. Petits contributeurs, notamment certains chemins PSG/échantillonnage en Release : les faibles effectifs ne permettent pas de les déclarer gratuits ni défectueux.

Ces points sont des candidats de profilage pour les audits ultérieurs, pas des régressions fonctionnelles démontrées ni des autorisations de les corriger maintenant.

## Identité de la référence

Date locale : 6 décembre 2026, Europe/Paris. Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 threads, Windows x64. Assemblages ciblant net10.0. Code de base : `be2c34fc9`, plus la réutilisation de `nextChannel` déjà validée avant cette campagne et encore non commitée. Aucune source de production modifiée pour les benchmarks.

| Build | Assembly effectivement utilisée par les tests | SHA256 |
| --- | --- | --- |
| Debug | retromedialab.chips.dll | `B2443F57C42BCCD12230465474A5D3C635A8105B5B7649443C457B4F0EE9BBAD` |
| Debug | retromedialab.emulation.sega.dll | `82C91D646A4B21EFEB183849810A4252E6821E668E4557C0A52F1D0A045DE67F` |
| Release | retromedialab.chips.dll | `BB7FDEFFD571E876C478046A767580ED3CD53F84A62038C754BB4B43CC69A030` |
| Release | retromedialab.emulation.sega.dll | `53C9D4E38C1B562AEA0F932255D9E0AEF9115F5B9603A7385082D5395A44B99D` |

ROM Sonic : SHA256 `46160BAA06362C711C9F1A5017CB7371026444936C8AF5E93A78996CF32FF2A6`. Les états de référence et les séquences d’entrée Sample/Cycle restent sous `artifacts/sessions/Sega/MegaDrive/SonicTheHedgehog`. Les réglages effectifs, signatures, fenêtres profilées, débits et fonctions CPU sont conservés dans les trois fichiers JSON/JSONL associés.

Clôture : méthode de test, déclarations temporaires, capture EventSource, outils, captures brutes/ETLX et journaux temporaires supprimés après export des valeurs et fonctions utiles. Aucun test, profilage ou build relancé après ce nettoyage. Aucun changement de production supplémentaire, aucun commit.
