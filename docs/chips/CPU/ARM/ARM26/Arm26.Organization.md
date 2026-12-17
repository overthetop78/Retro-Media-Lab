# ARM26 — Organisation du moteur CPU

Référence de départ : 351901864b5552f16abcc5fc0f32d2f853c45c1c.

ARM2 (ARMv2), ARM3 (ARMv2a) et ARM250 (ARMv2a, cœur ARM2as) utilisent une seule instance du moteur `CpuArm26`, sélectionnée par `Arm26Model`. L'ARM250 physique contient également MEMC, VIDC et IOC ; leurs instances restent assemblées dans `Arm250` et le bus de la carte reste emprunté.

- `CPU/ARM/Common/ARM26/Services/Execution/Interpreter/` : exécution actuelle et décodage des instructions.
- `Services/Execution/Arm26.Arithmetic.cs`, `Bus/`, `Pipeline/`, `Registers/`, `Timing/`, `Exceptions/`, `State/` : services réutilisables par les modes d'exécution. Ils ne dépendent pas d'un moteur dynarec.
- `CPU/ARM/ARM3/Services/` : cache et CP15 propres à l'ARM3. Les fichiers continuent de déclarer la même classe partielle `CpuArm26`, dans son namespace commun ; aucun second contexte ni intermédiaire à l'exécution. Les constantes matérielles du cache sont dans `ARM3/Constants/Arm3.Cache.Constants.cs`.
- L'ARM2 n'a pas d'implémentation isolée supplémentaire : ses différences existantes sont conservées dans le moteur partagé. Pas de dossier vide, pas de wrapper redondant.
- `CPU/ARM/ARM250/` : circuit intégré, séparé du câblage de la carte Acorn.
- `CPU/ARM/ARM7/ARM7DI/` : chantier distinct, non modifié ici.

## Préparation du dynarec

Le pipeline, les exceptions, le bus et les tests de condition sont communs. L'exécution native optionnelle recompile les opérations ALU simples sans mise à jour des flags, sans R15 et sans décalage d'un registre. Les autres instructions, notamment branches, mémoire et CP15, restent interprétées. Les fragments sont indexés par instruction effectivement prélevée, sans lecture directe ni entrée de cache d'adresse invitée. Le choix du moteur est indépendant du contexte sauvegardé.

Les trois architectures hôtes utilisent les émetteurs existants de `Chips/Common/Dynarec` et leurs pages exécutables immuables. Ce premier moteur natif n'est pas encore un recompilateur de blocs. L'interpréteur reste le choix par défaut jusqu'aux validations fonctionnelles et de performance.

Le futur traducteur devra préserver les transactions de bus, le pipeline visible, les échéances et interruptions, les abandons et changements de mode, la mémoire auto-modifiée et le cache ARM3 ; respecter la géométrie d'adresses et les particularités de chaque modèle. Ne pas traiter les instructions uniquement à partir d'une lecture mémoire hôte qui court-circuite les droits, signaux ou temporisations du bus. Aucun changement de format d'état ni de moteur d'exécution n'est effectué ici.

## Validation réalisée

Les résultats du lot sont consignés ci-dessous. Le code de production et les tests fournis ont été appliqués sans correction algorithmique supplémentaire.


### Contrôles du 17 décembre 2026

- Les **43 fichiers C#** (production, consommateurs et tests) correspondent exactement aux blocs du document `ARM26.Organisation.Lot2.md`. Aucun patch supplémentaire ni correction personnelle de production n'est ajouté.
- Les corps des méthodes du moteur, normalisés uniquement pour les alias des constantes ARM3 et les espaces/commentaires, sont conservés. Les **115 constantes** initiales gardent leur valeur ; les **six énumérations** conservent leurs membres et valeurs.
- Les deux consommateurs Acorn fournis ne changent que par la correction du namespace ARM250. Les anciens fichiers remplacés ont été supprimés ; les fichiers et services cibles sont ceux de la correspondance du lot.
- Aucune référence au namespace erroné ARM250 du lot précédent ni aucun ancien accès explicite aux constantes ARM3 déplacées ne subsiste dans les sources, tests et documents concernés. ARM7DI n'a aucune modification.
- Les formats de contexte, modèles CPU, transactions de bus et mécanismes d'exécution ne sont pas modifiés. Aucun dossier ARM2 vide, wrapper CPU ou dynarec fictif n'a été créé.

| Validation | Debug | Release |
|---|---:|---:|
| Compilation Chips et Acorn | Réussie, aucun avertissement | Réussie, aucun avertissement |
| Tests ARM26/ARM3/ARM250 existants | 72/72 | 72/72 |
| Contrôles CPU Archimedes existants concernés | 37/37 | 37/37 |
| Total ciblé | 109/109 | 109/109 |

