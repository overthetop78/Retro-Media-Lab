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

## Blocs ARM26 — code fourni après ceb42b735

Base : `ceb42b735860b9c9f7de5f32438984dad15865b6`. Application des 15 blocs complets du document ARM26.Optimisations.Interpreter.Dynarec.Blocs.md : douze remplacements et trois créations. Aucun autre changement de production. Le moteur de blocs utilise DynamicMethod et le JIT CLR ; il ne constitue pas un backend assembleur intégral. Les anciennes feuilles natives Step restent disponibles. Le contexte ARM26 v1 et le choix interpréteur par défaut sont inchangés. Aucun changement de contrôleur, bus, MEMC, IOC, VIDC, MediaEngine ou ARM7DI.

### Validation fonctionnelle

- 106 tests ARM26 réussis en Debug et Release, dont les dix nouveaux cas de blocs sur ALU/flags, transferts, branchements, automodification, cache ARM3 actif, restauration, interruptions et limites de cycles.
- 76 contrôles Acorn ciblés réussis par configuration (les 74 existants et deux cas supplémentaires). RunFrame est comparé entre interpréteur et blocs avant programmation vidéo et avec VIDC programmé : images, PCM, ticks, instructions et contexte CPU identiques ; CompiledInstructions strictement positif ; CPU fermé dans finally. Le petit programme de test branche vers une boucle dans la fenêtre ROM persistante, indépendante de la suppression de l’overlay de démarrage.
- Chips et Acorn compilent dans les deux configurations. Le projet LocalEmulationTests signale seulement l’avertissement NU1900 déjà présent pour la consultation NuGet des vulnérabilités via le projet Sega ; aucune correction hors périmètre.

### Mesures finales intrinsèques

À la demande de l’utilisateur, les mesures intermédiaires isolées sont abandonnées : seuls les tests ns et FPS de la version complète sont exécutés après les modifications. Banc existant enrichi des charges mixtes, sans nouveau projet de tests. Windows x64, .NET 10, DOTNET_TieredCompilation=0 dans les processus de mesure uniquement. Une charge par processus, 10 000 instructions de chauffe puis sept passages de 1 000 000 instructions, quatre processus A/B/B/A. Valeur centrale : médiane des deux médianes de processus ; intervalle : minimum et maximum de ces deux médianes. Même protocole et même programme pour les deux versions. ARM3 utilise la séquence CP15 existante d’activation de son cache.

Interpreter : Step ceb42b735 → Step révisé. Native : anciennes feuilles natives Step → nouveau RunWhile par blocs. NewModes : Step interprété révisé → RunWhile par blocs révisé. Le prédicat du banc s’arrête au même nombre exact d’instructions ; il est alloué hors chronométrage. Les compilations initiales et la chauffe ont leur durée/allocation séparées dans les résultats conservés ; ce coût global de chauffe n’est pas présenté comme un coût de compilation pur.

