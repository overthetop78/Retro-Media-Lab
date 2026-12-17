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

Le moteur ARM26 actuel est un interpréteur. La future recompilation dynamique aura sa place dans `Common/ARM26/Services/Execution/Dynarec/` ; aucun dossier vide ni API factice ne sont créés dans ce lot. Utiliser les implémentations déjà existantes dans `RetroMediaLab.Chips/Common/Dynarec` : `Native.CodeBuffer`, `Native.ExecutableMemory`, `Native.Platform`, ABI natives, `X64.Emitter`, `X86.Emitter` et `Arm64.Emitter`. Elles fournissent les primitives hôtes, pas un compilateur ARM26.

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