Les tests incluent pipeline, exceptions, abandons, instructions, cache/CP15, remplissage différé, SWP ARM250, horloge vidéo intégrée et contextes CPU/ARM250. Les contrôles de carte retenus couvrent exécution ARM2/ARM3, écritures CAM, séquentialité MEMC, cycles de multiplication, fusion des cycles et reset, horloge interne ARM3 et bus verrouillé/DMA. Les autres périphériques et campagnes de démarrage ne sont pas relancés.

Commandes de compilation : `dotnet build src/RetroMediaLab.Emulation.Acorn/RetroMediaLab.Emulation.Acorn.csproj -c Debug --no-restore --verbosity quiet`, puis équivalent Release ; Chips est construit dans ses références. Tests puce : `dotnet test tests/RetroMediaLab.Chips.Tests/RetroMediaLab.Chips.Tests.csproj -c Debug --no-restore --filter FullyQualifiedName~CPU.ARM.Common.ARM26 --verbosity quiet`, puis Release. LocalEmulationTests est compilé avec `BuildProjectReferences=false`, puis exécuté sans compilation supplémentaire avec les onze méthodes concernées de `AcornEmuArchimedesBoardTests` : ArmExecutesResetRomAndWritesPhysicalRam, ArmWordStoresKeepTheCamAddressPinsThatSelectPhysicalPages, MemcForcesNonSequentialCyclesAtFourWordBoundaries, LockedBusDefersSoundDmaAndUnlockRestoresTheProgrammedStereoImage, MultiplyRepeatsMemoryCyclesOnlyOnMemc1, MergedFetchSharesOneClockExceptAtTheMemc1Boundary, NonInstructionAccessAndIndependentCycleCancelPendingMerge, ResetDoesNotRetainAMergedFetch, MemoryRevisionControlsArm2InternalClockLength, ResetRetainsMemoryRevisionAndReplacesThePreviousBusCycle, Arm3FastInternalClockDoesNotInheritTheArm2MemoryStretch.

Le projet transversal de tests signale uniquement l'avertissement NU1900 de Sega déjà connu, concernant l'accès aux données de vulnérabilités NuGet. Il n'empêche ni la compilation ni les validations ciblées. Aucun nouveau test permanent n'est ajouté.

### Comparaison CPU avant/après

Référence avant : `351901864b5552f16abcc5fc0f32d2f853c45c1c`, sources ARM26 conservées avant modification. Après : blocs C# fournis, worktree validé, sans commit à cette étape. Machine hôte : AMD Ryzen 7 5700X, Windows x64, SDK .NET 10.0.401.

Banc console temporaire compilant les sources du CPU commun et les partiels ARM3 ; l'ordre relatif des fichiers reproduit celui du projet Chips. Le bus de mesure est identique dans les deux versions : tableau de 1 024 mots, lectures/écritures synchrones et empreinte incrémentale FNV des transactions, incluant adresse, valeur, séquentialité, mode utilisateur/instruction, LOCK et cycles internes/fusionnés. Cet instrument a un coût inclus dans les temps ; les chiffres ne représentent pas un CPU sans bus ni ceux d'une machine complète.

Deux charges, exécutées séparément pour ARM2, le cœur ARM250 et ARM3 :

- ALU : opcodes E2800001, E0211000, E1A011A1, EAFFFFFB, boucle d'addition, EOR et décalage.
- Transferts : E3A02C01, E5920000, E2800001, E5820000, EAFFFFFB, adresse de données 0x100 ; le branchement répète la lecture/addition/écriture après initialisation.

Pour ARM3, six instructions préalables configurent les registres CP15 cacheable/updateable/contrôle (région 0 et cache activés), puis réinitialisent R0. Les deux autres modèles exécutent directement la charge ; seules les comparaisons avant/après d'un même modèle sont interprétées.

Protocole final : **une seule charge par processus**, 10 000 instructions d'échauffement, sept échantillons de 3 000 000 instructions, quatre processus alternés A/B/B/A pour chaque modèle/charge/configuration. Les binaires sont compilés avant la mesure ; `DOTNET_TieredCompilation=0` est limité aux processus du banc. Aucun test ni compilation en parallèle pendant les chronométrages. Allocations mesurées avec `GC.GetAllocatedBytesForCurrentThread` ; contextes et résultats sérialisés après les boucles chronométrées.

Le premier banc avait deux limites relevées puis corrigées : les partiels ARM3 étaient compilés après le moteur commun, contrairement au projet Chips, et les six charges se succédaient dans le même processus. Des écarts de +5,20 % en ALU ARM3 Debug et jusqu'à +12,56 % dans un passage ARM250 transferts Release ne se reproduisent pas avec le protocole final. Les mesures intermédiaires ne sont pas retenues comme preuve de régression de production. L'examen du JIT Release montre également un code natif `Step()` identique avant/après sur le passage inspecté. Aucune modification du CPU n'a été faite pour modifier ces résultats.

Valeur centrale : moyenne des deux médianes de sept échantillons pour chaque version. Unité : **ns/instruction** ; écart de durée `(après/avant - 1) × 100`.