| Config. | CPU | Charge | Comparaison | Avant ns [min–max] | Après ns [min–max] | Écart durée |
|---|---|---|---|---:|---:|---:|
| Debug | Arm2 | Conditions | Interpreter | 90.505 [87.418–93.593] | 98.674 [97.972–99.376] | +9.03 % |
| Debug | Arm2 | Conditions | Native | 90.104 [89.733–90.475] | 95.580 [95.425–95.734] | +6.08 % |
| Debug | Arm2 | Conditions | NewModes | 98.977 [95.285–102.669] | 97.177 [96.984–97.370] | -1.82 % |
| Debug | Arm2 | Alu | Interpreter | 105.744 [102.028–109.459] | 109.420 [109.375–109.466] | +3.48 % |
| Debug | Arm2 | Alu | Native | 97.546 [95.353–99.740] | 93.832 [93.423–94.240] | -3.81 % |
| Debug | Arm2 | Alu | NewModes | 107.927 [102.663–113.192] | 94.526 [93.715–95.337] | -12.42 % |
| Debug | Arm2 | MultiplyShort | Interpreter | 113.730 [111.834–115.626] | 126.171 [125.292–127.049] | +10.94 % |
| Debug | Arm2 | MultiplyShort | Native | 125.288 [124.933–125.643] | 142.922 [142.429–143.414] | +14.07 % |
| Debug | Arm2 | MultiplyShort | NewModes | 125.764 [125.647–125.881] | 139.809 [139.310–140.309] | +11.17 % |
| Debug | Arm2 | MultiplyLong | Interpreter | 140.700 [140.622–140.778] | 157.643 [156.569–158.717] | +12.04 % |
| Debug | Arm2 | MultiplyLong | Native | 150.458 [149.506–151.410] | 173.377 [172.599–174.156] | +15.23 % |
| Debug | Arm2 | MultiplyLong | NewModes | 155.322 [153.584–157.061] | 175.494 [170.415–180.572] | +12.99 % |
| Debug | Arm2 | Transfers | Interpreter | 111.945 [109.133–114.758] | 122.405 [122.236–122.574] | +9.34 % |
| Debug | Arm2 | Transfers | Native | 113.713 [112.454–114.973] | 140.140 [135.397–144.882] | +23.24 % |
| Debug | Arm2 | Transfers | NewModes | 126.060 [124.465–127.656] | 134.160 [131.202–137.119] | +6.43 % |
| Debug | Arm2 | Mixed | Interpreter | 138.385 [137.192–139.578] | 142.413 [140.746–144.080] | +2.91 % |
| Debug | Arm2 | Mixed | Native | 143.092 [142.082–144.103] | 139.105 [135.612–142.597] | -2.79 % |
| Debug | Arm2 | Mixed | NewModes | 141.812 [140.841–142.783] | 139.367 [138.961–139.773] | -1.72 % |
| Debug | Arm250 | Conditions | Interpreter | 86.819 [85.615–88.022] | 100.493 [96.331–104.654] | +15.75 % |
| Debug | Arm250 | Conditions | Native | 90.066 [88.419–91.712] | 94.072 [92.532–95.611] | +4.45 % |
| Debug | Arm250 | Conditions | NewModes | 99.838 [99.067–100.609] | 96.626 [96.393–96.859] | -3.22 % |
| Debug | Arm250 | Alu | Interpreter | 103.025 [100.739–105.312] | 107.898 [107.801–107.995] | +4.73 % |
| Debug | Arm250 | Alu | Native | 95.935 [93.414–98.457] | 92.223 [91.940–92.506] | -3.87 % |
| Debug | Arm250 | Alu | NewModes | 104.358 [103.462–105.254] | 96.955 [94.891–99.020] | -7.09 % |
| Debug | Arm250 | MultiplyShort | Interpreter | 118.492 [113.538–123.446] | 124.191 [123.371–125.011] | +4.81 % |
| Debug | Arm250 | MultiplyShort | Native | 124.434 [122.962–125.905] | 140.761 [139.380–142.143] | +13.12 % |
| Debug | Arm250 | MultiplyShort | NewModes | 128.261 [124.604–131.918] | 138.886 [137.415–140.357] | +8.28 % |
| Debug | Arm250 | MultiplyLong | Interpreter | 143.894 [142.621–145.167] | 155.856 [154.585–157.126] | +8.31 % |
| Debug | Arm250 | MultiplyLong | Native | 149.926 [149.093–150.759] | 173.594 [171.058–176.131] | +15.79 % |
| Debug | Arm250 | MultiplyLong | NewModes | 156.484 [155.631–157.337] | 170.643 [167.653–173.633] | +9.05 % |
| Debug | Arm250 | Transfers | Interpreter | 111.815 [109.646–113.984] | 123.989 [118.283–129.694] | +10.89 % |
| Debug | Arm250 | Transfers | Native | 114.268 [112.895–115.641] | 128.560 [128.379–128.741] | +12.51 % |
| Debug | Arm250 | Transfers | NewModes | 120.719 [120.636–120.802] | 130.144 [129.087–131.201] | +7.81 % |
| Debug | Arm250 | Mixed | Interpreter | 140.425 [138.914–141.936] | 147.532 [147.319–147.744] | +5.06 % |
| Debug | Arm250 | Mixed | Native | 143.482 [143.356–143.608] | 137.535 [137.479–137.590] | -4.14 % |
| Debug | Arm250 | Mixed | NewModes | 144.188 [142.188–146.187] | 140.215 [137.899–142.530] | -2.76 % |
| Debug | Arm3 | Alu | Interpreter | 118.010 [116.404–119.617] | 132.874 [129.197–136.550] | +12.60 % |
| Debug | Arm3 | Alu | Native | 105.280 [105.091–105.469] | 116.407 [116.318–116.496] | +10.57 % |
| Debug | Arm3 | Alu | NewModes | 132.807 [128.401–137.213] | 119.260 [116.548–121.972] | -10.20 % |
| Debug | Arm3 | Transfers | Interpreter | 142.737 [140.084–145.390] | 167.419 [166.436–168.403] | +17.29 % |
| Debug | Arm3 | Transfers | Native | 136.551 [134.245–138.857] | 174.963 [173.774–176.151] | +28.13 % |
| Debug | Arm3 | Transfers | NewModes | 165.617 [164.321–166.913] | 169.986 [166.398–173.574] | +2.64 % |
| Debug | Arm3 | Mixed | Interpreter | 171.286 [169.991–172.580] | 184.919 [184.291–185.547] | +7.96 % |
| Debug | Arm3 | Mixed | Native | 177.377 [172.422–182.333] | 189.039 [187.256–190.822] | +6.57 % |
| Debug | Arm3 | Mixed | NewModes | 190.194 [189.381–191.007] | 174.743 [173.783–175.702] | -8.12 % |
| Release | Arm2 | Conditions | Interpreter | 17.267 [16.676–17.857] | 15.433 [15.204–15.663] | -10.62 % |
| Release | Arm2 | Conditions | Native | 14.770 [14.331–15.209] | 16.317 [15.816–16.817] | +10.47 % |
| Release | Arm2 | Conditions | NewModes | 15.349 [15.186–15.513] | 15.174 [15.160–15.188] | -1.14 % |
| Release | Arm2 | Alu | Interpreter | 20.690 [20.321–21.059] | 17.683 [17.208–18.158] | -14.53 % |
| Release | Arm2 | Alu | Native | 14.285 [13.992–14.578] | 16.153 [15.974–16.332] | +13.08 % |
| Release | Arm2 | Alu | NewModes | 18.298 [17.468–19.128] | 17.281 [16.618–17.944] | -5.56 % |
| Release | Arm2 | MultiplyShort | Interpreter | 22.490 [21.850–23.131] | 20.738 [20.730–20.746] | -7.79 % |
| Release | Arm2 | MultiplyShort | Native | 22.765 [22.666–22.863] | 23.671 [23.059–24.284] | +3.98 % |
| Release | Arm2 | MultiplyShort | NewModes | 20.575 [20.496–20.654] | 23.758 [23.511–24.006] | +15.47 % |
| Release | Arm2 | MultiplyLong | Interpreter | 36.036 [35.671–36.400] | 34.283 [33.671–34.895] | -4.86 % |
| Release | Arm2 | MultiplyLong | Native | 37.141 [36.418–37.863] | 37.715 [37.504–37.927] | +1.55 % |
| Release | Arm2 | MultiplyLong | NewModes | 35.789 [35.395–36.183] | 38.518 [38.203–38.833] | +7.63 % |
| Release | Arm2 | Transfers | Interpreter | 20.216 [20.028–20.405] | 20.089 [20.039–20.140] | -0.63 % |
| Release | Arm2 | Transfers | Native | 19.569 [19.474–19.664] | 22.454 [20.108–24.799] | +14.74 % |
| Release | Arm2 | Transfers | NewModes | 20.154 [19.970–20.337] | 23.672 [20.061–27.283] | +17.46 % |
| Release | Arm2 | Mixed | Interpreter | 23.937 [23.518–24.356] | 23.271 [22.323–24.219] | -2.79 % |
| Release | Arm2 | Mixed | Native | 23.249 [22.721–23.777] | 21.990 [21.123–22.857] | -5.42 % |
| Release | Arm2 | Mixed | NewModes | 22.726 [22.335–23.117] | 22.647 [22.213–23.080] | -0.35 % |
| Release | Arm250 | Conditions | Interpreter | 16.241 [16.056–16.426] | 16.152 [16.045–16.259] | -0.55 % |
| Release | Arm250 | Conditions | Native | 14.513 [14.223–14.804] | 15.850 [15.824–15.877] | +9.21 % |
| Release | Arm250 | Conditions | NewModes | 15.550 [15.541–15.559] | 15.917 [15.648–16.187] | +2.36 % |
| Release | Arm250 | Alu | Interpreter | 20.131 [20.022–20.241] | 17.779 [17.241–18.316] | -11.69 % |
| Release | Arm250 | Alu | Native | 15.515 [14.174–16.855] | 16.440 [16.254–16.625] | +5.96 % |
| Release | Arm250 | Alu | NewModes | 17.518 [17.436–17.600] | 16.564 [16.083–17.046] | -5.44 % |
| Release | Arm250 | MultiplyShort | Interpreter | 21.745 [21.552–21.938] | 22.919 [22.863–22.975] | +5.40 % |
| Release | Arm250 | MultiplyShort | Native | 23.210 [23.150–23.269] | 24.143 [23.567–24.718] | +4.02 % |
| Release | Arm250 | MultiplyShort | NewModes | 21.141 [20.713–21.568] | 24.679 [23.328–26.029] | +16.74 % |
| Release | Arm250 | MultiplyLong | Interpreter | 35.276 [34.395–36.158] | 34.519 [34.428–34.610] | -2.15 % |
| Release | Arm250 | MultiplyLong | Native | 35.563 [35.538–35.589] | 38.309 [37.240–39.378] | +7.72 % |
| Release | Arm250 | MultiplyLong | NewModes | 36.331 [34.828–37.835] | 36.169 [35.600–36.738] | -0.45 % |
| Release | Arm250 | Transfers | Interpreter | 20.822 [20.207–21.436] | 19.508 [19.217–19.800] | -6.31 % |
| Release | Arm250 | Transfers | Native | 19.712 [18.890–20.534] | 20.045 [19.999–20.091] | +1.69 % |
| Release | Arm250 | Transfers | NewModes | 20.350 [20.093–20.607] | 20.870 [20.202–21.538] | +2.55 % |
| Release | Arm250 | Mixed | Interpreter | 24.379 [23.888–24.869] | 23.094 [22.659–23.529] | -5.27 % |
| Release | Arm250 | Mixed | Native | 23.377 [22.055–24.698] | 21.511 [21.332–21.689] | -7.98 % |
| Release | Arm250 | Mixed | NewModes | 22.230 [21.962–22.497] | 22.527 [21.775–23.279] | +1.34 % |
| Release | Arm3 | Alu | Interpreter | 26.476 [25.783–27.168] | 23.999 [23.772–24.225] | -9.36 % |
| Release | Arm3 | Alu | Native | 19.796 [19.719–19.873] | 23.163 [22.829–23.497] | +17.01 % |
| Release | Arm3 | Alu | NewModes | 26.860 [23.756–29.964] | 23.193 [22.669–23.717] | -13.65 % |
| Release | Arm3 | Transfers | Interpreter | 30.306 [29.248–31.364] | 30.102 [29.838–30.367] | -0.67 % |
| Release | Arm3 | Transfers | Native | 29.868 [29.481–30.256] | 30.234 [30.220–30.249] | +1.23 % |
| Release | Arm3 | Transfers | NewModes | 30.537 [29.053–32.020] | 30.900 [30.570–31.229] | +1.19 % |
| Release | Arm3 | Mixed | Interpreter | 34.756 [33.621–35.892] | 32.891 [31.689–34.092] | -5.37 % |
| Release | Arm3 | Mixed | Native | 34.601 [34.596–34.606] | 30.523 [30.335–30.710] | -11.79 % |
| Release | Arm3 | Mixed | NewModes | 32.458 [31.759–33.157] | 31.435 [30.607–32.262] | -3.15 % |

