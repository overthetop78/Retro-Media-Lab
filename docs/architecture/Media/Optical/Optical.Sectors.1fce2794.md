# Secteurs optiques — suite du commit 1fce2794

Demande : complément utilisateur ECC P/Backward/XA, Q16 et précache, dans cet ordre. MediaEngine uniquement ; BBA, CPU, copies mémoire et benchmarks de machines hors périmètre. Aucun commit sans demande.

- [x] 1. Références et banc ciblé
  - [x] Créer `artifacts/optical-followup/Optical.Checks.csproj`, `Optical.Checks.cs`, `Baseline.Ecc.cs`, `Baseline.Encoder.cs`, `Baseline.Session.cs`, `Baseline.Session.Raw.cs` : sources du commit courant et banc temporaire d'équivalence/mesures appariées, mêmes données/JIT, Debug/Release, ns et allocations ; garder les résultats dans `artifacts/optical-followup-results`.
- [x] 2. Colonnes P 0–31, 32–63, 54–85
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Sector.Ecc.cs` : troisième bloc AVX2 chevauchant, sans lecture hors du corps principal ni queue scalaire ; mesurer ce seul changement et conserver ou retirer selon les preuves.
- [x] 3. Backward vectorisé
  - [x] Modifier `Optical.Sector.Ecc.cs` : tables de seize valeurs répétées par lane et ApplyBackward par Shuffle ; supprimer le tampon temporaire sur ce chemin.
  - [x] Créer `artifacts/optical-followup/Variant.Backward.cs` : variante isolée depuis la référence, sans le point précédent, pour distinguer son bénéfice ; vérifier les 256 entrées et les secteurs avant de retenir la combinaison.
- [x] 4. Séparation XA
  - [x] Modifier `Optical.Sector.Ecc.cs` : Generate sans stackalloc/EH pour Mode 1, GenerateParity inlinable, GenerateXa séparé avec restauration en finally.
  - [x] Créer `artifacts/optical-followup/Variant.Xa.cs` : variante XA seule pour comparaison isolée, AVX2 et repli scalaire ; conserver le code JIT et les propriétés IL permettant de vérifier la séparation, sans attribuer arbitrairement tout le surcoût à une seule cause.
- [x] 5. Q16 en place
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.Raw.cs` : lire 16 octets dans la destination, expansion inverse directe/async ; conserver InterleaveQ pour le cache distinct. Mesurer ce chemin sans modifier les autres locations ArrayPool.
- [x] 6. Précache contigu
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.cs` : lectures groupées de sous-canaux contigus par blocs de 64 Kio, chemin stridé conservé et contrôle d'annulation avant publication du cache.
  - [x] Créer `artifacts/optical-followup/data/q16.bin`, `pw96.bin` et leurs variantes stridées dans le banc : mesurer le précache sur des sources fichier réellement louées ; contrôler séparément les nombres d’appels avec sources mémoire et les enveloppes CloneCD/MDS.
  - [x] Modifier `Optical.Disc.Session.cs` après les premières mesures : garder la forme initiale du parcours principal et du chemin stridé, ajouter uniquement le groupement contigu et son contrôle final, pour réduire les changements de code généré sur le chemin non optimisé.
- [x] 7. Validation combinée et clôture
  - [x] Créer `artifacts/optical-followup/Variant.P86.cs` : comparer directement le groupement P seul avec P + Shuffle dans le même processus avant de retenir la combinaison.
  - [x] Modifier `Optical.Checks.cs` : mesurer la combinaison effectivement livrée P86 + Q16 sur un secteur Mode 1 cuit avec sous-canaux, et revalider ses octets contre les sources du commit.
  - [x] Créer `artifacts/optical-followup-results/*.json`, journaux et désassemblage ciblé : équivalence Mode 1/Form 1, corruptions détectées, en-têtes XA, 256 valeurs Backward, Q16 direct/cache/async, source contiguë/stridée et enveloppes CloneCD/MDS franchissant 64 Kio, annulation et reprise ; mesurer chaque changement séparément puis les combinaisons.
  - [x] Modifier ce document : résultats chiffrés avant/après, dispersion, choix conservés/retirés et limites réelles ; conserver les références historiques.
  - [x] Supprimer `artifacts/optical-followup` et ses sources/données temporaires après conservation des preuves ; aucune compilation après nettoyage.

Les mesures des commits précédents sont conservées comme historique, sans servir de références avant/après entre deux exécutions différentes. Les relectures des sources montrent que les enveloppes CloneCD et MDS acceptent déjà les requêtes partielles traversant leurs trames ; aucun changement de ces enveloppes n'est prévu.

## Décision intermédiaire sur le point XA

Le code proposé a été comparé seul et combiné, AVX2 et scalaire forcé, dans les deux builds. Pas de bénéfice temporel reproductible : le changement Generate/GenerateParity/GenerateXa est retiré, pas les autres candidats. Le JIT Release scalaire confirme Generate 290 → 143 octets, EH IL 1 → 0, mais P et Q restent respectivement 333 et 267 octets dans les deux versions. Cette séparation ne démontre donc pas la correction de la régression scalaire historique. Rapports xa-* et jit-scalar-Release.* conservés. Aucun changement arbitraire supplémentaire du scalaire n'est introduit.

## Sélection avant livraison

Le Shuffle est retiré après comparaison directe avec P86 seul : Release Mode 1 1 283,12 → 1 329,85 ns, XA 1 310,22 → 1 323,25 ns ; gain Debug Mode 1 mais pas XA. La combinaison ne démontre pas de bénéfice net suffisant pour conserver ce candidat. Les 256 valeurs restent vérifiées comme exactes, indépendamment de la décision temporelle.

Le groupement de précache est également retiré : deux formes de parcours ont été mesurées ; les gains P–W ne se généralisent pas à Q16 et aux chemins stridés, avec des inversions de signe entre passages et des plages larges incluant les allocations finales du cache. Cela ne démontre pas une régression intrinsèque certaine du groupement, mais ne satisfait pas le critère de gain reproductible. Les compteurs de lectures et les octets étaient corrects ; l'implémentation du commit est restaurée sans conserver de chemin expérimental ou d'exception par format.

## Bilan livré

Deux fichiers de production changent : `Optical.Sector.Ecc.cs` (P sur trois vecteurs) et `Optical.Disc.Session.Raw.cs` (Q16 en place, continuation asynchrone sans tampon loué). Les expériences Shuffle, séparation XA et précache groupé sont retirées. Aucun mécanisme alternatif, flag temporaire ou exception de format ne reste dans le produit. BBA/RTL8139/GAPS, SH-2 et SH-4 inchangés.

### Protocole

Références : sources de 1fce2794 copiées dans le seul banc temporaire, mêmes données et même processus pour chaque paire. Debug/Release, tiering désactivé symétriquement, 1 000 appels de chauffe, six passages alternés ; 2 000 appels par passage ECC et 4 000 Q16. Les tables statiques sont initialisées avant mesure. Les variantes isolées repartent chacune de la référence, sans cumuler les changements précédents. Gain positif = réduction du temps. Les minima/maxima sont dans les JSON et un faible écart dont les plages se recouvrent n'est pas présenté comme un gain certain.

### Mesures finales de la livraison

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| ECC-Mode1-combined | 13 022,62 → 11 519,70 | 11,54 % | 1 556,38 → 1 263,45 | 18,82 % |
| ECC-XA-combined | 12 533,92 → 11 203,53 | 10,61 % | 1 402,88 → 1 250,93 | 10,83 % |
| Mode1-complete | 21 366,08 → 20 181,28 | 5,55 % | 2 443,62 → 2 282,78 | 6,58 % |
| Form1-complete | 22 566,68 → 20 649,93 | 8,49 % | 2 379,68 → 2 403,25 | -0,99 % |

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| Q16-direct | 504,76 → 493,09 | 2,31 % | 125,07 → 79,96 | 36,07 % |
| Q16-raw-combined | 721,80 → 707,39 | 2,00 % | 239,20 → 194,16 | 18,83 % |

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| Mode1-cooked-Q16-combined | 24 401,40 → 23 987,55 | 1,70 % | 2 740,22 → 2 541,43 | 7,25 % |


Tous ces chemins mesurés allouent **0 octet par appel après chauffe**, avant comme après. Q16 supprimait des locations ArrayPool, pas des allocations systématiques dans la référence déjà chauffée. La légère médiane défavorable Form 1 Release (−0,99 % de gain) reste visible et ne démontre pas à elle seule une régression. La combinaison réellement livrée a été mesurée sur un secteur Mode 1 cuit avec Q16, pas seulement sur les deux composants isolés.

### 1 — P86 seul, première mesure indépendante

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| ECC-Mode1-combined | 12 475,78 → 11 114,35 | 10,91 % | 1 434,18 → 1 448,83 | -1,02 % |
| ECC-XA-combined | 12 259,85 → 11 548,17 | 5,80 % | 1 403,42 → 1 228,08 | 12,49 % |
| Mode1-complete | 21 008,43 → 20 184,90 | 3,92 % | 2 577,05 → 2 450,45 | 4,91 % |
| Form1-complete | 21 661,25 → 19 813,40 | 8,53 % | 2 481,07 → 2 677,68 | -7,92 % |


Le premier passage Release était mitigé ; les comparaisons ultérieures dans le même processus et la mesure finale livrée confirment le bénéfice ECC P86. Les trois blocs lisent au maximum l'octet 2075 du corps principal ; aucune lecture ne prend ses données dans les parités P/Q qu'elle est en train d'écrire. Les dix colonnes recalculées donnent les mêmes valeurs.

### 2 — Backward isolé et comparaison après P86

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| ECC-Mode1-Backward-isolated | 12 427,45 → 12 429,80 | -0,02 % | 1 457,08 → 1 466,45 | -0,64 % |
| ECC-XA-Backward-isolated | 13 069,12 → 11 969,38 | 8,41 % | 1 461,40 → 1 545,75 | -5,77 % |

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| Backward-after-P86-1 | 11 441,33 → 10 555,58 | 7,74 % | 1 283,12 → 1 329,85 | -3,64 % |
| Backward-after-P86-2 | 10 988,25 → 11 001,42 | -0,12 % | 1 310,22 → 1 323,25 | -0,99 % |


Les 256 entrées sont exactes, mais le gain temporel n'est pas établi face au P86 seul. Candidat retiré : la livraison garde Backward scalaire et son tampon de 32 octets, tout en vectorisant les 86 colonnes P. Elle ne prétend donc pas livrer la suppression des transferts SIMD/mémoire du point 2.

### 3 — XA isolé, AVX2 puis scalaire forcé

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| ECC-Mode1-Xa-isolated | 12 761,42 → 12 257,25 | 3,95 % | 1 396,15 → 1 418,97 | -1,63 % |
| ECC-XA-Xa-isolated | 12 251,92 → 12 000,48 | 2,05 % | 1 493,50 → 1 612,78 | -7,99 % |

| Mesure | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| ECC-Mode1-Xa-isolated | 17 518,58 → 18 159,80 | -3,66 % | 2 607,35 → 2 636,38 | -1,11 % |
| ECC-XA-Xa-isolated | 17 616,90 → 18 442,32 | -4,69 % | 2 546,32 → 2 646,05 | -3,92 % |


AVX2 désactivé pour le processus scalaire via DOTNET_EnableAVX2=0 : contrôle sur x64, pas exécution native ARM64/x86. La suppression de l'EH et de la sauvegarde d'en-tête sur Mode 1 est constatée en IL et dans le JIT Release, sans gain temporel démontré. Candidat retiré ; la régression scalaire historique ne peut pas être déclarée corrigée. Le repli livré reprend les méthodes et le traitement d'en-tête du commit de référence, sans modification de son algorithme.

### 4 — Q16 en place

Les mesures isolées sont dans le tableau final ci-dessus. L'expansion descendante préserve les octets source encore nécessaires. Le chemin précaché garde InterleaveQ avec source/destination distinctes. Les autres locations ArrayPool du traitement des secteurs bruts restent inchangées.

### 5 — Précache groupé, essais non livrés

Les mesures suivantes incluent les tableaux définitifs du cache et leurs allocations. Six paires sur 1 024 secteurs, fichiers sources loués pendant chaque session, tailles 16/96, offset initial 11, stride égal à la largeur ou largeur+7. Les signaux variables observés sur les contrôles stridés montrent qu'il ne faut pas attribuer automatiquement ces écarts à une ligne de code.

| Candidat | Largeur | Contigu | Debug avant → après (ns/secteur) | Gain | Release avant → après (ns/secteur) | Gain |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| code proposé | 16 | oui | 477,39 → 505,13 | -5,81 % | 368,75 → 322,71 | 12,49 % |
| code proposé | 16 | non | 485,94 → 599,76 | -23,42 % | 290,04 → 322,22 | -11,09 % |
| code proposé | 96 | oui | 533,06 → 425,15 | 20,24 % | 369,53 → 310,64 | 15,94 % |
| code proposé | 96 | non | 665,09 → 551,22 | 17,12 % | 365,72 → 348,58 | 4,69 % |
| parcours initial préservé | 16 | oui | 570,95 → 446,09 | 21,87 % | 378,66 → 450,39 | -18,94 % |
| parcours initial préservé | 16 | non | 566,65 → 602,59 | -6,34 % | 415,92 → 425,10 | -2,21 % |
| parcours initial préservé | 96 | oui | 644,04 → 501,07 | 22,20 % | 431,79 → 354,30 | 17,95 % |
| parcours initial préservé | 96 | non | 619,48 → 623,44 | -0,64 % | 412,55 → 551,76 | -33,74 % |

Le candidat groupé est exact mais retiré pour absence de bénéfice suffisamment reproductible sur le périmètre mesuré ; les gains P–W et valeurs défavorables Q16 restent conservés. Les allocations chiffrées avant/après sont présentes dans les mêmes JSON et incluent les caches finaux. La livraison ne change donc ni l'ordre des lectures du précache ni sa sémantique d'annulation : le contrôle final ajouté par ce candidat a été retiré avec lui.

### Contrôles et portée des preuves

- Chaque étape ECC : 64 vecteurs Mode 1 et 64 XA, secteur complet identique, en-tête restauré, corruption Q détectée et canaris d'écriture intacts. Comparaison aussi des encodeurs Mode 1 et Form 1 complets.
- Backward expérimental : 256 valeurs réparties sur les lanes basse/haute, exactes face à la table de référence.
- Q16 livré : 256 motifs directs, secteur brut 2448 exact, contrôle précaché ; lecture différée réellement en attente, réussite, annulation et IOException propagées dans la référence et dans la livraison.
- Combinaison livrée : 32 secteurs Mode 1 cuits avec Q16, égalité des 2448 octets et mesure appariée indépendante.
- Candidat précache retiré : Q16 4 097 secteurs et P–W 684 secteurs, frontière de 64 Kio, appels contigus N → 2 contre N → N en stridé ; contenu principal et sous-canaux exacts. Sources CloneCD/MDS franchissant cette frontière exactes. Annulation sur le dernier bloc sans publication, puis reprise réussie, uniquement pour ce candidat non livré.
- Désassemblage et IL du candidat XA conservés dans `jit-scalar-Release.txt/json`. Le code natif P et Q de ce contrôle est de taille identique avant/après ; aucune cause exclusive du surcoût scalaire n'est affirmée.

Compilations ciblées MediaEngine Debug/Release et contrôles ci-dessus réussis. Aucun nouveau test permanent, aucune campagne de machine ni modification d'une autre puce. Les résultats anciens restent dans leurs dossiers ; ceux du présent lot sont dans `artifacts/optical-followup-results`. Aucun commit effectué.

Banc temporaire supprimé après conservation de tous les résultats et du désassemblage ; aucun processus du banc restant au contrôle final. Aucun test ni build relancé après ce nettoyage.