| Configuration | Modèle | Charge | Avant | Après | Écart |
|---|---|---|---:|---:|---:|
| Debug | Arm2 | ALU | 112.156 | 112.116 | -0.04 % |
| Debug | Arm2 | Transfers | 126.943 | 127.589 | +0.51 % |
| Debug | Arm250 | ALU | 112.172 | 112.437 | +0.24 % |
| Debug | Arm250 | Transfers | 128.085 | 129.519 | +1.12 % |
| Debug | Arm3 | ALU | 123.873 | 122.732 | -0.92 % |
| Debug | Arm3 | Transfers | 153.269 | 151.759 | -0.99 % |
| Release | Arm2 | ALU | 22.465 | 22.713 | +1.10 % |
| Release | Arm2 | Transfers | 25.224 | 24.263 | -3.81 % |
| Release | Arm250 | ALU | 23.569 | 22.673 | -3.80 % |
| Release | Arm250 | Transfers | 23.213 | 22.971 | -1.04 % |
| Release | Arm3 | ALU | 29.327 | 29.447 | +0.41 % |
| Release | Arm3 | Transfers | 32.462 | 32.772 | +0.96 % |

Tous les passages mesurés donnent **0 octet alloué par instruction**. Les empreintes SHA-256 des contextes binaires, les nombres d'instructions et cycles, les empreintes des transactions de bus ordonnées, leurs compteurs et la mémoire finale sont identiques avant/après pour chaque charge et modèle. Ces contrôles complètent les assertions autonomes des tests existants ; les empreintes ne remplacent pas une validation exhaustive de tous les programmes invités.

Dispersion (ns/instruction) : minimum / moyenne arithmétique des 14 échantillons / valeur centrale précédente / maximum.

| Configuration | Modèle / charge | Avant : min / moyenne / médianes / max | Après : min / moyenne / médianes / max |
|---|---|---:|---:|
| Debug | Arm2.ALU | 108.333 / 113.692 / 112.156 / 136.340 | 109.089 / 113.942 / 112.116 / 135.026 |
| Debug | Arm2.Transfers | 124.584 / 128.862 / 126.943 / 146.764 | 124.303 / 130.422 / 127.589 / 151.088 |
| Debug | Arm250.ALU | 108.996 / 113.315 / 112.172 / 127.852 | 107.734 / 112.995 / 112.437 / 125.958 |
| Debug | Arm250.Transfers | 126.138 / 130.366 / 128.085 / 150.809 | 123.412 / 130.144 / 129.519 / 144.882 |
| Debug | Arm3.ALU | 118.429 / 127.866 / 123.873 / 158.848 | 116.755 / 122.025 / 122.732 / 125.201 |
| Debug | Arm3.Transfers | 150.269 / 153.750 / 153.269 / 161.203 | 148.525 / 153.675 / 151.759 / 171.562 |
| Release | Arm2.ALU | 21.139 / 22.612 / 22.465 / 26.590 | 22.123 / 23.315 / 22.713 / 25.370 |
| Release | Arm2.Transfers | 22.149 / 25.950 / 25.224 / 30.258 | 22.025 / 24.536 / 24.263 / 32.525 |
| Release | Arm250.ALU | 21.648 / 23.670 / 23.569 / 27.562 | 21.515 / 23.263 / 22.673 / 29.534 |
| Release | Arm250.Transfers | 21.973 / 23.719 / 23.213 / 26.657 | 21.638 / 23.044 / 22.971 / 24.874 |
| Release | Arm3.ALU | 28.520 / 29.558 / 29.327 / 31.317 | 28.727 / 29.982 / 29.447 / 32.916 |
| Release | Arm3.Transfers | 31.469 / 32.918 / 32.462 / 35.542 | 31.007 / 33.323 / 32.772 / 39.777 |

Les faibles différences finales et la dispersion ne justifient aucune revendication de gain. Le surcoût des passages intermédiaires n'est pas reproduit dans le banc final ; aucune régression temporelle significative et reproductible n'est établie sur ces charges. Aucun FPS, comparaison entre machines ou benchmark ARM7DI n'est effectué.

Les références, sources, projets, binaires, résultats bruts et désassemblages temporaires du banc sont supprimés après cette consolidation. Les 43 fichiers C# fournis sont vérifiés une dernière fois avant clôture. Aucun commit ni push créé.

## Lot 3 — état commité, 17 décembre 2026

Référence : `e3aa9c544924c5469e11f8aa8b84d050d798ca83`. Après : commit `d2346bc7c655a41b636e65a44da8f31f130afb1a`. Les blocs de `ARM26.Corrections.Lot3.md` sont appliqués ; la seule adaptation personnelle de production autorisée concerne la durée de vie du cache natif. Aucun changement ARM7DI, de contrat de bus, de scheduler ou des émetteurs communs.

### Durée de vie des fragments natifs