Les 90 comparaisons conservent exactement le contexte CPU complet, les cycles, le nombre d’instructions et l’empreinte ordonnée des accès au bus. Ces réussites ne prouvent pas un gain universel.

Les fenêtres Step mesurées n’allouent pas. Les fenêtres par blocs présentent selon la charge 0, 2 008, 3 112, 4 776 ou 7 008 octets cumulés sur les sept millions d’instructions. L’exigence zéro allocation à chaud n’est donc pas déclarée satisfaite par ces passages ; l’origine de ces allocations n’est pas affirmée sans preuve. Aucun changement de production supplémentaire n’est appliqué pour masquer ce résultat.

L’interpréteur Release progresse notamment sur ALU et la charge mixte, mais Debug régresse sur plusieurs charges. Les blocs ne battent pas systématiquement les anciennes feuilles et restent défavorables sur plusieurs transferts et multiplications. Ces résultats ne valident pas globalement les optimisations proposées.

### FPS et conservation

Mesures FPS terminées après les tests et les ns : bureau RISC OS, ARM2 froid et A3010 avec état de reprise existant, Debug/Release, interpréteur/blocs ; CompiledInstructions et NativeInstructions relevés par différences sur les seules 200 images mesurées. Les références du lot 4 sont réutilisées lorsque le protocole froid/reprise correspond exactement. A3010 Release nécessite une nouvelle référence reprise, ses anciens FPS Release étant froids. La régression Release constatée sur ces contrôles représentatifs ne justifie pas d’étendre la campagne aux cinq machines ; aucun FPS révisé ARM3/A3020/A4000 n’est annoncé. Aucun programme applicatif actif n’est inventé.

Les builds Baseline/Current Debug/Release, sources de banc réutilisables, états de reprise et manifestes restent conservés à la demande explicite de l’utilisateur. Le diagnostic est inclus temporairement au build par une cible MSBuild dans artifacts ; aucun fichier de diagnostic n’est ajouté aux sources permanentes du projet LocalEmulationTests. Aucun commit ni push pour ce lot.

### Résultats FPS finaux — bureau RISC OS

Chaque passage mesure 200 véritables images VIDC. ARM2 : protocole froid documenté, 1 000 appels de démarrage avant mesure. A3010 : état de reprise existant, 200 images de chauffe identiques, nouvelle restauration exacte puis 200 mesurées. Aucun mélange statistique froid/reprise. Les références Lot4 ARM2 Debug/Release et A3010 Debug sont réutilisées depuis les passages identifiés du lot précédent ; il ne s’agit pas de nouvelles alternances avant/après pour ces références. Les nouvelles versions interpréteur/blocs sont alternées I/N/N/I. Pour A3010 Release, les deux versions sont mesurées à nouveau en reprise, sur huit processus avec alternances avant/après dans chaque mode.

| Configuration | Modèle | Interpréteur avant → après (FPS) | Écart | Natif avant → blocs (FPS) | Écart |
|---|---|---:|---:|---:|---:|
| Release | ARM2 | 98.101 → 96.564 | -1.57 % | 95.060 → 86.663 | -8.83 % |
| Release | A3010 | 48.793 → 46.683 | -4.32 % | 48.745 → 45.427 | -6.81 % |
| Debug | ARM2 | 15.573 → 15.592 | +0.13 % | 15.456 → 15.666 | +1.36 % |
| Debug | A3010 | 7.527 → 7.750 | +2.96 % | 7.658 → 7.537 | -1.58 % |

Détail des deux processus de chaque groupe : FPS centraux [minimum–maximum], initialisation froide ou reprise/chauffe séparée du temps des images. Native compte les opérations directement générées ; Compiled compte toutes les instructions passant dans un bloc, même les conditions non exécutées. Ces deux pourcentages ne sont pas interchangeables. Les allocations machine ci-dessous incluent les chemins audio/vidéo ; elles ne sont pas présentées comme des allocations CPU seules.

| Config. | Modèle | Version | Mode | FPS [min–max] | Native % | Compiled % | Initialisation (ms) | Octets/image |
|---|---|---|---|---:|---:|---:|---:|---:|
| Release | ARM2 | Lot4 | Interpreter | 98.101 [97.093–99.109] | 0.00 | 0.00 | 10569.3 | 3548.68 |
| Release | ARM2 | Lot4 | Dynarec | 95.060 [91.815–98.305] | 5.13 | 0.00 | 11036.6 | 3550.24 |
| Release | ARM2 | Blocks | Interpreter | 96.564 [95.222–97.906] | 0.00 | 0.00 | 10777.7 | 3548.68 |
| Release | ARM2 | Blocks | Dynarec | 86.663 [84.264–89.061] | 33.31 | 99.83 | 30243.5 | 14493.12 |
| Release | A3010 | Lot4 | Interpreter | 48.793 [47.796–49.790] | 0.00 | 0.00 | 4305.8 | 3549.96 |
| Release | A3010 | Lot4 | Dynarec | 48.745 [48.702–48.788] | 5.12 | 0.00 | 4346.1 | 3551.84 |
| Release | A3010 | Blocks | Interpreter | 46.683 [46.029–47.338] | 0.00 | 0.00 | 4435.6 | 3568.42 |
| Release | A3010 | Blocks | Dynarec | 45.427 [44.380–46.475] | 33.30 | 99.86 | 4721.4 | 13681.68 |
| Debug | ARM2 | Lot4 | Interpreter | 15.573 [15.571–15.575] | 0.00 | 0.00 | 66924.0 | 64100.68 |
| Debug | ARM2 | Lot4 | Dynarec | 15.456 [15.432–15.480] | 5.13 | 0.00 | 67966.3 | 64102.24 |
| Debug | ARM2 | Blocks | Interpreter | 15.592 [15.533–15.652] | 0.00 | 0.00 | 67196.2 | 64100.68 |
| Debug | ARM2 | Blocks | Dynarec | 15.666 [15.594–15.739] | 33.31 | 99.83 | 73820.9 | 75045.12 |
| Debug | A3010 | Lot4 | Interpreter | 7.527 [7.242–7.812] | 0.00 | 0.00 | 26475.3 | 64101.92 |
| Debug | A3010 | Lot4 | Dynarec | 7.658 [7.593–7.723] | 5.12 | 0.00 | 26477.2 | 64103.84 |
| Debug | A3010 | Blocks | Interpreter | 7.750 [7.737–7.763] | 0.00 | 0.00 | 25950.3 | 64100.72 |
| Debug | A3010 | Blocks | Dynarec | 7.537 [7.524–7.551] | 33.30 | 99.86 | 26810.2 | 74226.42 |

Les comparaisons acceptées conservent exactement SHA256 ROM, compteurs de démarrage et de la fenêtre, images, PCM, contexte CPU, contexte MEMC et dimensions. Aucun scénario applicatif actif ou jeu n’est couvert. Validation hôte Windows x64 uniquement.

Le code fourni est appliqué et fonctionnel sur les cas testés. Les gains CPU Release sur certaines charges ne compensent pas une validation globale défavorable : le chemin de blocs perd 8,83 % sur ARM2 Release et 6,81 % sur A3010 Release par rapport aux anciennes feuilles. Le critère de bénéfice général n’est pas satisfait. L’origine des écarts n’est pas attribuée à une fonction sans profilage ; aucun profilage ni modification supplémentaire n’est entrepris dans ce lot. Le moteur par défaut reste interpréteur.

Le diagnostic FPS est retiré des builds de tests ordinaires par recompilation ciblée, afin qu’un lancement normal ne nécessite ni ROM externe ni variables du banc. Cette opération n’exécute aucun benchmark ni test supplémentaire. Ses builds dédiés et ses sources réutilisables restent disponibles dans artifacts, avec les références Baseline/Current et les états de reprise demandés. Aucun commit ni push.

## Diagnostic ciblé après 10a77afec — sorties, cache de blocs et Step Debug

Base : `10a77afec`. Un seul fichier de production modifié : Arm26.Dynarec.Block.cs. BeginCompiledInstruction retourne désormais Exception lorsque le PC diffère du PC attendu ; le délégué sort sans invalider son entrée. Seule une divergence du pipeline/opcode retourne Mismatch. Step de production et tous les autres composants restent inchangés. Aucun commit.

### Compteurs sur A3010 Release

Deux builds instrumentés, avant/après correction, mêmes cinq compteurs fournis par l’utilisateur. Même module Acorn, ROM RISC OS 3.11 originale, RAM/date/CMOS, état A3010 existant. Restauration exacte, 200 images de chauffe, restauration du même état puis 200 images mesurées. Les compteurs sont lus après chauffe et à la fin : seules leurs différences figurent ci-dessous. Pas de campagne complète ni nouvelle mesure sur les autres machines.

| Compteur / résultat | Avant | Après |
|---|---:|---:|
| BlockCompilations | 845 | 845 |
| BlockEvictions | 832 | 832 |
| BlockInvalidations | 0 | 0 |
| BlockCalls | 2119582 | 2119582 |
| BlockWordsCompiled | 1309 | 1309 |
| Mots / bloc nouvellement compilé | 1.5491 | 1.5491 |
| Octets alloués / image | 13655.88 | 13655.88 |
| Instructions invitées | 9443123 | 9443123 |
| Instructions exécutées par blocs | 9429683 | 9429683 |

Avant et après : mêmes empreintes ROM, vidéo, PCM, contextes CPU/MEMC, cycles, ticks, instructions, dimensions et données audio. Aucun changement de programme invité n’est détecté dans ces fenêtres. Les FPS produits accessoirement par le banc ne forment pas une comparaison A/B/B/A ; aucun gain FPS de cette correction n’est revendiqué.

La correction de sortie est conservée, mais aucune invalidation n’était déclenchée sur cette charge avant correction. Les 845 nouvelles compilations sont accompagnées de 832 évictions de délégués compilés : les conflits du cache sont donc un fait mesuré, sans être attribués à une paire d’adresses particulière. BlockEvictions compte uniquement les remplacements d’une entrée contenant du code compilé ; les conflits avec une entrée encore interprétée ne sont pas comptés. Le ratio 1,55 concerne uniquement les blocs nouvellement compilés dans la fenêtre. Les blocs effectivement appelés exécutent en moyenne 4,45 instructions compilées par appel ; ces deux grandeurs ne doivent pas être confondues.

### Extraction de Step — comparaison et JIT Debug

Variante de banc uniquement : corps complet de Step extrait du commit ceb42b73, en conservant toutes les autres optimisations actuelles et les helpers utilisés par les blocs. La version de production n’est pas remplacée. ARM250, interpréteur, mêmes paramètres .NET et même banc intrinsèque, 10 000 instructions de chauffe puis sept fois un million d’instructions, quatre processus A/B/B/A par charge. Contextes binaires, cycles, nombre d’instructions et empreintes de bus identiques ; zéro allocation sur les fenêtres comparées.