Le dictionnaire de fragments reste partagé et borné. Chaque CPU acquiert une référence par instruction compilée dont il se sert ; cette acquisition se fait sous le verrou déjà utilisé lors de la recherche/compilation. Les entrées chaudes ne font aucun comptage de références, ne prennent aucun verrou et ne font aucune allocation supplémentaire. Une instance conserve ses références pendant sa session native, même si une collision remplace une entrée de sa table locale.

La désactivation du mode natif ou `CpuArm26.Dispose()` rend toutes ses références. La dernière référence à un fragment retire celui-ci du dictionnaire et libère sa mémoire exécutable. Une nouvelle session peut le compiler à nouveau. Une finalisation de secours protège les sessions abandonnées ; les propriétaires normaux libèrent explicitement le CPU : `Arm250.Dispose()` et `ArchimedesMachine.Dispose()`, déjà appelé par la fermeture du cœur Acorn. Les ressources et bus empruntés ne sont pas détruits. Comme le pipeline et les registres, un CPU ne doit pas être exécuté et fermé simultanément ; des CPU distincts peuvent partager les fragments.

Les tests vérifient la même adresse entre deux utilisateurs, la survie après le premier départ, la fermeture effective du SafeHandle au dernier départ, la recompilation ultérieure et la libération par désactivation/fermeture du CPU.

### Validations fonctionnelles acquises

- Compilation Chips et Acorn Debug/Release : réussie, zéro avertissement.
- 92/92 tests ARM26 dans chaque configuration : pipeline et exceptions existants, 256 combinaisons condition/NZCV, neuf opérations natives immédiates/registre sur les trois modèles avec `NativeInstructions > 0`, fetch après modification de code, banques ARM2 différées, IRQ/FIQ et abandon de prélecture, cache ARM3 actif et contextes dans les deux sens.
- Les contextes ARM26 v1 restent de 5 648 octets. Les cas supplémentaires refusent un remplissage terminé/aborté incohérent, une adresse ou un tag désaligné, une ligne déjà valide en remplissage et des tags valides dupliqués ; ni CPU ni bus ne sont modifiés lors du refus.
- 47/47 contrôles de carte/configuration Acorn préexistants, dans chaque configuration. Les cinq nouveaux cas du sélecteur d’exécution passent également dans chaque configuration (52/52 au total). Le projet transversal conserve uniquement le NU1900 Sega déjà connu, consultation NuGet des vulnérabilités indisponible.
- Corpus temporaire indépendant exécutant les sources avant/après : 2 400 cas par modèle, 7 200 au total, en Release. Conditions, ALU sans S avec retenues/décalages/R15, MUL/MLA avec cas spéciaux Rd=Rm/R15 et valeurs limites/pseudo-aléatoires. Empreintes des contextes et du bus identiques pour chaque optimisation isolée et pour le worktree complet. Ce corpus ne constitue pas un démarrage RISC OS.

Hôte réellement exécuté : Windows x64, Ryzen 7 5700X, .NET 10. Les sources x86 et Arm64 sont compilées dans le projet ; leurs ABI, et Linux, ne sont pas validés par une exécution sur cet hôte.

### Mesures intrinsèques

Banc temporaire dans `artifacts/Tests_Chips/CPU/ARM/ARM26/Benchmarks/`, sources de référence conservées avant modification. Ordre relatif des partiels ARM3 puis ARM26 conforme au projet Chips. Une charge par processus, `DOTNET_TieredCompilation=0` limité au processus enfant, 10 000 instructions de chauffe, sept échantillons de 1 000 000 instructions, alternance A/B/B/A. Aucune compilation ou suite de tests exécutée en parallèle des chronométrages. Bus commun de 1 024 mots avec empreinte FNV des transactions, LOCK, cycles internes/fusionnés ; son coût est inclus.

Les chiffres ci-dessous ne sont pas directement comparables aux valeurs du lot 2, dont les charges/durées étaient différentes. Avant/après d’une même ligne utilisent exactement le même programme, le même bus et la même durée. La table de conditions, l’ALU sans S et la multiplication sont mesurées isolément à partir des sources de référence ; aucun changement expérimental de production n’est ajouté pour les mesurer.

Valeur centrale : moyenne des deux médianes de sept échantillons par version ; ns/instruction, écart de durée `(après/avant−1)×100`. Les contextes finaux, cycles et empreintes de bus sont identiques dans tous les passages.

| Configuration | Modèle | Charge / modification | Avant | Après | Écart |
|---|---|---|---:|---:|---:|
| Debug | 0 | Conditions / Conditions Interpreter | 101.715 | 163.720 | +60.96 % |
| Debug | 0 | Alu / Alu Interpreter | 121.452 | 108.034 | -11.05 % |
| Debug | 0 | MultiplyShort / Multiply Interpreter | 128.214 | 119.108 | -7.10 % |
| Debug | 0 | MultiplyLong / Multiply Interpreter | 213.816 | 145.325 | -32.03 % |
| Debug | 0 | Alu / Current Interpreter | 115.574 | 102.442 | -11.36 % |
| Debug | 0 | Alu / Current Native | 113.462 | 99.343 | -12.44 % |
| Debug | 2 | Alu / Current Interpreter | 127.220 | 121.351 | -4.61 % |
| Debug | 2 | Alu / Current Native | 129.501 | 115.959 | -10.46 % |
| Debug | 1 | Alu / Current Interpreter | 111.259 | 102.681 | -7.71 % |
| Debug | 1 | Alu / Current Native | 110.437 | 96.123 | -12.96 % |
| Release | 0 | Conditions / Conditions Interpreter | 18.933 | 17.159 | -9.37 % |
| Release | 0 | Alu / Alu Interpreter | 21.773 | 22.011 | +1.09 % |
| Release | 0 | MultiplyShort / Multiply Interpreter | 28.444 | 23.810 | -16.29 % |
| Release | 0 | MultiplyLong / Multiply Interpreter | 61.881 | 36.855 | -40.44 % |
| Release | 0 | Alu / Current Interpreter | 23.388 | 19.542 | -16.45 % |
| Release | 0 | Alu / Current Native | 22.578 | 20.114 | -10.91 % |
| Release | 2 | Alu / Current Interpreter | 29.203 | 25.559 | -12.48 % |
| Release | 2 | Alu / Current Native | 27.704 | 22.705 | -18.04 % |
| Release | 1 | Alu / Current Interpreter | 22.547 | 19.660 | -12.81 % |
| Release | 1 | Alu / Current Native | 22.792 | 21.307 | -6.52 % |

La version de référence est toujours l’interpréteur historique dans ce tableau ; le tableau suivant isole le natif par rapport au **nouvel** interpréteur.

| Configuration | Modèle | Interpréteur actuel | Natif actuel | Écart |
|---|---|---:|---:|---:|
| Debug | 0 | 104.936 | 100.993 | -3.76 % |
| Debug | 2 | 116.747 | 107.829 | -7.64 % |
| Debug | 1 | 103.701 | 101.725 | -1.91 % |
| Release | 0 | 20.369 | 18.631 | -8.53 % |
| Release | 2 | 27.936 | 24.579 | -12.02 % |
| Release | 1 | 20.406 | 18.544 | -9.12 % |

Les charges ALU/natif et multiplication mesurées ont zéro octet alloué à chaud. La table de conditions fournie présente une exception majeure : **54 octets/instruction en moyenne sur la charge conditionnelle Debug**, soit 378 000 000 octets sur 7 000 000 instructions par passage ; zéro pour la référence et pour Release. Le gain Release ne justifie pas de valider cette régression Debug. La décision sur un stockage partagé sans allocation ou le retrait de cette optimisation est demandée à l’utilisateur ; aucune correction personnelle de cette table n’est appliquée.

Compilation seule des neuf fragments, hors boucle d’exécution : appels directs au compilateur natif, première série incluant le JIT hôte et l’initialisation, puis libération des pages et seconde série après chauffe des services. Ces allocations sont hors chemin chaud.

| Configuration | Première série totale (µs) | Série après chauffe totale (µs) | Médiane après chauffe / fragment (µs) | Octets gérés après chauffe, neuf fragments |
|---|---:|---:|---:|---:|
| Debug | 12975.200 | 78.800 | 6.000 | 3408 |
| Release | 14829.600 | 54.600 | 4.600 | 3408 |

Ces mesures courtes n’annoncent pas un coût universel de compilation. Les gains sont limités aux programmes synthétiques testés ; le choix par défaut reste interpréteur.

### Réserves avant clôture

- Table de conditions Debug : correction ou retrait en attente de décision explicite.
- Démarrage RISC OS et scénario fonctionnel réel ARM2/ARM3/ARM250 en Debug/Release, interpréteur/natif : **non effectués** ; chemin des ROM demandé à l’utilisateur. Aucun FPS machine n’est inventé ni déduit des ns/instruction.
- Les binaires, sources et résultats du banc restent temporairement disponibles pour reprendre les points en attente. Le nettoyage final interviendra après consolidation et clôture ; aucune ancienne référence extérieure à ce lot n’est supprimée.
- Lot 3 commité sous `d2346bc7c` ; aucune publication distante effectuée.

## Lot 4 — corrections et mesures machine en cours

Base : `d2346bc7c655a41b636e65a44da8f31f130afb1a` ; historique avant lot 3 : `e3aa9c544924c5469e11f8aa8b84d050d798ca83`. Corrections validées commitées à la demande de l’utilisateur ; campagne FPS complémentaire encore en cours au moment du commit. Aucun changement de contrôleur, MediaEngine, VIDC, MEMC, scheduler ou ARM7DI.

### Corrections obligatoires validées