| Charge Debug ARM250 | Step extrait (ns/instruction) | Step complet ceb42b73 | Écart durée |
|---|---:|---:|---:|
| Alu | 105.973 | 96.819 | -8.64 % |
| Mixed | 146.597 | 125.987 | -14.06 % |

Désassemblage JIT MinOpts : Step extrait (251 octets) appelle directement TryBeginInstruction (1 237 octets) puis InstructionConditionPassed (106 octets). Aucun des deux helpers n’est inliné malgré AggressiveInlining. Le code comporte trois hooks CORINFO_HELP_DBG_IS_JUST_MY_CODE contre un dans Step complet (1 427 octets). Le gain observé isole le remplacement de Step, pas le coût individuel d’un seul des deux helpers. Aucun gain FPS machine n’est déduit de ces ns et aucune restauration permanente de Step n’est effectuée.

### Profilage A3010 Release — allocations ETW et piles du thread d’émulation

L’élévation Windows est finalement validée par l’utilisateur. Un seul PowerShell administrateur enchaîne les deux collectes PerfView avant/après ; leurs sessions ETW sont fermées et les traces fusionnées. Aucun réglage Windows ni autre composant n’est modifié.

Les ETL PerfView contiennent les allocations CLR, avec piles et zéro événement perdu. Ils ne contiennent en revanche aucun échantillon CPU noyau, même sur la trace complète, malgré l’activation du mot-clé Kernel Profile. Cette absence est vérifiée dans le fichier, pas seulement déduite d’un affichage vide. La cause Windows n’est pas identifiée ici et aucun contournement système n’est appliqué.

La partie exécution est complétée par dotnet-trace déjà installé, profil Windows dotnet-sampled-thread-time, lisible par PerfView et dépouillé avec TraceEvent 4.0.2. Ce sont des échantillons de piles du temps du thread .NET, pas des mesures matérielles du temps CPU OS ni des nombres d’appels. Le profil cpu-sampling de cette version de dotnet-trace est réservé à collect-linux ; il n’est pas employé sous Windows. Les pourcentages servent à localiser les fonctions occupées sur ce thread, pas à calculer des cycles ou prouver seuls un gain FPS.

Même état de reprise, 200 images de chauffe, restauration exacte et 200 images observées. Un point d’attente dans le diagnostic permet d’attacher le collecteur au vrai PID testhost après chauffe. La fenêtre UTC est publiée dans chaque résultat. Le processus reste vivant jusqu’à la fermeture du collecteur et à sa collecte des symboles ; une première trace avant tronquée est remplacée par une capture complète. Les comptages CPU ci-dessous retiennent seulement les piles RunFrame/DrainAudio de cette fenêtre, excluant notamment le calcul SHA du banc. La sélection retient 3 406 piles avant et 3 353 après, sans perte signalée par le lecteur ; les noms des fonctions citées ci-dessous sont résolus. Le contexte CPU, MEMC, les images, le PCM et tous les compteurs invités correspondent entre collectes.

| Fonction — part exclusive des échantillons RunFrame/DrainAudio | Avant | Après |
|---|---:|---:|
| ArchimedesMachine.AccessCycle | 13.71 % | 12.82 % |
| Arm250FloppyDrive.Advance | 13.59 % | 13.33 % |
| ArchimedesMachine.AdvanceMasterTicks | 6.69 % | 6.38 % |
| CpuArm26.RunWhile | 6.55 % | 7.58 % |
| ArchimedesVidc.PixelClock | 5.84 % | 6.23 % |
| Upd765.Advance | 4.84 % | 4.50 % |
| ArchimedesVidc.AdvanceMasterClocks | 3.96 % | 4.03 % |
| Arm250FloppyDrive.PrepareEvent | 3.73 % | 4.15 % |
| Arm26Block généré | 3.61 % | 3.52 % |
| CpuArm26.BeginCompiledInstruction | 0.82 % | 1.01 % |

AccessCycle se trouve dans src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Common/Services/ArchimedesMachine.Bus.cs (méthodes AccessCycle et AdvanceMasterTicks). Arm250FloppyDrive.Advance appartient à Hardware/Arm250/Services/Disk/Arm250.Floppy.Timing.cs dans la même machine. RunWhile et CompileObservedBlock appartiennent aux deux fichiers ARM26 de blocs. Les coûts des périphériques/VIDC sont signalés, sans aucun changement de ces composants.

Les parts inclusives ne sont pas additionnées aux parts exclusives : BeginCompiledInstruction apparaît dans environ la moitié des piles à cause de ses appels au bus, mais sa part exclusive reste voisine de 1 %. Ce serait une erreur de lui attribuer seul le coût de ses descendants. De même, RunWhile est un ancêtre de presque toute l’émulation : son pourcentage inclusif ne constitue pas un surcoût propre du dispatcher.

| Compilation — attribution | Avant | Après |
|---|---:|---:|
| CompileObservedBlock, part inclusive des piles du thread | 1.09 % | 1.19 % |
| CompileObservedBlock, part des octets attribués par ticks CLR | 74.95 % | 65.56 % |
| Nombre de ticks CLR d’allocation dans la fenêtre | 28 | 29 |

Les piles d’allocation passent par ObserveAndCompileBlock → CompileObservedBlock → émission Reflection.Emit / CreateDelegate. Les types échantillonnés comprennent Byte[], Object[], fixups IL, RuntimeLocalBuilder et les délégués CompiledBlock ; Int16[] provient aussi du drain audio. Les ticks CLR attribuent périodiquement une quantité d’allocation à une pile/type : ces pourcentages ne sont pas des nombres exacts d’objets ni d’octets par type. La mesure exacte du thread pendant RunFrame/DrainAudio reste 13 655,88 octets/image, inchangée avant/après. La fenêtre ETW contient également les opérations du banc entre deux images ; elle n’est pas confondue avec les seules sections chronométrées.

La compilation et ses allocations sont donc un coût observé, associé aux évictions répétées. Sur cette charge, son coût en piles échantillonnées reste voisin de 1,1–1,2 %, alors que les allocations qui lui sont attribuées représentent environ 66 à 75 % selon la trace. Les 28 et 29 ticks restent un échantillonnage grossier : leur écart n’est pas présenté comme une variation exacte des allocations, lesquelles sont identiques dans le compteur du thread. Cela ne démontre pas qu’elle explique toute la baisse FPS du lot précédent. Les profils comparent le moteur par blocs avant/après la correction de PC ; ils ne sont pas une comparaison complète avec l’ancien moteur de feuilles. Aucune nouvelle optimisation de cache ou modification des périphériques n’est décidée sur cette seule analyse.