- Table privée `ushort[]` initialisée une fois ; accès direct par `GetConditionMask()`. Valeurs des seize masques inchangées. La réserve Debug du lot 3 est résolue : zéro allocation à chaud dans les deux configurations.
- Refus d’une `Lease` déjà fermée sous le verrou existant, avant acquisition d’un fragment partagé ou nouveau. Test de refus et fermeture de la dernière référence réussi. Le mécanisme de partage/libération du lot 3 est conservé.
- `GC.KeepAlive(_nativeLease)` après le retour du fragment ; aucun verrou ni comptage de référence par instruction ajouté.
- 14 tests ciblés réussis en Debug et Release pour les corrections obligatoires, dont les 256 couples condition/NZCV. Le corpus de 7 200 cas du lot 3 n’est pas relancé.
- Les candidats facultatifs sont mesurés séparément ; 17 tests ciblés passent dans les deux configurations avec le candidat complet, dont trois nouveaux cas sous allocation et collectes GC forcées sur un autre thread. Le thread est arrêté et joint dans finally.

Références .NET consultées : [GC.KeepAlive](https://learn.microsoft.com/en-us/dotnet/api/system.gc.keepalive?view=net-10.0) et [SuppressGCTransition](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.suppressgctransitionattribute?view=net-10.0). La suppression de transition ne concerne que les fragments ALU feuilles sans boucle, appel, verrou ou E/S ; elle n’est pas généralisée aux services communs.

### Table de conditions : mesures isolées

Banc existant, même charge Conditions : une charge par processus, 10 000 instructions de chauffe, sept échantillons de 1 000 000 instructions, quatre processus A/B/B/A. DOTNET_TieredCompilation=0 uniquement dans les processus enfants. Valeur centrale : moyenne des deux médianes de sept échantillons. Contextes binaires, cycles et empreintes de bus identiques pour chaque comparaison.

| Configuration | Référence | Avant ns/instruction | Après ns/instruction | Écart durée | Allocation après |
|---|---|---:|---:|---:|---:|
| Debug | Switch historique e3aa9c544 | 103.192 | 92.085 | -10.76 % | 0 octet/instruction |
| Debug | Table du lot 3 d2346bc7c | 156.875 | 87.536 | -44.20 % | 0 octet/instruction |
| Release | Switch historique e3aa9c544 | 18.395 | 17.463 | -5.07 % | 0 octet/instruction |
| Release | Table du lot 3 d2346bc7c | 16.870 | 16.740 | -0.78 % | 0 octet/instruction |

### Candidats facultatifs : mesures indépendantes

C : corrections obligatoires, appel natif ordinaire ; C1 : C avec filtre CandidateRejectMask ; C2 : C1 avec SuppressGCTransition. Même protocole intrinsèque, même bus et mêmes nombres d’instructions. Toutes les comparaisons donnent les mêmes contextes, cycles et transactions ; zéro allocation à chaud. Les chiffres ci-dessous sont intrinsèques, pas des FPS.

| Configuration | Modèle | Charge | Comparaison | Avant ns/instruction | Après | Écart durée |
|---|---|---|---|---:|---:|---:|
| Debug | 0 | Alu | C → C1 | 97.540 | 96.460 | -1.11 % |
| Debug | 0 | Transfers | C → C1 | 125.453 | 114.863 | -8.44 % |
| Debug | 2 | Alu | C → C1 | 108.045 | 107.745 | -0.28 % |
| Debug | 2 | Transfers | C → C1 | 147.219 | 137.980 | -6.28 % |
| Debug | 1 | Alu | C → C1 | 97.038 | 95.905 | -1.17 % |
| Debug | 1 | Transfers | C → C1 | 126.808 | 116.026 | -8.50 % |
| Debug | 0 | Alu | C1 → C2 | 94.402 | 98.556 | +4.40 % |
| Debug | 0 | Transfers | C1 → C2 | 120.305 | 113.728 | -5.47 % |
| Debug | 2 | Alu | C1 → C2 | 103.728 | 105.393 | +1.61 % |
| Debug | 2 | Transfers | C1 → C2 | 137.213 | 142.587 | +3.92 % |
| Debug | 1 | Alu | C1 → C2 | 96.947 | 94.928 | -2.08 % |
| Debug | 1 | Transfers | C1 → C2 | 115.927 | 115.804 | -0.11 % |
| Release | 0 | Alu | C → C1 | 18.786 | 17.361 | -7.58 % |
| Release | 0 | Transfers | C → C1 | 23.046 | 20.542 | -10.87 % |
| Release | 2 | Alu | C → C1 | 22.332 | 23.902 | +7.03 % |
| Release | 2 | Transfers | C → C1 | 31.786 | 29.408 | -7.48 % |
| Release | 1 | Alu | C → C1 | 19.271 | 16.361 | -15.10 % |
| Release | 1 | Transfers | C → C1 | 24.029 | 21.069 | -12.32 % |
| Release | 0 | Alu | C1 → C2 | 16.938 | 15.208 | -10.21 % |
| Release | 0 | Transfers | C1 → C2 | 20.403 | 19.822 | -2.85 % |
| Release | 2 | Alu | C1 → C2 | 23.569 | 20.511 | -12.97 % |
| Release | 2 | Transfers | C1 → C2 | 29.340 | 29.894 | +1.89 % |
| Release | 1 | Alu | C1 → C2 | 17.144 | 14.879 | -13.21 % |
| Release | 1 | Transfers | C1 → C2 | 20.737 | 19.852 | -4.27 % |

Le filtre améliore les charges mixtes avec transferts sur les trois modèles en Debug et Release. Certaines mesures ALU sont défavorables : elles ne sont pas masquées. La suppression de transition améliore l’ALU Release ; ses chiffres Debug sont irréguliers. Le candidat complet reste soumis aux mesures machine avant décision finale de conservation.

### Validation RISC OS et protocole FPS

ROM originale lue directement dans le dossier utilisateur du module : `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\acorn\Firmware\Acorn Archimedes RISC OS 3.11.bin`, 2 097 152 octets, SHA1 `3487729e87bebc9cb51665838c27beff22f7b3bd`, SHA256 `e916a0b84a2c8d96d43731ec9a02c9dff31312c95bca725b2b60e7eb3bfe7384`. Aucune copie de ROM créée.

Le bureau a été contrôlé visuellement sur ARM2, ARM3, A3010, A3020 et A4000 avec 1 000 appels de démarrage. À 600 appels, le premier essai ARM2 affichait encore Initialise : ses chiffres ne sont pas retenus comme benchmark de bureau. Un premier contrôle prolongé à 1 800 appels avait confirmé le bureau ; le contrôle à 1 000 appels le confirme ensuite sur les cinq modèles.

Le diagnostic temporaire fourni a été compilé dans le projet LocalEmulationTests existant puis son source conservé sous artifacts/Tests_Machines/Acorn/Benchmarks/Arm26.Fps.Diagnostic.cs ; import System.IO explicite, capture PNG facultative hors chronométrage avec ressources Skia libérées. Les sources historiques sont sélectionnées par une cible MSBuild temporaire limitée aux fichiers modifiés, sans checkout ni copie complète du dépôt. Les assemblages utiles des références sont conservés dans Baseline/Debug et Baseline/Release ; ceux des corrections/candidats dans Current.

La campagne est en cours : processus distincts A/B/B/A, 1 000 appels de démarrage puis 200 vraies images VIDC, sans VSync ni attente hôte. RAM 4 Mio, date/CMOS fixes, ARM2 8 MHz/MEMC1, ARM3 25 MHz/MEMC1A, ARM250 sur les trois cartes. Les empreintes et compteurs invités sont comparés avant toute conclusion de débit. Aucun FPS Linux, x86 ou ARM64 n’est annoncé. Le commit demandé ne constitue pas la clôture de la campagne.


### Adaptation du banc autorisée par l’utilisateur

Après mesure du coût Debug (premier ARM2 : 68,3 s de démarrage avant les 200 images), l’utilisateur autorise explicitement de séparer le démarrage froid des passages chauds repris, sans changement de production. Les passages froids complets déjà acquis sont conservés.

La sauvegarde machine complète existante ne concerne que les cartes ARM250 A3010/A3020/A4000. Le banc utilise leurs CaptureState/RestoreState existants ; aucune sauvegarde ARM2/ARM3 n’est ajoutée. Les derniers passages ARM3 restent froids.

Les états des trois cartes sont capturés après 1 000 appels avec la ROM originale, RAM/date/CMOS identiques. Chaque processus repris restaure cet état, vérifie CaptureState octet par octet, exécute 200 images identiques pour échauffer le JIT et le natif, restaure de nouveau le même état matériel puis mesure les 200 images. Le cache natif de l’hôte n’est pas sérialisé : son échauffement suit la même séquence pour chaque référence/mode. Les résultats repris ne sont pas mélangés statistiquement aux résultats froids.

Validation initiale A3010 : historique/interpréteur, lot 3/natif et lot 4/natif, Debug et Release ; six reprises donnent exactement les empreintes, compteurs invités et dimensions des passages froids. La vérification est répétée dans chaque processus avant d’accepter ses chiffres. Le diagnostic commun détecte IDisposable via un objet à l’exécution pour rester compatible avec la référence historique qui ne l’implémentait pas.

La campagne froide interrompue pour cette adaptation ne fournit aucun chiffre pour son passage inachevé ; ses résultats complets sont réutilisés. Aucun code de production n’est modifié pour cette adaptation.


### Conservation demandée des builds de test

L’utilisateur demande explicitement de conserver les builds de test pour de futures comparaisons. Les références Baseline/Current Debug/Release, leurs symboles et les manifestes d’identification ne seront donc pas supprimés à la clôture du lot. Les versions froides et le diagnostic de reprise restent distingués. Le nettoyage final exclut ces références réutilisables.

### Résultats machine disponibles au commit demandé

Valeurs centrales : médianes des deux passages de chaque version dans une séquence A/B/B/A complète. Les groupes incomplets sont exclus. Cold et Resumed ne sont pas regroupés. History compare historique → lot 3 ; Lot4Interpreter compare lot 3 → lot 4 interpréteur ; Lot4Native compare interpréteur → natif du lot 4 ; PreviousNative compare interpréteur → natif du lot 3 ; CandidateConfirmation compare corrections obligatoires → candidat complet, en natif.

| Configuration | Modèle | Protocole | Comparaison | Avant FPS | Après FPS | Écart FPS |
|---|---|---|---|---:|---:|---:|
| Release | ARM2 | Cold | History | 96.082 | 98.248 | +2.25 % |
| Release | ARM2 | Cold | Lot4Interpreter | 92.668 | 99.144 | +6.99 % |
| Release | ARM2 | Cold | Lot4Native | 98.101 | 95.060 | -3.10 % |
| Release | ARM2 | Cold | PreviousNative | 94.264 | 93.678 | -0.62 % |
| Release | ARM2 | Cold | CandidateConfirmation | 93.077 | 92.604 | -0.51 % |
| Release | ARM3 | Cold | History | 55.035 | 55.152 | +0.21 % |
| Release | ARM3 | Cold | Lot4Interpreter | 54.968 | 53.639 | -2.42 % |
| Release | ARM3 | Cold | Lot4Native | 53.289 | 57.917 | +8.69 % |
| Release | ARM3 | Cold | PreviousNative | 55.902 | 54.331 | -2.81 % |
| Release | A3010 | Cold | History | 46.820 | 47.003 | +0.39 % |
| Release | A3010 | Cold | Lot4Interpreter | 45.540 | 45.857 | +0.69 % |
| Release | A3010 | Cold | Lot4Native | 46.267 | 46.465 | +0.43 % |
| Release | A3010 | Cold | PreviousNative | 46.203 | 45.012 | -2.58 % |
| Release | A3020 | Cold | History | 45.778 | 44.257 | -3.32 % |
| Release | A3020 | Cold | Lot4Interpreter | 45.636 | 45.004 | -1.39 % |
| Release | A3020 | Cold | Lot4Native | 43.880 | 44.437 | +1.27 % |
| Release | A3020 | Cold | PreviousNative | 45.636 | 45.868 | +0.51 % |
| Release | A4000 | Cold | History | 44.230 | 45.193 | +2.18 % |
| Release | A4000 | Cold | Lot4Interpreter | 44.202 | 42.846 | -3.07 % |
| Release | A4000 | Cold | Lot4Native | 44.019 | 43.080 | -2.13 % |
| Release | A4000 | Cold | PreviousNative | 43.158 | 40.390 | -6.41 % |
| Debug | ARM2 | Cold | History | 15.801 | 14.594 | -7.64 % |
| Debug | ARM2 | Cold | Lot4Interpreter | 14.979 | 15.779 | +5.34 % |
| Debug | ARM2 | Cold | Lot4Native | 15.573 | 15.456 | -0.75 % |
| Debug | ARM2 | Cold | PreviousNative | 15.161 | 14.590 | -3.77 % |
| Debug | ARM2 | Cold | CandidateConfirmation | 14.532 | 15.718 | +8.16 % |
| Debug | ARM3 | Cold | History | 10.605 | 9.618 | -9.31 % |
| Debug | ARM3 | Cold | Lot4Interpreter | 9.717 | 10.535 | +8.41 % |
| Debug | ARM3 | Cold | Lot4Native | 10.090 | 10.179 | +0.89 % |
| Debug | ARM3 | Cold | PreviousNative | 9.332 | 9.012 | -3.43 % |
| Debug | A3010 | Resumed | History | 7.738 | 7.503 | -3.03 % |
| Debug | A3010 | Resumed | Lot4Interpreter | 7.608 | 7.833 | +2.95 % |
| Debug | A3010 | Resumed | Lot4Native | 7.527 | 7.658 | +1.74 % |

Toutes ces séquences acceptées conservent les empreintes vidéo, audio, CPU et MEMC ainsi que les compteurs invités contrôlés par le banc. La dispersion des passages interdit de conclure à un gain FPS universel ; le natif ne couvre qu’environ 5 % des instructions de ce bureau. L’interpréteur reste le moteur par défaut. Les chiffres défavorables sont conservés.

Limites : bureau RISC OS uniquement, sans scénario applicatif ou jeu ; Windows x64 uniquement. Les dernières comparaisons Debug ARM250 et leur analyse finale restent en cours. Les 17 tests ciblés Debug/Release et les mesures intrinsèques sont acquis ; aucun résultat restant n’est présenté comme réussi. La clôture du lot reste distincte de ce commit.