Références : [syntaxe PerfView](https://github.com/microsoft/perfview/blob/main/src/PerfView/CommandLineArgs.cs), traces ETL/.nettrace, résultats JSON de fenêtre et synthèses sous artifacts/Tests_Machines/Acorn/Profiling/PerfView. Le document conserve ici les résultats exploitables indépendamment des traces brutes.

### Validation et conservation

106 tests ARM26 réussis en Debug et Release avec la correction et les compteurs ; Chips recompile ensuite sans avertissement ni erreur dans les deux configurations après retrait des seuls compteurs temporaires. Le projet de tests ordinaire Release est recompilé sans diagnostic externe ; son avertissement NuGet NU1900 préexistant est conservé comme réserve de restauration, sans changement hors périmètre.

Les cinq compteurs et leurs incréments ne restent pas dans la production. Les builds instrumentés Before/After, leurs sources figées, les manifestes, résultats de compteurs et désassemblages JIT sont conservés pour relire ou reproduire les captures. Le script de collecte ferme ses processus/sessions dans finally et restaure le build de tests ordinaire en fin d’utilisation. Aucun build historique supprimé ; aucun autre composant modifié. Les captures et leur dépouillement sont terminés, avec la limite explicitée du profilage noyau CPU ETW absent et son complément par échantillonnage de piles .NET. Aucun commit effectué.

## Cache associatif, Step Debug et optimisations CPU ciblées

Base : `10a77afec` avec la correction de sortie de bloc documentée ci-dessus. Six fichiers CPU modifiés conformément aux blocs fournis : constantes du cache, cache de blocs, Step, compilateur de blocs, statut des registres et traitement des données. Aucun changement dans les contrats du bus, l’assemblage Acorn, le scheduler, la RAM/ROM, le contrôleur de disquette ou le VIDC. Les remarques d’intégration de l’utilisateur restent des travaux futurs ; elles ne sont pas appliquées dans ce lot.

### Changements et validation

- Cache de 4 096 ensembles à quatre voies, promotion du dernier bloc utilisé en voie zéro ; les entrées vides puis non compilées sont prioritaires avant l’éviction du bloc compilé le moins récent. Accès direct à la première voie pour le cas courant. Tableau x64 : 64 → 256 Kio hors en-tête et code généré, soit +192 Kio par CPU utilisant les blocs.
- Step reprend son corps complet en DEBUG ; Release garde TryBeginInstruction et InstructionConditionPassed. Les helpers restent disponibles pour le compilateur de blocs. Les autres optimisations existantes sont conservées.
- EmitOperand charge directement _registers pour R0–R7 ; les registres bancarisés et R15 conservent Operand. Les mises à jour logiques et arithmétiques des flags sont fusionnées, sans modifier les masques ou les règles PSR.
- 106 tests ARM26 réussis en Debug et Release après tous les changements : conditions, flags, banques, transferts, interruptions, automodification, cache ARM3 et restauration. Aucun corpus complet ni campagne de jeux relancé. Les compilations Chips sont sans erreur ni avertissement ; les modules Acorn et le diagnostic déjà compilés sont réutilisés puisque leurs contrats n’ont pas changé.

### A3010 Release : cache et allocations après chauffe

Même ROM RISC OS 3.11 originale, RAM/date/CMOS et état de reprise. Restauration exacte, 200 images de chauffe, restauration du même état puis 200 images mesurées. Les cinq compteurs fournis précédemment sont ajoutés uniquement dans une variante de source et un build instrumenté sous artifacts ; ils ne sont pas présents dans les fichiers de production. La référence est le relevé direct-map corrigé du lot précédent, conservé avec ses sources/binaires.

| Relevé sur 200 images | Correspondance directe | Quatre voies + optimisations CPU |
|---|---:|---:|
| BlockCompilations | 845 | 9 |
| BlockEvictions | 832 | 0 |
| BlockInvalidations | 0 | 0 |
| BlockCalls | 2119582 | 2124227 |
| BlockWordsCompiled | 1309 | 30 |
| Mots / bloc nouvellement compilé | 1.5491 | 3.3333 |
| Octets alloués / image | 13655.88 | 3717.52 |

Les évictions passent de 832 à zéro et les compilations de 845 à 9 (-98.93 %). Les allocations de RunFrame/DrainAudio passent de 13 655,88 à 3 717,52 octets/image (-72.78 %). Les neuf compilations résiduelles sont réellement comptées après chauffe ; aucune absence totale de compilation ou allocation à chaud n’est revendiquée. Les compteurs et empreintes invités CPU/MEMC, vidéo et PCM sont identiques à la référence.

### Mesures isolées des deux optimisations CPU

Banc intrinsèque existant, ARM250, DOTNET_TieredCompilation=0 dans les processus enfants uniquement, 10 000 instructions de chauffe puis sept passages d’un million d’instructions ; quatre processus A/B/B/A. Les deux versions gardent le nouveau cache et le même Step DEBUG : seuls EmitOperand puis les flags changent successivement. Valeur centrale : médiane des deux médianes de processus. Les intervalles sont les minima/maxima de ces médianes. Même contexte CPU, cycles, instructions et empreinte de bus pour chaque comparaison.

| Config. | Changement | Charge / mode | Avant ns [min–max] | Après ns [min–max] | Écart durée |
|---|---|---|---:|---:|---:|
| Debug | Lecture directe R0–R7 | Alu / Native | 96.577 [95.580–97.575] | 92.905 [91.264–94.545] | -3.80 % |
| Debug | Flags fusionnés | Mixed / Native | 137.430 [137.218–137.642] | 138.084 [137.989–138.179] | +0.48 % |
| Debug | Flags fusionnés | Mixed / Interpreter | 128.743 [126.897–130.590] | 127.276 [126.127–128.424] | -1.14 % |
| Release | Lecture directe R0–R7 | Alu / Native | 16.213 [16.001–16.424] | 14.436 [14.319–14.553] | -10.96 % |
| Release | Flags fusionnés | Mixed / Native | 22.892 [21.897–23.886] | 20.867 [20.649–21.085] | -8.84 % |
| Release | Flags fusionnés | Mixed / Interpreter | 22.310 [21.907–22.713] | 22.405 [22.404–22.406] | +0.43 % |

Les charges mixtes mesurées n’allouent pas. Sur ALU natif, les fenêtres de sept millions d’instructions comptent 7 008 octets avant et 7 064 après ; cette différence est conservée et ces fenêtres ne sont pas présentées comme sans allocation. Les chiffres Debug des flags natifs et Release des flags interprétés ne montrent pas de gain sur cette charge ; les résultats défavorables ne sont pas masqués. Les gains CPU sont locaux et ne sont pas extrapolés aux FPS.

### FPS de la version complète et références conservées

Pas de reconstruction des anciennes références. Interpréteur et dynarec courants sont alternés I/N/N/I sur ARM2 et A3010, Debug et Release. ARM2 conserve le démarrage froid de 1 000 appels puis 200 vraies images ; A3010 conserve la reprise validée avec 200 images de chauffe/200 mesurées. Les comparaisons ci-dessous réutilisent les passages avant du moteur par blocs de 10a77afec, effectués plus tôt ; la correction de PC qui a suivi n’avait produit aucune invalidation sur cette charge. Les compteurs, images, PCM, contextes CPU/MEMC et dimensions invités correspondent exactement. Les deux versions restent séparées, froid et reprise ne sont pas regroupés.

| Config. | Modèle | Interpréteur avant → après FPS | Écart | Dynarec avant → après FPS | Écart |
|---|---|---:|---:|---:|---:|
| Release | ARM2 | 96.564 → 101.537 | +5.15 % | 86.663 → 96.564 | +11.42 % |
| Release | A3010 | 46.683 → 51.241 | +9.76 % | 45.427 → 51.643 | +13.68 % |
| Debug | ARM2 | 15.592 → 16.609 | +6.52 % | 15.666 → 16.175 | +3.25 % |
| Debug | A3010 | 7.750 → 8.132 | +4.93 % | 7.537 → 8.131 | +7.88 % |

Ces hausses apparentes ne sont pas annoncées comme des gains FPS reproductibles : une confirmation alternée avec les binaires conservés avant/après est effectuée sur A3010 Release pour contrôler la dispersion. Même diagnostic pour les deux versions, même état de reprise et mêmes fenêtres de 200 images. Ordre : avant I, après I, avant N, après N, après N, avant N, après I, avant I. Les empreintes et compteurs invités restent identiques.

| A3010 Release, confirmation A/B/B/A | Avant FPS [min–max] | Après FPS [min–max] | Écart central |
|---|---:|---:|---:|
| Interpreter | 48.397 [46.052–50.742] | 46.306 [41.301–51.311] | -4.32 % |
| Dynarec | 44.420 [39.110–49.729] | 46.096 [42.647–49.545] | +3.77 % |

La dispersion est trop importante pour valider un gain ou une régression FPS reproductible : la même version interpréteur courante passe de 41,301 à 51,311 FPS, et les plages avant/après se recouvrent fortement. Les médianes par image changent elles aussi (23,885 puis 19,380 ms sur ces deux passages), ce qui n’est pas limité à une seule image exceptionnellement longue. La cause de cette variabilité d’exécution hôte n’est pas identifiée ici. Aucune autre campagne, aucun réglage système ni modification d’un périphérique n’est lancé pour obtenir artificiellement un résultat stable.

Les constats solides de ce lot sont la suppression des évictions sur la charge A3010, la baisse des allocations, les résultats CPU isolés et l’identité des états invités. Les FPS ont été mesurés, mais leur gain global reste non concluant. Le moteur par défaut reste interpréteur. La consommation de cache hôte augmente comme indiqué ; le format de contexte ARM26 ne change pas.

### Conservation et état du worktree

Les builds avant/après propres et instrumentés, leurs sources figées et les états de reprise sont conservés à la demande de l’utilisateur. Les compteurs temporaires sont limités au build de diagnostic et ne figurent pas en production. Le banc restaure les builds de tests ordinaires dans finally ; aucune nouvelle compilation du projet de tests n’est nécessaire pour son nettoyage, car les diagnostics déjà compilés ont été réutilisés. Aucun autre composant modifié, aucun commit ni push. Les résultats détaillés sont conservés dans Arm26.Associative.Cpu.json, Arm26.Associative.Campaign.json, Arm26.Associative.Confirmation.json et le relevé A3010 instrumenté ; ce Markdown reste autonome.

## Intégration Acorn : synchronisation IOC et lecteur ARM250, 17 décembre 2026

Référence avant : 69bab983214a2c0c805cc4b1135042fa430f256b. Application des quatre fichiers Acorn fournis : réutilisation de la phase IOC, calcul WD177x réservé aux anciennes cartes, conversions temporelles ARM250 différées jusqu'à l'écriture ou la sauvegarde, calcul de cellule réservé à la transmission série active. Le format du contexte reste inchangé.

Compilation Acorn Debug et Release sans erreur ni avertissement. 86 tests Archimedes existants et quatre cas ARM250 nouveaux réussis dans chaque configuration. Ces derniers vérifient la restauration exacte du contexte et la phase/durée de la fenêtre d'écriture sur deux positions du cristal. La fixture a été corrigée pour utiliser les options 82C711 de la carte ARM250, sans modification de production supplémentaire.

Comparaison A3010 Release A/B/B/A, même état repris, 200 images de chauffe et 200 mesurées :

| Moteur | Avant FPS [min-max] | Après FPS [min-max] | Écart |
|---|---:|---:|---:|
| Interpréteur | 47,931 [47,552-48,310] | 50,299 [49,824-50,774] | +4,94 % |
| Dynarec | 49,918 [49,805-50,031] | 48,005 [47,170-48,841] | -3,83 % |

États CPU/MEMC, cycles, instructions, images et PCM identiques. Allocations machine par image : interpréteur avant 3 548,72-3 582,92 octets, après 3 548,72 ; dynarec avant/après 3 717,52. Cette série ne valide pas une optimisation globale et ne démontre pas à elle seule une régression reproductible. Résultats : artifacts/Tests_Machines/Acorn/Results/Arm250.Machine.Campaign.json. Builds Machine.Before, Machine.After et Machine.Ordinary conservés en Debug/Release. Les optimisations suivantes utilisent ce même assemblage Acorn avant et après.

## ARM26/MEMC : configurations et optimisations fournies, 17 décembre 2026

### Changements appliqués

Application des points 5 à 9 du document utilisateur, avec sa correction Release :

- Directory.Build.props : Debug non optimisé avec DEBUG et symboles portables ; DebugOptimized optimisé avec DEBUG, DEBUG_OPTIMIZED et symboles portables ; Release optimisé sans DEBUG, avec DebugSymbols=false et DebugType=none. Propriétés évaluées par MSBuild vérifiées sur Chips et Acorn ; aucun override trouvé dans les projets sources.
- Arm26.Execution.cs : le corps Step spécifique Debug est réservé à DEBUG && !DEBUG_OPTIMIZED.
- Transferts simples ARM26 : chemins immédiats mot pré-indexés sans write-back ni R15 ; les autres formes conservent le chemin générique. Le dynarec sélectionne le helper et le déplacement à la compilation.
- ALU compilée : constantes immédiates et registres sans décalage résolus à la compilation ; retenue du shifter calculée uniquement lorsque nécessaire.
- Boucles : retour direct à l'entrée du même bloc compilé pour un branchement de fin qui le cible. Les contrôles par instruction (budget, PC, pipeline, interruptions) restent présents. Il s'agit du compilateur CIL existant, pas d'un nouveau backend assembleur.
- MEMC : tables d'adressage DRAM dérivées et mises en cache par taille de page, initialisées lors de RebuildCam et sélectionnées lors de LoadContext. L'algorithme générique construit les tables. Format de contexte inchangé. Coût maximal : 64 Kio par MEMC après utilisation des quatre tailles de pages.

Aucun enchaînement entre blocs différents, nouveau scheduler ou accès mémoire natif direct ajouté. Les quatre modifications Acorn précédentes restent identiques avant/après cette comparaison.

### Validations exécutées

- Compilations Chips et Acorn dans les trois configurations : zéro erreur, zéro avertissement.
- 124 tests ARM26/MEMC réussis dans chaque configuration : transferts, exceptions, banques, flags/shifts, blocs, budgets, modification de code, cache, pagination et restauration.
- 90 tests Archimedes/ARM250 réussis en Debug et Release avec les nouvelles assemblies. Le lancement ordinaire DebugOptimized a réutilisé une sortie Debug avant remplacement des assemblies : il ne constitue donc pas une validation ordinaire supplémentaire DebugOptimized. En revanche, tous les passages FPS DebugOptimized ci-dessous chargent les DLL dédiées, identifiées dans le manifeste, et comparent leurs états invités.
- Avertissement NU1900 dans le graphe Sega de LocalEmulationTests : consultation des vulnérabilités NuGet inaccessible. Aucun avertissement des compilations ciblées Chips/Acorn.

### Protocole et résultats FPS

Banc existant Arm26.Fps.Run.py et diagnostic précompilé inchangé ; Windows x64, .NET 10.0.16, compilation tiercée désactivée uniquement dans les processus de mesure. ROM RISC OS 3.11 lue directement à son emplacement original. ARM2/ARM3 : 1 000 appels de démarrage à froid puis 200 véritables images VIDC mesurées. A3010/ARM250 : état existant repris et vérifié byte à byte, 200 images de chauffe, restauration du même état puis 200 mesurées. Ordre avant/après/après/avant pour chaque comparaison.

Avant : CPU/MEMC de 69bab983 et Acorn du worktree précédent. Une référence DebugOptimized a été construite avant les changements CPU/MEMC. Après : points 5 à 9 et correction Release. Le manifeste conserve les SHA-256 des DLL exactes. Les anciens builds Release avec symboles sont conservés comme références ; les nouvelles DLL Release sont compilées avec DebugType=none.

| Configuration | Modèle | Moteur | Avant FPS, centre [min-max] | Après FPS, centre [min-max] | Écart |
|---|---|---|---:|---:|---:|
| Release | ARM2 | Interpreter | 98.435 [97.136-99.734] | 102.170 [101.780-102.560] | +3.79 % |
| Release | ARM2 | Dynarec | 106.050 [105.327-106.773] | 99.031 [98.764-99.298] | -6.62 % |
| Release | ARM3 | Interpreter | 60.834 [60.536-61.132] | 62.303 [62.041-62.564] | +2.41 % |
| Release | ARM3 | Dynarec | 57.435 [57.021-57.849] | 59.392 [59.178-59.607] | +3.41 % |
| Release | A3010 | Interpreter | 50.289 [49.604-50.975] | 51.600 [51.422-51.778] | +2.61 % |
| Release | A3010 | Dynarec | 49.696 [48.380-51.012] | 46.670 [44.902-48.437] | -6.09 % |
| DebugOptimized | ARM2 | Interpreter | 105.394 [102.059-108.729] | 105.059 [102.524-107.595] | -0.32 % |
| DebugOptimized | ARM2 | Dynarec | 99.785 [98.724-100.846] | 92.109 [81.896-102.322] | -7.69 % |
| DebugOptimized | ARM3 | Interpreter | 59.557 [59.466-59.649] | 58.962 [57.875-60.050] | -1.00 % |
| DebugOptimized | ARM3 | Dynarec | 59.975 [58.918-61.032] | 62.502 [60.561-64.443] | +4.21 % |
| DebugOptimized | A3010 | Interpreter | 49.575 [48.240-50.910] | 50.056 [49.958-50.154] | +0.97 % |
| DebugOptimized | A3010 | Dynarec | 48.916 [48.472-49.360] | 48.228 [47.683-48.773] | -1.41 % |
| Debug | ARM2 | Interpreter | Non mesure | Non mesure | - |
| Debug | ARM2 | Dynarec | Non mesure | Non mesure | - |
| Debug | ARM3 | Interpreter | 10.691 [10.533-10.850] | 10.689 [10.585-10.792] | -0.02 % |
| Debug | ARM3 | Dynarec | Non mesure | Non mesure | - |
| Debug | A3010 | Interpreter | 8.280 [8.218-8.341] | 8.110 [8.073-8.146] | -2.05 % |
| Debug | A3010 | Dynarec | 8.242 [8.012-8.472] | 8.473 [8.394-8.552] | +2.81 % |

Campagne arrêtée à la demande explicite de l'utilisateur après 60 passages terminés sur 72. Aucun résultat attribué au passage interrompu. Debug ARM3 dynarec et Debug ARM2 sont reportés. Aucun test ni benchmark supplémentaire relancé après cet arrêt.

Pour chaque modèle, les 200 images, cycles/instructions/ticks, PC final, états CPU/MEMC, dimensions, quantités et empreintes vidéo/PCM sont identiques dans tous les passages terminés, y compris entre configurations et moteurs. Cela valide les scénarios mesurés, pas tous les logiciels invités.

Les performances demeurent mixtes et parfois très dispersées : ARM2 DebugOptimized dynarec après modification donne 102,322 puis 81,896 FPS avec les mêmes empreintes. Le lot n'est pas présenté comme une amélioration globale ou comme une élimination des régressions. Aucune cause attribuée sans analyse. Le choix du moteur par défaut est inchangé ; les prochaines optimisations seront traitées séparément selon la décision utilisateur.

Résultats et identification : artifacts/Tests_Machines/Acorn/Results/Arm26.Memory.Campaign.json et Arm26.Memory.Manifest.json. Builds conservés sous Current/{Debug,DebugOptimized,Release}/Memory.Before, Memory.After et Memory.Ordinary, ainsi que toutes les références antérieures. Les assemblies ordinaires sont restaurées après interruption. La préparation DebugOptimized avait copié inutilement le sous-dossier artifacts présent dans la sortie de tests ; seul ce doublon nouvellement créé a été retiré. Aucun build de référence supprimé.
