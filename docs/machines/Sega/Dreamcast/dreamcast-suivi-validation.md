# Suivi des corrections et validations Dreamcast

Le [plan d’optimisation](dreamcast-plan-optimisation.md) fixe le périmètre, l’ordre et les critères de validation. Ce suivi conserve les résultats et les interventions supplémentaires rendues nécessaires par les essais.

## Résultats

Les journaux cités se trouvent dans `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs`.

| Point | Validation |
| --- | --- |
| 1.1 à 1.3 | Taxi 2 PAL à 50 Hz sur SegaEmu complet. Identité des essais, rejet des écarts de configuration, déduplication et comptage des publications vérifiés. [Référence Taxi 2](dreamcast-reference-taxi-2.md) · [Relevé de cadence](dreamcast-fps-apres-corrections-memoire.md). |
| 2.1 | Démarrage, pas à pas et repli LDTLB vérifiés sur deux répétitions dans le même processus. Journal `revalidation-2.1-lifecycle.log`. |
| 2.2 | Douze tests Debug passent avec les délégués. Le comparatif déjà consigné ne démontre pas de gain du pointeur managé. Journal `revalidation-2.2-dispatch.log`. |
| 2.3 | Débit de 24 cycles pour une lecture RAM en slot sur la machine complète. Transitions MMU et alternance MT/EX/CO vérifiées. Le comparatif consigné ne démontre pas de gain reproductible. Journaux `revalidation-2.3-slot-cycles.log` et `revalidation-2.3-penalties.log`. |
| 2.4 | Six cas RTE passent dans les deux moteurs, dont l’interruption pendante et le fetch privilégié. Journal `revalidation-2.4-rte.log`. |
| 2.5 | Vingt-deux cas passent sur SegaEmu x64. Le banc Chips x86 confirme les événements invités 0x1A0 et 0x820. Les quatre mesures de la garde FD sont dans le [relevé de cadence](dreamcast-fps-apres-corrections-memoire.md). Journal `revalidation-2.5-machine.log`. |
| 2.6 | Vingt-trois cas passent sur SegaEmu x64 Debug, dont vingt cas MAC et trois cas complémentaires de MMU et de repli. Journal `validation-2.6-mac-fallback.log`. |
| 2.7 | Douze cas FCMP passent en simple et double précision. Le calcul expérimental BigInteger a été retiré et les émissions natives de FADD, FSUB, FMUL et FDIV ont été rétablies. Sur ce worktree, quarante tests arithmétiques, FCMP et MAC passent sur SegaEmu x64 Debug. Ce contrôle fonctionnel ne mesure pas les FPS. Journaux `validation-2.7-fcmp-all.log` et `revalidation-apres-retrait-bigint.log`. |

## Corrections supplémentaires déclenchées par les tests

- [x] **2.5.** Corriger `shop_illegal` dans `Sh4.X86Compiler.Opcodes.cs`. Le slot avec l’opcode 0xFFFD provoquait une violation d’accès dans le chemin canonique. Le backend émet désormais l’appel Cdecl et reprend au vecteur invité. Le test s’exécute dans Chips seul, car le gestionnaire Windows embarqué de SegaEmu refuse x86. La machine complète a été vérifiée sous x64.
- [x] **2.6.** Corriger la frontière native/managée dans `Sh4.OpcodeTable.cs` et les émetteurs SH‑4. La faute MMU à la seconde lecture de MAC faisait planter le CLR lorsque l’exception traversait un second point d’entrée natif. Le handler reste dans la même transition et renvoie un statut au bloc compilé pour rejoindre le vecteur invité. Les quatre cas de faute passent sur SegaEmu x64.
- [x] **2.6, contrôle complémentaire.** Le banc Chips x86 confirme pour MAC.W et MAC.L une faute MMU à la seconde lecture. EXPEVT vaut 0x40, SPC vaut 0xAC000000 et TEA vaut 0x00400000. Les deux registres opérandes et MACH/MACL sont préservés. Le projet de test temporaire a été supprimé.

## Validation restante du 2.7

- [x] Modifier `Sh4.Interpreter.Fpu.cs`, `Sh4.OpcodeTable.cs` et les émetteurs concernés pour publier les indicateurs FPSCR prescrits. Garder les opérations natives dans les cas architecturalement équivalents, y compris les comparaisons. Réserver les chemins spécialisés aux cas qui en ont besoin. Vérifier si MXCSR permet d’attribuer les indicateurs à l’instruction correcte tout en préservant l’état hôte et les règles SH‑4 d’arrondi, de NaN, de DN et de trap.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` avec les vecteurs manquants pour FADD, FSUB, FMUL, FDIV, FSQRT et les conversions concernées. Vérifier dans les deux moteurs les indicateurs, le PC et les destinations préservées lors d’un trap. [Manuel Renesas, chapitre 6](https://www.renesas.com/en/document/mas/sh-4-software-manual?language=en#page=149).
- [x] Ajouter à ce suivi le comparatif de débit avant/après de chaque groupe de corrections en Debug, DebugOptimized et Release sur SegaEmu complet, à scène et réglages identiques.

### Évaluation de MXCSR pour le 2.7

Dans `Sh4.CoreRegisters.cs`, `SetHostRoundingMode` configure déjà l’arrondi et le traitement des dénormalisés par thread. Sous Windows, il passe par `ControlFloatingPoint`. Sous POSIX x86/x64, il charge un MXCSR avec exceptions hôtes masquées. Les blocs SH‑4 ne capturent actuellement aucun statut MXCSR autour des opérations scalaires. Les indicateurs hôtes sont collants. Un relevé en fin de bloc ne permet donc pas de déduire le champ Cause de chaque instruction invitée. [Intel SDM, MXCSR](https://cdrdv2-public.intel.com/843823/253665-sdm-vol-1-dec-24.pdf#page=252).

- [x] Ajouter dans le banc de cadence une sonde temporaire de l’émission scalaire x86/x64. Sauvegarder MXCSR, effacer ses six bits de statut en conservant les contrôles, exécuter une seule opération SSE masquée, lire le statut puis restaurer MXCSR avant tout retour au code managé. Vérifier la restauration avec des flags sentinelles. Retirer la sonde après validation.
- [x] Dans le suivi, comparer les résultats de la sonde aux causes SH‑4. La correspondance candidate des bits MXCSR 5, 4, 3, 2 et 0 est respectivement I, U, O, Z et V. Le bit 1 signale un opérande dénormalisé côté hôte et doit être interprété selon l’opération invitée et DN. Les NaN invités, les traps forcés et la publication du résultat seulement après la décision de trap nécessitent leurs propres gardes. Inclure un cas exact immédiatement après un cas inexact pour contrôler l’attribution des causes.


Résultat de la sonde en Debug sous Windows. Les processus x64 et x86 renvoient les mêmes six bits pour chaque opération. Le test vérifie la restauration de la valeur sentinelle 0x1F95 avant de recharger le MXCSR hôte. Aucun projet temporaire ne subsiste.

| Opération SSE scalaire | Statut MXCSR sur x64 et x86 |
| --- | ---: |
| 1 + 1 | 0x00 |
| 1 + plus petit sous-normal | 0x22 |
| Plus grand fini × 2 | 0x28 |
| Plus petit normal × plus petit normal | 0x30 |
| 1 ÷ 0 | 0x04 |
| 0 ÷ 0 | 0x01 |
| 1 ÷ 3 | 0x20 |
| 1 ÷ 1, immédiatement après 1 ÷ 3 | 0x00 |

Sur les opérandes normaux et les zéros de cette sonde, les bits mesurés correspondent à I, U+I, O+I, Z et V selon le calcul. Le cas sous-normal montre une différence concrète. SSE signale un opérande dénormalisé et un résultat inexact (0x22), alors que FADD doit signaler E avec DN=0 et traiter cet opérande comme un zéro signé avec DN=1. Les bits SSE ne suffisent donc qu’après classification des opérandes.

- [x] Ajouter à `X64Emitter.cs` les encodages mémoire STMXCSR et LDMXCSR utilisés par x86 et x64, puis les vérifier avec la sonde temporaire avant de les introduire dans les blocs SH-4.
- [x] Modifier `Sh4.X64Recompiler.cs` pour restaurer la comparaison native FCMP en simple précision pour zéro et les valeurs normales. Vérifier la remise à zéro de Cause, la conservation de Flag et le résultat dans T. Les NaN, dénormalisés, infinis et la double précision utilisent le repli protégé. Dix-sept cas passent en Debug sur SegaEmu x64, dont cinq nouveaux contrôles des valeurs normales, zéros signés, Cause et Flag. Journal validation-2.7-fcmp-native-x64.log. Le débit du nouveau chemin reste à mesurer.

### Référence de débit avant raccordement arithmétique FPSCR

Taxi 2 PAL à 50 Hz sur SegaEmu complet, état taxi2-early-race-pal.state, Direct3D 11 WPF synchrone sans OIT, dynarecs SH‑4, ARM7 et DSP. Les opérations arithmétiques binaires sont encore natives, FCMP utilise le repli protégé. Cinquante appels de chauffe, puis dix fenêtres de vingt appels.

| Configuration | FPS min. / moy. / max. | VBlank / images CPU | Cycles SH‑4 | Journal |
| --- | ---: | ---: | ---: | --- |
| Debug | 19,93 / 20,67 / 21,66 | 200 / 200 | 799 999 872 | fpscr-native-baseline-Debug.log |
| DebugOptimized | 62,95 / 69,92 / 76,16 | 200 / 200 | 799 999 872 | fpscr-native-baseline-DebugOptimized.log |
| Release | 63,63 / 68,74 / 73,53 | 200 / 200 | 799 999 872 | fpscr-native-baseline-Release.log |

- [x] Modifier `Sh4.X86Compiler.Opcodes.cs` pour émettre FCMP en SSE dans les cas ordinaires en simple et double précision. Vérifier T et FPSCR dans Chips x86 avec un cas double qui dépend du mot bas. Les quatre cas Chips x86 Debug passent. Cause est effacé, Flag est préservé et les deux comparaisons doubles distinguent les mots bas.

- [x] Étendre dans `Sh4.X64Recompiler.cs` la comparaison native aux doubles normaux et aux zéros. Vérifier dans `Dreamcast.Boot.Tests.Current.Core.cs` une comparaison dont le résultat dépend du mot bas de l’opérande double. 21 cas FCMP passent en Debug sur SegaEmu x64. Journal validation-2.7-fcmp-native-double.log.

### Relevé après restauration du chemin natif de FCMP

Même jeu, état et fenêtre que la référence ci-dessus. Comparaison descriptive de deux compilations. Les identités de plusieurs DLL ont changé lors de la reconstruction. Une seule paire par configuration ne permet pas de mesurer la dispersion.

| Configuration | Avant min. / moy. / max. | Après min. / moy. / max. | Journal après |
| --- | ---: | ---: | --- |
| Debug | 19,93 / 20,67 / 21,66 | 24,74 / 25,79 / 26,61 | fpscr-native-fcmp-Debug.log |
| DebugOptimized | 62,95 / 69,92 / 76,16 | 41,56 / 64,45 / 81,83 | fpscr-native-fcmp-DebugOptimized.log |
| Release | 63,63 / 68,74 / 73,53 | 45,98 / 70,67 / 83,81 | fpscr-native-fcmp-Release.log |

### 2.7 — Effets FPSCR et optimisation SSA

- [x] Consigner dans `docs/emulation/dreamcast-suivi-validation.md` le comportement de `RemoveDeadCode` pour le FCMP actuel. Le décodeur produit `shop_ifb`. En remontant le bloc, `RemoveDeadCode` conserve cette opération et réinitialise les versions de registres suivies. La comparaison reste donc présente pour l’émission native même si une instruction suivante écrase T.
- [x] Dans `Sh4.SsaOptimizer.cs`, lors du raccordement des opérations arithmétiques au FPSCR, préserver leurs effets sur Cause, Flag et les exceptions invitées jusque dans les blocs où le résultat numérique est constant ou écrasé. La propagation actuelle peut calculer `shop_fadd` et `shop_fmul` à la compilation.

Le compilateur SSA conserve maintenant FADD, FSUB, FMUL, FDIV, FSQRT et les conversions scalaires après propagation des constantes et élimination des résultats inutilisés. Compilation Debug de RetroMediaLab.Chips réussie. La publication des causes par ces opérations, la vérification des exceptions au PC invité et le coût de cette conservation restent à valider avant de cocher cette action.

- [x] Modifier `Sh4.Interpreter.Fpu.cs` pour publier la division par zéro d’un opérande normal avant l’écriture de FR ou DR. Adapter `Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier séparément l’interruption activée et le résultat infini avec interruption masquée, y compris dans un slot.

FDIV, numérateur normal et diviseur nul. En Debug x64, les quatre cas simple précision passent sur l’interpréteur (exception masquée ou activée, avec ou sans slot). Les quatre échouent sur le chemin natif du dynarec. Journal `validation-2.7-fdiv-zero.log`. Les appels existants au handler FDIV depuis un bloc recompilé utilisent désormais la frontière protégée. La division scalaire émise en natif reste à raccorder. Compilation Debug Chips réussie après cette modification.
- [x] Raccorder FDIV dans `Sh4.OpcodeTable.cs`, `Sh4.X64Recompiler.cs` et `Sh4.X86Compiler.Opcodes.cs` pour émettre DIVSS/DIVSD pour les opérandes normaux et traiter les diviseurs nuls avec le handler protégé. Rejouer les huit scénarios FDIV.

SegaEmu Debug x64. Les huit cas FDIV avec diviseur nul et les quatre cas d’arithmétique existants passent (`validation-2.7-fdiv-native.log`). Quatre cas supplémentaires vérifient le quotient signé en simple et double précision et le bit bas du résultat double (`validation-2.7-fdiv-normal.log`). Le coût en jeu, l’exécution sur hôte x86 et les autres causes FPSCR restent à vérifier.
- [x] Enregistrer `validation-2.7-fdiv-x86.log` pour les quotients normaux, divisions par zéro et exceptions en slot, dans les deux précisions sur le dynarec x86. Supprimer le programme temporaire après exécution.

Huit contrôles Chips x86 réussis. En double précision le quotient conserve le mot bas 00000001. SPC vaut AC000002 sur FDIV et AC000000 en slot.

- [x] Ajouter à ce suivi le débit après FDIV sur la même sauvegarde Taxi 2, en Debug, DebugOptimized et Release.

Taxi 2 PAL 50 Hz, D3D11/WPF synchrone, sans OIT, trois moteurs en dynarec. Après 50 appels de chauffe, chaque essai compte 200 VBlank, 200 images CPU, 799 999 872 cycles SH-4 et 176 640 trames audio. Les colonnes donnent les FPS minimum / moyen / maximum.

| Configuration | Avant (FCMP) | Après (SSA et FDIV) |
| --- | ---: | ---: |
| Debug | 24,74 / 25,79 / 26,61 | 25,56 / 27,96 / 29,50 |
| DebugOptimized | 41,56 / 64,45 / 81,83 | 64,13 / 72,76 / 95,00 |
| Release | 45,98 / 70,67 / 83,81 | 67,02 / 72,94 / 81,50 |

Une paire par configuration. La variation du débit inclut la dispersion entre passages et les changements SSA. Journaux `fpscr-native-fcmp-*` et `fpscr-native-fdiv-*`.

- [x] Modifier `Sh4.Interpreter.Fpu.cs` pour publier V avant le résultat de FDIV sur deux zéros ou deux infinis. Vérifier les mots du NaN invité et les bits FPSCR dans `Dreamcast.Boot.Tests.Current.Core.cs` sur les deux moteurs et dans les deux précisions.

Journal `validation-2.7-fdiv-invalid.log`. En Debug x64, les huit cas indéterminés produisent le NaN invité, remplacent Cause.Z par Cause.V et conservent Flag.Z. Les douze contrôles FDIV précédents repassent.

- [x] Étendre le traitement FDIV dans `Sh4.Interpreter.Fpu.cs` aux NaN SH-4 silencieux et signalants. Tester le résultat et FPSCR dans `Dreamcast.Boot.Tests.Current.Core.cs` avec les deux moteurs.

Journal `validation-2.7-fdiv-nan.log`. Les 32 cas FDIV passent en Debug x64. Le NaN silencieux efface la cause antérieure et conserve Flag.Z. Un NaN signalant dans le numérateur ou le diviseur positionne Cause.V et Flag.V, y compris si l’autre opérande est un NaN silencieux.

- [x] Dans `Sh4.Interpreter.Fpu.cs`, appliquer la table FDIV §9.30 aux zéros, infinis et opérandes dénormalisés selon DN. Valider les résultats signés et le remplacement de Cause dans `Dreamcast.Boot.Tests.Current.Core.cs`.

Journal `validation-2.7-fdiv-special.log`. 36 tests Debug x64 réussis. Les quatre nouveaux tests exécutent sept vecteurs chacun (interpréteur/dynarec × simple/double). Les résultats couvrent le zéro et l’infini signés, le diviseur dénormalisé avec DN actif ou inactif et la conservation du drapeau V antérieur. Référence : [Renesas, FDIV §9.30](https://www.renesas.com/en/document/mas/sh-4-software-manual?language=en#page=288).

- [x] Dans `Sh4.Interpreter.Fpu.cs`, calculer quotient et reste des significandes pour les divisions normales et publier les causes avant la destination. Dans les deux compilateurs x86, envoyer les modes Enable.O/U/I au chemin protégé. Vérifier la conservation de FR et de SPC sur une division exacte avec exception activée.

Journal `validation-2.7-fdiv-enable.log`. Huit vérifications Debug x64 réussies. En slot, 1/2 déclenche le trap avec Cause vide et 1/3 avec Cause.I, en conservant FR et le PC du branchement. Le chemin natif ordinaire avec Enable.O/U/I à zéro doit encore publier les indicateurs du quotient.

- [x] Modifier `Sh4.XbyakBaseCompiler.cs` et les deux émetteurs FDIV pour isoler MXCSR autour de DIVSS/DIVSD, restaurer le contexte hôte et publier O/U/I dans FPSCR. Tester les résultats exacts, inexacts, les limites et la conservation des flags invités.

Journal `validation-2.7-fdiv-mxcsr.log`. Les quatre tests x64 couvrent chacun cinq quotients avec contrôle des bits résultat, Cause et Flag. En x86, 1/3 donne 3EAAAAAB ou 3FD55555_55555555 et Cause.I/Flag.I dans les deux précisions (`validation-2.7-fdiv-mxcsr-x86.log`). Coût de cette séquence native en jeu encore inconnu.

- [x] Ajouter à ce suivi le relevé Taxi 2 après les corrections FDIV sur NaN, dénormalisés et arrondis, avec les mêmes trois builds et les compteurs d’émulation.

Taxi 2 PAL 50 Hz, même sauvegarde, Direct3D 11/WPF synchrone sans OIT, SH-4/ARM7/DSP dynarec. Chaque passage compte 50 appels de chauffe puis 200 VBlank, 200 publications CPU, 799 999 872 cycles et 176 640 trames audio.

| Configuration | Avant (min / moy / max) | Après (min / moy / max) | Écart des moyennes |
| --- | ---: | ---: | ---: |
| Debug | 25,56 / 27,96 / 29,50 | 26,05 / 27,34 / 28,41 | −2,2 % |
| DebugOptimized | 64,13 / 72,76 / 95,00 | 59,54 / 68,65 / 78,27 | −5,6 % |
| Release | 67,02 / 72,94 / 81,50 | 63,12 / 71,03 / 80,31 | −2,6 % |

Une paire par build. Le lot inclut toutes les corrections FDIV depuis le relevé précédent. Sa dispersion et le coût propre de MXCSR restent à isoler. Journaux `fpscr-native-fdiv-*` et `fpscr-fdiv-status-*`.

- [x] Raccorder FSQRT au FPSCR dans `Sh4.Interpreter.Fpu.cs`, la table d’opcodes et les émetteurs x86/x64. Vérifier les résultats et causes en simple et double précision dans `Dreamcast.Boot.Tests.Current.Core.cs`.

Debug x64 : 28 vecteurs FSQRT (sept opérandes, deux précisions, deux moteurs). Lot initial 16/18 ; les deux attentes antérieures ignoraient Cause.I et Flag.I pour √2. Quotient de racine arrondi vers zéro conservé bit à bit. Après correction de cette attente, les deux tests repassent. Journaux `validation-2.7-fsqrt.log` et `validation-2.7-fsqrt-repeat.log`. Validation x86, traps FSQRT et coût en jeu encore ouverts.

- [x] Enregistrer `validation-2.7-fsqrt-x86.log` pour √2 et √4 avec et sans Enable.I en simple et double précision. Vérifier le PC sauvegardé en slot, puis supprimer le programme de contrôle temporaire.

Huit contrôles Chips x86 réussis. √2 publie Cause.I et Flag.I ; √4 est exact. Avec Enable.I, les deux opérations préservent la destination et déclenchent EXPEVT 0x120. Le test en slot sauvegarde AC000000, l’adresse du branchement.

- [x] Ajouter au suivi le relevé après FSQRT dans les trois configurations sur Taxi 2, en contrôlant l’identité de chaque passage et les compteurs.

Taxi 2, PAL 50 Hz, D3D11/WPF synchrone sans OIT, trois moteurs en dynarec. Identités comparées dans les journaux `fpscr-fdiv-status-*` et `fpscr-fsqrt-status-*`. Les différences portent sur les empreintes des binaires et leurs MVID. 200 VBlank, 200 publications CPU, 799 999 872 cycles et 176 640 trames audio par passage après 50 appels de chauffe.

| Configuration | Avant FSQRT, min / moy / max | Après FSQRT, min / moy / max | Écart des moyennes |
| --- | ---: | ---: | ---: |
| Debug | 26,05 / 27,34 / 28,41 | 24,30 / 26,51 / 29,09 | −3,0 % |
| DebugOptimized | 59,54 / 68,65 / 78,27 | 44,98 / 66,09 / 83,13 | −3,7 % |
| Release | 63,12 / 71,03 / 80,31 | 39,44 / 64,20 / 83,34 | −9,6 % |

Une paire par configuration. La chute du minimum Release justifie un contrôle apparié avant toute attribution au chemin FSQRT.

- [x] Consigner le contrôle Release A/B/B/A du descripteur FSQRT avec Taxi 2, restaurer `Sh4.OpcodeTable.cs` à l’octet près et vérifier les identités des paires.

Taxi 2 PAL, Release dynarec D3D11/WPF. A = descripteur FSQRT avec publication FPSCR. B = ancien décodage SHIL de FSQRT dans le même worktree. Les identités de chaque paire A/A et B/B concordent. Entre A et B, seuls le hachage et le MVID de Chips diffèrent.

| Ordre | Passages successifs, FPS moyens | Débit A agrégé | Débit B agrégé |
| --- | --- | ---: | ---: |
| A/B/B/A | 70,58 / 75,17 / 74,19 / 67,08 | 68,79 | 74,68 |
| B/A/A/B | 71,06 / 79,59 / 71,55 / 72,09 | 75,36 | 71,57 |

Le débit agrégé est 400 VBlank divisés par la somme des deux durées. Le sens de l’écart s’inverse. Les huit passages ont les mêmes compteurs, sans empreinte PCM ou vidéo dans ces journaux. Le descripteur corrigé est restauré et le banc Release reconstruit. Journaux `fpscr-fsqrt-release-abba-*` et `fpscr-fsqrt-release-baab-*`.

### 2.7 — Multiplication flottante SH-4

Le chemin ordinaire du dynarec émet MULSS ou MULSD. L’interpréteur calcule le produit exact des significandes sur 128 bits et partage la publication des indicateurs de résultat avec FDIV. En Debug x64, les quatre couples moteur/précision passent chacun quatre vecteurs FMUL (zéro × infini, résultat exact, dépassement et sous-dépassement). Les assertions contrôlent les mots de destination, le remplacement de Cause et la conservation du Flag antérieur. Journaux `validation-2.7-fmul.log` et `validation-2.7-fmul-normal.log`. Le second journal couvre les seize exécutions. La mesure de coût, les traps FMUL et la validation x86 restent à effectuer.

Le dynarec x86 passe huit cas FMUL en simple et double précision. Le produit normal conserve le bit faible, le produit par zéro conserve le signe, et une exception activée préserve la destination avec SPC sur l’instruction ou sur le branchement pour un slot de délai. En Debug x64, huit tests du cœur SegaEmu vérifient les traps en slot de FDIV et FMUL, pour des résultats exacts et inexacts, avec les deux moteurs. Journaux `validation-2.7-fmul-x86.log` et `validation-2.7-fmul-enabled.log`.

Taxi 2 PAL à 50 Hz, D3D11/WPF synchrone, sans OIT, sur la sauvegarde et la fenêtre précédentes. Chaque ligne représente 200 VBlank et 799 999 872 cycles SH-4 après 50 appels de chauffe.

| Build dynarec | Avant FMUL, FPS moyens | Après FMUL, FPS min / moy / max |
| --- | ---: | ---: |
| Debug | 26,51 | 19,47 / 21,64 / 23,31 |
| DebugOptimized | 66,09 | 62,37 / 71,70 / 82,16 |
| Release | 64,20 | 64,16 / 73,55 / 84,00 |

Les valeurs avant FMUL proviennent du relevé après FSQRT. Un seul passage par build après FMUL. L’attribution des écarts exige des passages appariés. Journaux `fpscr-fmul-{Debug,DebugOptimized,Release}.log`.

- [x] Consigner dans ce suivi le contrôle Debug A/B/B/A du descripteur FMUL, les identités des binaires et les compteurs de Taxi 2, puis vérifier la restauration du descripteur et du banc.

Avec A (FMUL corrigé) et B (ancien descripteur SHIL), le débit Debug agrégé est de 20,82 contre 24,26 FPS en A/B/B/A (−14,1 %), puis 22,02 contre 26,29 en B/A/A/B (−16,2 %). Seuls le hachage et le MVID de Chips distinguent les identités A et B. Le hachage du binaire reconstruit correspond à A. Les huit passages mesurent 200 VBlank et 799 999 872 cycles. Le coût concerne le chemin FMUL complet. Journaux `fpscr-fmul-debug-paire-*`.

Les 32 exécutions FMUL en Debug x64 (deux précisions, deux moteurs, huit vecteurs) passent, incluant la troncature en débordement et le sous-normal exact avec DN désactivé puis activé. Journal `validation-2.7-fmul-dn-rm.log`.

- [x] Modifier la garde native de FMUL dans Sh4.X64Recompiler.cs et Sh4.X86Compiler.Opcodes.cs pour accepter les deux zéros signés avec un second opérande fini normal ou nul. Garder la validation des deux opérandes, les traps et les indicateurs. Vérifier les vecteurs et mesurer le coût dans Taxi 2.

La garde accepte les zéros signés et les nombres normaux des deux opérandes. Les non-finis et dénormalisés gardent le traitement spécialisé. Les 40 exécutions FMUL sur le cœur SegaEmu x64 et huit cas du dynarec x86 passent. Les six tests FDIV complémentaires passent (30 exécutions), dont le débordement et le sous-dépassement double précision avec DN à 0 et à 1. Journaux `validation-2.7-fmul-zero-signe.log`, `validation-2.7-fmul-zero-x86.log` et `validation-2.7-fdiv-dn.log`.

| Taxi 2 PAL, Debug dynarec | Ancienne garde, FPS agrégés | Nouvelle garde, FPS agrégés | Écart |
| --- | ---: | ---: | ---: |
| Ancienne / nouvelle / nouvelle / ancienne | 21,98 | 28,07 | +27,7 % |
| Nouvelle / ancienne / ancienne / nouvelle | 20,38 | 24,96 | +22,5 % |

Même état, même cache applicatif initial, mêmes entrées et mêmes compteurs sur huit passages. Seuls le hachage et le MVID de Chips diffèrent. Les deux binaires publient FPSCR. Le hachage du binaire en place correspond à la nouvelle garde. Journaux `fpscr-fmul-zero-[1-8]-*.log`. Les débits concernent cette scène en Debug.

- [x] Raccorder FADD et FSUB dans Sh4.Interpreter.Fpu.cs, Sh4.OpcodeTable.cs et les émetteurs x86/x64, puis comparer résultat et FPSCR dans Dreamcast.Boot.Tests.Current.Core.cs en simple et double précision.

FADD/FSUB utilisent ADDSS/ADDSD et SUBSS/SUBSD sur les opérandes finis normaux ou nuls lorsque les exceptions O/U/I sont désactivées. L’interpréteur aligne les significandes avec trois bits de garde, d’arrondi et de retenue des bits perdus. Les deux moteurs publient les causes avant l’écriture du résultat. Sur x64, 96 exécutions couvrent les deux opérations et précisions, les deux moteurs, les NaN invités, les zéros signés, les annulations, les débordements, DN et les deux arrondis. Seize contrôles des slots portent sur les quatre opérations arithmétiques. Sur le dynarec x86, seize exécutions FADD/FSUB vérifient le calcul ordinaire et les exceptions activées en slot et hors slot. Journaux `validation-2.7-addsub-special-slot.log` et `validation-2.7-addsub-x86.log`.

| Taxi 2 PAL, D3D11/WPF, dynarec | FPS minimum | FPS moyens | FPS maximum |
| --- | ---: | ---: | ---: |
| Debug | 21,33 | 25,26 | 27,29 |
| DebugOptimized | 57,23 | 65,24 | 80,84 |
| Release | 59,96 | 65,54 | 83,27 |

Un passage par build après FADD/FSUB, 50 appels de chauffe, 200 VBlank, 799 999 872 cycles. Le coût propre aux deux instructions reste à isoler. Journaux `fpscr-fadd-fsub-{Debug,DebugOptimized,Release}.log`.

- [x] Raccorder FLOAT dans Sh4.Interpreter.Fpu.cs, Sh4.OpcodeTable.cs et les émetteurs x86/x64. Vérifier FR/DR, FPSCR et la destination avant trap dans Dreamcast.Boot.Tests.Current.Core.cs.

- [x] Raccorder FTRC dans Sh4.Interpreter.Fpu.cs, Sh4.OpcodeTable.cs et les émetteurs x86/x64. Vérifier les bornes de troncature, Cause.V, Flag.V et le maintien de FPUL sur exception dans Dreamcast.Boot.Tests.Current.Core.cs.

FLOAT et FTRC du SH-4 conservent leurs conversions SSE sur x86/x64 dans le chemin ordinaire. FLOAT distingue un entier exact d’une valeur arrondie et publie Cause.I et Flag.I. En double précision, tout entier signé de 32 bits est exact. FTRC publie Cause.V pour un NaN ou une troncature hors intervalle. Le résultat ambigu INT_MIN du convertisseur SSE passe par le traitement protégé qui distingue le résultat valide et la saturation. Référence [Renesas, FLOAT §9.35 et FTRC §9.46](https://www.renesas.com/en/document/mas/sh-4-software-manual?language=en).

Sur x64 Debug, 14 vecteurs FLOAT, 18 vecteurs FTRC et six enchaînements FLOAT/FTRC passent. Quatre essais en slot vérifient FR, FPUL, SPC, EXPEVT et FPSCR à l’entrée du gestionnaire dans les deux moteurs. Sur x86 Debug, huit exécutions par instruction couvrent simple/double, conversion ordinaire et exception en slot et hors slot. Journaux `validation-2.7-ftrc.log`, `validation-2.7-conversion-slot.log`, `validation-2.7-float-x86.log` et `validation-2.7-ftrc-x86.log`.

| Taxi 2 PAL, D3D11/WPF, dynarec | Avant, FPS moyens | Après, FPS min / moy / max |
| --- | ---: | ---: |
| Debug | 25,26 | 23,41 / 25,40 / 26,35 |
| DebugOptimized | 65,24 | 41,00 / 63,48 / 78,43 |
| Release | 65,54 | 60,14 / 69,53 / 80,21 |

Un passage par build après FLOAT/FTRC sur la sauvegarde précédente. Les trois passages rapportent 200 VBlank et 799 999 872 cycles. Le comparatif ne mesure pas isolément le coût des conversions. Journaux `fpscr-float-ftrc-{Debug,DebugOptimized,Release}.log`.

- [x] Raccorder FCNVSD et FCNVDS dans Sh4.Interpreter.Fpu.cs, Sh4.OpcodeTable.cs et les émetteurs x86/x64. Vérifier les résultats, les modes réservés et les traps avant écriture dans Dreamcast.Boot.Tests.Current.Core.cs.

- [x] Modifier les accès aux bits de DR dans Sh4.Interpreter.Fpu.cs pour préserver les NaN invités des opérations du point 2.7 sur x86. Le contrôle du qNaN 7FF7FFFFFFFFFFFF échoue sur les six opcodes F020, F021, F022, F023, F06D et F024 avec Cause.V erronée.

Les 113 tests de la série FPU x64 ont réussi. Après regroupement de la publication des causes, les 20 tests ciblés ont réussi, y compris le résultat constant écrasé dans les deux moteurs. Sur hôte x86, les six opérations ont été contrôlées avec les deux encodages NaN invités. Journaux `validation-2.7-fpu-integrale.log`, `validation-2.7-fpu-finale.log` et `validation-2.7-fpu-nans-x86.log`.

Taxi 2 PAL 50 Hz, D3D11 WPF synchrone, SH-4, ARM7 et DSP en dynarec. Même sauvegarde et 50 appels de chauffe. Chaque passage mesure 200 VBlank, 200 publications CPU et 799 999 872 cycles.

| Build | Moyenne précédente | FPS minimum / moyen / maximum après FCNV et correction des NaN x86 |
|---|---:|---:|
| Debug | 25,40 | 21,49 / 22,41 / 23,65 |
| DebugOptimized | 63,48 | 38,64 / 59,27 / 75,42 |
| Release | 69,53 | 51,04 / 64,60 / 79,73 |

Un passage par build. Les trois moyennes baissent. Cette comparaison ne sépare pas le coût des conversions, celui des autres changements et la dispersion entre passages. Journaux `fpscr-fcnv-bits-{Debug,DebugOptimized,Release}.log`.

### 2.8 — Transferts MOV

- [x] Modifier `Sh4.Interpreter.IntegerOpcodes.cs` pour utiliser le local addr du MOV.B pré-décrémenté et vérifier dans `Dreamcast.Boot.Tests.Current.Core.cs` la valeur source, la mémoire voisine et les registres en cas de registre partagé.

Deux tests Debug passent sur SegaEmu. MOV.B R8,@-R8 écrit 0x82 à 0xAC001081 et laisse R8 à cette adresse. Les trois octets voisins et R9 conservent leur valeur. Journal `validation-2.8-mov-predec.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour MOV.B/W/L post-incrémenté avec registres identiques et distincts, extension de signe, mémoire intacte et registre témoin.

Les deux moteurs passent les trois séquences en Debug. Chaque séquence couvre les registres distincts et partagés. Journal `validation-2.8-mov-postinc.log`.
- [x] Modifier `Dreamcast.Boot.Tests.Current.Core.cs` pour couvrir MOV.W, MOV.L et MOVA relatifs au PC avec déplacement maximal et instructions à deux octets de la frontière de mot long.

Les deux moteurs passent le test Debug. Avec le déplacement 0xFF, MOV.L charge 0x87654321, MOVA produit 0xA0000404 et MOV.W étend 0x8001 en 0xFFFF8001. Journal `validation-2.8-mov-pc.log`.
- [x] Étendre `IndexedAndGlobalMemoryOperandsUseTheBusAndExtendSignedValues` dans `Dreamcast.Boot.Tests.Current.Core.cs` aux transferts longs indexés et au déplacement GBR maximal avec contrôle des adresses écrites.

Deux tests Debug passent. La RAM contient 0xFFFFFF80 aux adresses physiques correspondant à R1 + 8 et à GBR + 0x3FC après les écritures longues. Les lectures correspondantes restituent la même valeur. Journal `validation-2.8-mov-index-gbr.log`.
- [x] Ajouter dans `Dreamcast.Boot.Tests.Current.Core.cs` les fautes TLB sur MOV.L post-incrémenté et pré-décrémenté. Vérifier TEA, EXPEVT, SPC et les registres dans les deux moteurs.

Quatre exécutions Debug réussies. Les deux moteurs signalent EXPEVT 0x40 en lecture et 0x60 en écriture, avec TEA = 0x00400000 et SPC = 0xA0000000. R8 et R9 gardent leur valeur antérieure. Journal `validation-2.8-mov-tlb.log`.
- [x] Compléter `Sh4CarryAndBorrowPropagateThroughAddSubtractAndNegate` dans `Dreamcast.Boot.Tests.Current.Core.cs` avec ADDC, SUBC et NEGC sur un registre partagé et les deux états initiaux de T.

Les quatre cas Debug passent. ADDC double 0x80000000 et ajoute T, puis SUBC et NEGC consomment chacun la retenue précédente. Les valeurs intermédiaires et T sont vérifiés après chaque instruction. Journal `validation-2.8-carry-alias.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour CMP/HS, GE, HI et GT aux bornes signées et sur opérandes identiques, avec contrôle de T et des registres sources.

Les deux moteurs passent les huit comparaisons du nouveau vecteur en Debug. Les dix cas CMP/STR existants passent également. Journal `validation-2.8-cmp-entier.log`.
- [x] Modifier `Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier AND, XOR, OR, NOT sur registre partagé, les masques immédiats et la conservation de T avant TST.

Deux tests Debug passent, avec T initial à 0 puis à 1 dans chacun des deux moteurs. La séquence logique conserve T et les deux TST immédiats donnent successivement 1 et 0. Journal `validation-2.8-logique.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour compter les accès octet au bus Holly de TST.B, AND.B, XOR.B et OR.B à des adresses distinctes avec le traçage existant.

Les deux moteurs passent en Debug sur quatre adresses non assignées de la zone MMIO Holly. TST.B produit une seule lecture et aucune écriture. AND.B, XOR.B et OR.B produisent chacun une lecture et une écriture de huit bits. Journal `validation-2.8-rmw-bus.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour EXTS, EXTU, SWAP et XTRCT avec mots et octets distincts, signes négatifs, alias et contrôle de T.
- [x] Corriger le cas des deux sources identiques de XTRCT dans `Sh4.XbyakBaseCompiler.cs`. Le dynarec produit 0xABCDABCD au lieu de 0xABCD1234. Rejouer le test des deux moteurs.

Le décalage gauche détruisait la valeur nécessaire au décalage droit lorsque les deux sources occupaient le même registre. Une rotation native de 16 bits échange les demi-mots. Les deux tests Debug x64 passent après correction, y compris XTRCT à sources distinctes. Journaux `validation-2.8-ext-swap-xtrct.log` et `validation-2.8-ext-swap-xtrct-corrige.log`.
- [x] Compléter `Sh4VariableShiftsUseSignedDirectionAndPreserveT` dans `Dreamcast.Boot.Tests.Current.Core.cs` pour les comptes 0, +1, ±31 et +32 dans les deux moteurs.

16 cas Debug réussis. Chaque moteur exécute SHAD et SHLD avec les comptes 0, ±1, ±31, ±32 et +33. Pour -32, SHAD propage le signe et SHLD donne zéro. Pour +32, les deux conservent la valeur. R2 et le bit T gardent leurs valeurs. Journal `validation-2.8-shad-shld.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour les six décalages fixes SHLL/SHLR de 2, 8 et 16 bits, avec contrôle du résultat et de T après chaque instruction.

Les deux tests Debug passent. Chaque moteur exécute les six instructions avec T à 0 puis à 1. Les 24 résultats et les 24 lectures de T concordent avec les valeurs attendues. Journal `validation-2.8-shll-shlr.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour ROTCL, ROTCR, SHLL, SHLR et SHAR avec lecture du bit sortant après chaque instruction et les deux valeurs entrantes de T.

Quatre tests Debug réussis sur les deux moteurs, rotations ordinaires incluses. ROTCL et ROTCR injectent T dans le registre et le remplacent par le bit sortant. SHLL, SHLR et SHAR publient également le bit sortant. Journal `validation-2.8-rotations-retenue.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour MUL.L, MULS.W et MULU.W en contrôlant MACL, MACH, T et les deux sources après les produits.

Les deux moteurs passent le nouveau vecteur en Debug. Avec 0x1234FFFE et 3, MACL vaut successivement 0x369EFFFA, 0xFFFFFFFA et 0x0002FFFA. MACH et T conservent leurs valeurs après chaque produit. Les trois cas antérieurs de division et de produits longs passent également. Journal `validation-2.8-produits-entiers.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` avec deux séquences DIV0S/U et trois DIV1, en contrôlant le reste partiel et Q/M/T à chaque étape dans les deux moteurs.
- [x] Modifier `Sh4.SsaRegisterAllocator.cs` pour synchroniser SR avec le helper natif DIV1 avant sa lecture et sa modification de Q. Rejouer les deux séquences et le quotient complet.

En Debug x64, STC SR lisait Q=0 après le premier DIV1 non signé au lieu de Q=1 en dynarec. La synchronisation ciblée de reg_sr_status avant DIV1 corrige cette lecture. Les cinq tests passent après correction, y compris les restes et Q/M/T des deux séquences. Journaux `validation-2.8-div1-etapes.log` et `validation-2.8-div1-sr.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour BSRF et JSR dont le slot change le registre cible, puis vérifier PR, le retour par RTS et les deux effets des slots.

Deux tests Debug passent. Chaque moteur exécute JSR et BSRF vers PC+12 malgré le changement de cible dans le slot. RTS revient à PC+4 après son propre slot. Journal `validation-2.8-jsr-bsrf.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour BT, BF, BT/S et BF/S, pris et non pris, avec contrôle du chemin exécuté et du bit T après le branchement.

Les seize combinaisons instruction, T initial et moteur passent en Debug. Un compteur distingue les deux chemins et MOVT contrôle si la modification de T immédiatement après le branchement a été exécutée. Journal `validation-2.8-branches-conditionnelles.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour BRA, BRAF, JMP et BSR, avec contrôle du slot, du chemin atteint et de PR, puis rejouer les validations des interruptions et de SLEEP.

Huit tests Debug réussis. Les deux moteurs exécutent les quatre branchements vers la cible attendue et seul BSR remplace PR. Les six tests existants de TRAPA/RTE, IRQ après slot et réveil par Holly passent. Journal `validation-2.8-branches-irq.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour LDC/STC SR avec tous les bits en entrée, SET/CLRS, SET/CLRT, DIV0U et NOP. Vérifier le mot SR complet après chaque opération.

Quatre tests Debug réussis. LDC/STC SR restitue 0x700083F3 après écriture de 0xFFFFFFFF, puis DIV0U laisse 0x700080F2. Les instantanés intermédiaires vérifient les changements de S et T. Le test du post-incrément dans la banque sortante passe également. Journal `validation-2.8-sr-masque.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour les transferts directs et mémoire de SGR et DBR, avec contrôle du contenu RAM et des adresses avant et après lecture.

Les deux tests Debug passent. Les valeurs distinctes de SGR et DBR sont empilées, puis rechargées dans les registres opposés. Les contrôles portent sur les deux mots RAM, les adresses intermédiaires et finales et les copies directes. Journal `validation-2.8-sgr-dbr.log`.
- [x] Compléter `OperandCacheMaintenanceControlsVisibilityOnTheBus` dans `Dreamcast.Boot.Tests.Current.Core.cs` pour OCBWB et OCBP sur ligne propre après écriture par le miroir non caché.

Interpréteur Debug SH4_STRICT_MODE. Après écriture de 0x44 par le miroir non caché, OCBWB conserve la ligne propre contenant 3 et la RAM à 0x44. OCBP invalide la ligne et la lecture suivante retrouve 0x44. Le test existant des lignes sales passe en Debug standard. Journaux `validation-2.8-cache-propre-strict.log` et `validation-2.8-cache-propre.log`.
- [x] Compléter `Dreamcast.Boot.Tests.Current.Core.cs` pour MOVCA.L sur adresse non cachée en fin de ligne et sur page non traduite. Vérifier la RAM, les registres et les informations de faute.

Quatre tests Debug réussis. MOVCA.L écrit le mot à 0xAC00401C et préserve les voisins. Sur la page non traduite, les deux moteurs signalent EXPEVT 0x60, TEA 0x0040001C et SPC 0xA0000000 avant le marqueur suivant. Les tests TAS.B existants passent également. Journal `validation-2.8-movca.log`.
- [x] Modifier `DynarecFetchesNewCodeAfterVirtualPageRemap` dans `Dreamcast.Boot.Tests.Current.Core.cs` pour charger les deux traductions par LDTLB invité et vérifier la réutilisation puis le remplacement du bloc compilé.

Les deux cas Debug x64 passent, via les tableaux UTLB et via LDTLB. À adresse virtuelle identique, la première traduction réutilise le bloc et donne R0=1. La deuxième exécute un bloc distinct et donne R0=4, avec EXPEVT nul. Journal `validation-2.8-ldtlb-remap.log`.
- [x] Compléter `FloatingTransfersPreserveWordsAndSelectTheAlternateRegisterBank` dans `Dreamcast.Boot.Tests.Current.Core.cs` pour lire les deux mots de XD via FRCHG, puis retrouver FR0 et vérifier FR/SZ après le retour de banque.

Les deux moteurs passent en Debug après déplacement des constantes de la ROM synthétique au-delà des instructions ajoutées. Les deux mots de XD restent distincts, FR0 retrouve 0x3F800000 et FPSCR vaut 0x00140001. Journal `validation-2.8-fmov-banques.log`.
- [x] Compléter `Sh4FscaUsesTheLowWordOfFpul` dans `Dreamcast.Boot.Tests.Current.Core.cs` pour comparer deux FPUL de même angle avec FR et SZ activés et désactivés, puis rejouer le vecteur FTRV/FIPR existant.

Quatre tests Debug réussis. Les deux moteurs donnent sin = -1 et cos = +0 pour 0xABCDC000 et 0x1234C000 dans les quatre combinaisons FR/SZ. FPSCR est préservé. Le vecteur matriciel FTRV suivi de FIPR FV0,FV0 passe également. Le premier paquet TA historique de Chaos 0 reste à comparer. Journal `validation-2.8-geometrie-fr-sz.log`.

### 2.8 — Paquet de référence de Chaos 0

- [x] Reporter dans ce suivi les huit mots des deux traces historiques retrouvées dans la sortie du banc du 29 novembre (appel 7202). Après 2 868 paquets identiques, les deux moteurs exécutent PREF au PC 0x8C03757C vers la Store Queue 0xE0000000. Le premier écart apparaît au mot d’index 2.
- [x] Ajouter dans les journaux de session Sonic Adventure la capture du paquet sur la version actuelle et comparer ses huit mots à la référence interpréteur.

| Moteur historique | Mots du paquet TA, dans l’ordre |
| --- | --- |
| Interpréteur | `808C000E C8800000 200824E4 880D95FC 43AF6937 438A100A 3C108A79 3F800000` |
| Dynarec avant correction | `808C000E C8800000 2008241B 88054420 43B15F05 43895F05 BB22FBB4 3F800000` |
- [x] Modifier artifacts/emulation-cadence/Program.cs pour relire LeftY et reconstruire la sauvegarde Sonic Adventure avec les entrées historiques des 7200 appels.
Reprise de la sauvegarde reconstruite au 7200e appel, en PAL. Les deux moteurs exécutent deux VBlank et 7 999 936 cycles SH-4. Les 3 430 paquets de la Store Queue de l’interpréteur sont intégralement identiques au préfixe du dynarec, adresse et huit mots compris. Le dynarec a soumis 12 257 paquets à cette échéance. Le paquet numéro 2 869 est identique entre moteurs mais diffère de la référence historique. Les trois mots 43AF6937 438A100A 3C108A79 sont absents des deux traces. La sauvegarde reconstruite montre Chaos 0 avant le combat et ne reproduit donc pas encore le paquet historique. Traces conservées dans session/sega/dreamcast/sonic-adventure/logs/ta-7202-{interpreter,dynarec}.log. La sonde de production a été retirée.
- [x] Reconstituer la sauvegarde du protocole original avec les sources précédant la correction FMOV, puis la relire dans les deux moteurs actuels. Garder la sauvegarde et les entrées dans la session Sonic Adventure.
Validation sur la sauvegarde du banc original, reconstruite en exécutant le commit 3dbb0a8ec jusqu’à l’appel 7200 (1,82 % de pixels éclairés, empreinte vidéo 101B405E1CFA500A). SHA-256 de states/menu.state : CC9C4A632EF6344186B8AECD6D0E7452DBD42CEDEBFAAE0F934E275E100A191C. Les journaux ta-originalstate-interpreter.log et ta-originalstate-dynarec.log contiennent exactement les huit mots historiques de référence à E0000000, suivis du même sommet E0000020, lui aussi identique aux huit mots historiques. Le rang dans ces traces partielles diffère du rang global historique. Contrôle de fidélité, sans conclusion de cadence.
FMAC, FSQRT et FSRRA : dix cas réussis dans le journal validation-2.8-fmac-fsrra.log, Debug x64, interpréteur et dynarec. FMAC est exercé par le mot F21E dans FloatingSquareRootAndMultiplyAccumulate. Pour les instructions sans double précision, le résultat sous PR=1 est indéfini selon Renesas (SH-4 Software Manual, §2, FPSCR). Aucune valeur numérique ni exception invitée imposée par ces vecteurs pour ce mode.

### 3.1 — STM/LDM de l’interpréteur ARM7

- [x] Rétablir dans Arm7Di.Interpreter.cs les trois dispatchs décrits au plan. Le worktree contient un switch monolithique. Préserver son hash, ses coûts et son traitement des instructions indéfinies.
- [x] Comparer les journaux de transfert avant et après la boucle STM sans changement de banque, puis étendre la transformation aux autres formes selon 3.1.
Premier palier 3.1 : compilation Debug de Chips réussie. Comparaison des huit formes STM sans ^ extraites de HEAD et du worktree, avec bus instrumenté. Les 720 combinaisons (six listes, base r0 à r14) concordent sur chaque adresse, valeur écrite, appel de timing non séquentiel ou séquentiel, total de ticks et état des seize registres. Les formes bancarisées et LDM restent à traiter.
Les 32 encodages P/U/S/W/L ont été comparés sur six listes (0000, 0001, 8000, 8001, FFFF, 4212), seize registres de base et quatre modes (utilisateur, FIQ, superviseur, système). Les 12 288 vecteurs concordent entre les corps extraits de HEAD et du worktree en Debug : mêmes lectures et écritures, marqueurs de timing, registres bancarisés, PC et arguments de changement de mode. Le banc observe l’appel à CPUSwitchMode, dont le corps est inchangé. Aucun débit déduit de ce contrôle.
- [x] Ajouter à tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs les vecteurs LDM avec retour par r15 sur le cœur ARM7 et exécuter les douze cas de banques et d’adressage.
Les douze cas LDM avec r15 passent sur Arm7Di.Interpret en Debug : transfert depuis la RAM AICA, quatre adressages, départ FIQ/IRQ/superviseur, retour utilisateur, writeback, PC aligné, SP utilisateur et CPSR restauré à 0xA0000090. Journal validation-3.1-ldm-pc-targeted.log. Exécution ciblée avec le véritable fichier de test ; le projet Chips.Tests complet est arrêté à la compilation de Upd780C1Tests.cs (CS0234).
- [x] Rétablir tests/RetroMediaLab.Chips.Tests/CPU/Common/Z80/Z80TestCircuit.cs depuis sa dernière version suivie, adapter les appels au cœur actuel et exécuter le projet Chips.Tests.
Z80TestCircuit, supprimé par f1c67025e alors que Upd780C1Tests le référence encore, est rétabli à partir de son parent. Le code original compile avec les API actuelles. Depuis le projet Chips.Tests : 3 cas NEC et 12 cas ARM7 réussis. Suite Debug complète : 5 161 réussites, 2 échecs dans Shared.ArchitectureTests sur les contrats de composants Fujitsu, Adaptec et Acorn. Journal validation-3.1-chips-complete.log.
- [x] Comparer les journaux Taxi 2 PAL du point 3.1 dans session/sega/dreamcast/taxi-2/logs, avec empreintes PCM et PNG, cycles, backend et compteurs.
Taxi 2 PAL 50 Hz, DebugOptimized, SH-4 dynarec, ARM7 interpréteur, DSP dynarec, D3D11 WPF synchrone. Ordre A1/B1/B2/A2. FPS min/moy/max : 17,58/17,98/18,62 ; 26,66/28,45/29,61 ; 27,46/28,23/28,99 ; 18,74/19,15/19,85. Chaque fenêtre donne 96 VBlank, 96 publications, 384 000 064 cycles et 84 480 trames audio après 24 appels de chauffe. Empreintes PCM et PNG identiques. A reprend le fichier monolithique HEAD ; B inclut le découpage du dispatch et la mutualisation STM/LDM. Le gain mesuré porte sur les deux changements ensemble. Journaux validation-3.1-taxi-{A1,B1,B2,A2}.log.

### 3.2 — Opérandes décalés ARM7

- [x] Extraire les deux calculs dans Arm7Di.Interpreter.cs en préservant les particularités du dispatch existant.
- [x] Compléter Dreamcast.Memory.Tests.cs pour les opérandes MOVS et comparer état et cycles au chemin antérieur.
- [x] Consigner le contrôle sur Taxi 2, les empreintes et les tailles JIT dans ce suivi.
Les 224 calculs des opcodes logiques et arithmétiques sont extraits. Les 24 cas ciblés du projet Chips.Tests passent en Debug, dont MOVS avec décalage 0/1/31/32/33/255, RRX pour les deux retenues et r15 lu après incrémentation. La comparaison différentielle complète, la taille JIT et la mesure sur Taxi 2 restent ouvertes. Journal validation-3.2-movs.log.
Contrôle différentiel sur 10 080 vecteurs avant et après extraction. L’empreinte SHA-256 du tableau de registres complet, comprenant les drapeaux et CYCL_CNT après Interpret, est identique (9F8D01B2756ED58E211B8F1E0E97DD34CB5BD27F576356F6EEE7A6B23950439B). Le banc injecte l’opcode directement. Il ne trace pas les transactions bus.
Désassemblage x64 du point 3.1 puis du 3.2 sur ces vecteurs, compilation par niveaux désactivée. Le dispatch compilé en MinOpts passe de 317 593 à 305 588 octets. Les deux méthodes extraites occupent 185 et 181 octets en FullOpts, soit 305 954 octets au total et 11 639 octets économisés.
Taxi 2 PAL à 50 Hz, DebugOptimized, 24 appels de chauffe puis 96 mesurés. FPS min/moy/max : A1 28,83/29,15/29,40 ; B1 29,60/31,13/31,94 ; B2 26,72/28,68/30,24 ; A2 26,91/28,19/29,43. A est le dispatch du 3.1, B ajoute uniquement l’extraction des décalages. Les quatre passages ont produit les mêmes empreintes PCM et PNG, 96 publications, 384 000 064 cycles et 84 480 trames audio. Les moyennes par paire progressent de 6,8 % et de 1,7 %. La baisse de taille est établie ; le gain de débit isolé reste incertain.
Contrôle complémentaire du bus sur deux copies de diagnostic. Les huit entrées de lecture et écriture ARM7 déclenchent une exception dès le premier accès. Les 10 080 vecteurs aboutissent sur les deux versions avec la même empreinte. La séquence bus de ces instructions arithmétiques à opcode injecté est vide dans les deux cas. Journal validation-3.2-bus.log.

### 4.1 — Validité des traductions rapides

Validation après réutilisation des nœuds : quatre tests FastTlb réussis et quatre essais de traduction et remappage sur machine complète réussis en Debug. Le scénario de 65 538 remplacements conserve un seul emplacement alloué. FastMmuTranslatesInstructionsAndData vérifie ensuite le rejet du fetch, de la lecture et de l’écriture après invalidation, dans les deux moteurs. Les quatre essais complets passent, journal artifacts/emulation-cadence/mmu-4.1-invalid.log. Le test utilise la surcharge TranslateData avec paramètre booléen explicite pour éviter une résolution ambiguë par réflexion.

- [x] Modifier Sh4.FastMmu.cs pour retirer les identités ancienne et nouvelle lors de la synchronisation UTLB, rejeter V=0 et effacer les plages natives concernées.
- [x] Modifier Sh4.X64Recompiler.MainLoop.cs pour vérifier V avant utilisation de la traduction récente.
- [x] Modifier Sh4.MmuCore.cs pour purger les traductions dérivées à la désérialisation rapide.
- [x] Ajouter dans Dreamcast.Memory.Tests.cs les contrôles du remplacement, des plages natives de 64 Kio et de la restauration. Les trois tests FastTlb passent en Debug. Journal artifacts/emulation-cadence/mmu-4.1-tests.log.
- [x] Vérifier le scénario existant DynarecFetchesNewCodeAfterVirtualPageRemap dans Dreamcast.Boot.Tests.Current.Core.cs avec les corrections 4.1. Les variantes LDTLB et registres mémoire exécutent MOV #4 après remappage, après avoir exécuté MOV #1 et retrouvé le même bloc physique initial. FastMmuTranslatesInstructionsAndData passe aussi dans les deux moteurs. Quatre essais Debug réussis après le raccordement du résolveur WinCE, journal artifacts/emulation-cadence/mmu-4.1-machine.log.
- [x] Modifier Sh4.FastMmu.cs pour réutiliser les nœuds retirés afin que les réécritures répétées d’une même case UTLB ne consomment pas la capacité du cache. Ajouter dans Dreamcast.Memory.Tests.cs un contrôle dépassant 65 536 synchronisations de cette même case.

### 3.3 — Frontière ARM7/AICA

- [x] Ajouter dans Dreamcast.Memory.Tests.cs un scénario avec fetch en RAM, condition fausse, report du budget et FIQ de part et d’autre de l’échéance.
- [x] Compléter les assertions de branchement, SWI et accès MMIO à la frontière de l’échantillon.
- [x] Consigner dans ce suivi la comparaison des moteurs homologues sur Space Channel 5 et la reprise PCM.

Le test Arm7PendingFiqIsTakenOnlyWhenTheNextFetchIsDue passe en Debug. Après MOVEQ avec Z à zéro, les cinq cycles reportés sont consommés avant que la FIQ soit prise. Le premier fetch au vecteur 0x1C expose r15=0x24 et LR=0x108.
Le scénario Debug vérifie aussi la branche de 0x20 à 0x28, le maintien de la sortie IRQ AICA pendant les huit cycles reportés, son acquittement par STR au registre 0x802D04 au fetch suivant, puis le passage du SWI au vecteur 0x08 en mode superviseur. Ce test contrôle le budget de RunInterpreter. Sur la machine complète, Arm7ObservesAicaTimerBetweenSuccessiveAudioSamples passe en interpréteur et en dynarec ARM7. Le programme invité observe le changement de valeur du timer entre deux échantillons successifs.

Référence Space Channel 5 déjà mesurée dans dreamcast-fps.md, sections « Contrôle du moteur ARM7 sur la fenêtre PCM » et « Comparaison ARM7 avec le même moteur dans Flycast ». Même savestate, SH-4 interprété, Direct3D 11 synchrone, 190 976 positions stéréo. Les interpréteurs homologues diffèrent à 53 positions (maximum 2 unités par canal). Le contrôle en dynarec ARM7 relève 122 différences (maximum 3). La section sur RMLPCM01 documente la concordance des 662 016 trames stéréo après reprise avec la lecture continue. Ces mesures historiques ne constituent pas une nouvelle comparaison du binaire actuel.

- [ ] Raccorder dans Dreamcast.Boot.Tests.cs les scénarios qui appellent encore le bus supprimé, en conservant leurs assertions. La compilation normale du projet a signalé CS0234 et CS0246 avant la découverte des tests du timer.

- [x] Réparer les accès du service flash HLE révélés par les tests sur la machine complète.
  - [x] Modifier DreamcastReios.SysFlashRom dans src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Reios.cs pour vérifier la plage avant la lecture ou la programmation et renvoyer le nombre d’octets transférés en cas de succès.
  - [x] Modifier SystemFlashProgramsBitsAndPreservesFactorySettings dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs pour programmer un bloc utilisateur vierge de la partition formatée et vérifier les mêmes opérations par son alias.
  - [x] Modifier les données initiales de BootstrapFirmwareReadsFlashWithinBounds dans Dreamcast.Boot.Tests.cs pour fournir un en-tête de partition valide et vérifier dans le test des préférences le bit alloué au bloc contrôlé.
  - [x] Corriger le décodage de secteur de DreamcastFlash.Write dans src/RetroMediaLab.Chips/Memory/Flash/DreamcastFlash.cs pour accepter toute adresse intérieure au secteur. Dans Dreamcast.Boot.Tests.cs, contrôler les octets réellement présents avant identification et effacement.
  - [x] Modifier DreamcastFirmwareStorage.cs et Dreamcast.Reios.cs pour partager le contrôle des plages programmables et protéger la partition usine pendant FLASHROM_WRITE et FLASHROM_DELETE. Adapter les adresses du scénario HLE dans Dreamcast.Boot.Tests.cs à la flash formatée.

Debug, projet LocalEmulationTests compilé en entier, filtre DreamcastBootTests et Flash. Les 17 cas passent en 35 secondes, y compris les trois séquences de déverrouillage, la protection de la zone usine, la lecture aux limites et la reprise de la lecture normale après identification.
  - [x] Modifier les scénarios PCM et ADPCM de Dreamcast.Boot.Tests.cs pour couper le filtre passe-bas et l’atténuation lors du contrôle des échantillons bruts. Vérifier les valeurs PCM attendues en Debug.
    Debug, machine complète : 5 cas réussis en 18 secondes. Séquences PCM 8 et 16 bits, boucles ADPCM normale et streaming, saut de source par le pitch. Les échantillons attendus sont inchangés.
  - [x] Modifier AicaSoundGenerator.Init dans src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.cs pour réinitialiser le secteur CD-DA et son curseur à la création de la machine. En suite, le premier couple stéréo vaut 0/0. En processus isolé, les deux premiers couples sont 1024/2048 et 3072/4096. Le défaut de pause à l’intérieur du secteur est distinct.
  - [x] Modifier GdRomInterface.cs et AicaSoundGenerator.Mixer.cs pour terminer la plage CD-DA après la consommation du secteur, suspendre le curseur pendant la pause, puis reprendre au couple stéréo suivant. Rejouer le test GD-ROM audio avec les scénarios AICA.
    Machine complète en Debug, six tests CD-DA, PCM et ADPCM réussis en 12 secondes. Le lecteur restitue 1024/2048, puis 0/0 pendant la pause, puis 3072/4096. Le test vérifie les deux entrées externes de l’AICA et une seule lecture du secteur 150.
  - [x] Modifier AicaReportsAttackDecayAndReleaseAndKeepsOutputDuringRelease dans Dreamcast.Boot.Tests.cs pour isoler l’enveloppe du filtre passe-bas et vérifier son attaque et son relâchement sur le PCM publié.
    Test d’enveloppe réussi en Debug en 7 secondes, avec les valeurs PCM et les états d’attaque, de décroissance et de relâchement attendus.
  - [x] Modifier les réglages de filtre dans AicaAmplitudeLfoAttenuatesAndResetsAtTheProgrammedPhase et AicaPitchLfoChangesTheReadPositionWithoutChangingTheOutputRate de Dreamcast.Boot.Tests.cs pour isoler le LFO. Vérifier les amplitudes et positions attendues en Debug.
  - [x] Modifier la source PCM de AicaDspRoutesAVoiceThroughMicrocodeAndReturnsItToTheStereoMixer dans Dreamcast.Boot.Tests.cs pour isoler le chemin voix vers DSP du filtre de voix. Vérifier la sortie du microprogramme et le retour stéréo.
    Le test atteint EFREG=8192 puis 16384. Effacer le microprogramme arrête le DSP et laisse EFREG à 16384. Dans Dreamcast.Boot.Tests.cs, programmer un coefficient nul au troisième échantillon et conserver l’écriture EFREG afin de tester effectivement un retour stéréo nul.
    Debug, machine complète : les trois cas LFO passent. Le lot des 24 cas AICA a donné 22 réussites, dont les deux cas DSP, et deux échecs du test de FIQ ARM7. Les deux variantes lisent 0 au lieu du niveau 5 attendu.
  - [x] Modifier AicaArmAcknowledgesItsLatchedFiqAndReturnsWithTheOriginalRegisters dans Dreamcast.Boot.Tests.cs pour sortir du reset avant de déclencher la source logicielle. Vérifier le niveau mémorisé après effacement de la source, les deux retours et la deuxième interruption.
    Les deux retours de FIQ passent en 11 secondes. Le lot complet DreamcastBootTests.Aica passe ensuite en Debug : 24 réussites, aucun échec, en 1 min 2 s.
  - [x] Modifier BootstrapFirmwareProcessesGdRomRequests dans Dreamcast.Boot.Tests.cs pour initialiser le service avec GDROM_INIT_SYSTEM avant la première requête, puis contrôler les dix cas sur les deux moteurs.
    Après initialisation, six cas sur dix passent. Les quatre échecs concernent SET_MODE (bits réservés renvoyés) et DMAREAD (interruption finale absente), chacun sur les deux moteurs.
  - [x] Modifier Dreamcast.GdRom.Hle.cs pour publier la fin du DMA au dernier secteur transféré avec le mécanisme Holly existant et utiliser le masque des indicateurs de lecture de SPI_REQ_MODE pour la réponse HLE. Vérifier les dix cas et l’acquittement. Résultat Debug : dix réussites en 35 secondes, cinq commandes sous chacun des deux moteurs SH-4.
  - [x] Modifier HollySystemBus.Init dans src/RetroMediaLab.Chips/Controllers/Sega/Holly/Holly.System.Bus.cs pour enregistrer SB_G1SYSM en lecture seule. La valeur de reset vaut 1 et le test GD-ROM vérifie sa conservation après écriture.
    Deux réussites en Debug en six secondes : transfert des deux secteurs, interruption du SH-4 et acquittement vérifiés en interpréteur et en dynarec.
  - [x] Modifier le disque synthétique dans GdRomPioReportsTocAndStreamsHighDensitySectorsThroughG1 de Dreamcast.Boot.Tests.cs pour décrire les deux pistes de basse densité et la piste 3 de haute densité. Vérifier la TOC et la séquence PIO.
  - [x] Corriger le sens I/O de la phase de données SET_MODE dans src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.cs et son assertion dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs. Le lecteur reçoit les mots du SH-4.
  - [x] Modifier GdRomPioReportsTocAndStreamsHighDensitySectorsThroughG1 dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs pour terminer l'insertion comme DreamcastDiscDrive.InsertDisk et lire le motif 06/28 avant CD_READ.
    Insertion vérifiée en Debug : REQ_ERROR renvoie 06/28, la TOC est correcte, CD_READ présente DRQ sans CHECK. Modifier le test de phase dans Dreamcast.Boot.Tests.cs pour vérifier BSY, DRQ, CHECK, DF, les bits réservés et le sens des données selon la section 7.1 du protocole SPI Sega. DRDY et DSC ne sont pas imposés à cette étape.
  - [x] Modifier GdRomInterface.cs et GdRomInterface.Registers.cs pour limiter chaque phase PIO CD_READ au compteur demandé et lever une interruption par phase. Versionner le plafond et le contenu du tampon dans DreamcastStateSerializer.Contracts.cs pour reprendre en milieu de transfert.
  - [ ] Modifier GdRomPioReportsTocAndStreamsHighDensitySectorsThroughG1 dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs pour reprendre après un mot via SaveState/LoadState, vérifier les quatre interruptions et la longueur de chaque phase, puis le statut final selon SPI 7.1.
  - [x] Modifier GdRomMedia.cs et GdRomInterface.cs dans src/RetroMediaLab.Chips/Controllers/Sega/GdRom pour refuser une plage CD_READ hors pistes avant le transfert PIO ou DMA. Vérifier CHECK, le motif 05/21/00 et la conservation de la position de lecture dans Dreamcast.Boot.Tests.cs.
  - [x] Modifier GdRomInterface.Registers.cs et GdRomInterface.cs pour compter les octets PIO, arrondir uniquement les accès au bus et préserver le curseur en écriture lors des lectures GD_DATA. Vérifier les cinq octets de SET_MODE dans Dreamcast.Boot.Tests.cs et la reprise de lecture.
  - [x] Modifier la piste synthétique du test PIO dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs pour décrire le secteur brut de données réellement fourni par readRaw. Vérifier le transfert de 2340 octets et le DMA de deux secteurs bruts.
    Test PIO complet réussi en Debug. La reprise après un mot utilise la sérialisation du contrôleur GD-ROM. La reprise par la sauvegarde publique de la machine entière reste à vérifier avec un média chargé.
  - [x] Corriger le déplacement BF du programme synthétique Sh4InterpreterExecutesTheNextBranchAfterAnUntakenDelayedBranch dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs. Depuis +2, la cible MOV #3,R2 à +10 demande un déplacement de deux mots. Vérifier le PC et le résultat R2.
    La correction du seul déplacement laisse une exception de slot. Le manuel SH-4 §7.1 impose le slot même pour BT/S non pris. Modifier le programme du même test : NOP dans le slot, BF à +4 ciblant +10. Le cas BF interdit dans le slot est déjà couvert par Sh4IllegalDelaySlotSavesGuestState sur les deux moteurs.
  - [ ] Modifier les deux tests RTT de tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs pour activer le retour en VRAM pendant leurs assertions sur la mémoire du SH-4, puis restaurer la configuration. Contrôler les pixels et les interruptions.
  - [ ] Modifier WithRttReadback dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs pour décrire une région terminée et son bloc de listes avant TA_LIST_INIT. Lire la destination RTT par la fenêtre VRAM linéaire utilisée par Direct3D 11.
  - [ ] Instrumenter temporairement WithRttReadback dans Dreamcast.Boot.Tests.cs pour relever les messages du moteur sur STARTRENDER, puis retirer le collecteur après le diagnostic.
  - [x] Modifier WriteTextureToVram et TexturePixelWriter dans src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs pour encoder le mode RTT 6 avec LineWriter8888 et sa largeur effective, y compris au bouclage VRAM. Rejouer les tests des deux formats.
  - [ ] Modifier les deux scènes de fond dans Dreamcast.Boot.Tests.cs pour fournir la même couleur aux trois sommets du strip de fond décodés par FillBgp (pas de 16 octets). Vérifier que le mélange conserve le bleu et que le découpage RGB565 conserve le vert.
  - [ ] Modifier FloatingArithmeticFollowsFpscrPrecision dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs pour vérifier CAUSE.I et FLAG.I après la division de 1 par 3, en conservant les contrôles du résultat et des autres bits FPSCR. Exécuter les quatre combinaisons.
  - [ ] Modifier FloatingCompareMatchesSh4NaNAndZeroRules dans Dreamcast.Boot.Tests.Current.Core.cs pour lever SR.BL dans la préparation du gestionnaire invité, comme les autres tests de faute. Vérifier EXPEVT, SPC et PC pour le NaN avec exception activée.
  - [x] Modifier MapP4 dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MemoryMappedRegisters.cs pour raccorder les registres de la zone physique 7 au décodage existant. Le test écrit TSTR à 1FD80004 et lit TCR par P4 (table 12.2 du SH7750). Vérifier les deux moteurs.
    Debug, machine complète : les deux moteurs passent le test de débordement, priorité, acquittement et reset du TMU après écriture de TSTR par la zone 7.
  - [x] Modifier WriteSbChannel2Start dans src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrSystemBusRegisters.cs et StartChannel2 dans src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.DmaRegisters.cs pour publier C2DST actif après validation de DMAOR et de la source. Vérifier le refus puis le démarrage dans les deux modes VRAM.
  - [x] Modifier Sh4.DmaRegisters.cs pour séparer la copie du canal 2 de sa terminaison et mettre à jour SAR2, DMATCR2, C2DLEN et la destination Holly après chaque plage transférée, y compris au bouclage de la RAM.
  - [x] Modifier Sh4.DmaRegisters.cs, PvrSystemBusRegisters.cs et Sh4.Scheduler.cs pour planifier les rafales, sauvegarder leur échéance et distinguer arrêt et interruption de fin. Vérifier les deux fenêtres VRAM.
  - [x] Modifier Sh4.InterruptControllerRegisters.cs et Sh4.Interrupts.cs pour conserver le niveau NMI en lecture, masquer les bits réservés d’IPRB et décoder les lignes Holly selon ICR.IRLM. Vérifier les vecteurs invités et le reset dans les deux modes.
    Debug, machine complète : les deux variantes de Sh4InterruptControlSelectsHowHollyPinsAreDecoded passent. Le programme invité atteint son gestionnaire avec INTEVT 0x320 ou 0x2A0 et vérifie ICR et IPRB après reset.
  - [x] Modifier Holly.Area0.cs, Sh4AddressSpace.cs, DreamcastNvMemory.cs et Sh4.SsaOptimizer.cs pour intégrer une constante alignée de la ROM de boot P2 dans son bloc natif après vérification du mapping effectif et du type ROM. Vérifier la réutilisation du bloc et du littéral.
  - [x] Modifier Holly.System.Bus.cs, Holly.Interrupt.Controller.Contracts.cs et PvrSystemBusRegisters.cs pour filtrer les écritures de PDAPRO, limiter la copie à la partie autorisée, exposer les compteurs et signaler une adresse initiale interdite ou un franchissement. Vérifier la copie et sa relance sur la machine complète.
    Debug, machine complète : Sh4CompiledBootRomBlockReusesTheEmbeddedLiteral et PowerVrDmaHonorsProtectedRamRange passent séparément. Le premier vérifie le SHIL et la valeur relue après réutilisation du bloc. Le second contrôle le rejet initial, les 32 octets copiés avant la frontière, les interruptions et la relance.
  - [x] Modifier DreamcastStateSerializer.Contracts.cs et Sh4.Scheduler.cs pour distinguer le format V60 du GD-ROM du format qui ajoute la rafale DMA en attente. Tester les deux formats avant validation.
    - [x] Ajouter dans Dreamcast.Boot.Tests.cs un test en mémoire de lecture du scheduler V60 puis de restauration V61 sur le canal 2 actif, avec arrêt en attente. Contrôler la consommation du flux, la prochaine rafale et le nombre d’octets restant.
    Debug : le lecteur V60 consomme exactement les anciens registres. Le lecteur V61 restitue une demande d’arrêt en attente ; après la rafale, C2DST vaut zéro, C2DLEN vaut 32 et SAR2 pointe sur le second bloc.
  - [x] Ajouter au relevé docs/emulation/dreamcast-fps-apres-corrections-memoire.md le contrôle Taxi 2 demandé pendant la validation, avec anciens et nouveaux FPS, compteurs et charge concurrente signalée.
  - [x] Modifier PowerVrPaletteDmaIgnoresProgrammedProtectionOnCurrentCore dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs. Vérifier les compteurs des deux bus au refus ou au franchissement, puis conserver les assertions de copie complète après ouverture de la seconde page.
    Debug, 3/3 tests ciblés réussis. Les deux points de départ vérifient les compteurs, les IRQ distinctes et la copie complète après ouverture de la seconde page.
  - [x] Reconstituer la séquence de boutons du banc Space Channel 5 sous artifacts/emulation-cadence/session/sega/dreamcast/space-channel-5/inputs et sauvegarder le point de reprise à 12 840 appels sous states. Vérifier la scène capturée avant la comparaison PCM.
  - [x] Ajouter dans ce suivi le contrôle PCM actuel sur Space Channel 5 : reprendre le même état, mesurer 260 appels après 900 appels de chauffe, refaire les 900 appels pour sauvegarder, puis mesurer les 260 appels après rechargement. Comparer les empreintes, les quantités audio et les cycles pour chaque moteur ARM7.
    Dans les quatre passages, le SH-4 interprété exécute 1 040 000 192 cycles sur 260 VBlank et livre 229 376 trames audio. Le SHA-256 PCM est identique avant et après reprise pour chaque ARM7. Il vaut `44F2B3C31FAB8C8B8E68CB9FD0B11CDB933989D10C0984C09DDA7C3DE72FD5FD` en interpréteur et `0F57B5CA7B160B5DCAB2D92205A1AFB967E7D7DF8DBA9917C997E4865056B75A` en dynarec. Avec chaque ARM7, WPF compte 260 publications en continu et 259 après reprise. Journaux `pcm-*-continuous.log` et `pcm-*-restored.log` dans la session Space Channel 5.
  - [x] Ajouter au relevé de cadence la répétition des deux passages Debug de Taxi 2, vérifier les identités et les compteurs avant comparaison.
    Space Channel 5, état rhythm-pal-12840.state : la capture à 12 840 appels montre Ulala, les Moroliens, le score et la consigne de tir au bouton A. Le contrôle 50 Hz du banc est passé.
  - [x] Ajouter au banc unique artifacts/emulation-cadence/Program.cs le contrôle audio du cœur Flycast par ExternalCore. Charger la même scène dans chaque moteur, appliquer les mêmes entrées et écrire le PCM brut pour comparer les échantillons homologues.

    Space Channel 5, état commun `flycast-sc5-resume-start.state` (SHA-256 B815ABE56C9AF5885047331F464A8F2BF699F5A52F6C0FE2AE9951CE11F50E47). La première capture montrait le menu Pause. La pression de Start suivie de son relâchement restitue le jeu et la capture montre Ulala avec un audimat de 7 %. SH-4 interprété, DSP désactivé. Flycast 12a7f18b exécute un appel avant le chargement, conformément au contrôle historique. Comparaison des positions stéréo dans leur ordre de production, depuis l’indice zéro, sans rééchantillonnage.

    | ARM7 comparé à son homologue Flycast | Positions communes | Positions différentes | Premier indice | Écart maximal par canal (PCM 16 bits) |
    |---|---:|---:|---:|---:|
    | Interpréteur | 228 864 | 0 | — | 0 |
    | Dynarec x64 | 228 864 | 140 | 152 953 | 2 |

    En 260 appels, SegaEmu mesure 260 VBlank à 50 Hz. Flycast livre 458 656 positions en interpréteur et 458 655 en dynarec et son interface libretro annonce 59,827 Hz. Ces appels ne constituent pas une fenêtre de débit comparable. Le tableau porte uniquement sur le préfixe audio commun. Exports sous `session/sega/dreamcast/space-channel-5/logs`, fichiers `active-segaemu-*.pcm` et `warm-flycast-*.pcm`.

### 4.2 — Pages partagées et ASID

- [x] Modifier Sh4.FastMmu.cs pour indexer les seaux par VPN et taille et utiliser Match dans les recherches et la traduction récente.
- [x] Modifier Match dans Sh4.MmuCore.cs pour accepter les pages partagées, les ASID identiques et le cas MD=1 avec SV=1.
- [x] Ajouter les contrôles des pages partagées et des quatre couples MD/SV dans Dreamcast.Memory.Tests.cs. Neuf tests FastTlb passent en Debug, journal artifacts/emulation-cadence/mmu-4.2-tests.log.
- [x] Compléter Dreamcast.Memory.Tests.cs avec deux entrées privées de même VPN sous des ASID distincts. Les lectures alternent entre les deux physiques et l’invalidation d’une entrée préserve l’autre. Dix tests FastTlb passent en Debug.
- [x] Ajouter les résultats des quatre essais machine FastMmuTranslatesInstructionsAndData et DynarecFetchesNewCodeAfterVirtualPageRemap dans ce suivi. Ils passent en Debug avec le hachage sans ASID et Match, journal artifacts/emulation-cadence/mmu-4.2-machine.log.
- [x] Ajouter au banc unique Program.cs le relevé des chaînes MMU puis écrire les résultats Sega Rally 2 dans ce suivi.

Le passage actuel termine 1 800 appels et publie MMU_CHAINS,entries=1,buckets=1,max=1. La sauvegarde mmu-chains.state contient 27 520 927 octets. Le processus termine avec code 0 et disparaît. Il s’agit d’un instantané du cache au démarrage Windows CE. Le relevé historique de course décrit ci-dessous couvre les publications pendant la course. Aucun gain FPS n’est déduit de ces contrôles.

### 4.3 — Pages de 1 Kio et droits

- [x] Modifier Sh4.FastMmu.cs pour accepter les pages de 1 Kio et les rechercher avec leur masque.
- [x] Modifier Sh4.Mmu.Contracts.cs pour exclure leur publication dans la table native de 4 Kio.
- [x] Ajouter à Dreamcast.Memory.Tests.cs quatre mappings distincts dans une même page de 4 Kio. Vérifier fetch, lecture et résolveur natif pour chacun, puis constater que la case native reste vide. Onze tests FastTlb passent en Debug, journal artifacts/emulation-cadence/mmu-4.3-tests.log.
- [ ] Modifier les chemins rapides de Sh4.FastMmu.cs et Sh4.MmuCore.cs pour appliquer les droits des entrées architecturales et conserver la politique distincte du résolveur Windows CE prescrite au point 4.3.

Validation intermédiaire : 23 tests FastTlb et les deux variantes de DmaContinuesThroughRamMirrorAtEitherEndOfTheCopy passent en Debug. Ces variantes vérifient maintenant que ReadWindowsCeRam32 lit 0x78563412 depuis les octets 12/34/56/78 répartis de part et d’autre de la limite RAM. Le miss avec RAM absente retourne TlbMiss. Dix essais de machine complète passent, dont les quatre exceptions d’écriture et les accès P3. Journaux mmu-4.3-tests.log et mmu-4.3-machine.log sous artifacts/emulation-cadence. La provenance Windows CE après restauration reste à réaliser.

Le relevé historique décrit dans le plan porte sur 3 265 768 publications UTLB avec chaîne de longueur 1, depuis une sauvegarde PAL de course en interpréteur Debug/Vulkan WPF. La trace synchrone exclut toute interprétation de ses FPS. Le contrôle actuel repart du démarrage, en Debug dynarec/Direct3D 11 WPF, et atteint le 900e appel avec une capture du démarrage Windows CE. Les deux périmètres seront indiqués explicitement dans le relevé.
La provenance MMU utilise V62, car V60/V61 sont déjà occupés par les formats publiés. Ajouter le masque des 64 cases et lire les versions antérieures avec une provenance matérielle par défaut.

- [x] Ajouter à Dreamcast.Memory.Tests.cs les contrôles PR/D, la non-publication native des pages RO ou non dirty, le multi-hit et la reprise après invalidation. Ces contrôles passent en Debug.
- [x] Ajouter FastMmuWriteFaultPreservesGuestExceptionState dans Dreamcast.Boot.Tests.Current.Core.cs. Quatre essais vérifient TEA, PTEH, EXPEVT, SPC et l’absence d’écriture, dans les deux moteurs.
- [x] Étendre FastMmuTranslatesInstructionsAndData aux adresses P3 et fournir un mapping RW dirty. Les deux moteurs passent les accès traduits.
- [x] Modifier Sh4.WindowsCe.cs pour traiter la RAM absente et le bouclage des quatre octets. Les contrôles mémoire passent.
- [x] Modifier Sh4.MmuCore.cs et DreamcastStateSerializer.Contracts.cs pour écrire la provenance UTLB dans V62. Les tests de consommation exacte des formats précédent et courant et de priorité matérielle après restauration passent en Debug.
- [ ] Vérifier le résolveur Windows CE sur une scène réelle avec ces dernières modifications, ainsi que sa pénalité de 164 cycles dans un cas de repli synthétique.
Reprise Sega Rally 2 depuis mmu-chains.state : 60 appels, 60 VBlank, 240 000 320 cycles SH-4, 52 736 trames audio, chaîne maximale 1. Aucune nouvelle publication vidéo sur cette fenêtre. Ce passage confirme la progression des compteurs et la lecture du format antérieur, mais laisse la validation visuelle Windows CE ouverte. Journal session/sega/dreamcast/sega-rally-2/logs/mmu-4.3-resume.log.
Trois contrôles de sauvegarde sur machine complète passent en Debug avec V62 : SaveStateRestoresSh4RegistersProgramCounterAndMainRam dans les deux moteurs et Channel2SchedulerRestoresThePendingStopAndReadsLegacyState. Journal artifacts/emulation-cadence/mmu-4.3-state.log. Le banc relève maintenant PC/SPC/EXPEVT avec RML_BENCH_MMU_CHAINS pour diagnostiquer la reprise Windows CE sans publication vidéo.
Diagnostic reprise Windows CE : au premier appel, PC=8C012512, SPC=01E024EE, EXPEVT=60, TEA=01E1C0E8, PTEH=01E1C000, TTB=8C1458A0 et MMUCR=1. Le miss concerne une écriture dans la plage virtuelle 01E1C000. Journal mmu-4.3-first.log. La scène reste à réparer ou à établir comme déjà bloquée dans la référence, avant validation visuelle.
Lecture des tables pour TEA=01E1C0E8 : groupe 8C149B40, descripteur 8CEEE510, mot PTEL 0CEE317D. Le calcul du groupe, du descripteur et du mot correspond à wince_resolve_address dans Flycast core/hw/sh4/modules/wince.h, révision 12a7f18b. La condition de propriétaire précède encore la publication et reste à examiner. Journal mmu-4.3-table.log.
Condition propriétaire Windows CE : r_bank[4]=8CEEE5F4, lecture à +14=00000000 et propriétaire du descripteur=00000001. Les deux valeurs sont différentes, donc la condition du résolveur autorise la lecture PTEL. Elle ne suffit pas à expliquer le défaut de progression visuelle. Journal mmu-4.3-owner.log.
Contrôle direct LookupFull pour TEA=01E1C0E8 : résultat None et physique 0CEE30E8. EXPEVT seul ne prouve donc pas un miss encore actif. Le diagnostic précédent de boucle de miss était prématuré. La reprise sans nouvelle image reste à comparer à sa référence. Journal mmu-4.3-resolver.log.
Comparaison de la sauvegarde avec le binaire Debug antérieur au 4.3 (Chips SHA-256 78D464DDFCF261F15AF70387DBECD4325688477108CBC92F2A36419EE17592C2) : mêmes 20 VBlank, 80 000 256 cycles, 17 408 trames audio, aucune publication vidéo, et même PCM B5822048397CFB7E72443FBE3F37FB07BBD0B397C11177CFD71CF768D44E924A que le passage courant interprété. Le défaut visuel de cette sauvegarde est donc antérieur au 4.3. Ce contrôle compare les sorties fonctionnelles, sans attribution de performances entre Debug et DebugOptimized. Journaux mmu-before-4.3.log et mmu-4.3-interpreter.log.
- [ ] Utiliser le mode flycast-pcm du banc unique pour créer une sauvegarde Sega Rally 2 indépendante de la reprise sans image, puis comparer sa progression dans SegaEmu. Garder la capture et la sauvegarde dans la session Sega Rally 2.
Référence Flycast 12a7f18b : après 1 800 appels puis 260 capturés, la capture native montre elle aussi le logo Windows CE, avec signal annoncé 50 Hz et 2 751 932 octets PCM. La sauvegarde flycast-1800.state est conservée. Une seconde fenêtre continue depuis cet état est lancée pour établir la progression visuelle native avant comparaison au port.
Dernier lot Debug : 27 tests FastTlb réussis et 12 essais de machine complète réussis après contrôle natif de SR.MD, dont P3, fautes en écriture et sauvegarde des registres/RAM. Les six premières sous-tâches originales du 4.3 sont cochées sur ces preuves. Le point principal reste ouvert, notamment pour la validation Windows CE réelle et les essais x86.
Validation x86 Debug : les 27 tests FastTlb passent avec Microsoft.NETCore.App 10.0.12 x86 installé. Journal artifacts/emulation-cadence/mmu-4.3-x86.log. Les essais de machine complète x86 sont lancés séparément et restent en attente de résultat.
Le premier lot de machine complète x86 échoue avant les scénarios : le module Sega est présent mais son projet impose PlatformTarget=x64. Relance avec le paramètre de build PlatformTarget=x86 pour valider le backend x86 sans modifier la cible de distribution du module.
- [ ] Corriger la cause du plantage x86 révélé par les essais du point 4.3. Capturer un dump sous artifacts/emulation-cadence/x86-crash, vérifier le code natif et la convention des appels, corriger dans Chips puis rejouer les essais. Le module de test doit être compilé explicitement en x86 car son projet de distribution impose x64.
Cause établie du premier échec x86 : Sh4WindowsFaultHandler.InstallForEmbeddedMachine refuse explicitement toute architecture autre que x64, avant création du filtre natif. ReadContext et WriteContext possèdent déjà une branche X86. Le correctif devra fournir un filtre natif x86 respectant stdcall et une allocation exécutable adaptée, puis vérifier sa libération après erreur. La pile figure dans mmu-4.3-x86-crash.log.
Isolation x86 : le filtre DisplayName~False sélectionnant les cas interpréteur de FastMmuTranslatesInstructionsAndData provoque également le plantage du processus. Le défaut ne peut donc pas être attribué uniquement à la génération des blocs dynarec. Journal artifacts/emulation-cadence/mmu-x86-interpreter.log. Les dumps createdump disponibles ne contiennent pas de flux MINIDUMP_EXCEPTION_STREAM ; leur liste de threads est lisible.
- [ ] Ajouter temporairement dans WithSyntheticBoot des jalons conditionnés par RML_X86_BOOT_TRACE vers artifacts/emulation-cadence/mmu-x86-boot-trace.log, pour distinguer initialisation, exécution et libération. Retirer ces jalons après localisation du plantage, puis supprimer ce journal temporaire et les dumps de diagnostic créés pour cet essai.
- [ ] Modifier Sh4.VirtualMemory.Windows.cs : à la destruction, libérer les vues et réservations recensées par WindowsMappedRegions/WindowsUnmappedRegions avant le bloc de contrôle et le handle du mapping, puis remettre les pointeurs à zéro. Le contrôle temporaire montre qu'un scénario interprété passe seul, mais que l'initialisation de la seconde machine plante dans le même processus. Rejouer les deux scénarios ensemble pour vérifier cette cause, sans modifier la MMU invitée.
Retrait immédiat de la sonde temporaire TraceBoot dans Dreamcast.Boot.Tests.Current.Core.cs. Contrôle du diff : aucune variante FMUL dans le lot courant ; Sh4.FastMmu.cs possède un seul cache récent _recent[1]. _recentWindowsCe est un booléen de provenance, pas un deuxième cache. Les exemples historiques cités dans la conversation ne prouvaient pas leur présence actuelle ; ne pas supprimer les corrections prescrites sur cette base.
Après libération des vues et réservations Windows à la destruction, les deux cas MMU interprétés passent ensemble en x86 (avant : le deuxième démarrage plantait ; chaque cas isolé passait). Le lot mixte avec dynarec reste en échec de processus. Journal mmu-4.3-x86-machine.log. Aucun point original supplémentaire coché.
## Retrait des extrapolations demandé le 2 décembre

- [ ] Contrôler les modifications de production de chaque commit depuis e811c96e8 contre les points originaux du plan et les défauts reproduits consignés ci-dessus ; inscrire dans ce suivi les fichiers à retirer et leur justification, puis retirer uniquement les ajouts sans prescription ni correction de bug établie.
- [ ] Contrôler également les différences e5f7604d4 → 67d8e08da déjà présentes avant l'exécution du plan, afin de ne pas limiter le retrait au dernier point ; conserver les optimisations explicitement demandées et les corrections matérielles.
- [ ] Supprimer les journaux temporaires TraceBoot et dumps x86 créés pour ce diagnostic après vérification de leur emplacement sous artifacts/emulation-cadence ; conserver les états de référence et les captures de jeux.
Nettoyage effectué : les deux répertoires x86-crash et x86-crash2 ont été contrôlés sous artifacts/emulation-cadence puis supprimés (260 729 983 octets de dumps et séquences temporaires). Le journal temporaire mmu-x86-boot-trace.log est supprimé. Les journaux des résultats des tests, les sauvegardes et les captures de jeux sont conservés.
### Classement des différences déjà contrôlées

| Révision / fichiers | Motif de conservation |
| --- | --- |
| aa7835b67, 83a4fd77e, 3765083a3 | Identité et compteurs du banc, références des points 1.1–1.3 ; pas de changement du cœur de production. |
| 5b2d3afc1, a286e5268 | Points 2.1–2.2 : suppression des fermetures non utilisées, dispatch conservé. |
| b54cf122d | Point 2.3 : classe mémoire et comptage des cycles, sans nouveau dispatch expérimental. |
| 24de4a6a8 | Point 2.4 : banque SR visible pendant le slot de RTE. |
| 6f3fa891e | Point 2.5 : exceptions invitées et frontière native/managée, avec plantage x86 consigné. |
| f9b7025f5 | Point 2.6 : saturation MAC et faute de deuxième lecture ; plantage CLR reproduit et corrigé. |
| 066872a1b | Point 2.7 : FPSCR ; la présence de FMUL est une réalisation du traitement des exceptions demandé, et non une preuve que l'ancienne variante expérimentale subsiste. Les émissions natives restent présentes. |
| f7a183298 | Point 2.8 : vecteurs manquants et défauts reproduits XTRCT aliasé, DIV1/SR et invalidation des instructions. |
| 0880df2aa, 0fe03ae09 | Points 3.1–3.2 : mutualisation STM/LDM et shifter ARM7, prévue au plan. |
| d7e1e694f, AicaSoundGenerator* / GdRomInterface* | Corrections fonctionnelles : secteur CD-DA survivant entre machines, pause avançant dans le secteur et fin de lecture prématurée ; sorties erronées reproduites consignées dans ce suivi. |
| d7e1e694f, DreamcastFlash / DreamcastFirmwareStorage / DreamcastReios | Effacement de secteur et protection usine incorrects, reproduits par les tests flash. |
| d7e1e694f, Sh4.SsaOptimizer / DreamcastNvMemory / HollyArea0 | Conservation des effets FPSCR lors du pliage des constantes et accès aux littéraux ROM du cœur courant ; à conserver avec 2.7 et sa couverture fonctionnelle. |
| 79238f576, c8c483a24 | Points 4.1–4.2 : validité, invalidation, réutilisation des emplacements, ASID et pages partagées. |
| Worktree 4.3 | Pages 1 Kio, droits PR/D, multi-hit, régions hautes, distinction WinCE et provenance sauvegardée : exigences explicites du point 4.3. |
| Worktree, Sh4.VirtualMemory.Windows.cs | Fuite des vues/réservations à la destruction ; un scénario x86 passe isolément mais la deuxième initialisation plantait. Deux cas interprétés passent ensemble après correction. |
| Worktree, Sh4.FaultHandler.Windows.cs / X64CodeBuffer.cs | Suppression du refus explicite x86 et filtre stdcall. Validation dynarec x86 encore en échec : ne pas considérer ce correctif comme validé. |

Le contrôle des différences e5f7604d4 → 67d8e08da a également couvert les protections des miroirs RAM, le découpage des copies DMA, les délégués réutilisés du TA et la restauration FPU dans finally. Ce sont respectivement des corrections mémoire et des optimisations/règles de durée de vie déjà demandées. Aucun retrait global de ces corrections n'est justifié par les seuls anciens chiffres FPS.
Retrait à la demande explicite de l'utilisateur : Sh4.FaultHandler.Windows.cs et X64CodeBuffer.cs restaurés exactement à HEAD. L'extension x86 ajoutée pendant le diagnostic n'est pas conservée : un cas dynarec isolé passait, mais le lot complet plantait encore et cet ajout n'était pas validé. La correction séparée de destruction des mappings Windows reste présente, avec deux cas interprétés réussis dans le même processus. Le backend x86 embarqué retrouve donc son refus explicite initial ; aucune case de validation x86 du plan n'est cochée.
Périmètre du retrait : les 16 commits aa7835b67 → c8c483a24 sont inclus, et pas seulement le worktree du 4.3. Le diff du plan depuis e811c96e8, après normalisation des seules cases [ ]/[x], ne contient aucune réécriture de tâche : il reste uniquement la suppression de la section finale de présentation vidéo déjà demandée. Les familles de code conservées correspondent aux points 2.1–4.3 et aux bugs reproduits référencés dans le classement ci-dessus. Aucun autre ajout expérimental à supprimer n'a été identifié dans les différences contrôlées. Ce constat de périmètre n'est pas une garantie de correction fonctionnelle de tous les chemins.
Contrôle x86 complémentaire, uniquement sur l'ancien binaire de diagnostic conservé dans le répertoire de tests : le cas dynarec P3 isolé passe, comme le cas P0 isolé. Ce binaire contient encore le filtre expérimental retiré des sources ; ces résultats établissent le fonctionnement de la traduction testée dans ce diagnostic, pas la validation d'un SegaEmu x86 distribué. Les sources de production ne sont pas modifiées par cet essai. La case originale x86 reste ouverte.
Après retrait de l'extension x86 : reconstruction Debug x64 du module réussie ; 8 essais de machine complète passent (FastMmuTranslatesInstructionsAndData et FastMmuWriteFaultPreservesGuestExceptionState), journal mmu-4.3-current-x64.log. La première sous-tâche ouverte demande encore l'exécution x86. Le module actuel est distribué en x64 et InstallForEmbeddedMachine refuse explicitement x86. La suppression de cette restriction nécessite le support natif x86 retiré à la demande de l'utilisateur ; ne pas le réintroduire implicitement ni remplacer la validation par un succès x64.

## Reprise ordonnée du plan après l'audit c8c483a

4.3, régions hautes : code déjà présent vérifié dans Mmu.Contracts, FastMmu et les émetteurs x64/x86. Le fetch P4 est rejeté ; les données à partir de P3 contournent l'identité de la table native et sont résolues. Huit cas machine x64 passent dans plan-4.3-high-regions-tests.log, dont P0/P3 en interpréteur et dynarec, lecture/écriture/fetch puis invalidation. La suite des 94 tests de composant confirme notamment les refus de privilège et les droits. Les deux sous-tâches régions hautes/P3 sont cochées après ce contrôle.

Exécution x86 non effectuée : exception explicitement accordée par l'utilisateur pour ce test non essentiel ; aucune extension SegaEmu 32 bits ajoutée et aucun succès x86 prétendu. La distribution et les tests machine concernés sont x64. Cette réserve accompagne la case d'origine sans en modifier le texte.

4.3, Store Queue : TranslateStoreQueue conserve le contrôle commun d'alignement/SQMD et utilise désormais CheckDataProtection, partagé avec les accès de données rapides/précis. Treize cas passent (plan-4.3-sq-tests.log), couvrant alignement, SQMD, privilèges, PR et dirty. Aucun repli interpréteur ajouté.

4.3, contrôle Windows CE en cours : le banc actuel a rejoué mmu-chains.state de Sega Rally 2 à 50 Hz, D3D11/WPF synchrone, ARM7 dynarec et DSP désactivé. Les journaux sont session/sega/dreamcast/sega-rally-2/logs/plan-4.3-wince-interpreter.log (Debug, 48 appels) et plan-4.3-wince-optimized.log (DebugOptimized, 360 appels). Le contrôle post-exécution lit les tables réelles : TTB=8C1458A0, groupe=8C149B40, descripteur=8CEEE510, PTE=0CEE317D ; LookupFull résout 01E1C0E8 vers 0CEE30E8 sans erreur. Cela démontre la lecture/résolution d'une table du jeu, pas encore la progression d'une scène rendue.

Aucune nouvelle image n'a été publiée dans ces deux passages. Les nombres FPS=0 ne sont donc pas des résultats de performance à comparer au tableau historique. La validation visuelle Windows CE n'est pas cochée. La capture antérieure de cette référence montre le logo Sega/Windows CE, pas une course : elle ne prouve pas une scène jouable. Cette réserve doit être résolue avant de terminer 4.3.

La première invocation donnait à la préparation des firmwares un fichier source situé exactement dans son dossier destination ; cette invocation a été corrigée en prenant session/system/dc comme source. Aucun code de production de préparation des firmwares n'a été modifié. Les processus des essais sont terminés ; aucun modèle local n'a été chargé.

- [x] 4.3 — Lever l'absence d'image de la sauvegarde Windows CE avant validation.
  - [x] Modifier temporairement artifacts/emulation-cadence/Program.cs pour relever, après un essai court, l'activation MMU, SR, les registres et les instructions traduites autour du PC/SPC ; enregistrer le diagnostic dans le journal Sega Rally 2, puis restaurer le fichier et reconstruire sa DLL dans finally. Aucun changement de production sans cause identifiée dans ces données ou dans le diff avec Flycast.
  - [x] Modifier Sh4.MmuCore.cs pour partager avec LookupFast l'incrément URC/URB déjà présent dans LookupFull précis ; ajouter dans Dreamcast.Memory.Tests.cs les cas hit/miss, rebouclage 63 et limite URB, puis revalider la scène Windows CE avec le banc restauré.

Diagnostic : MMU active, SSR=40008000, SR=70008000. SPC=01E024EE pointe sur MOV.L R8,@R1 (2182), R1=01E1C0E8 ; le gestionnaire reprend à 8C012512 et MMUCR reste 00000001. Le retour précoce FastMmu dans LookupFull saute l'incrément du compteur URC, alors que le chemin précis l'exécute. Le compteur pilote LDTLB et la référence stricte Flycast l'incrémente également. Manuel Renesas SH7750, §3 MMUCR/URC : compteur incrémenté à chaque accès UTLB, rebouclage à URB (si non nul) ou sur 6 bits ; LDTLB ne l'incrémente pas. Source primaire : https://www.renesas.com/en/document/mah/sh7750-sh7750s-sh7750r-group-users-manual-hardware . L'impact sur la boucle du jeu doit être validé après correction ; aucune cadence arbitraire ni suppression de contrôle de droits n'est envisagée.

Le premier diagnostic lisait une adresse physique via l'API invitée traduite et a donc levé une exception invitée dans le diagnostic. Il a été corrigé pour lire par Read8WithoutMmu ; le programme et sa DLL sont ensuite restaurés (plan-4.3-diagnostic-restore.log, compilation réussie). Ce défaut d'invocation n'a entraîné aucun patch de production.

4.3, résolution Windows CE et provenance : les deux passages de 360 appels en DebugOptimized, PAL 50 Hz, D3D11/WPF produisent maintenant de nouvelles images après le correctif URC. La capture finale concorde entre interpréteur et dynarec (SHA256 5A8019DF0790ABA65D1D31882E84563F3843A326F7573F92841AE4BEBAD40433) et montre l'écran d'avertissement de carte mémoire Sega Rally 2 avec son modèle 3D de casque. Ce contrôle valide la progression Windows CE et le rendu ; il n'est pas présenté comme une course jouable ni comme un comparatif de gains à charge constante. Journaux plan-4.3-urc-interpreter-360.log et plan-4.3-urc-dynarec-360.log, captures correspondantes dans session/sega/dreamcast/sega-rally-2/screenshots.

ReadWindowsCeRam32 : accès sans RAM, lecture contiguë et quatre octets rebouclés sont couverts par les tests conservés. Les tests de repli vérifient les 164 cycles, la priorité matérielle après remplacement et après restauration, et les anciens/nouveaux layouts de provenance. Les 106 tests DreamcastMemoryTests passent ensemble (plan-4.3-components-final.log). La provenance est ajoutée au nouveau format V62/857, et non rétroactivement à V60 : V60/V61 existaient déjà sans ces huit octets. Les réinterpréter corromprait le décalage des champs suivants. Le lecteur accepte les anciennes versions avec provenance matérielle par défaut ; le numéro de format a donc été augmenté pour préserver leur compatibilité. Le texte de la tâche originale est conservé.

URC : le déplacement de son incrément avant le choix rapide/précis rétablit le compteur matériel sans ajouter de cache historique ni supprimer les droits. Les douze cas hit/miss couvrent le rebouclage 63, URB, le cas URC supérieur à URB et l'absence d'incrément par la synchronisation LDTLB. Les deux moteurs sortent de la boucle observée ; les différences de compteurs/PCM entre moteurs ne constituent pas une preuve d'équivalence temporelle et ne sont pas utilisées comme telle.

- [x] 4.3 — Vérifier le remplacement de la deuxième sous-page de 1 Kio pendant une exécution réelle.
  - [x] Ajouter temporairement dans Dreamcast.Boot.Tests.Current.Core.cs deux cas interpréteur/dynarec : quatre mappings 1 Kio, exécution sur le deuxième, remplacement de ce mapping et nouvelle exécution sans modifier les trois voisins ; exécuter les cas et consigner le journal.
  - [x] Supprimer cette méthode temporaire utilisant les fichiers BIOS synthétiques du helper, puis reconstruire la DLL de tests. Les tests de composant autonomes préexistants sur les quatre sous-pages restent conservés.
  - [x] Compléter le test autonome FastTlbKeepsFourOneKibMappingsDistinct dans Dreamcast.Memory.Tests.cs avec quatre combinaisons PR/D distinctes, sans dépendance de fichier ; vérifier fetch/lecture/écriture et non-publication native 4 Kio.

Les dix cas machine passent dans plan-4.3-final-machine-tests.log : P0/P3, TEA/PTEH/EXPEVT sur protection/dirty et remplacement du deuxième sous-bloc 1 Kio dans les deux moteurs. La nouvelle exécution lit la seconde page physique remplacée, sans modifier les trois pages voisines ni l'ancienne page physique. La méthode temporaire a été retirée après cet essai ; la reconstruction de sa DLL reste à terminer.

4.3, dernier contrôle : le test autonome des quatre mappings 1 Kio couvre désormais RO/clean, RW/dirty, RW/clean et RO/dirty, avec fetch/lecture/écriture et non-publication en case native 4 Kio (plan-4.3-one-kib-attributes-tests.log). Le test temporaire d'exécution de la seconde sous-page a été supprimé et la DLL de tests reconstruite sans erreur (plan-4.3-test-cleanup-build.log). Les droits, multi-hit, ASID, TEA/PTEH/EXPEVT et les mappings P3 ont leurs preuves précédentes. Aucun support x86 supplémentaire n'a été ajouté.

La référence wince-warning-pal.state (27 522 463 octets) est conservée à côté de mmu-chains.state, sans écrasement de celle-ci ; journal plan-4.3-wince-save.log. Ce nouvel état est un écran actif de Windows CE/Sega Rally 2, pas une course. Il permet de poursuivre sans rejouer le démarrage bloqué anciennement.

## Point 4.4 — Frontières des accès directs

- [x] Modifier Sh4AddressSpace.cs et Dreamcast.Memory.Tests.cs : accès rapide limité au minimum de la vue de 16 Mio et du masque du mapping ; chemin par portions contiguës uniquement lorsqu'un accès commencé en mémoire ordinaire franchit cette limite. Préparation de chaque plage écrite ; branche MMIO d'origine inchangée.
- [x] Compléter le test de miroirs existant : lectures/écritures 16, 32 et 64 bits, extension de signe des lectures, largeurs MMIO 8/16/32 et ordre des deux transactions 32 bits pour 64 bits, puis passage mémoire ordinaire vers handler. Les deux cas passent (plan-4.4-boundaries-tests.log).
- [x] Mesurer les deux variantes sur les scènes de référence : créer uniquement les sources MSBuild et binaires temporaires de comparaison dans references, ajouter chaque résultat au relevé existant, puis supprimer ces fichiers temporaires et rétablir les DLL du code courant dans finally.

La frontière de chaque mapping est une puissance de deux : mask & 0x00ffffff permet de calculer sa distance à la fin de vue sans consulter MemoryInformation une deuxième fois sur le chemin courant. Aucun dispatch 8/32 spécialisé supplémentaire n'est ajouté sans profil prouvant un appelant chaud.

- [x] 4.4 — Préparer une référence Skies exploitable avant les mesures.
  - [x] Créer session/sega/dreamcast/skies-of-arcadia/inputs/recover-reference.json dans le banc : pressions Start/A depuis la sauvegarde PAL conservée ; sauvegarder la progression dans states/recovered-reference-candidate.state et sa capture dans screenshots, sans écraser les états antérieurs.
  - [x] Après contrôle de l'image, utiliser uniquement une scène rendue pour la comparaison ; un écran noir ne constitue pas une référence de performances valide.

Les anciennes captures video-reference-candidate sont grises et le contrôle actuel de pal-title-candidate donne un écran noir. Ces états ne sont pas assimilés au combat historique supprimé ; aucun chiffre issu de cette préparation n'est ajouté au tableau de gains.
  - [x] Modifier le relevé SH4_STATE existant de artifacts/emulation-cadence/Program.cs pour inclure VBR et INTEVT : la référence récupérée reste noire à PC=8C00FA00, SPC=8C2E23D8 et EXPEVT=20 ; identifier le vecteur réellement exécuté avant de modifier le cœur ou d'utiliser cet état comme référence.
  - [x] Créer une nouvelle référence froide PAL de Skies dans states/cold-current-pal.state avec le BIOS réel et les entrées conservées, pour distinguer l'état ancien bloqué dans le vecteur d'interruption (VBR=8C00F400, INTEVT=320) d'une anomalie du code courant ; conserver le résultat et sa capture sans contourner l'interruption.

4.4, références : Sonic/Chaos 0 est confirmé visuellement en PAL 50 Hz. Pour Skies, le démarrage froid progresse bien jusqu'aux logos Sega/Overworks, puis les références continuées donnent encore une image noire sous D3D11 et Vulkan. Le PC à l'entrée d'un vecteur d'interruption en fin de RunFrame ne prouve pas à lui seul un blocage CPU ; aucun masquage d'IRQ ou autre contournement n'a été appliqué. La comparaison Sonic peut être effectuée indépendamment ; la validation complète 4.4 reste ouverte pour Skies.

- [x] 4.4 — Mesurer Sonic avant/après dans les deux builds, sans changer les autres composants.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-4.4-cadence.ps1 et references/plan-4.4-comparison : compiler uniquement Sh4AddressSpace.cs du commit b895c91f6 comme variante A, garder le code courant comme B ; exécuter A/B/B/A en Debug puis DebugOptimized, sur Chaos 0, 120 appels de chauffe et 96 mesurés. Inscrire chaque relevé dans dreamcast-fps-apres-corrections-memoire.md, vérifier images/PCM/cycles et conserver logs/captures.
  - [x] Supprimer le script et les sources de comparaison temporaires après les essais, restaurer le cache initial et reconstruire les DLL courantes dans finally ; ne pas conclure à un gain si la différence reste dans la dispersion.

4.4, Sonic : huit passages A/B/B/A terminés et inscrits progressivement dans dreamcast-fps-apres-corrections-memoire.md. Moyennes pondérées : Debug 10,12 → 9,95 FPS (-1,66 %), DebugOptimized 80,31 → 80,84 (+0,65 %). Images, PCM et cycles concordent dans les huit passages ; chaque build contient deux empreintes Chips distinctes et aucune autre différence d'identité. Le signe varie selon les paires et l'écart reste dans la dispersion : aucun gain ou recul confirmé n'est annoncé. Les deux DLL courantes ont été reconstruites ; script et sources de comparaison temporaires supprimés, cache restauré.

- [x] 4.4 — Contrôle limité de la référence Skies noire.
  - [x] Compiler temporairement Sh4AddressSpace.cs de b895c91f6 en DebugOptimized, rejouer la référence Skies noire et comparer l'image/PCM au code courant ; restaurer les DLL courantes et supprimer sources/targets temporaires dans finally. Ce contrôle doit déterminer si les bornes du 4.4 causent l'anomalie, avant toute modification d'un autre composant.

Contrôle Skies avec la seule ancienne version de Sh4AddressSpace.cs : même image noire EEBCD5F3… et même PCM/cycles sur la sauvegarde cold-current-pal-later.state (plan-4.4-baseline-state.log). Le correctif de frontière n'est donc pas la cause de cette image. Les DLL courantes sont restaurées et le répertoire temporaire a été supprimé.

- [x] 4.4 — Contrôle des moteurs sur la référence Skies, sans modification de production.
  - [x] Rejouer cold-current-pal-later.state avec SH-4 interpréteur et ARM7 dynarec, puis inspecter la capture ; si nécessaire contrôler ARM7 interpréteur. Consigner le résultat afin de localiser l'écart avant tout correctif du cœur.

- [x] 4.4 — Terminer la progression Skies vers une scène jouable.
  - [x] Créer states/interactive-reference-stage4.state avec 6 000 appels depuis stage3, en conservant les pressions A dans inputs/recover-dialogues-long.json ; conserver le journal et la capture et vérifier la scène avant les mesures.

4.4, progression Skies : les contrôles interpréteur et dynarec de cold-current-pal-later.state montrent le globe après 120 appels supplémentaires. Les images noires précédentes correspondent donc à une transition observée, sans preuve de blocage. Aucun correctif CPU, ARM7, IRQ ou GPU ajouté pour cette préparation. Les états stage1 à stage3 conservent la progression de la cinématique (navire et lune) ; ils ne sont pas déclarés scènes jouables. Le diagnostic VBR/INTEVT est terminé et conservé dans le banc.

- [x] 4.4 — Mesurer le premier combat Skies récupéré.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-4.4-skies.ps1 et references/plan-4.4-skies : comparer uniquement Sh4AddressSpace.cs de b895c91f6 au code courant en A/B/B/A, Debug puis DebugOptimized, 120 appels de chauffe et 96 mesurés ; publier chaque résultat dans le relevé existant.
  - [x] Supprimer le script et les sources temporaires, restaurer le cache et les DLL courantes dans finally ; comparer les empreintes des images, du PCM et les cycles avant de valider 4.4.

4.4, référence jouable : interactive-reference-stage4.state est sauvegardé après progression continue et pressions A conservées. La capture montre le premier combat sur le pont du navire, avec Aika et la commande Attack. Le comparatif utilise cet état sans entrées supplémentaires ; les images de cinématique antérieures ne sont pas substituées à une scène jouable.

4.4, banc Skies : la première invocation MSBuild incluait deux fois Sh4AddressSpace.cs ; le remplacement de Compile est corrigé par son nom de fichier. La tentative suivante utilisait deux DLL identiques à cause du cache incrémental : le contrôle les a rejetées avant toute mesure. Les essais retenus reconstruisent explicitement les deux variantes. Sur A1/B1 Debug, seules les empreintes binaire/MVID de Chips diffèrent ; même état, même cache, même PCM, même image, mêmes 383 999 616 cycles pour 96 VBlank. Aucune modification du cœur supplémentaire pour résoudre ces erreurs de banc.

4.4 terminé : les deux cas de frontières passent ; les huit passages Sonic et les huit passages Skies ont des images/PCM/cycles identiques pour chaque scène. Skies : Debug 9,24 → 9,28 FPS, DebugOptimized 64,87 → 66,57 FPS, écarts non démontrés au-delà de la dispersion. La source et les DLL courantes sont reconstruites dans les deux builds après suppression des sources/targets/scripts temporaires (plan-4.4-Debug-cleanup-rebuild.log et plan-4.4-DebugOptimized-cleanup-rebuild.log). Aucun fallback interpréteur ajouté, aucune spécialisation 8/32 sans profil, aucune modification d'un autre composant pendant ce point.

## Point 4.5 — Frontières DMA et Store Queue

- [x] Réaliser les bornes des copies DMA, sans modifier la temporisation des contrôleurs.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Memory.cs : borner chaque portion par les deux mappings, compléter les lectures source handler par 16/8 bits, et rejeter dans GetMemoryPointer les tailles qui dépassent la RAM sans addition susceptible de déborder.
  - [x] Compléter tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs : longueur nulle, deux frontières simultanées différentes, RAM vers handler et handler vers RAM avec fins 32/16/8, pointeur hors limite ; conserver les sentinelles.
  - [x] Modifier ce suivi avec les résultats des tests ciblés et les contraintes de largeur des appelants Holly existants, sans inventer de modes DMA supplémentaires.
- [x] Valider les deux banques Store Queue et leurs écritures préparées.
  - [x] Modifier Sh4.StoreQueueWriteback.cs pour sélectionner le QACR de la banque réellement écrite lorsque QACR0 et QACR1 diffèrent ; conserver les chemins rapides lorsque les deux zones sont identiques.
  - [x] Compléter les tests de mémoire autonomes pour deux QACR différents et exécuter les tests machine existants QACR/MMU/invalidation ; consigner les résultats et le contrôle du recouvrement du DMA manuel déjà exécuté par transactions dans ce suivi.

4.5, copies : les deux cas Debug passent (plan-4.5-boundaries-tests.log). Ils couvrent les deux frontières décalées, les sentinelles, les tailles nulles et le débordement arithmétique, puis RAM vers handler et handler vers RAM avec transactions 32/16/8. Les masques de HollySystemBus.Initialize limitent C2DLEN, PDLEN, ADLEN et les longueurs G2 aux multiples de 32 ; les transferts matériels existants gardent ces masques. La terminaison 16/8 du helper ne crée pas un nouveau mode de contrôleur. Le DMA manuel SH-4 utilise déjà une boucle lecture puis écriture par unité avec incrément/décrément/fixe ; il ne passe pas par NativeMemory.Copy et cet ordre sera conservé pour le test de recouvrement.
  - [x] Créer temporairement tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.Plan45Temporary.cs : vérifier le recouvrement du DMA manuel dans les deux sens et une écriture DMA par P1/P2 dans une page verrouillée dont les références de blocs ont été retirées ; exécuter avec les tests QACR/MMU et d'interruptions préexistants, puis supprimer ce fichier et reconstruire la DLL de tests dans finally.

4.5 terminé : les 106 tests DreamcastMemoryTests passent ensemble (plan-4.5-components-final.log). Les 13 contrôles machine passent (plan-4.5-machine-tests.log) : deux banques QACR et MMU en interpréteur/dynarec, invalidation SQ, directions et fin G2/Holly, limite CH2, recouvrement du DMA manuel dans les deux sens, et copie via P1/P2 sur une page verrouillée vidée de références. Dans le recouvrement, la propagation du premier/dernier mot confirme l'ordre transactionnel de la boucle manuelle ; aucune copie en bloc n'a été substituée à ce canal.

QACR : le chemin sans MMU sélectionnait toujours la traduction de la banque zéro et choisissait son handler rapide en ignorant QACR1. Les deux traductions sont désormais mises à jour ; les zones différentes prennent le handler générique existant, les zones identiques conservent leurs chemins natifs spécialisés. Le test natif envoie la banque 1 à un handler de zone 5 puis la banque 0 en RAM, sans mélange des données. Le premier essai de ce test n'avait pas installé le mapping RAM de lecture ; son initialisation est corrigée, sans modifier la valeur attendue.

Les buffers GD-ROM restent sous fixed jusqu'au retour de WriteBlockWithoutMmu, et WriteStoreQueueWithoutMmu maintient son span fixé pendant la copie. Le fichier Plan45Temporary.cs utilisant le BIOS synthétique du helper est supprimé et sa DLL reconstruite (plan-4.5-test-cleanup-build.log, zéro erreur). Aucun changement de cycles, d'interruption ou de largeur de registre Holly ; aucune expérimentation de performance ajoutée.

## Point 4.6 — Reset des protections RAM

- [x] Réaliser le reset par suites de pages verrouillées.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.BlockManager.cs : parcourir les suites de bits vrais, appeler SetRamProtection pour chaque suite et effacer ses bits seulement après le retour réussi ; conserver RamWriteAccess et la voie POSIX.
  - [x] Créer temporairement DreamcastBootTests.Plan46Temporary.cs : VirtualQuery sur les quatre miroirs Windows, cas aucun/un/contigus/disjoints/toute RAM, déprotection après écriture et second reset ; injecter un échec VirtualProtect à adresse nulle avec notification levant une exception avant DebugBreak, restaurer les champs dans finally, puis vérifier un reset réussi.
  - [x] Supprimer le fichier de test temporaire et reconstruire sa DLL après les contrôles ; inscrire les résultats dans ce suivi avant de cocher le point original.

4.6 terminé : dix contrôles machine passent (plan-4.6-machine-tests.log), dont six scénarios VirtualQuery Windows x64 sur les quatre miroirs RAM : aucun bit, une page, deux pages contiguës, deux disjointes, toute la RAM et échec suivi de reprise. Les protections observées sont RO avant reset, RW après reset ou écriture préparée, et RW sur la page témoin ; le second reset vide reste correct. La RAM entièrement verrouillée est traitée comme une seule suite, donc un appel par miroir.

Échec de protection : le test fait pointer temporairement le calcul de la première plage vers zéro, puis la notification fatale lève une exception contrôlée avant DebugBreak. Les champs et la notification sont restaurés dans finally. Le bit reste vrai après cet échec, la vraie page reste RO, puis le reset réussi déprotège les quatre miroirs et efface le bit. Aucun nouveau hook ni changement du traitement des erreurs de production. RamWriteAccess et la voie POSIX restent inchangés.

Le test temporaire a été supprimé après utilisation du BIOS synthétique préexistant ; la DLL de tests est reconstruite sans erreur (plan-4.6-test-cleanup-build.log). Ce point réduit le travail du reset et ne revendique pas de gain de FPS en jeu.

## Point 4.7 — Distinction caches, RAM et MMIO

- [x] Compléter et valider les tests de cache existants.
  - [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs : vérifier directement les octets RAM après le writeback du tableau P4 et après OCBWB/OCBP/OCBI, en conservant les attentes de données déjà présentes.
  - [x] Modifier temporairement les deux fichiers projet Chips et LocalEmulationTests pour définir SH4_STRICT_MODE, exécuter les tests existants IC/OC/P4/ORA/OIX et TAS, puis restaurer leurs octets et reconstruire la DLL normale dans finally ; consigner les résultats sans modifier le cache de production.

4.7, premier lot strict : cinq succès et deux échecs (plan-4.7-strict-cache-tests.log). Les quatre tests IC/OC/P4 passent. Le test ORA/OIX échoue car la plage RAM interne 7C000000–7FFFFFFF est traitée comme une ligne du cache externe avant son handler de RAM interne. Le manuel Renesas SH7750 §4.3.6 décrit un accès direct à la RAM interne avec ses alias ; §4.3.7 décrit OIX. Flycast sh4_cache.h conserve une sélection générique cachedArea et l'exception de traduction, ce qui ne suffit pas à garantir le routage RAM interne de notre handler. Référence : https://www.renesas.com/en/document/mah/sh7750-sh7750s-sh7750r-group-users-manual-hardware (pages 123–124 imprimées).

L'autre échec est TAS en interpréteur strict, test ajouté au filtre à titre de contrôle : octet externe encore nul après une écriture dans une ligne copy-back. Aucune modification TAS n'a été apportée pendant ce point ; ce résultat est conservé séparément et n'est pas présenté comme un test réussi. Aucun repli interpréteur, désactivation de cache ou changement d'attente de test pour le masquer.

- [x] 4.7 — Corriger le routage RAM interne révélé par le test ORA/OIX demandé.
  - [x] Modifier Sh4.Cache.cs/TranslateAddress pour router la plage 7C000000–7FFFFFFF vers son handler RAM interne existant, sans remplissage/writeback de cache externe ni traduction MMU ; revalider les tests IC/OC/P4 et ORA/OIX en strict, puis restaurer les projets et revalider TAS dans son mode normal préexistant.

4.7 terminé : cinq tests stricts IC/OC/P4/ORA/OIX passent (plan-4.7-strict-cache-final.log). Les deux lectures directes de RAM vérifient les données réellement publiées après writeback ; les attentes antérieures sont conservées. Les modes ORA/OIX retrouvent leurs alias en utilisant le handler interne existant, tandis que les accès aux autres zones passent toujours par le cache strict, ses tags et ses opérations de maintenance.

Après restauration exacte des deux fichiers projet, quatre contrôles normaux passent, dont les deux cas TAS interpréteur/dynarec (plan-4.7-normal-final.log). Aucun fichier projet n'est conservé modifié. La limitation TAS en interpréteur strict du premier lot reste consignée comme échec distinct ; elle n'est pas déclarée corrigée et n'a pas donné lieu à une réécriture hors des contrôles IC/OC/RAM interne prescrits ici.

## Point 5.1 — Réentrance du scheduler

- [x] Revalider les mécanismes déjà présents avant toute réapplication.
  - [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs/SchedulerPreservesSlotOrderAndJitterForSimultaneousEvents : après les contrôles d'ordre existants, annuler le dernier slot et le slot courant depuis son callback, enregistrer un remplacement et renvoyer un délai positif ; vérifier les seuls callbacks attendus en interpréteur et dynarec.
  - [x] Modifier Dreamcast.Memory.Tests.cs/SchedulerPreservesWrappedDeadlineAndPerSlotStateFormat : placer l'horloge juste avant le rebouclage 32 bits sans reboucler l'horloge 64 bits, conserver le format par slot, vérifier jitter de 10 cycles puis une seconde échéance et la monotonie.
  - [x] Modifier ce suivi avec les résultats des tests scheduler de composant, de machine et de restauration ; conserver la liste et TimeSlice=448 déjà présents, sans tas ni nouvel algorithme.

5.1 terminé : le code actuel contient déjà les indices stables pendant Tick, les générations d'inscription, la réutilisation différée des cases et la suppression du suffixe après le tick. HandleCallback copie son entrée et ne garde pas de référence Span pendant l'appel ; la génération empêche le réarmement de l'inscription annulée. Ces modifications de l'audit ne sont pas réappliquées.

Les trois tests de composant passent (plan-5.1-component-tests.log), dont croissance de liste, requête émise dans le callback, annulation/réinscription et restauration du format par slot. Le test de rebouclage place Now64 à 0xFFFFFFF0 : première échéance à 32 cycles, livraison à 42 (jitter 10), seconde à 64 livrée à 65 ; l'horloge 64 bits reste monotone, sans modifier le format de 12 octets par slot.

Cinq tests machine passent (plan-5.1-machine-tests.log) : ordre et jitter en interpréteur/dynarec, puis annulation du dernier slot et de soi-même, inscription d'un remplacement et retour positif sans résurrection ; restauration complète dans les deux moteurs et état CH2/compatibilité ancienne. TimeSlice=448 et l'ordre des slots restent inchangés. Aucun tas ni optimisation de coût inclusif ajoutés.

## Point 5.2 — Tri DMA circulaire et listes cycliques

- [x] Fermer les frontières du tri DMA avant sa validation.
  - [x] Modifier PvrSystemBusRegisters.cs : lire table et entêtes à travers la RAM circulaire, mémoriser le lien avant envoi et remettre les rafales au TA en portions contiguës, avec assemblage local uniquement pour une rafale fractionnée.
  - [x] Modifier les deux tests existants HollySortDmaFollowsLinkedPacketsBeforeCompleting et HollySortDmaFollowsLinksAndSubmitsEveryBurst : ajouter la variante dont les quatre rafales traversent la fin RAM et vérifier l'intégralité des octets remis au TA dans les deux formats de lien.
  - [x] Modifier PvrSystemBusRegisters.cs et le test IRQ existant : détecter les revisites paquet/position physique de table, conserver SDST occupé et SDSTAW inchangé sans IRQ finale, puis confirmer que RunFrame peut continuer.
  - [x] Modifier ce suivi avec les résultats des contrôles du tri DMA ; ne pas inventer de délai ni de terminaison réussie pour un cycle.

5.2 terminé : neuf cas Debug passent (plan-5.2-sort-tests.log), avec les deux formats de lien, les variantes normales et celles commençant dans la dernière rafale RAM, l'acquittement IRQ et une liste cyclique. Le test de paramètres TA compare chacun des 256 octets transmis, et pas uniquement la ligne d'interruption.

La table et les deux mots de métadonnées sont lus sans sortir de la RAM. La longueur et le prochain lien sont mémorisés avant l'envoi au TA ; les unités restent des rafales de 32 octets. L'envoi utilise les plages contiguës, avec un tampon local pour une éventuelle rafale fractionnée. Les marqueurs 1/2, le mode SDLAS, SDDIV et l'incrément final de 32 de SDSTAW restent conservés.

La revisite du couple paquet/position physique de table est signalée par Debug.WriteLine : SDST reste à 1, SDSTAW ne progresse pas et aucune IRQ de succès n'est produite. Le test effectue ensuite RunFrame et confirme que l'émulation rend la main. Aucun délai supplémentaire ni transfert réussi artificiel n'est ajouté pour une liste cyclique.

## Point 5.3 — Autres maîtres DMA

- [x] Valider le canal 2 avant de poursuivre les autres maîtres.
  - [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs/Channel2DmaStopsAtTheEndOfThePhysicalRamWindow : conserver le cas de fin physique 0x10000000 et ajouter les deux modes texture au franchissement du miroir 16 Mio ; vérifier octets, SAR/TCR/CHCR, C2DLEN/C2DST et IRQ. Le prêt borné de TransferChannel2 est déjà présent et ne doit pas être réappliqué.
- [x] Valider les copies PVR vers la palette.
  - [x] Étendre le test palette existant à un début dans la dernière rafale du miroir RAM et inscrire son résultat ; conserver DoPvrDma/CopyBlockWithoutMmu déjà bornés.
- [x] Corriger et valider les réponses Maple aux frontières.
  - [x] Modifier MapleInterface.cs/Schedule pour vérifier la destination puis écrire le tableau de réponse sous fixed via WriteBlockWithoutMmu ; compléter le test Maple existant avec une réponse réelle traversant le miroir, les échéances et MDEN.
  - [x] Modifier MapleInterface.cs/DoDma pour assembler un payload RAM fractionné dans InputBuffer déjà existant, fixé pendant RawDma ; ajouter au test Maple existant un payload traversant le miroir sans modifier les commandes ni leur résultat.
- [x] Valider les copies GD-ROM et le recouvrement manuel.
  - [x] Compléter les tests GD-ROM existants pour un secteur DMA à la fin RAM et un abandon par GDEN ; conserver le buffer épinglé de ScheduleGdRom.
  - [x] Modifier ce suivi avec la preuve du recouvrement manuel déjà exécuté au 4.5, ses registres TCR/TE et son ordre séquentiel ; ne pas remplacer ce canal par une copie en bloc.

5.3, canal 2 : huit cas Debug réussissent (plan-5.3-channel2-tests.log), incluant les deux formats texture au franchissement de miroir, les deux fins physiques en erreur, l'abandon/reprise et la concurrence avec DMA manuel. Aucun changement de la production CH2 déjà bornée.

5.3, PVR : quatre cas Debug réussissent (plan-5.3-pvr-tests.log), avec la copie palette normale, la copie depuis la dernière rafale du miroir et les deux protections de plage. DoPvrDma conserve son helper borné actuel.

5.3, Maple : cinq scénarios passent (plan-5.3-maple-final.log). La réponse de la vraie manette traverse le miroir depuis sa dernière rafale et conserve ses octets attendus ; les réponses restent absentes avant échéance, puis MDEN désactivé annule les réponses pendantes sans IRQ de succès. Le payload d'entrée fractionné utilise InputBuffer déjà existant, fixé jusqu'au retour de RawDma. Une réponse dépassant la fenêtre physique est rejetée avec MapleOverrun, sans écriture partielle ni pointeur nul. Aucun changement de délai Maple.

5.3, GD-ROM : six cas passent (plan-5.3-gd-tests.log), avec les deux moteurs, le transfert normal, le départ à la dernière rafale du miroir et GDEN annulé avant échéance. GDLEND, GDSTARD, ST, les deux motifs de secteurs et les lignes IRQ/acquittements restent vérifiés. ScheduleGdRom garde son buffer fixed et son helper borné ; aucun nouveau délai G1.

5.3, recouvrement manuel : les deux scénarios Plan45ManualDmaOverlapKeepsTransactionOrder déjà exécutés au 4.5 vérifient les deux directions, les mots effectivement propagés, SAR/DAR, TCR=0 et TE=1. Leur preuve est dans plan-4.5-machine-tests.log ; le fichier temporaire externe a été supprimé conformément à la règle de nettoyage. Ne pas refaire ce contrôle ni remplacer la boucle matérielle par une copie en bloc.

- [x] 5.3 — Fermer également le contrôle FIFO TA à la frontière RAM.
  - [x] Modifier le test CH2 existant pour transmettre au TA depuis la dernière rafale, comparer les 32/64 octets reçus et conserver les cas de fin physique en erreur et de miroir circulaire ; consigner le résultat avant la validation globale du point.

5.3 terminé : le contrôle final CH2 ajoute les deux cas FIFO TA au franchissement de miroir et à la fin physique (six succès, plan-5.3-channel2-final.log). Tous les octets TA sont comparés ; les fenêtres texture, registres de fin, arrêt/reprise et concurrence restent couverts par le lot CH2 précédent. La validation du point réunit CH2, PVR, Maple et GD sans imposer de temporisation commune à ces contrôleurs.

Les tests Maple et GD préexistants résident dans Dreamcast.Boot.Tests.cs : ils sont étendus sur place, au lieu de dupliquer leur préparation dans CurrentCore.cs. Les tests de frontière CH2 et PVR restent dans CurrentCore.cs. Le seul correctif de production supplémentaire du point concerne Maple : réponses sous fixed et helper borné, payload fractionné dans le tampon d'entrée existant, plage physique vérifiée. Les chemins déjà sécurisés de CH2, PVR et GD ne sont pas réécrits.

## Point 5.4 — Observation de la limitation G2/AICA

- [x] Exposer les phases du transfert sans inventer un DMA progressif.
  - [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs/AicaLongG2DmaDefersCompletionUntilScheduledDeadline : capturer ADSTAR/ADSTAG/ADLEN, ADSUSP, ST, IRQ et les deux extrémités de destination avant départ, immédiatement après départ, avant échéance et après échéance ; conserver le contrôle de suspension et du vecteur invité.
  - [x] Modifier ce suivi avec les quatre résultats AICA DMA ciblés et la distinction copie immédiate/IRQ différée. Conserver AicaInterface.cs inchangé en l'absence de trace matérielle établissant les valeurs intermédiaires, conformément au verrou de fidélité du plan.

5.4, premier contrôle : les données et registres de copie concordent, mais le nouveau snapshot attendait ST=0 à la première lecture après IRQ. ReadSbAdst possède déjà une lecture avec effet : cette première lecture renvoie 1 et acquitte le latch interne ; la suivante renvoie 0. Le test doit vérifier ces deux lectures, plutôt que modifier le polling de production ou traiter cette valeur comme un DMA encore actif.

5.4 terminé : quatre cas Debug passent (plan-5.4-aica-dma-final.log), avec les deux moteurs pour le transfert long et les deux directions du transfert court. Les snapshots montrent les deux mots de destination encore nuls avant départ, puis tous deux copiés immédiatement et toujours présents avant échéance ; ADSTAR/ADSTAG et ADLEN ne progressent qu'à la fin. ADSUSP passe de 0 à 1 après la demande de suspension puis à 0x11 à l'échéance. L'IRQ, son vecteur invité et les valeurs finales restent vérifiés.

La première lecture ADST après fin renvoie le latch de polling 1, la suivante 0 ; les tests préservent cet effet au lieu de changer la production. Sans trace matérielle G2 établissant les rafales, priorités et valeurs intermédiaires, le verrou de fidélité du point impose de conserver AicaInterface.cs. Aucune copie progressive, nouvelle sérialisation ni hypothèse de gain FPS n'est introduite.

## Point 5.5 — Niveaux et acquittements d'interruptions

- [x] Valider les transitions sans changer le contrôleur.
  - [x] Modifier AicaDividedTimerLatchesExternalInterruptUntilSourceIsCleared dans CurrentCore.cs : déclencher une fin de tri DMA alors que la ligne AICA est active, acquitter la source normale, vérifier le maintien de la source externe et de son résumé et l'absence de changement de la banque erreur, puis laisser l'acquittement AICA existant relâcher la ligne.
  - [x] Étendre Sh4SleepAdvancesDevicesAndResumesAfterHollyInterrupt aux masques RL2/RL4/RL6 et à leurs événements 0x3A0/0x360/0x320 dans les deux moteurs ; garder le polling et les traces à la demande inchangés.
  - [x] Créer temporairement DreamcastBootTests.Plan55Temporary.cs pour présenter ensemble les entrées DMAC, TMU0 et VBlank au contrôleur INTC, vérifier les vecteurs dans l'ordre de priorité puis les acquittements dans les deux moteurs ; supprimer le fichier et reconstruire la DLL dans finally.
  - [x] Modifier ce suivi avec les résultats des contrôles et les preuves de conservation du code de production.

5.5, essai de priorité : le premier test utilisait SetBootStatus, qui initialise les registres de démarrage sans recalculer le masque décodé INTC. L'invocation de test doit appeler DecodeStatusRegister après cette initialisation manuelle ; aucun défaut de production n'est déduit de cet essai. Les huit contrôles MMIO/SLEEP passent déjà avec les instructions invitées normales de mise à jour de SR.

5.5 terminé : huit cas AICA/Holly/SLEEP passent (plan-5.5-holly-tests.log). Une fin de tri DMA normale est acquittée alors que la ligne AICA reste active ; la banque externe et son résumé restent présents jusqu'au relâchement à la source, et la banque erreur est inchangée. Les masques RL2/RL4/RL6 réveillent SLEEP avec leurs événements 0x3A0/0x360/0x320 en interpréteur et dynarec.

Deux contrôles de priorité INTC passent également (plan-5.5-priority-final.log) : les entrées TMU0, DMAC0 et VBlank sont présentées sans avancée du compteur invité, avec priorités 8/7/6. Les vecteurs successifs sont 0x400, 0x640 et 0x320 après acquittement de la source précédente, puis l'exécution reste dans la boucle normale après désactivation du dernier masque. Il s'agit du stimulus des entrées du contrôleur, pas d'une nouvelle hypothèse sur le délai des DMA/TMU.

Le test temporaire et son artefact de découverte sont retirés par reconstruction de la DLL (plan-5.5-cleanup-build.log). HollyInterruptController, ses lectures avec effet, les traces à la demande et les points d'arrêt ne sont pas modifiés. Aucun surcoût de trace n'est réintroduit par défaut.

## Point 6.1 — Fusion du calcul de voix AICA et du mixage

- [x] Réaliser uniquement la fusion prescrite.
  - [x] Modifier AicaSoundGenerator.Channel.cs : intégrer le corps de Step(out...) dans Step(ref mixLeft, ref mixRight), garder le sample calculé avant AEG et le second contrôle Enabled, puis le mixage commun ; ne pas changer StepAll, les 64 canaux ou Sample.
  - [x] Étendre le test DSP de voix existant aux modes interpréteur et natif, et exécuter les tests PCM8/16, ADPCM, boucle, note-off, enveloppe, panning et LFO ; inscrire les résultats sans modifier les attentes PCM.
- [x] Mesurer et vérifier la fidélité de la fusion.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-6.1-compare.ps1 et ses sources/binaires sous artifacts/emulation-cadence/references/plan-6.1-comparison : A est Channel.cs du commit 978556fe5, B le code fusionné ; A/B/B/A Sonic Chaos 0 en Debug et DebugOptimized, dynarec, Vulkan WPF, 60 appels de chauffe puis 120 mesurés. Inscrire chaque relevé au document FPS et comparer PCM/images/cycles.
  - [x] Réutiliser la sauvegarde rythmique de Space Channel 5 pour comparer le PCM continu des deux variantes aux mêmes entrées ; conserver les logs et captures, supprimer script/sources de comparaison et restaurer les DLL courantes dans finally. Ne pas conserver une fusion causant une régression optimisée reproductible.

6.1, première validation : onze cas Debug réussissent (plan-6.1-voice-tests.log). Les neuf cas de voix couvrent PCM8/16, ADPCM, boucle, note-off et progression des enveloppes/LFO ; le routage DSP conserve les échantillons exacts en interpréteur et en natif. Aucun changement de Sample, de l'ordre des canaux ni des sorties CDDA/EXTS.

6.1, contrôles terminés : onze tests audio réussis ; huit passages Sonic et quatre passages de fidélité Space Channel 5 ont les mêmes PCM/images/cycles avant/après. La capture Space Channel 5 confirme une séquence rythmique jouable. Sonic : Debug 44,32 → 43,08 FPS (-2,81 %), DebugOptimized 62,15 → 64,80 (+4,27 %). Les écarts restent dans la dispersion ; aucune conclusion de gain n'est prise.

Profil historique conservé : dreamcast-fps-apres-corrections-memoire.md distingue Arm7Di.RunDynarec inclusif (3,83 %) et exclusif (1,69 %) sur Shenmue II. Les autres captures AicaUpdate inclusives contiennent le travail ARM7 et ne constituent pas le coût propre du mixeur ; ces anciennes conditions ne sont pas assimilées à la présente fusion. Aucun gain du mixeur n'est déduit de ces pourcentages.

- [x] 6.1 — Répéter dans l'ordre inverse conformément au point 1.3 pour un résultat dans la dispersion.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-6.1-reverse.ps1 et references/plan-6.1-comparison, réutiliser les DLL B courantes après contrôle de leurs empreintes, compiler seulement A, puis mesurer B/A/A/B Sonic Debug et DebugOptimized ; ajouter les résultats au relevé et restaurer DLL/cache/sources temporaires dans finally.

6.1 terminé : après A/B/B/A puis B/A/A/B, Sonic donne Debug 43,85 → 43,58 FPS (-0,62 %) et DebugOptimized 62,93 → 63,96 (+1,63 %). Le signe change selon les paires et l'ordre des lots : aucune régression optimisée reproductible, aucun gain global démontré. Seules les empreintes binaire/MVID Chips changent ; deux binaires distincts par build et les mêmes PCM/images/cycles sur les seize passages.

Space Channel 5 utilise rhythm-pal-12840.state du banc unique : la scène rythmique est confirmée visuellement et les deux comparaisons A/B, Debug et DebugOptimized, ont un PCM bit à bit identique aux mêmes entrées, avec les mêmes images et cycles. Les nombres déjà inscrits dans la tâche originale sont historiques ; les nouvelles valeurs sont exclusivement dans le relevé FPS. La fusion conserve l'ordre des 64 canaux, le sample avant AEG, le second contrôle Enabled et les contributions DSP ; aucun changement du mixeur final ni liste de voix actives.

Les deux scripts, sources/targets et binaires temporaires sont supprimés. Les DLL courantes sont reconstruites pour Debug et DebugOptimized et leurs caches sont restaurés (plan-6.1-*-reverse-cleanup.log). Les profils inclusifs historiques sont distingués du coût propre et de l'ARM7 ; aucune part du coût ARM7 n'est attribuée au mixeur.

## Point 6.2 — Timers et interruptions AICA

- [x] Valider les trois timers dans la machine complète.
  - [x] Modifier AicaDividedTimerLatchesExternalInterruptUntilSourceIsCleared dans CurrentCore.cs pour paramétrer les timers A/B/C et les bits 6/7/8, avec les deux moteurs ; garder les observations par sample et l'acquittement MCIRE.
- [x] Valider tous les diviseurs sans dépendance de fichier.
  - [x] Ajouter à Dreamcast.Memory.Tests.cs un test autonome des 24 couples timer/diviseur, avec sauvegarde/restauration des registres, StepTimer(1) et vérification des deux bits pendants au sample exact.
- [x] Valider les niveaux et les acquittements indépendants.
  - [x] Ajouter temporairement dans CurrentCore un scénario SCILV SCPU/SAMPLE_DONE avec écriture entre deux samples, observer le niveau ARM, l'acquittement indépendant et le maintien de la source SH-4, puis supprimer la méthode et reconstruire sa DLL après utilisation du BIOS synthétique.
- [x] Fermer la frontière du DMA interne, distinct du G2.
  - [x] Modifier Aica.cs/AicaInternalDma pour borner DLG par les mots réellement disponibles, puis ajouter temporairement trois scénarios machine DGATE/RAM→registres/registres→RAM au dernier mot avec sentinelles, DEXE et DMA_END des deux côtés ; supprimer les tests temporaires après exécution et consigner les preuves.

6.2, extension timer C : le scénario initial acquittait MCIRE par un octet, ce qui ne peut pas porter le bit 8. L'invocation de test doit utiliser une écriture 16 bits pour les trois timers ; aucun changement du routage matériel n'est requis. Quatre premiers cas passent déjà et les deux cas timer C conservent correctement leur bit tant qu'il n'a pas été acquitté.

6.2, timers machine : les six cas A/B/C, interpréteur/dynarec, passent (plan-6.2-machine-timers-final.log). Les bits 6/7/8 sont présents côté ARM et SH-4, puis MCIRE relâche uniquement la source SH-4 demandée ; les observations de sample et les vecteurs restent conservés.

6.2, diviseurs : les 24 cas autonomes passent (plan-6.2-timer-divisors.log). Pour chaque timer et division 1–128, SCIPD et MCIPD restent nuls avant le sample d'échéance, puis reçoivent uniquement le bit 6/7/8 ; le compteur reboucle et la phase du diviseur est réarmée. Le tableau de registres est restauré dans finally ; aucun fichier ni moteur externe n'est utilisé par ces tests conservés.

6.2, SCILV : les deux scénarios machine passent (plan-6.2-scilv-tests.log), avec écritures entre les samples 1 et 2, SCPU au niveau 1 et SAMPLE_DONE au niveau 4 après acquittement du latch ARM. SCIRE ne supprime pas MCIPD ; MCIRE ne supprime pas SCIPD. L'acquittement d'une seule source laisse l'autre visible, puis les lignes reviennent à zéro. Le fichier temporaire est supprimé et la DLL reconstruite (plan-6.2-scilv-cleanup.log).

6.2 terminé : neuf cas machine réussis (six timers et trois DMA internes), en complément des 24 couples timer/diviseur et des deux contrôles SCILV. DLG est borné en mots, sans changer l'ordre des samples ni les IRQ. Les sentinelles RAM et registres restent intactes, DEXE est acquitté et DMA_END est levé des deux côtés. Le test temporaire est supprimé et la DLL reconstruite sans erreur. Journaux : plan-6.2-internal-dma-tests.log et plan-6.2-dma-cleanup.log.

## Point 6.3 — Transition du DSP vers le natif

- [x] Invalider le programme à la transition prescrite.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaMachine.cs/ConfigureDsp avec le remplacement 13.1 ; conserver le choix même désactivé et ne marquer Dirty qu'à l'entrée en natif.
  - [x] Modifier src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.cs/Step : conserver Dirty si Recompile échoue en ne le consommant qu'après succès.
  - [x] Ajouter à tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs un contrôle autonome de transition et de stabilité, restaurant la configuration et l'état emprunté dans finally.
- [x] Valider les programmes et la mémoire DSP.
  - [x] Ajouter dans Dreamcast.Memory.Tests.cs la comparaison P1/P2 interpréteur puis natif, sorties EFREG/MDEC_CT, MIXS/MEMS et délai ; modifier AicaDsp.X64.cs pour remplacer les push/pop temporaires par des emplacements fixes hors shadow space, avec rechargement du sample avant Pack après Unpack, conformément au point 6.3.
  - [x] Compléter ce suivi avec les résultats DSP et le PCM de la scène audio de référence après contrôles ciblés.

6.3 : les deux contrôles de transition et de second programme réussissent (plan-6.3-program-transition.log). Le programme P2 écrit une autre sortie EFREG non nulle ; les 16 EFREG et MDEC_CT concordent après retour au natif. Le programme vide arrête le DSP. Le mode identique ne réinvalide pas ; la sélection native conservée même désactivée invalide à son entrée. Dirty est consommé après compilation réussie, donc conservé en cas d'exception.

- [x] 6.3 — Comparaison audio dans le banc unique.
  - [x] Reconstruire artifacts/emulation-cadence/Cadence.csproj en Debug et exécuter rhythm-pal-12840.state de Space Channel 5 avec DSP interprété puis natif, mêmes 60 appels de chauffe et 120 appels mesurés ; enregistrer les PCM et journaux dans la session du jeu, comparer échantillons, cycles et images puis supprimer uniquement les deux fichiers PCM temporaires dans finally. Consigner le résultat dans ce suivi.

6.3, mémoire : quatre tests Debug passent (plan-6.3-memory.log). Les deux variantes ADRL avec SHIFT=0 et SHIFT=3 combinent MRD/MWT/EWT au même pas impair, puis relisent le délai via MEMS[1]. Les 16 EFREG, 32 MEMS, 16 MIXS, la RAM audio entière et MDEC_CT sont identiques. Les emplacements RSP+32/+36 sous Windows sont hors shadow space, dans le cadre de 40 octets existant ; System V utilise +0/+4 dans ses 8 octets. Aucun push/pop conditionnel ne modifie l'alignement avant les callbacks. Le sample est rechargé avant Pack même après Unpack. Les données empruntées sont restaurées et le cache DSP/RAM créé par les tests est libéré dans finally.

6.3 terminé, avec le remplacement rattaché 13.1 : quatre tests autonomes réussis et comparaison Space Channel 5 sur la même scène PAL 50 Hz, Debug Vulkan WPF synchrone. Les deux moteurs DSP produisent exactement les mêmes 211 968 échantillons, 120 images, 120 VBlank et 480 000 192 cycles SH-4. Capture contrôlée : Ulala en scène rythmique, View Rating 98. FPS du contrôle consignés dans le relevé séparé, sans attribution à un gain avant/après. PCM temporaires supprimés, aucune fenêtre ou processus de banc restant. Les choix persistants SegaEmu existants et l'indépendance SH-4/ARM7/DSP restent inchangés.

## Point 6.4 — Reprise audio exacte

- [x] Valider le tampon partiel sans modifier le format.
  - [x] Ajouter à tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs quatre coupures 0/1/511/512 : sérialiser le tampon, comparer la suite stéréo continue et restaurée échantillon par échantillon, restaurer le callback et le tampon empruntés dans finally.
- [x] Valider le savestate machine.
  - [x] Ajouter temporairement DreamcastBootTests.Plan64Temporary.cs : comparer trois trames après reprise avec un sample non nul en attente, dans les trois modes DSP ; ajouter une piste CDDA déterministe via le contrat média existant, déclencher la lecture par commande et comparer PCM et secteurs après reprise au milieu du secteur ; supprimer le fichier et reconstruire la DLL dans finally.
  - [x] Modifier ce suivi avec les résultats des quatre reprises machine et les contrôles du format existant.

6.4 terminé : les quatre coupures 0/1/511/512 passent (plan-6.4-buffer.log), avec 2 048 échantillons stéréo livrés après chaque reprise, identiques à la suite continue. Quatre reprises de la machine entière passent également (plan-6.4-machine.log) : DSP désactivé/interprété/natif et CDDA déterministe. Chaque cas conserve un sample stéréo non nul dans le tampon, puis compare les trois trames suivantes échantillon par échantillon ; le cas CDDA vérifie l'index au milieu du secteur, les échantillons ultérieurs non nuls et la même séquence de secteurs.

Le premier appel de test passait par ManagedCore.SaveState, dont CanSave refuse normalement un BIOS synthétique sans contenu monté. Le contrôle utilise désormais directement DreamcastStateFiles.Capture/Restore, comme le test de savestate machine préexistant ; c'est le même sérialiseur complet, sans modifier la règle utilisateur ni la production. Le fichier temporaire est supprimé et la DLL reconstruite (plan-6.4-cleanup.log, zéro erreur). Aucun changement du format RMLPCM01, de sa lecture optionnelle, du CDDA, des enveloppes ou de l'ADPCM.

## Point 7.1 — Identité des descripteurs Vulkan (remplacement 16.2)

- [x] Remplacer les clés fondées sur une adresse managée.
  - [x] Modifier PvrVulkanDevice.cs, PvrVulkanPipeline.Contracts.cs et PvrVulkanOitPipeline.Contracts.cs avec le diff exact 16.2, après contrôle des méthodes existantes : clé immuable des valeurs Vulkan, mêmes valeurs pour les écritures, portée des pools inchangée. Extraire temporairement le diff dans artifacts/emulation-cadence/plan-7.1.patch puis le supprimer après application.
  - [x] Ajouter à Dreamcast.Memory.Tests.cs les identités équivalentes et les différences de masque, sampler/vue0/1, handle/offset/range des deux UBO, y compris après GC compactant ; compiler et inscrire le résultat ici.
- [x] Valider les ressources et le rendu effectifs.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-7.1-compare.ps1 et references/plan-7.1-comparison pour compiler A avec les trois sources Vulkan du commit 32dbd056c, B avec le worktree ; exécuter Chaos 0 en DebugOptimized, Vulkan et VulkanOit, 60 appels de chauffe puis 120 mesurés. Inscrire chaque relevé et les empreintes au document FPS, restaurer les DLL courantes puis supprimer script/sources/binaires temporaires dans finally.
  - [x] Ajouter temporairement un scénario de descripteurs à deux textures et volumes avec compactage GC, renouvellement du buffer et compteurs de sets/mises à jour ; retirer son code et ses artefacts temporaires après utilisation et consigner les ressources liées et les deux passes dans ce suivi.

7.1 : le diff 16.2 s'applique sans adaptation aux trois fichiers actuels. Compilation Chips Debug et test d'identité réussis (plan-7.1-key-tests.log). Le test distingue les treize variations de ressources/catégorie, les bindings absents de bindings présents à handle nul et retrouve la même clé après compactage GC. Les listes de sets et leurs remises à zéro par génération restent inchangées. Le point reste à valider sur le rendu et les bindings réels ; ces contrôles de valeurs seuls ne prouvent pas le contenu des sets GPU.


7.1, comparaison Chaos 0 terminée : les deux binaires sont distincts et les paires A/B Vulkan et VulkanOit gardent les mêmes PCM et PNG, 120 images et VBlank par passage. Les quatre relevés sont inscrits progressivement dans dreamcast-fps-apres-corrections-memoire.md. Les sources/binaires et le script de comparaison sont retirés, les DLL et le cache courants restaurés (plan-7.1-cleanup-build.log, zéro erreur). Ce passage court ne conclut pas sur les performances.

- [x] 7.1 — Contrôle des écritures et binds réels, sans sonde conservée.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-7.1-bindings.ps1 et references/plan-7.1-bindings : compiler une copie des deux managers avec un observateur de test après WritePolySet et avant CmdBindDescriptorSets, puis exercer deux vues réelles, un GC compactant, deux buffers UBO possédés par le test, leurs offsets et la catégorie volume. Les binds de test sont suivis du bind original avant le draw. Compter hits/écritures et vérifier les valeurs écrites pour chaque set ; retenir les UBO jusqu'à WaitIdle et les libérer dans finally de Term. Rejouer Chaos 0 sous Vulkan et VulkanOit, comparer les captures/PCM aux passages B, puis restaurer la DLL et supprimer toutes les copies/scripts/binaires de diagnostic dans finally.

7.1 terminé, avec le remplacement 16.2 : les deux managers sont exercés sur le vrai périphérique Vulkan. La sonde compare la clé de chaque set lié avec les valeurs transmises au WritePolySet réussi. Sous Vulkan : 8 196 écritures et 70 249 binds ; sous OIT : 8 197 écritures et 44 258 binds. Le scénario contrôlé ajoute exactement cinq écritures distinctes sous Vulkan, six sous OIT : deux vues de textures effectivement créées par le jeu, catégorie volume, offset UBO et nouveau handle de buffer. La même clé après GC ne réécrit pas le set ; la seconde image OIT est réutilisée sur le bind suivant. Les deux buffers de test restent vivants jusqu'au WaitIdle puis sont libérés dans finally. Ces binds sans draw sont suivis du bind original ; les sorties PNG et PCM concordent avec les binaires B sans sonde.

Les journaux plan-7.1-bindings-Vulkan.log et plan-7.1-bindings-VulkanOit.log, et leurs captures, sont conservés dans la session Sonic. Le manager non utilisé affiche zéro écriture et zéro bind, ce qui distingue bien les chemins normal/OIT. Aucun compteur, observateur, GC forcé ni buffer de test n'est conservé dans la production ; les copies diagnostiques, DLL et scripts sont supprimés et la DLL courante restaurée (plan-7.1-bindings-cleanup.log, zéro erreur). Les performances relevées sans sonde sont uniquement dans le document FPS : Vulkan A 66,88 / B 67,21 moyens ; OIT A 69,55 / B 68,79. Une seule paire par backend ne démontre ni gain ni régression.

## Point 7.2 — Transaction des écritures VRAM

- [x] Sérialiser la décision d'invalidation.
  - [x] Modifier PvrTextureCache.cs/PrepareManagedWrite : borner les intervalles au rebouclage VRAM, prendre VramLock avant de consulter les listes et extraire VramLockedWriteOffsetLocked ; garder size==0 sans acquisition. Exécuter les contrôles RTT existants et inscrire le résultat ici.
- [x] Couvrir la transaction RTT.
  - [x] Modifier PvrTextureCache.cs/WriteTexture pour garder VramLock autour de la préparation et de la conversion de chaque segment, ainsi que des deux moitiés du pixel partagé ; exécuter les contrôles RTT existants.
- [x] Couvrir les autres écritures VRAM.
  - [x] Modifier PvrMemory.cs : garder VramLock sur préparation/écriture des lignes YUV et des écritures Area4, SQ 64 bits et VRAM 32 bits ; modifier Sh4AddressSpace.cs et Sh4.Memory.cs pour conserver le verrou jusqu'à la fin des copies directes VRAM, sans le prendre pour la RAM. Valider les tests PowerVR et DMA concernés.
- [x] Valider la concurrence.
  - [x] Ajouter temporairement un scénario Windows de reprotection concurrente dans Dreamcast.Memory.Tests.cs, avec mémoire mappée et Barrier : vérifier l'attente de l'écriture puis l'invalidation et le mot via l'alias ; supprimer le scénario après exécution et reconstruire la DLL, consigner le résultat.

7.2, décision d'invalidation : onze cas RTT passent (plan-7.2-invalidation.log). La consultation des listes se fait sous VramLock ; le parcours est limité à une VRAM et à deux intervalles sans addition débordante, et la voie de faute utilise le même corps verrouillé. La transaction préparation/copie reste la sous-tâche suivante.

7.2, chemins PVR : onze cas RTT passent après la transaction complète (plan-7.2-rtt-transaction.log). Trente-deux contrôles machine PowerVR/canal 2 passent après le raccordement des écritures VRAM 32 bits, Area4, SQ 64 bits et YUV (plan-7.2-pvr-writes.log). Le verrou ne contient ni appel GPU ni livraison d'interruption YUV ; celle-ci reste après la copie. Le lot SH-4/DMA direct suit.

7.2, écritures directes : treize contrôles composants passent (RTT et copies RAM/mirrors), puis vingt-cinq contrôles machine passent (canal 2, palette, alias VRAM, GD-ROM et Maple). Journaux plan-7.2-direct-component.log et plan-7.2-direct-machine.log. Les copies et valeurs directes VRAM partagent le verrou préparation/écriture ; les accès RAM gardent la préparation du block manager sans VramLock. GetWritableMemoryPointer reste limité à la RAM et ne publie pas de pointeur VRAM non protégé par transaction.

7.2 terminé : le contrôle concurrent Windows passe (plan-7.2-concurrency-final.log). La texture est reprotégée sous VramLock ; une Barrier libère le writer, qui reste bloqué tant que le propriétaire détient le verrou, puis invalide la texture et publie 0x12345678, visible par le miroir VRAM. Le thread est joint avant la libération des mappings. Le test temporaire est supprimé et la DLL reconstruite (plan-7.2-cleanup.log, zéro erreur), puis les onze RTT passent encore (plan-7.2-rtt-final.log).

Le premier montage du test utilisait MapBlockMirror sur 8 Mio alors que cette API découpe des fenêtres de 16 Mio ; il exécutait aussi les contrôles RTT d'une autre classe en parallèle sur les mêmes singletons. Le montage corrigé utilise MapBlock avec le masque VRAM et exécute la concurrence isolément, puis RTT séquentiellement. Aucun changement de production n'est déduit de ces erreurs de test.

La correction conserve un verrou par segment de conversion/copie, sans attente GPU et sans verrou sur les écritures RAM. Les protections et l'invalidation restent communes aux chemins Area4, SQ, VRAM32, YUV, copies directes SH-4 et DMA. Les tests fonctionnels ne constituent pas une mesure de gain FPS.

## Point 7.3 — Writer RTT spécialisé

- [x] Partager les formules existantes sans dispatch par pixel.
  - [x] Modifier PvrTextureCache.cs : rendre les quatre LineWriter 16 bits génériques sur leur writer, de type valeur ; ajouter TexturePixelWriter de type valeur avec pointeur contigu et réutiliser ces quatre boucles dans WriteRtt0555/565/4444/1555. Le framebuffer conserve FramebufferPixelWriter et les mêmes formules ; conserver les segments et verrous 7.2 et la voie 32 bits existante. Exécuter les contrôles RTT existants.
- [x] Compléter les limites et le code JIT.
  - [x] Étendre Dreamcast.Memory.Tests.cs aux quatre formats 16 bits, stride nul/paddé, clip sur chaque côté, rangée vide, destination paire/impaire et dernière adresse ; comparer toute la VRAM et ses sentinelles.
  - [x] Enregistrer les listings JIT des quatre packers en Debug et DebugOptimized, tiering désactivé, et les résultats des contrôles mémoire existants dans les journaux du banc ; consigner les appels directs et l'absence de dispatch IPixelWriter dans ce suivi.
- [x] Qualifier une vraie scène RTT.
  - [x] Consigner dans ce suivi les limites des mesures historiques Sonic/Skies/Shenmue/Grandia citées dans le plan, sans les confondre avec une validation actuelle.
  - [x] Ajouter temporairement des compteurs et durées aux limites ReadRttRenderTarget/CopyResource/Map/WriteTextureToVram dans les deux variantes, mesurer une scène PAL jouable Skies ou Grandia/Shenmue avec conversions non nulles ; inscrire FPS, lectures, pixels et durées séparées dans le relevé existant, restaurer les DLL et supprimer les instruments/scripts/binaires temporaires après utilisation.

7.3, conversions et JIT : quinze cas RTT passent, dont quatre nouveaux formats avec stride nul/paddé, clip sur chaque côté, rangées vides et destinations paires/impaires à la dernière adresse ; chaque cas compare les 4 096 octets, sentinelles comprises. Les 143 DreamcastMemoryTests passent en Debug et DebugOptimized. Les listings plan-7.3-Debug-jit.log et plan-7.3-DebugOptimized-jit.log, tiering désactivé pour ce contrôle uniquement, montrent les appels directs TexturePixelWriter.Write[ushort] dans les quatre boucles MinOpts, puis leur intégration dans les boucles FullOpts. Aucun dispatch IPixelWriter dans ces boucles. Les quatre boucles sont partagées avec le framebuffer ; les conversions 24/32 bits restent distinctes.

Limites des références historiques citées au 7.3 : Sonic 68,76/66,45 FPS correspond à une ancienne variante sans comptage RTT ni séparation lecture/conversion ; ce résultat ne valide pas le writer actuel. Skies premier combat : 900 appels, 600 images après chauffe, 17,94/21,17/23,65 FPS sans listing WriteTextureToVram. Shenmue : 480 appels, 300 de chauffe, 180 images, 16,50/16,77/17,11 FPS sans listing du writer. Ces scènes n'étaient donc pas qualifiées pour attribuer un gain au RTT. Grandia au démarrage : 900 appels, 600 images après chauffe, 13,00/38,41/132,90 FPS à 59,945 Hz ; ce passage est exclu d'un comparatif PAL 50 Hz. Les dossiers historiques dreamcast-memory-validation cités dans le plan ont été supprimés par l'utilisateur ; la session unique courante utilise notamment skies-of-arcadia/states/interactive-reference-stage4.state. Aucun de ces chiffres historiques n'est présenté comme une mesure effectuée aujourd'hui.

- [ ] 7.3 — Mesure instrumentée de la scène RTT prescrite.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 et references/plan-7.3-rtt : copies instrumentées de PvrDx11Renderer.cs et de PvrTextureCache.cs, A au commit 0939d65f9 et B courant, chronométrages identiques autour de CopyResource, Map et WriteTextureToVram et compteur des pixels réellement traités. Compiler les DLL Debug hors des sources de production, qualifier interactive-reference-stage4.state de Skies à 50 Hz, puis comparer A/B/B/A seulement si les compteurs RTT sont non nuls. Écrire les relevés au document FPS et restaurer DLL/cache, supprimer script/sources/binaires temporaires dans finally.

7.3, qualification Skies : le passage de 180 appels (60 de chauffe) est PAL 50 Hz et jouable, mais le compteur ReadRttRenderTarget est nul. Aucune comparaison A/B n'est lancée sur cette scène ; le relevé l'indique explicitement. Les copies instrumentées et DLL sont nettoyées. La première invocation avait envoyé les entrées de 6 000 appels au banc de 180 : son rejet était correct ; la séquence a ensuite été bornée à la fenêtre. Le processus resté après cette exception est terminé et sa destruction attendue avant la reprise.

- [ ] 7.3 — Référence Shenmue conforme au choix de scène demandé.
  - [x] Créer dans artifacts/emulation-cadence/session/sega/dreamcast/shenmue les dossiers inputs/states/logs/screenshots, écrire une séquence Start/A bornée et utiliser le banc unique en DebugOptimized pour sauvegarder une scène de Shenmue PAL CD1 ; conserver la sauvegarde et les entrées pour les prochaines validations et contrôler la capture.
  - [ ] Reprendre les compteurs RTT prescrits sur cette sauvegarde et effectuer le comparatif du writer uniquement si les copies et pixels convertis sont non nuls ; inscrire les résultats et retirer les copies instrumentées après utilisation.

7.3, référence Shenmue : play-pal.state contient Ryo contrôlable dans sa chambre, confirmé par la capture after-transition-DebugOptimized-dynarec-dynarec-disabled-Direct3D11-wpf-disabled-120-final.png. PAL 50 Hz vérifié par le banc. Les entrées et les états de préparation sont conservés dans la session Shenmue. Le relevé du writer utilise cette sauvegarde et une pression Start au 30e appel, dans les deux variantes ; il compte aussi les formats effectivement convertis pour ne pas attribuer au writer 16 bits une conversion 32 bits inchangée.

7.3, recherche de la fenêtre RTT : les reprises courtes de la chambre de Shenmue, de l'aide et du carnet n'ont aucune requête RTT ; elles restent exclues du comparatif. Le journal historique dreamcast-fps-anomalies.md signale en revanche ReadRttRenderTarget dans une reprise longue de Skies entre 7 500 et 7 800 appels. La sauvegarde historique n'est plus disponible ; les nouveaux compteurs doivent retrouver le transfert avant de fixer une fenêtre de mesure.

- [ ] 7.3 — Retrouver la fenêtre réellement convertie signalée par le journal existant.
  - [ ] Reprendre temporairement le script instrumenté du banc en DebugOptimized pour une qualification unique de 9 000 appels depuis interactive-reference-stage4.state avec A tous les 30 appels ; ajouter dans la copie de PvrDx11Renderer.cs le cycle du premier Render et du premier ReadRttRenderTarget pour localiser la fenêtre. Écrire les compteurs dans la session Skies, restaurer DLL/cache et retirer scripts/sources/binaires temporaires dans finally ; ne pas lancer A/B si le compteur reste nul.

7.3, reprise longue Skies : 9 000 appels, 8 928 images mesurées à 50 Hz, aucun ReadRttRenderTarget. La capture finale montre Vyse contrôlable dans le navire ; le journal historique de plantage ne suffit pas à identifier cette fenêtre depuis la nouvelle sauvegarde. Aucun A/B n'est effectué sur ce compteur nul.

- [x] 7.3 — Contrôle positif du compteur avant une autre qualification de scène.
  - [x] Réutiliser temporairement le même instrument ReadRttRenderTarget sur le test machine préexistant PowerVrRenderWritesTheClippedBackgroundBeforeSignalingCompletion, qui programme explicitement le bit RTT. Enregistrer ses sorties dans artifacts/emulation-cadence/plan-7.3-positive.log, restaurer les DLL du projet de tests et du banc dans finally et supprimer les copies instrumentées. Ne tirer aucune conclusion de scène à partir d'un compteur non vérifié.

7.3, contrôle positif réussi : le test machine préexistant produit exactement une requête RTT, une copie GPU et quatre pixels convertis. Le journal plan-7.3-positive.log distingue CopyResource, Map et conversion. Le compteur est donc vérifié sur le vrai chemin Direct3D 11. DLL du test et du banc restaurées ; copies instrumentées supprimées. Les compteurs nuls des scènes commerciales précédentes ne sont pas assimilés à une mesure du writer.

- [ ] 7.3 — Qualification de Grandia II prévue dans le plan.
  - [ ] Créer la session sega/dreamcast/grandia-ii et ses dossiers states/inputs/logs/screenshots, préparer une reprise PAL CD1 avec le banc DebugOptimized et contrôler les écrans de démarrage avant de choisir les entrées ; conserver l'état et les entrées de référence.
  - [ ] Réutiliser les mêmes instruments RTT sur la scène Grandia II retenue ; effectuer A/B/B/A seulement pour des copies et pixels convertis non nuls, consigner le résultat et retirer les copies instrumentées dans finally.

7.3, Grandia : le banc rejette bien le passage à 59,945 Hz ; aucune mesure n'est retenue. Le signal 50 Hz reste obligatoire pour le comparatif. Le processus du banc après ce rejet a été terminé et sa destruction attendue.

- [x] 7.3 — Corriger la sortie du banc après un rejet attendu.
  - [x] Modifier artifacts/emulation-cadence/Program.cs/Main pour capturer à la frontière CLI les exceptions après les finally existants, imprimer l'exception entière sur stderr et retourner le code d'échec 1 ; garder tous les contrôles PAL, backend et entrées inchangés. Reconstruire le même banc en Debug et DebugOptimized et vérifier qu'une entrée hors fenêtre échoue sans laisser le processus ouvert ; supprimer l'entrée temporaire après contrôle.

7.3, sortie CLI corrigée : le banc Debug et DebugOptimized compile sans erreur. Une séquence hors fenêtre est rejetée avec l'exception complète et le code 1 ; le processus termine en 2,008 s, après les finally existants (plan-7.3-cli-rejection.log). Aucun contrôle PAL ou backend n'est désactivé. L'entrée temporaire est supprimée.

- [x] 7.3 — Préparer la copie PAL avec le mécanisme de savestate existant.
  - [x] Créer dans la session Grandia une sauvegarde après initialisation, sans fenêtre mesurée, puis produire states/title-pal.state avec RML_BENCH_PAL_REFERENCE et la référence vidéo 50 Hz déjà validée de Shenmue. Vérifier le signal pendant la reprise avant toute qualification RTT ; conserver la sauvegarde et consigner les réglages effectifs.

7.3, scène spéciale Skies : une reprise rtt-smove-queued.state est préparée dans le premier combat PAL, après deux tours de garde. La capture montre Aika au choix de commande et 7 points réservés pour Cutlass Fury de Vyse (jauge 1/8 restante). Les entrées de préparation sont conservées dans la session. Le contrôle instrumenté déclenche ensuite la garde d'Aika après la chauffe pour placer l'attaque spéciale dans la fenêtre mesurée.

Le passage complet de 1 500 appels compte 1 440 images mesurées à 40,09 / 53,34 / 74,03 FPS, mais zéro requête RTT. Il ne valide pas les performances de conversion.

- [ ] Terminer la qualification Grandia II déjà engagée.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 pour reprendre states/battle-candidate.state sur 6 000 appels avec A tous les 30 appels ; conserver states/battle-next.state, les captures et compteurs dans la session Grandia. Restaurer les DLL et supprimer les instruments temporaires dans finally ; ne pas lancer de comparatif sur un compteur RTT nul.

La reprise Grandia de 6 000 appels est terminée : zéro requête RTT, état battle-next.state conservé. Aucune fenêtre de FPS n'était demandée pour cette préparation.

- [x] Vérifier le framebuffer partagé après la spécialisation des writers 16 bits.
  - [x] Écrire artifacts/emulation-cadence/plan-7.3-framebuffer.log en exécutant les deux tests machine préexistants PowerVrRenderWritesTheClippedBackgroundBeforeSignalingCompletion et PowerVrRenderBlendsBothTrianglesOfATexturedQuad sur les DLL courantes Debug ; conserver leurs assertions et consigner le résultat ici.

Les deux tests machine de rendu passent en Debug, sans modification de leurs assertions.

- [ ] Qualifier la sortie du combat et le menu Skies avec le même compteur RTT.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 : reprendre cutlass-fury-after.state pendant 6 000 appels, faire avancer les dialogues avec A puis ouvrir le menu avec Start ; sauvegarder states/field-menu-candidate.state, la capture et le journal séparé plan-7.3-field-menu.log. Restaurer les DLL et supprimer les instruments dans finally ; ne pas assimiler un compteur nul à une validation du writer.

- [ ] Corriger les descriptions des reprises dans le relevé FPS.
  - [ ] Modifier uniquement les sections 7.3 ajoutées dans docs/emulation/dreamcast-fps-apres-corrections-memoire.md : reprendre le nombre réel d'appels et le nom de sauvegarde source de chaque exécution depuis son script et son journal ; conserver tous les résultats et distinguer préparation sans FPS et fenêtre mesurée.

La sortie du combat Skies est sauvegardée dans field-menu-candidate.state ; la capture montre Vyse contrôlable dans la salle du navire. Zéro requête RTT. Le script de restitution attendait à tort une ligne FPS sur cette préparation sans fenêtre mesurée : seule la restitution a échoué, après sauvegarde et capture ; son finally a restauré les DLL et nettoyé les instruments.

- [ ] Contrôler le menu accessible depuis cette sauvegarde de terrain.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 pour reprendre field-menu-candidate.state avec Y au 100e appel sur 600 appels, en Debug Direct3D 11 WPF ; conserver le journal plan-7.3-menu-qualification.log et la capture, comparer les variantes seulement si les compteurs RTT sont positifs, puis restaurer et supprimer les instruments dans finally.

Y active la vue à la première personne, confirmée par la capture ; le passage de 528 images donne 37,33 / 55,21 / 66,01 FPS et zéro RTT. Ce n'est pas une ouverture du menu.

- [ ] Contrôler l'ouverture du menu avec X.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 pour rejouer la même référence field-menu-candidate.state avec X au 100e appel sur 600 appels ; écrire plan-7.3-menu-x-qualification.log et la capture dans la session Skies, puis restaurer les DLL et supprimer les instruments dans finally. Comparer les variantes seulement si les conversions sont effectivement non nulles.

Le menu Skies est confirmé par la capture : 528 images, 38,72 / 57,85 / 72,45 FPS, zéro conversion RTT. Il ne valide pas le coût du writer.

- [ ] Qualifier l'attaque de groupe d'Aika dans le combat conservé.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 : reprendre battle-smove-ready.state, choisir garde pour Vyse puis S.Move pour Aika et confirmer sa cible ; conserver states/aika-special-after.state et le journal plan-7.3-aika-qualification.log après 2 000 appels DebugOptimized instrumentés. Restaurer les DLL et supprimer les instruments dans finally ; ne retenir la scène que si les pixels convertis sont non nuls.

Le passage Aika a sauvegardé l'état et la capture, mais cette dernière reste sur le choix S.Move : l'attaque n'a pas été déclenchée. Zéro RTT ; la scène n'est pas qualifiée. Une copie supplémentaire de capture a échoué parce que le script temporaire conservait l'ancien nom Grandia ; la capture originale correcte existe sous battle-smove-ready-DebugOptimized-dynarec-dynarec-disabled-Direct3D11-wpf-disabled-2000-final.png. Les finally ont restauré les DLL et supprimé le script ainsi que son répertoire temporaire. Aucune case originale supplémentaire n'est cochée et aucun gain de conversion n'est revendiqué.

- [ ] Préparer une reprise Shenmue hors de la chambre pour qualifier le RTT.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 : reprendre shenmue/states/play-pal.state, écrire inputs/leave-room.json avec rotation à gauche puis marche avant, conserver states/house-candidate.state, la capture et logs/plan-7.3-house.log après 480 appels DebugOptimized. Réutiliser les mêmes compteurs RTT, restaurer les DLL et supprimer les instruments dans finally ; contrôler la capture avant de choisir la suite.

La capture house-candidate montre Ryo devant la fenêtre de sa chambre après une rotation d'environ un quart de tour ; aucun RTT. DLL restaurée et instruments supprimés.

- [ ] Préparer la sortie par la porte de la chambre.
  - [ ] Écrire shenmue/inputs/leave-room-2.json (gauche 60 appels, marche avant 180 puis A), exécuter le banc existant en DebugOptimized pendant 480 appels depuis house-candidate.state et conserver states/house-candidate-2.state avec son journal et sa capture. Utiliser uniquement une préparation sans fenêtre de FPS ; nettoyer les variables temporaires après la commande.

- [ ] Orienter Ryo vers la porte visible à gauche de l'armoire.
  - [ ] Écrire shenmue/inputs/leave-room-3.json (gauche 10 appels, marche avant 80 puis A), reprendre house-candidate-2.state pendant 240 appels et conserver house-candidate-3.state avec sa capture et logs/plan-7.3-house-3.log ; nettoyer les variables temporaires après la commande.

- [ ] Conserver la reprise après l'animation de la porte.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 pour reprendre house-candidate-3.state sans entrée pendant 600 appels DebugOptimized instrumentés ; conserver states/house-hall.state, sa capture et logs/plan-7.3-house-hall.log puis restaurer les DLL et supprimer les instruments dans finally.

La porte conduit à la conversation automatique avec Ine ; house-hall.state conserve cette séquence, sans RTT dans les 600 appels.

- [ ] Conserver le retour au contrôle après la conversation.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 : reprendre house-hall.state pendant 3 000 appels, écrire inputs/house-dialogue.json avec A tous les 60 appels, conserver states/house-ready.state, sa capture et logs/plan-7.3-house-ready.log avec les compteurs RTT ; restaurer les DLL et supprimer les instruments dans finally.

house-ready.state contient Ryo contrôlable dans le couloir après la conversation. Le passage est terminé, sans RTT ; les instruments et DLL temporaires sont retirés.

- [ ] Préparer la traversée du couloir.
  - [ ] Écrire shenmue/inputs/house-turn-1.json (droite 20 appels puis marche avant 100), reprendre house-ready.state pendant 240 appels DebugOptimized sans fenêtre mesurée, conserver states/house-turn-1.state, sa capture et logs/plan-7.3-house-turn-1.log ; nettoyer les variables temporaires après la commande.

- [ ] Vérifier la porte accessible depuis la reprise du couloir.
  - [ ] Écrire shenmue/inputs/house-open-1.json (A au premier appel), reprendre house-turn-1.state pendant 600 appels sans fenêtre de FPS et conserver states/house-open-1.state, sa capture et logs/plan-7.3-house-open-1.log ; nettoyer les variables temporaires après la commande.

- [ ] Préparer l'autre direction du couloir depuis la reprise conservée.
  - [ ] Écrire shenmue/inputs/house-left-1.json (gauche 20 appels puis marche avant 180), reprendre house-ready.state pendant 240 appels et conserver states/house-left-1.state, sa capture et logs/plan-7.3-house-left-1.log ; nettoyer les variables temporaires après la commande.

- [ ] Préparer la traversée dans l'axe du couloir.
  - [ ] Écrire shenmue/inputs/house-forward.json (marche avant 180 appels sans rotation), reprendre house-ready.state pendant 240 appels et conserver states/house-forward.state, sa capture et logs/plan-7.3-house-forward.log ; nettoyer les variables temporaires après la commande.

- [ ] Conserver le déplacement au bout du couloir.
  - [ ] Écrire shenmue/inputs/house-forward-2.json (marche avant 600 appels), reprendre house-forward.state pendant 720 appels et conserver states/house-forward-2.state, sa capture et logs/plan-7.3-house-forward-2.log ; nettoyer les variables temporaires après la commande.

- [ ] Préparer la reprise avancée Skies fournie avec le rapport Flycast.
  - [x] Enregistrer la pièce jointe https://github.com/flyinghead/flycast/files/11996139/vmu_save_A1.zip dans session/sega/dreamcast/skies-of-arcadia/inputs/references ; vérifier son contenu avant extraction et conserver l'empreinte du fichier VMU PAL. Source : https://github.com/flyinghead/flycast/issues/1141 ; la présence de RTT reste à mesurer et n'est pas déduite du rapport.
  - [x] Modifier uniquement artifacts/emulation-cadence/Program.cs pour permettre l'activation explicite d'une VMU A1 par RML_BENCH_VMU_A1=enabled, avec les constantes de configuration SegaEmu existantes, sans changer l'absence de VMU par défaut ni les modes CPU/vidéo du banc. Reconstruire le banc Debug et DebugOptimized. Cette option sert uniquement à charger la sauvegarde de jeu dans la machine complète, sans modification de SegaEmu ou Chips.
  - [ ] Copier le fichier VMU dans un sous-dossier de travail isolé de la session Skies, démarrer le disque PAL avec la VMU A1 activée et conserver la reprise après chargement du jeu, ses entrées et captures. Ne remplacer aucune VMU de session existante ; qualifier ensuite les conversions avec les instruments 7.3.
    - [x] Créer rtt-worldmap/saves/vmu_save_A1.bin à partir de la référence vérifiée et inputs/title.json avec Start ; sauvegarder states/load-menu.state après 2 000 appels. La capture termine sur le ciel de l'introduction, pas encore sur le chargement.
    - [x] Écrire rtt-worldmap/inputs/title-2.json (Start tous les 120 appels), reprendre load-menu.state pendant 1 200 appels et conserver states/title-ready.state, sa capture et logs/plan-7.3-worldmap-title-2.log.
    - [x] Écrire rtt-worldmap/inputs/select-vmu.json (A au premier appel), reprendre title-ready.state pendant 120 appels et conserver states/select-save.state, sa capture et logs/plan-7.3-worldmap-select-vmu.log.
    - [x] Écrire rtt-worldmap/inputs/load-save.json (A au premier appel et au 60e), reprendre select-save.state pendant 600 appels et conserver states/worldmap-candidate.state, sa capture et logs/plan-7.3-worldmap-load-save.log. Le fichier proposé est North Ocean, disque 1, niveau 28 ; ne pas sélectionner une autre sauvegarde.
    - [x] Écrire rtt-worldmap/inputs/confirm-save.json (A au premier appel), confirmer Yes dans worldmap-candidate.state pendant 600 appels et conserver states/worldmap-ready.state, sa capture et logs/plan-7.3-worldmap-confirm-save.log.

- [ ] Mesurer la reprise avancée Skies avec les compteurs prescrits.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 : reprendre rtt-worldmap/states/worldmap-ready.state, VMU A1 activée, pendant 600 appels Debug Direct3D 11 WPF synchrone sans OIT, après 60 appels de chauffe ; instrumenter A=0939d65f9 et B=courant de façon identique. Écrire les compteurs, formats, durées et FPS dans le relevé existant ; lancer A/B/B/A seulement pour des conversions non nulles. Restaurer les DLL et le cache et supprimer les instruments dans finally.

La carte du monde déjà chargée produit zéro conversion dans ces 600 appels (528 images : 33,97 / 37,58 / 40,99 FPS). Le script a ensuite échoué sur un ancien nom de copie de capture ; l'image finale correcte et les compteurs sont présents, les DLL ont été restaurées. Aucun comparatif du writer n'est déduit de ce passage.

- [ ] Vérifier les conversions lors du chargement réel de cette même scène.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 pour reprendre rtt-worldmap/states/worldmap-candidate.state, confirmer Yes avec A au 100e appel après 60 appels de chauffe, puis poursuivre jusqu'à 1 200 appels en Debug. Corriger le nom de copie de capture pour reprendre le nom exact worldmap-candidate et 1200, sans toucher au banc. Appliquer les mêmes compteurs et durées aux variantes, écrire les résultats dans le relevé existant et ne lancer A/B/B/A que si des pixels RTT sont convertis ; restaurer et supprimer les instruments dans finally.

Le chargement puis la carte du monde produisent 1 128 images, 33,00 / 50,97 / 119,21 FPS et zéro RTT. Ce passage n'est pas présenté comme un gain du writer.

- [ ] Qualifier l'entrée dans la zone mentionnée par le rapport Flycast.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 : reprendre rtt-worldmap/states/worldmap-ready.state, avancer au manche vertical et au D-pad pendant 60 appels à partir du 100e, puis A au 200e pour entrer chez Gordo ; conserver states/bistro-after.state sur le premier passage et la capture après 1 200 appels Debug instrumentés. Reprendre le nom réel de la capture et la même séquence pour les deux variantes ; restaurer DLL/cache et supprimer les instruments dans finally.

Ce passage a changé la vue de caméra sans entrer dans la zone : 35,84 / 39,08 / 42,73 FPS et zéro RTT. Le manuel original distingue le D-pad (caméra) et le manche analogique (navigation du navire), https://www.digitpress.com/library/manuals/dreamcast/skies_arcadia.pdf ; la séquence suivante ne combine plus les deux commandes.

- [ ] Préparer l'approche au manche seul, conformément aux commandes du jeu.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 : écrire rtt-worldmap/inputs/bistro-entry.json avec manche avant pendant 360 appels à partir du 100e et A périodique dès le 200e, reprendre worldmap-ready.state pendant 1 200 appels, sauvegarder states/bistro-entry.state et la capture sous un nom distinct. Garder les mêmes compteurs, variantes et conditions de mesure ; restaurer DLL/cache et supprimer les instruments temporaires dans finally. Vérifier visuellement l'entrée effective avant de retenir cette reprise.

La capture plan-7.3-bistro-entry-qualification.png confirme Vyse dans Gordo's Bistro. Les 1 128 images donnent 28,11 / 35,50 / 57,28 FPS, mais toujours zéro requête, copie et pixel RTT ; ce n'est pas une mesure du writer. L'état bistro-entry.state et les entrées sont conservés. Les DLL et le cache sont restaurés, les instruments sont supprimés.

Référence VMU : archive SHA-256 3A15F81DB55998AA6006F4DB057D34A729923165CD1A4C0C60F916B7DEEF2D3A ; seul fichier extrait vmu_save_A1.bin, exactement 131 072 octets, SHA-256 EB25E3690AA2331DE51D00925CE137DF7F998375AA6F007C13FDFCEF03F4D63A. La copie de travail est isolée dans rtt-worldmap/saves. Le banc confirme explicitement segaemu_dreamcast_port1_slot1=VMU, effectiveHz=50 et effective.backend=PvrDx11Renderer. Les deux builds du banc ont zéro erreur et zéro avertissement. Aucun code de production n'est modifié pour cette préparation.

Contrôle du parcours existant : PvrRegisters.Write conserve le bit 24 de FB_W_SOF1 par le masque 0x01fffffc ; PvrRenderer le transmet à Rend.IsRtt avant le rendu. Le contrôle positif déjà exécuté écrit 0x01001000 par le bus de la machine complète, puis obtient une lecture et quatre pixels convertis. Aucune anomalie de masquage n'est établie par les passages commerciaux nuls ; aucun correctif de registre n'est ajouté.

- [ ] Distinguer une absence de demande RTT d'un contexte de rendu perdu avant le backend.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 et une copie instrumentée supplémentaire de PvrRenderer.cs : compter StartRender, le bit RTT au départ, les contextes RTT absents et les contextes RTT réellement mis en file. Rejouer worldmap-candidate.state avec confirmation après chauffe, écrire ces compteurs dans logs/plan-7.3-rtt-route.log avec ceux du backend ; restaurer la DLL et supprimer toutes les copies instrumentées dans finally. Ne modifier aucun registre ni la logique de file.

Le contrôle de parcours compte 495 StartRender et zéro bit RTT au départ, zéro contexte RTT absent et zéro contexte RTT mis en file. Le backend compte aussi zéro lecture. Sur ce passage précis, le jeu ne demande donc pas de RTT ; aucune perte de contexte RTT n'est démontrée.

- [ ] Qualifier la cinématique conservée avant le menu Skies.
  - [ ] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 pour reprendre rtt-worldmap/states/load-menu.state sans entrée pendant 9 000 appels DebugOptimized, avec les compteurs StartRender et backend ; ajouter les cycles du premier rendu et du premier départ RTT pour localiser une éventuelle fenêtre courte. Conserver states/intro-complete.state, sa capture et logs/plan-7.3-intro-route.log ; restaurer DLL/cache et supprimer les instruments dans finally. Ne déclarer aucun gain ni lancer de comparatif sur un compteur nul.

Qualification positive : la cinématique produit un départ RTT, mis en file et lu par le backend, sans contexte perdu ; 327 680 pixels convertis, masque de format 8 (1555). Premier rendu au cycle 8 004 988 096, premier RTT au cycle 43 887 078 144, soit vers le 8 972e appel après la reprise. CopyResource : 0,0007 ms ; Map : 3,127 ms ; conversion : 9,6142 ms, sur cette unique occurrence en DebugOptimized. Les 8 928 images donnent 83,65 / 183,54 / 295,64 FPS sur l'ensemble de la cinématique ; ce n'est pas un gain du writer.

- [x] Préparer la fenêtre courte contenant le RTT confirmé.
  - [x] Écrire rtt-worldmap/inputs/intro-pre-rtt.json sans entrée, reprendre load-menu.state pendant 8 700 appels DebugOptimized sans fenêtre mesurée et conserver states/intro-pre-rtt.state, sa capture et logs/plan-7.3-intro-pre-rtt.log ; garder VMU A1 activée et nettoyer les variables temporaires après la commande.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-7.3-rtt.ps1 pour comparer A=0939d65f9 et B=courant en A/B/B/A après qualification, sur intro-pre-rtt.state, 600 appels Debug dont 60 de chauffe, mêmes entrées et cache initial. Confirmer le transfert et ses pixels dans chaque passage, comparer PCM/image/cycles et écrire les FPS et les durées séparées ; restaurer DLL/cache et supprimer les instruments dans finally.

Le lot court est terminé. A/B/B/A convertit à chaque passage deux RTT, soit 655 360 pixels en 1555. PCM, PNG, compteurs d'émulation, cycles et identités (hors DLL/MVID Chips) concordent exactement. Durées de conversion : A 26,791 et 28,198 ms ; B 20,413 et 23,760 ms. Moyennes A 27,4945 ms, B 22,0865 ms ; baisse du coût de conversion observée de 19,67 %. Les FPS moyens A 34,65/35,62 et B 35,50/35,60 ne démontrent pas un gain global distinct de la dispersion. CopyResource et Map restent séparés dans le tableau. La qualification B préalable est exclue de ces moyennes. DLL/cache restaurés et instruments supprimés.

- [x] Vérifier les sentinelles sur toute la taille matérielle de VRAM.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs, RttValueWritersPreserveClippingStrideAndEveryVramSentinel : conserver tous les cas et valeurs attendues, remplacer la VRAM de fixture de 4 Kio par 8 Mio et réutiliser le tableau attendu entre les cas. Exécuter les 143 tests DreamcastMemoryTests en Debug et DebugOptimized et consigner les résultats ici, sans modifier la production.

Validation finale 7.3 : 143 tests passent en Debug et 143 en DebugOptimized, zéro échec. Les quatre formats comparent désormais chacun les 8 Mio de VRAM et toutes les sentinelles pour chaque combinaison de stride, clip et destination. Les deux tests machine du framebuffer ont également passé. Le lot RTT court a conservé 528 VBlank et 2 112 000 128 cycles mesurés par passage, 465 920 trames audio publiées, le PCM 728B6AB2FFC264E7AB09EAF583E0942C688E6F0D5619201CEC332E386734A384 et l'image 0C23DD0B1C4C092FD74C6040CE64637A0DBB262C3B3FF9A8213C1C22023FEB29. La capture finale montre la cinématique à l'intérieur du navire. La référence avant RTT, les entrées, la VMU source et les captures de chaque variante restent dans la session ; les instruments et DLL temporaires sont supprimés.

## Point 14.6 — Bornes YUV

- [x] Borner les écritures YUV sans changer les compteurs ou la temporisation.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrMemory.cs avec le diff 14.6 : passer explicitement le pas aux convertisseurs 8×8/384, garder la conversion directe contiguë sous verrou, convertir uniquement la tuile de 512 octets sur pile au rebouclage puis copier chaque rangée en un ou deux segments verrouillés. Conserver la progression de destination, TA_YUV_TEX_CNT, l'IRQ et le rejet du format d'entrée 512.
- [x] Vérifier les rangées, les protections et les paquets partiels.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs pour comparer les 8 Mio de VRAM après deux macroblocs aux motifs U/V et quatre quadrants Y distincts ; inclure une destination contiguë, fin−32 et fin−16 autorisée par le masque de registre, des paquets partiels de 32 octets et les deux textures protégées au début et à la fin de VRAM. Sauvegarder et restaurer l'état global et libérer la mémoire dans finally.
  - [x] Écrire les journaux plan-14.6-Debug.log et plan-14.6-DebugOptimized.log sous artifacts/emulation-cadence en exécutant les tests mémoire concernés, puis plan-14.6-machine.log avec les deux tests machine YUV SQ/DMA préexistants. Consigner les compteurs, IRQ et invalidations sans modifier leurs critères.

14.6 : les 151 tests mémoire passent en Debug et DebugOptimized, et les deux tests machine SQ/DMA passent en Debug. Les huit nouveaux cas couvrent les destinations 0x200, 0x7fffe0 et 0x7ffff0 avec les deux voies d'entrée, plus le rejet inchangé du format 512. Les 8 Mio et leurs sentinelles concordent après chacun des deux macroblocs ; les 11 premiers paquets ne changent ni VRAM, ni compteur, ni texture, ni IRQ. Le compteur passe à 1 après le douzième paquet et à 2 après le second macrobloc, avec l'IRQ uniquement à cette complétion. Les textures protégées au début et à la fin sont invalidées sur les pages effectivement touchées ; la texture de fin reste valide pour la destination contiguë 0x200. Le registre conserve bien fin−16 (alignement de huit octets), ce qui valide une rangée répartie sur les deux extrémités.

Le montage de test a été corrigé pour utiliser le type TCW existant et fournir temporairement un Sh4ContextData sur pile lorsque le contexte partagé n'est pas lié. Son adresse originale est restaurée dans un finally dédié ; aucun changement de contexte de production n'est ajouté. Tous les états YUV, PVR, Holly et interruption empruntés sont restaurés, les protections retirées et la VRAM libérée.

## Point 7.4 — Plages décodées et protégées

- [x] Aligner les limites du décodage planaire et de sa protection.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs dans Update : déterminer le chemin planaire avec ScanOrder et Pl32, utiliser stride/4 pour les rangées d'indices VQ et stride×bits/8 pour les autres ; borner aux rangées complètes disponibles, conserver Size tronqué jusqu'à ProtectVram et rejeter les textures twiddlées hors plage. Compiler Chips en Debug.
- [x] Exécuter les validations du point, dans leur ordre.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs pour vérifier le décodage VQ planaire partiel, les invalidations du codebook et des indices et le rejet twiddlé ; exécuter les tests mémoire en Debug et DebugOptimized.
  - [x] Modifier le même fichier pour vérifier l'invalidation du premier mip VQ situé sur une autre page que le dernier niveau ; exécuter les tests mémoire dans les deux configurations.
  - [x] Modifier le même fichier pour vérifier les empreintes des palettes PAL4/PAL8 sélectionnées et l'absence de changement des textures utilisant une autre palette ; exécuter les tests mémoire dans les deux configurations.

7.4, limites et protection : les décodeurs examinés utilisent des pointeurs contigus, sans masque VRAM lors de chaque lecture. Le décodage twiddlé hors plage reste donc rejeté ; aucune seconde zone de miroir n'est inventée. Pour le planaire, Size est borné au nombre de rangées réellement consommées puis transmis au ProtectVram existant avant restauration de la taille nominale. Le test VQ utilise un stride de 64 pixels : 24 octets d'indices restent disponibles, une seule rangée de 16 octets est décodée et LockBlock.End s'arrête à VRAM−9. Les pixels restants sont nuls. Les écritures séparées dans le codebook et les indices invalident la texture. Une écriture au début de VRAM n'ajoute pas de dépendance de miroir à la texture valide de fin de VRAM.

7.4, premier mip : le plus petit index VQ et le début du dernier niveau sont sur deux pages différentes. La protection existante commence bien au codebook et couvre ce premier index ; sa modification invalide le cache et le pixel 1×1 passe du blanc au noir après décodage. Aucun élargissement indépendant de la plage de protection n'est nécessaire dans ce cas. Les 153 tests mémoire passent en Debug et DebugOptimized après ce contrôle.

7.4, palettes : les deux cas PAL4/PAL8 modifient la RAM de palette par PvrRegisters.Write puis recalculent les empreintes. La palette sélectionnée devient périmée, celle de l'autre texture reste valide ; en PAL8, deux sélecteurs dont seuls les quatre bits bas diffèrent partagent correctement la même palette. Le comportement des textures de palette GPU est conservé sans créer de backend graphique ni exécuter de rendu. Tous les tableaux de couleurs, empreintes, registres et indicateurs empruntés sont restaurés.

Validation finale 7.4 : 155 réussites, zéro échec, en Debug et DebugOptimized (plan-7.4-palette-Debug.log et plan-7.4-palette-DebugOptimized.log). Aucune nouvelle mesure FPS ni recherche de scène n'est effectuée pour ce point.

## Point 21.1 — Petits mipmaps et Morton

- [x] Appliquer les changements fournis ensemble.
  - [x] Extraire le diff 21.1 dans artifacts/emulation-cadence/plan-21.1.patch, vérifier son application puis modifier uniquement PvrTextureConversion.cs, PvrTextureConversion.Contracts.cs et PvrTextureCache.cs selon ce diff ; supprimer le fichier patch temporaire après application.
- [x] Vérifier les conversions et le positionnement.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec les cas PAL4/PAL8 bruts et VQ en 1², 2², 4², 8², 8×1024 et 1024×8 : marqueurs de nibbles, coins et dictionnaires 0/255, oracle TwiddleSlow, pixels et sentinelles ; vérifier séparément les adresses et valeurs des onze niveaux SetMipmap. Exécuter ces tests en Debug et DebugOptimized.
  - [x] Créer temporairement tests/RetroMediaLab.Chips.Tests/SegaEmu/SmallMipGuard.Temporary.cs pour placer les entrées brutes de 1 ou 2 octets juste avant une page Windows inaccessible ; exécuter ce contrôle isolément dans les deux builds et écrire les journaux sous artifacts/emulation-cadence.
  - [x] Supprimer SmallMipGuard.Temporary.cs après utilisation et reconstruire les DLL de tests dans les deux configurations afin de retirer ce contrôle temporaire utilisant les API Windows externes.

21.1, contrôle demandé de fin de source : trois cas exécutés avec succès en Debug et DebugOptimized, PAL4 1×1 (1 octet), PAL4 2×2 (2 octets), PAL8 1×1 (1 octet), pour les sorties 16 et 32 bits. Chaque source finit immédiatement avant une page Windows PAGE_NOACCESS. Les pixels attendus sont contrôlés, les palettes empruntées restaurées et les deux pages libérées dans finally. SmallMipGuard.Temporary.cs a ensuite été supprimé ; les deux DLL de tests ont été reconstruites avec zéro erreur. Aucun autre test ni changement de production ajouté pendant ce contrôle.

## Point 7.5 — Reprise dans l’ordre demandé

- [x] Isoler la consommation TA avant la séparation des textures.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Vertices.cs : extraire la boucle de consommation des paquets dans DecodeDreamcastPackets(TaContext), sans réinitialiser _taCommand entre les passes et sans changer le catch TaParserException ; construire Chips en Debug.

7.5, première sous-tâche : boucle extraite sans changement des instructions consommées, de la continuité de _taCommand, du traitement TaParserException ou des appels texture. Compilation Chips Debug réussie : zéro erreur. La séparation effective des demandes texture appartient à la sous-tâche suivante et reste à réaliser.

- [x] Séparer les demandes texture du décodage TA.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Context.Contracts.cs pour porter les demandes ordonnées dans TaContext et leurs identifiants dans PolyParam ; modifier PowerVr2Ta.Vertices.cs pour enregistrer les demandes pendant le décodage puis les résoudre avant le tri de chaque passe ; construire le banc en Debug.

7.5, deuxième sous-tâche : demandes TSP/TCW/zone enregistrées dans la liste réutilisable du contexte TA, résolues dans leur ordre avant les opérations de tri/fusion. Les identifiants sont portés par PolyParam pour préserver les copies existantes de strips et sprites. Le chemin de réception Naomi 2 conserve _fetchTextures et sa résolution propre. Aucun chevauchement de threads activé. Build Debug du banc réussi : zéro erreur, journal artifacts/emulation-cadence/plan-7.5-build-Debug.log. La comparaison visuelle prescrite suit ; elle n’est pas encore validée.

- [x] Effectuer le relevé de séparation TA prescrit au 7.5.
  - [x] Créer artifacts/dreamcast-memory-validation/ta-skies-check et y enregistrer le journal et les captures du banc existant : Skies PAL premier combat conservé, D3D11 WPF synchrone, dynarec Debug, 300 appels de chauffe puis 600 mesurés ; reporter les compteurs, le PCM et les empreintes des captures dans le suivi sans modifier le texte du plan.

7.5, premier relevé courant demandé : Skies of Arcadia PAL, état interactive-reference-stage4.state (SHA256 DC4FE83EA8C62E57071471D994867CA35DB2578E892BC760FFF27138093FFDE3), D3D11 WPF synchrone, SH-4/ARM7 dynarec, DSP désactivé, Debug, 50 Hz. Après 300 appels de chauffe : 600 images et VBlank, 2 400 000 064 cycles SH-4, 529 408 trames audio par canal ; FPS min/moy/max 42,62 / 46,93 / 51,68. PCM CC784BA979B2780BD9EF0DF7BE1E9B51BAE8032AFAD71EE1C1A319D46F128420 ; PNG BE68B019AD58CC83D61309ABDD65BDB1A83B34D5E0FB97ACAACAAF211CB5E8BD. Journal et captures sous artifacts/dreamcast-memory-validation/ta-skies-check. Le savestate disponible n’est pas établi comme identique à l’ancien relevé inscrit au plan : ses compteurs audio/cycles et son PCM diffèrent. Aucune conclusion de gain ni validation d’égalité historique. La variante TA de HEAD avec les autres sources courantes, explicitement demandée ensuite, permettra la comparaison sur ce même état disponible.

- [x] Comparer la variante TA de HEAD prescrite.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-7.5-baseline.ps1 pour compiler les deux fichiers TA de HEAD dans artifacts/dreamcast-memory-validation/ta-skies-baseline/bin, restaurer immédiatement les sources courantes, exécuter le même état PAL et la même fenêtre que ta-skies-check, puis restaurer la DLL empruntée du banc dans finally ; conserver les résultats prescrits et supprimer le script temporaire après usage.

7.5, comparaison HEAD/courant sur l’état disponible : variante HEAD compilée dans ta-skies-baseline/bin avec les autres sources courantes ; les deux sources TA sont restaurées immédiatement après compilation et la DLL empruntée du banc est restaurée dans finally après l’exécution. Script temporaire supprimé. HEAD : 37,05 / 41,90 / 47,49 FPS ; courant : 42,62 / 46,93 / 51,68 FPS. Les deux passages donnent exactement les mêmes PNG BE68B019AD58CC83D61309ABDD65BDB1A83B34D5E0FB97ACAACAAF211CB5E8BD, PCM CC784BA979B2780BD9EF0DF7BE1E9B51BAE8032AFAD71EE1C1A319D46F128420, 600 images/VBlank, 2 400 000 064 cycles et 529 408 trames audio par canal. Aucune divergence de pixels sur cet état ; l’ancien rectangle de divergence du plan n’est donc pas reproduit ici. Pas de conclusion de gain sur une paire unique.

- [x] Réaliser les sous-tâches de restauration et d’héritage du 7.5 dans leur ordre.
  - [x] Restaurer src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs à HEAD, après conservation temporaire de la variante courante sous artifacts/dreamcast-memory-validation/ta-skies-inherited ; vérifier leur identité avec HEAD.
  - [x] Modifier ces deux fichiers en réappliquant la variante conservée : identifiants de demandes copiés avec PolyParam, résolution unique dans l’ordre et application à chaque polygone avant tri. Exécuter le relevé Skies PAL prescrit dans artifacts/dreamcast-memory-validation/ta-skies-inherited, puis supprimer les copies temporaires des sources.

7.5, restauration puis héritage : les deux sources TA ont été remises à HEAD (diff vide), puis la variante portant les identifiants a été réappliquée. Les copies temporaires de sources sont supprimées. Le passage ta-skies-inherited retrouve exactement le PNG, le PCM, les 600 images/VBlank, les 2 400 000 064 cycles et les 529 408 trames audio de HEAD. FPS 36,45 / 40,20 / 42,33. La comparaison valide l’identité fonctionnelle sur cet état, pas un gain de débit. Les anciennes valeurs inscrites au plan restent historiques ; le suivi conserve explicitement les valeurs réellement produites et l’identité de l’état courant.

- [x] Mettre le curseur de décodage dans le contexte TA.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs : porter la commande Dreamcast courante par TaContext, conserver une commande séparée pour la réception Naomi 2 et les resets hors contexte ; construire Chips en Debug.

7.5, curseur : commande Dreamcast portée par TaContext ; réception Naomi 2 et reset hors contexte conservent une commande séparée. La collecte est déjà portée par le contexte. Compilation Chips Debug réussie, zéro erreur, journal plan-7.5-cursor-build.log.

- [x] Exécuter la comparaison Sonic Chaos 0 demandée.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-7.5-sonic.ps1 : utiliser le même état Chaos 0 pour les variantes TA HEAD et courante, 300 appels de chauffe puis 600 mesurés, D3D11 WPF synchrone dynarec Debug ; conserver captures et relevés sous artifacts/dreamcast-memory-validation/ta-sonic-baseline et ta-sonic-current, restaurer la DLL du banc dans finally et supprimer le script après usage. Ce contrôle conserve le signal historique du savestate conformément à cette sous-tâche et ne sert pas de référence PAL 50 Hz.

7.5, Sonic Chaos 0 : HEAD 41,48 / 44,61 / 48,19 FPS ; courant 41,65 / 46,08 / 49,25 FPS, 600 images après 300 appels de chauffe, mêmes 600 VBlank, 2 400 000 064 cycles et 529 408 trames audio par canal. PNG commun B97EB94783363FD8891A523266FE451E36A3A489097779A8DA99EDBF743F41AF ; PCM commun A64F9D7CBA9EFE20082CC98A0AA44893148CBA778C3F6D24D293E9AC9707A8E6. Les identités effectives sont conservées dans ta-sonic-baseline/cadence.log et ta-sonic-current/cadence.log. Le fichier disponible porte des timings différents de l’ancien relevé du plan. DLL du banc restaurée, script temporaire supprimé. Identité fonctionnelle observée ; pas de conclusion de gain sur une seule paire.

- [x] Attribuer les champs de décodage Dreamcast au contexte.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Context.Contracts.cs pour porter couleurs de face/sprites, clip, liste courante et curseurs de sommets dans un état réutilisé par TaContext ; modifier PowerVr2Ta.Vertices.cs pour utiliser cet état, préserver la réception Naomi 2 et transmettre le clip entre contextes ; construire le banc en Debug.

7.5, état de décodage : couleurs de face et de sprites, clip, liste courante, curseur de polygone et fonction de sommet appartiennent maintenant à TaContext.Decode. Les tableaux sont réutilisés avec le contexte ; le chemin Naomi 2 garde son état séparé et le clip est transmis entre contextes Dreamcast sans remise à zéro supplémentaire. Le banc compile en Debug, zéro erreur, journal plan-7.5-context-build.log.

- [x] Relever le rendu après mise en contexte des champs.
  - [x] Créer artifacts/dreamcast-memory-validation/ta-skies-context et y enregistrer avec le banc existant le même passage Skies PAL que la référence courante : D3D11 WPF synchrone dynarec Debug, 300 appels de chauffe puis 600 mesurés ; reporter PNG, PCM, cycles et FPS dans le suivi et le relevé existants.

7.5, état TA mis en contexte : Skies PAL 50 Hz, Debug D3D11 WPF synchrone dynarec, 300 appels de chauffe puis 600 mesurés. 42,03 / 45,95 / 51,77 FPS ; 600 images/VBlank, 2 400 000 064 cycles, 529 408 trames audio par canal. PNG BE68B019AD58CC83D61309ABDD65BDB1A83B34D5E0FB97ACAACAAF211CB5E8BD et PCM CC784BA979B2780BD9EF0DF7BE1E9B51BAE8032AFAD71EE1C1A319D46F128420 identiques à la référence TA de HEAD sur l’état courant. Résultats sous artifacts/dreamcast-memory-validation/ta-skies-context.

- [x] Capturer les paramètres de chaque passe physique au début du travail TA.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Context.Contracts.cs pour porter RenderPass RegionSettings par contexte ; modifier PowerVr2Ta.Vertices.cs pour les lire dans Parse avant le décodage et les reprendre depuis chaque enfant, même après une passe vide ; conserver NewRenderPass pour Naomi 2 et construire Chips en Debug.

7.5, paramètres de région : chaque enfant TA reçoit ses paramètres de passe physique à l’entrée de Parse, avant le décodage et avant AllowRollback. La suppression d’une passe vide n’altère plus l’association de la passe suivante. Naomi 2 conserve NewRenderPass. Chips compile en Debug sans erreur (plan-7.5-regions-build.log).

- [x] Vérifier les trois régions et la passe vide prescrites.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec un flux TA à trois contextes, un contexte intermédiaire vide et un triangle dans le troisième ; vérifier les paramètres de tri, profondeur et partage de volumes, puis exécuter les tests mémoire Dreamcast en Debug et DebugOptimized.

7.5, trois régions : le test TaPhysicalRegionSettingsSurviveAnEmptyIntermediatePass construit trois contextes et un triangle brut dans le troisième. Deux passes sont conservées ; les paramètres propres à la deuxième région vide sont lus, ceux de la troisième (tri, absence de remise à zéro Z et partage des volumes) sont conservés. Les 181 tests mémoire Dreamcast passent en Debug et DebugOptimized. Les contextes créés et la VRAM sont libérés dans finally, les registres et le clip empruntés restaurés.

- [x] Protéger la publication et le réveil de la file TA.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Context.cs : admission de l’unique contexte sous FrameFinishedMutex, publication Volatile.Write et lecture Volatile.Read ; attendre de nouveau tant que la file est occupée, recycler avant de publier sa libération et réveiller le producteur ; conserver la politique de saut et traiter FinishRender(null) comme demande de sortie ; construire Chips en Debug.

7.5, file TA : admission et attente sous FrameFinishedMutex, publication Volatile.Write et lecture Volatile.Read. FinishRender recycle avant de publier la libération ; la condition est réévaluée après réveil et FinishRender(null) conserve le contexte consommé en vol tout en réveillant le producteur pour lui faire abandonner son attente. Capacité et sauts de trames inchangés. Build Chips Debug réussi sans erreur.

- [x] Vérifier consommation et demande de sortie de la file TA.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec deux scénarios : producteur bloqué jusqu’à FinishRender(contexte), puis admission du suivant ; producteur bloqué puis abandon via FinishRender(null). Rejoindre le thread créé, retirer et libérer les seuls contextes créés par le test, restaurer les paramètres empruntés ; exécuter les tests mémoire en Debug et DebugOptimized.

7.5, file TA : les deux scénarios TaProducerWaitsForRecyclingOrExit confirment l’attente du second producteur, son admission après consommation, puis son abandon après FinishRender(null), sans second consommateur. Les 183 tests mémoire passent en Debug et DebugOptimized. Les threads sont rejoints ; seuls les contextes créés sont retirés du pool puis libérés et les paramètres globaux empruntés sont restaurés, y compris le signal rollback.

- [x] Consigner le contrôle multipasse final demandé au 7.5.
  - [x] Modifier docs/emulation/dreamcast-suivi-validation.md avec les paramètres obtenus par le test à trois contextes, les résultats des contrôles existants de paquets 64 octets, transparence et YUV SQ/DMA ; exécuter ces seuls tests directement concernés, puis construire le banc et enregistrer le rendu Skies PAL final dans artifacts/dreamcast-memory-validation/ta-skies-final. Conserver le chevauchement de décodage désactivé tant que les autres lecteurs VRAM ne sont pas validés.

7.5, rendu final après capture des régions et correction de file : Skies PAL 50 Hz, Debug D3D11 WPF synchrone dynarec, 300 appels de chauffe puis 600 mesurés. 47,75 / 52,66 / 56,37 FPS ; mêmes 600 images/VBlank, 2 400 000 064 cycles et 529 408 trames audio par canal. PNG BE68B019AD58CC83D61309ABDD65BDB1A83B34D5E0FB97ACAACAAF211CB5E8BD et PCM CC784BA979B2780BD9EF0DF7BE1E9B51BAE8032AFAD71EE1C1A319D46F128420 identiques à HEAD sur l’état courant. Le test multipasse valide les paramètres de la troisième région malgré la deuxième vide. Les cinq tests machine préexistants sur paquets TA 64 octets, transparence et YUV SQ/DMA passent. Aucun chevauchement de décodage supplémentaire n’est activé : la validation des autres lecteurs VRAM et de la palette en vol reste requise avant une telle activation. La préparation TA reste sur le thread propriétaire du backend.

- [x] Terminer les cas de géométrie explicitement cités par le 7.5.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs pour décliner le test multipasse existant avec un sprite translucide ou un volume de modification ajouté au triangle de la troisième région ; vérifier coordonnées, nombres de sommets et comptages des listes, puis exécuter ces cas en Debug et DebugOptimized.

7.5, géométries : les trois variantes du test multipasse (triangle seul, sprite translucide ajouté, volume de modification ajouté) passent en Debug et DebugOptimized. Les coordonnées complétées par la seconde moitié des commandes 64 octets et les nombres de sommets/listes sont vérifiés.

- [x] Vérifier les demandes texture et palettes entre listes, critère du 7.5.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec un backend de test sans GPU : deux strips translucides partageant une demande, suivies d’une liste opaque ; observer l’ordre des demandes et modifier la palette entre les deux résolutions. Vérifier l’héritage des textures par les strips et les valeurs de palette ; libérer le contexte et détacher le backend créé dans finally, restaurer les états empruntés, puis exécuter les tests mémoire en Debug et DebugOptimized.

Validation finale 7.5 : 186 tests mémoire réussis dans chaque build Debug et DebugOptimized. Le contrôle TaRequestsKeepListOrderPaletteChangesAndInheritedStripTextures résout la liste translucide avant la liste opaque malgré l’ordre de stockage des listes, n’émet qu’une demande pour deux strips héritées, affecte les bons objets texture et observe le noir puis le blanc après écriture du registre palette entre les deux résolutions. Les trois variantes de géométrie et les deux scénarios de file sont valides ; cinq tests machine préexistants ciblés sont aussi valides. Après correction du nettoyage si Thread.Start échoue, les deux cas de file sont à nouveau réussis dans chaque build. Les deux états de jeu comparés gardent images et PCM identiques à leur référence TA HEAD ; les valeurs historiques différentes du plan restent conservées sans être présentées comme reproduites. Aucun gain chiffré n’est conclu de passages uniques. Le chevauchement de décodage reste conditionné à la validation des autres lecteurs VRAM, sans activation supplémentaire ici.

Le 21.1 est enregistré séparément dans le commit 3ed6d5954. Les journaux plan-21.1-guard-Debug.log et plan-21.1-guard-DebugOptimized.log transcrivent les résultats déjà obtenus avant suppression du test temporaire ; aucun passage supplémentaire n’est revendiqué.

## Point 7.6 — Cadence SPG et présentation

- [x] Vérifier HBlank, VBlank et entrelacement après changement de géométrie.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs, PowerVrVBlankInterruptsLatchAndAcknowledgeIndependently : conserver les assertions initiales, changer à chaud hcount/vcount/entrelacement, vérifier le comparateur HBlank, les deux IRQ VBlank, leur acquittement séparé et l’alternance du champ dans les deux moteurs SH-4 ; exécuter les tests PowerVR du banc en Debug.

7.6, première sous-tâche : HBlank sur ligne 4, VBlank-in sur ligne 8, VBlank-out sur ligne 16, acquittement séparé des trois bits et alternance du champ vérifiés sur trois champs dans les deux moteurs SH-4 après changement de géométrie. Le premier essai utilisait par erreur hcount=2699, hors du champ de 10 bits : seule la donnée du test a été corrigée en 269. Les deux cas passent ensuite ; les 18 autres tests PowerVR du premier lot étaient déjà réussis. Aucun code de production modifié. Journal plan-7.6-scan-detail.log.

- [x] Vérifier ScheduleRenderDone par le scheduler SH-4.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs : enregistrer un rappel instrumenté dans le scheduler du contexte actif, appeler ScheduleRenderDone sans contexte, avec deux passes de 64+32 octets et avec une taille plafonnée ; vérifier 4096/459600/1500000 cycles, absence de rappel avant terme et jitter de 1 au premier cycle après échéance. Restaurer contexte actif et identifiant de rappel, libérer les allocations dans finally ; exécuter les tests mémoire en Debug et DebugOptimized.

7.6, deuxième sous-tâche : les trois délais ScheduleRenderDone sont vérifiés par le scheduler du contexte SH-4 actif : 4096 sans contexte, 459600 pour deux passes de 64+32 octets, 1500000 au plafond. Aucun rappel avant le terme ni à l’échéance exacte ; premier rappel un cycle après avec jitter=1, délai et horloge exacts. Les 189 tests mémoire passent en Debug et DebugOptimized. Les allocations de contexte et les identifiants empruntés sont restaurés/libérés dans finally. Le vrai rappel Holly est traité ensuite, comme prévu au plan.

- [x] Vérifier les trois IRQ du vrai rappel de fin de rendu.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs, dans le scénario SPG existant pour les deux moteurs : lancer STARTRENDER, vérifier les bits de fin de rendu immédiatement à zéro, les attendre après exécution du scheduler puis les acquitter indépendamment ; exécuter les deux cas Debug concernés.

7.6, troisième sous-tâche : STARTRENDER laisse les trois bits Holly à zéro pendant la commande ; leur livraison par le vrai rappel après exécution du scheduler et leur acquittement séparé sont validés en interpréteur et dynarec Debug. Journal plan-7.6-render-irq-Debug.log. Aucun remplacement du vrai rappel ni changement de temporisation de production.

- [x] Vérifier la reprise du champ et de la mesure pistolet.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs dans le scénario SPG existant : mettre une mesure pistolet en attente, capturer par DreamcastStateFiles, comparer une trame continue à sa reprise, vérifier champ, IRQ acquittées, mesure pendante et SPG_TRIGGER_POS ; exécuter les deux moteurs en Debug.

7.6, quatrième sous-tâche : le scénario existant sauvegarde un champ entrelacé avec une mesure pistolet pendante, via DreamcastStateFiles.Capture/Restore. Les deux moteurs restaurent le champ, les IRQ acquittées et la ligne de mesure pendante. La trame suivante retrouve exactement le champ, les trois IRQ SPG et SPG_TRIGGER_POS de la lecture continue. Les deux cas Debug passent (plan-7.6-scan-state-Debug.log).

- [x] Exécuter le scénario SPG et savestate dans les deux modes de rendu.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs : décliner le scénario existant en quatre couples SH-4/rendu, passer le mode au helper existant WithSyntheticBoot et vérifier son application avant et après restauration ; exécuter les quatre cas Debug.

7.6, cinquième sous-tâche : les quatre couples interpréteur/dynarec × rendu synchrone/multithread passent en Debug. Le scénario vérifie le mode effectivement appliqué avant et après restauration, les champs, les IRQ SPG et de fin de rendu, les acquittements et la mesure pistolet. Journal plan-7.6-render-modes-Debug.log. Le helper conserve le mode synchrone par défaut pour tous ses autres appelants.

- [x] Comparer les bornes de livraison SPG entre modes de rendu.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs, dans le test existant de géométrie SPG : conserver les assertions de fréquence et comparer six sondes du scheduler autour des lignes 4/8/16, en synchrone et multithread pour chaque moteur SH-4 ; vérifier les cycles et les masques Holly identiques, désinscrire les rappels créés dans finally et exécuter les deux cas Debug.

7.6, sixième sous-tâche : deux tests Debug réussis, un par moteur SH-4, comparent chacun six sondes en rendu synchrone puis multithread. Les sondes encadrent les lignes 4, 8 et 16 avec une marge de 449 cycles autour des échéances ; elles relèvent l’horloge du scheduler et les bits Holly. Les séquences de cycles concordent exactement entre les modes ; masques observés : 0, 0x20, 0x20, 0x28, 0x28, 0x38. Le rappel contrôle aussi horloge écoulée = délai demandé + jitter. Les rappels sont désinscrits dans finally. Journal plan-7.6-scan-boundaries-Debug.log.

Validation finale 7.6 : les six sous-tâches sont réalisées. Les arrondis entiers, les échéances et le jitter de production ne sont pas modifiés. Les 189 tests mémoire passent dans les deux builds ; quatre combinaisons CPU/rendu valident la reprise du champ, de la mesure pistolet et des IRQ ; les deux comparaisons de sondes valident l’identité temporelle entre modes. Aucun benchmark supplémentaire ni modification de production dans ce point.

## Point 8.1 — Producteur SH-4 persistant

- [x] Créer le producteur par génération prescrit.
  - [x] Créer src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Vblank.Producer.cs : thread permanent, signaux demande/arrêt, générations requested/completed, une seule demande en vol, propagation ExceptionDispatchInfo, réveil du consommateur dans finally et fermeture avec annulation/jonction/libération des signaux sans jonction du thread courant ; construire SegaEmu en Debug. Le callback Run existant conserve la restauration du contexte et de l’arrondi déjà faite par les deux exécuteurs SH-4.

8.1, première sous-tâche : DreamcastVblankProducer créé ; une seule génération demandée à la fois, publication completed par Volatile.Write, erreurs capturées par ExceptionDispatchInfo, réveil dans finally, Drain et fermeture avec annulation puis jonction. La fermeture depuis son propre thread reporte la libération des signaux à sa sortie. SegaEmu compile en Debug sans erreur (plan-8.1-producer-build.log). Le raccordement n’est pas encore validé.

- [x] Raccorder le producteur au cycle de vie existant.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs : réutiliser le producteur dans RenderVblankBudget, propager les erreurs des deux côtés, fermer le producteur avant pause/arrêt/libération et drainer avant reset/chargement/changement de mode ; préserver SingleFrame et le rendu synchrone ; exécuter les tests PowerVR du banc en Debug.

8.1, deuxième sous-tâche : RenderVblankBudget soumet une génération au producteur réutilisé puis consomme la file jusqu’à son achèvement ; le résultat est joint et l’erreur producteur est propagée, ou agrégée avec une erreur du consommateur. Stop ferme aussi un producteur présent en état Error/Loaded, la terminaison le ferme avant libération et Reset/LoadState le drainent. Les chemins SingleFrame et synchrones restent en place. SegaEmu compile en Debug ; les 23 tests PowerVR du banc passent (plan-8.1-power-vr-Debug.log).

- [x] Vérifier réutilisation et pauses du thread.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs, scénario existant DreamcastFramesFollowTheScanGeneratorAndDrainAica : activer le rendu multithread, vérifier la même instance et le même identifiant de producteur entre VBlank, puis deux cycles pause/reprise avec fermeture effective de chaque thread ; exécuter interpréteur et dynarec en Debug.

8.1, troisième sous-tâche : les deux moteurs passent le scénario existant en rendu multithread. La même instance de producteur et le même identifiant de thread sont conservés sur huit VBlank. Deux pauses, séparées par une reprise, ferment réellement chacun des deux threads ; une pause répétée reste sans thread vivant. Audio et nombre de VBlank du scénario initial conservés. Journal plan-8.1-thread-reuse-Debug.log.

- [x] Vérifier la propagation de l’exception du producteur.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs pour ajouter au scénario existant un troisième cas injectant une exception dans le callback Run du producteur, en conservant ses callbacks existants d’annulation/réveil ; vérifier que RunFrame relaie le même objet exception, que le thread est mort et que le champ du producteur est détaché avant retour ; exécuter les trois cas Debug, sans ajouter de point d’injection au code de production.

8.1, quatrième sous-tâche : les trois cas du scénario passent en Debug. Le cas injecté utilise les callbacks existants d’annulation/réveil et un Run qui lève une exception déterminée, sans modifier la production pour le test. RunFrame relaie ce même objet ; le thread est mort et le champ du producteur est nul avant le retour. Journal plan-8.1-producer-errors-Debug.log.

- [x] Comparer la tâche par trame au producteur permanent.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-8.1-ab.ps1 pour construire Dreamcast.Emulator.cs de HEAD dans artifacts/dreamcast-memory-validation/vblank-producer-ab/old et la version courante dans new ; restaurer les octets de production immédiatement après la compilation de référence, construire un seul banc et vérifier les empreintes Chips/App/banc inchangées.
  - [x] Exécuter avec ce script A1/B2/B3/A4 sur le même état Skies PAL 50 Hz, Debug dynarec D3D11 WPF multithread, 180 appels de chauffe puis 300 mesurés ; enregistrer run.log/final.png dans chaque dossier et comparer images, PCM, cycles et compteurs.
  - [x] Restaurer la DLL Sega empruntée du banc dans finally et supprimer le script temporaire après usage ; conserver les variantes et les résultats de référence prescrits et les reporter dans le suivi et le relevé FPS existants.

8.1, comparaison prescrite A/B/B/A terminée : A1 49,65 / 52,23 / 54,89 ; B2 51,23 / 53,15 / 55,15 ; B3 51,94 / 53,47 / 56,74 ; A4 51,87 / 53,55 / 55,22 FPS. Moyennes A 52,89 et B 53,31, sans gain démontré face à la variation des références. Les quatre passages retrouvent 300 images/VBlank, 1 199 999 808 cycles et 264 704 trames audio par canal, même PCM et même PNG. Les valeurs mesurées sont inscrites dans le relevé FPS. Sources de production restaurées immédiatement après compilation de la référence et DLL Sega du banc restaurée dans finally ; script temporaire supprimé. Les variantes old/new, run.log/final.png et empreintes des binaires communs sont conservés aux emplacements du plan. La première invocation de compilation avec -o et BuildProjectReferences=false avait déplacé le chemin attendu des DLL de référence : le script a été corrigé pour compiler dans la sortie normale puis copier uniquement la DLL de variante, sans modifier la production.

- [x] Terminer les critères RTT et erreurs des deux côtés explicitement demandés au 8.1.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs pour exécuter les deux contrôles RTT existants également en mode multithread avec le helper existant ; préserver les assertions de pixels et IRQ et la libération existante du cœur.
  - [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs, dans le cas d’erreur existant du producteur, pour vérifier aussi qu’une erreur d’annulation sur le thread consommateur n’empêche pas la jonction et la libération du producteur ; exécuter seulement ces scénarios concernés en Debug.

Validation complémentaire 8.1 : les sept cas directement concernés passent en Debug (plan-8.1-rtt-errors-Debug.log). Les deux tests RTT existants conservent leurs pixels et IRQ en synchrone et multithread. Le cas d’erreur vérifie aussi qu’une exception du callback d’annulation sur le thread appelant est relayée sans empêcher la jonction : la génération finit et le thread est mort. Aucun point d’injection ajouté en production.

Validation finale 8.1 : un seul worker par instance active, une demande Run par génération, contexte/arrondi restaurés par l’exécuteur existant, fermeture après pauses et erreurs vérifiée. Les changements de mode quittent le chemin du producteur, reset/chargement drainent le travail et la fermeture joint avant destruction des ressources. Le comparatif A/B/B/A est fonctionnellement identique sans gain de FPS démontré ; l’architecture demandée est conservée. Les détails et limites du protocole restent dans ce suivi et dans le relevé FPS, pas dans le texte original du plan.

## Point 8.2 — File des actions Dreamcast

- [x] Conserver la liste au repos et annuler les actions anciennes.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Thread.Runner.cs : retourner sous verrou si la file est vide, extraire le lot sous verrou puis l’exécuter hors verrou ; Term invalide la génération et vide la file sous le même verrou, et le lot extrait vérifie sa génération avant chaque action.
- [x] Vérifier réentrance et fermeture, comme prescrit.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs avec quatre tests ciblés : réenfilage depuis un autre thread pendant une action, fermeture d’une file non consommée, fermeture au milieu d’un lot extrait et absence d’allocation au repos. Joindre les threads créés dans finally et fermer le runner ; construire le module puis exécuter les quatre cas Debug.

Validation finale 8.2 : les quatre tests ciblés passent en Debug (plan-8.2-runner-tests-Debug.log). Le réenfilage depuis un autre thread durant une action est consommé au passage suivant, donc hors du verrou du lot courant. Term annule la file non extraite et les actions restantes du lot déjà extrait, sans rejouer ces actions après Init. Les 1024 passages à vide après chauffe n’allouent aucun octet sur le thread mesuré. Les threads de test sont joints dans finally. Le module compile en Debug sans erreur ; aucun benchmark FPS supplémentaire réalisé pour ce point.

## Point 8.3 — Présentation CPU empruntée

- [x] Faire écrire les backends dans la destination fournie.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrFrameOutput.cs, Direct3D11/PvrDx11Renderer.cs et Vulkan/PvrVulkanContext.cs : ajouter un fournisseur optionnel de tableau XRGB, conserver le point d’entrée propriétaire existant, accepter une capacité supérieure sans écrire après width×height×4 et refuser une capacité insuffisante ; préserver les finally de démappage et compiler Chips en Debug.

8.3, première sous-tâche : surcharge publique conservant ReadVideoFrame(out width,out height), plus fournisseur optionnel de destination. D3D11 et Vulkan écrivent exactement width×height×4 octets même si la capacité est supérieure ; une capacité insuffisante est rejetée. Les démappages restent dans finally et le chemin propriétaire conserve son allocation exacte. Chips compile en Debug sans erreur (plan-8.3-destination-build.log). Le raccordement au rappel de présentation suit, sans encore changer les consommateurs.

- [x] Proposer le rappel CPU synchrone et son repli propriétaire.
  - [x] Modifier src/RetroMediaLab.Emulation/Interfaces/IEmulationVideo.cs avec un délégué nommé ReadOnlySpan et un enregistrement optionnel par défaut ; modifier Dreamcast.Video.Output.cs pour réutiliser sa destination CPU et ne copier vers une trame propriétaire qu’en cas de refus ; modifier ManagedCore.Dreamcast.Video.cs pour proposer ce rappel après les chemins GPU et conserver le repli sans seconde capture. Construire le SDK requis puis SegaEmu en Debug.

8.3, deuxième sous-tâche : SDK et module Sega compilés en Debug sans erreur (plan-8.3-sdk-build.log et plan-8.3-callback-build.log). Le tampon est réutilisé après le retour synchrone ; un refus produit une copie propriétaire de la même capture. Le raccordement des abonnés reste la sous-tâche suivante.

- [x] Associer le présentateur emprunté à son seul abonné de repli.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Common/Services/Machine.cs : enregistrer le rappel et son abonné, autoriser l’emprunt uniquement si cet abonné est seul, revérifier sous verrou lors du rappel et conserver la publication propriétaire pour les autres abonnés. Modifier Machine.Commands.cs au seul point de publication pour utiliser le nouvel événement à accesseurs et détacher le rappel lors de la fermeture. Préciser le contrat dans IEmulationVideo.cs ; compiler SegaEmu en Debug.

8.3, troisième sous-tâche : module Debug compilé sans erreur. L’éligibilité compare le délégué complet à l’unique abonné associé ; un deuxième abonnement, même identique, force le chemin propriétaire. Le rappel revérifie cette condition sous le verrou des abonnements. Les scénarios de pixels et d’abonnements seront exécutés aux sous-tâches de tests prescrites.

- [x] Préserver la copie immédiate et la restitution du worker existant.
  - [x] Valider src/RetroMediaLab.VideoPresentation/Windows/Rendering/Emulation/Processing/SoftwareVideoFrameProcessingWorker.cs : SubmitBorrowed copie déjà dans ArrayPool avant son retour ; remplacement et suspension rendent le tampon en attente, ProcessPending le rend dans finally sauf transfert au résultat propriétaire IDisposable. Conserver cette implémentation existante sans réappliquer le patch ; construire App en Debug comme demandé.

8.3, quatrième sous-tâche : implémentation déjà présente conservée ; App Debug compile sans erreur (plan-8.3-app-build.log). Le résultat conserve la location lorsqu’il expose le même tableau, sinon le tableau de travail est rendu dans finally.

- [x] Raccorder le rappel au présentateur WPF.
  - [x] Modifier src/RetroMediaLab.VideoPresentation/Windows/Presenters/Emulation/Machine/MachineVideoPresenter.cs : enregistrer le rappel associé à VideoFrameReady, le détacher avec les rappels GPU, refuser si la surface WPF ne peut pas consommer le span, si le désentrelacement est actif ou si le ratio nécessite une disposition ; utiliser TryPresentBorrowed déjà présent dans WpfVideoSurface.cs et compiler App en Debug.

8.3, cinquième sous-tâche : App Debug compile sans erreur (plan-8.3-presenter-build.log). Le changement de machine et Dispose passent déjà par DisconnectSharedVideo, qui détache maintenant aussi ce rappel.

- [x] Conserver le transfert de propriété déjà présent dans le résultat WPF.
  - [x] Valider SoftwareVideoFrameProcessingWorker.cs et WpfVideoSurface.cs : TransferPixels compare l’identité du tableau XRGB ; CpuVideoFrameProcessingResult.Dispose rend uniquement la location transférée. WritePixels est protégé par finally et les résultats abandonnés sont libérés. Ces chemins existants sont conservés ; la compilation App Debug précédente les couvre.

- [x] Vérifier les trames empruntées en vol.
  - [x] Modifier tests/RetroMediaLab.Tests/Interface/EmulationViews/HiddenMachineRenderingTests.cs avec un test autonome du worker : deux soumissions empruntées successives de tailles différentes, source à offset non nul et pitch paddé, première trame conservée pendant la seconde, source réécrite après chaque soumission ; vérifier pixels, pitch et SourceFrame, puis libérer les résultats et le worker dans finally. Exécuter le groupe HiddenMachineRendering en Debug.

8.3, septième sous-tâche : les 10 tests HiddenMachineRendering passent en Debug (plan-8.3-hidden-tests.log). Le nouveau test conserve le premier résultat durant la seconde soumission et vérifie les deux tailles/pitchs, les pixels après réécriture de la source et les métadonnées SourceFrame sans pixels empruntés.

- [x] Conserver l’annulation des publications WPF déjà implémentée.
  - [x] Valider WpfVideoSurface.cs : SuspendPresentation et Dispose invalident la version puis appellent AbortPendingPublications ; chaque DispatcherOperation rend son résultat sur Completed/Aborted et le rappel dispose en finally. L’échange atomique du tableau interdit une double restitution. Les 10 tests HiddenMachineRendering précédents passent en Debug ; aucun second patch identique ajouté.

- [x] Comparer les pixels empruntés à la capture propriétaire du cœur.
  - [x] Modifier le scénario de scanout existant dans tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs pour comparer les pixels des deux chemins et vérifier qu’un refus conserve une trame propriétaire lisible après la capture suivante ; exécuter uniquement ce scénario Debug.

8.3, neuvième sous-tâche : le test de scanout D3D11 existant passe en Debug (plan-8.3-scanout-test.log). Image empruntée identique à la propriétaire, LatestVideoFrame nul après acceptation, repli sur refus et pixels du repli inchangés après une image différente. Le premier essai conservait l’ancien numéro de séquence dans l’attente du blanking ; l’attente compare maintenant la dernière capture intermédiaire, sans changer l’assertion matérielle.

- [x] Vérifier la politique des abonnés sur le scanout existant.
  - [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs : prolonger le scénario existant avec le wrapper Machine propriétaire du même cœur, un présentateur associé puis un second abonné ; vérifier emprunt, repli propriétaire, retour à l’emprunt et pixels identiques. Ajouter au helper existant le transfert explicite de propriété du cœur au wrapper pour qu’un seul propriétaire le ferme dans finally ; exécuter ce seul scénario Debug.

8.3, dixième sous-tâche : le scanout existant passe en Debug avec le wrapper Machine (plan-8.3-subscribers-test.log). Un seul abonné associé accepte l’emprunt ; un second impose LatestFrame propriétaire sans appeler le présentateur ; son retrait rétablit l’emprunt. Pixels identiques dans les trois cas, fermeture unique par le propriétaire dans finally.

- [x] Mesurer la paire WPF asynchrone prescrite.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-8.3-wpf-ab.ps1 pour adapter le Program.cs du banc unique : Application WPF explicite, sélection propriétaire/empruntée par variable, comptage des callbacks, allocations et pompage du dispatcher ; construire un seul binaire Debug puis restaurer immédiatement les octets de Program.cs dans finally.
  - [x] Exécuter ce binaire dans les deux modes sur Skies PAL 50 Hz, D3D11 WPF asynchrone rendu synchrone, 180 appels de chauffe puis 300 mesurés ; conserver relevés et PNG sous artifacts/dreamcast-memory-validation/wpf-borrowed-ab, comparer PCM/cycles/pixels et reporter les valeurs mesurées dans le suivi et le relevé FPS.
  - [x] Supprimer le script temporaire après usage ; conserver les résultats et le banc unique, sans autre campagne.

8.3, paire prescrite : propriétaire 37,94 / 39,21 / 41,86 FPS et 2 654 214 296 octets ; emprunté 36,95 / 39,03 / 42,34 FPS et 2 120 111 408 octets, 479 rappels acceptés sur 480 appels. Réduction d’allocation de 534 102 888 octets (20,12 %), sans gain de FPS démontré sur cette seule paire. Les deux passages conservent 300 images/VBlank mesurés, 1 199 999 808 cycles et 264 704 trames audio par canal. PNG commun 5534B51D75E220BB7B0D7605516A2EF8ACBE43C0749DC4DC1FF82E0D624FA287 ; PCM commun E3AE4C90161CC63EF6F23AB6E8FAB5F06CB1A2FDE0BB634A348F38D77BD20641. État courant identique aux contrôles récents ; les chiffres historiques écrits dans le plan restent distincts. Le banc appelle la surface directement ; le wrapper est couvert par le test précédent. Program.cs restauré immédiatement après compilation, ressources fermées dans finally, script supprimé.

- [x] Terminer les garanties de capture WPF du point 8.3.
  - [x] Modifier WpfVideoSurface.cs pour fournir une capture explicite clonée et figée, indépendante des WritePixels suivants ; prolonger le test existant SoftwareWorkerDropsPendingFrameAndResetsBeforeResuming dans HiddenMachineRenderingTests.cs avec une présentation empruntée, une capture lue après réutilisation et redimensionnement de la source, et comparaison des pixels. Conserver la restitution existante des résultats et exécuter le groupe HiddenMachineRendering en Debug.
  - [x] Modifier le test de scanout existant dans Dreamcast.Boot.Tests.Current.Core.cs pour vérifier par identité que le tableau privé de capture est réutilisé après chauffe et après refus, et que la trame publique de repli ne l’expose pas ; exécuter le scénario Debug.
  - [x] Modifier ce suivi et le relevé FPS avec les validations finales, confirmer la réutilisation des tableaux du chemin direct sans copie de restitution supplémentaire, puis cocher le point seulement si tous ses critères sont établis.

Validation finale 8.3 : le scénario scanout complet passe (plan-8.3-buffer-reuse-test.log) et conserve le même tableau privé entre capture empruntée et refus ; la trame publique de repli possède un autre tableau et reste lisible après la capture suivante. Sur le chemin synchrone accepté à dimensions stables, ReadPixels fournit ce tableau existant aux backends ; aucune nouvelle image plein écran n’est créée par ce chemin. Le worker copie dans une location immédiatement, puis la transfère au résultat sans copie lorsque le pipeline restitue une vue XRGB de ce tableau. La surface le rend après WritePixels/abandon ; les traitements qui créent leur propre image conservent leur tableau propriétaire. Les captures explicites WPF sont clonées et figées. Le test différé relit les couleurs initiales après remplacement par une image de dimensions différentes et après réutilisation de la source. Le groupe WPF passe ses 10 cas ; les erreurs, suspensions, remplacements et fermetures gardent les finally de restitution. Les mesures d’allocations globales ne constituent pas une mesure du temps propre du GC. Aucun bénéfice de FPS n’est affirmé sur cette paire. Les résultats restent ici et dans le relevé FPS ; le texte original du plan reste inchangé hors cases.

## Point 8.4 — Génération et contrat des publications

- [x] Préserver la génération de chaque soumission jusqu’à sa notification.
  - [x] Modifier src/RetroMediaLab.VideoPresentation/Windows/Presenters/Emulation/Machine/MachineVideoPresenter.cs : capturer la génération à la soumission CPU/GPU/empruntée, la transmettre à PresentOnUi et NotifyFrameCompleted, transporter génération et séquence avec la notification différée et vérifier de nouveau la génération sur le dispatcher ; incrémenter la génération sous le verrou du changement de machine et écarter les notifications dupliquées de la même séquence. Exécuter les 10 tests HiddenMachineRendering existants en Debug avant la sous-tâche suivante.

8.4, première sous-tâche : les 10 tests existants passent en Debug (plan-8.4-generation-tests.log). Le premier essai avait ajouté un verrou de surface dans la réception CPU : le test existant de masquage pendant un rendu GPU a détecté l’attente introduite. Cette modification a été retirée ; les champs gardent leur verrou existant et la notification emploie un verrou court distinct. Les abonnements capturent leur machine d’origine et sont détachés avec le même délégué, également associé au repli emprunté. Le couple génération/séquence reste attaché à la notification et une séquence déjà notifiée dans cette génération n’est pas notifiée deux fois.

- [x] Vérifier la substitution avant la présentation WPF.
  - [x] Modifier tests/RetroMediaLab.Tests/Interface/EmulationViews/HiddenMachineRenderingTests.cs : envoyer une trame de l’ancienne machine, remplacer celle-ci avant le traitement du dispatcher, envoyer la nouvelle trame et vérifier que seule cette dernière est présentée et notifiée ; vérifier aussi que la notification de la même séquence n’est pas doublée. Fermer la fenêtre et le présentateur dans finally ; exécuter les 11 cas Debug du groupe.

8.4, deuxième sous-tâche : les 11 cas passent en Debug (plan-8.4-machine-switch-tests.log). La trame 101 de l’ancienne machine, déjà reçue avant SetMachine, n’est ni présentée ni notifiée ; seule la 201 apparaît et sa notification n’est pas doublée. L’ancien abonnement est détaché et le nouveau reste unique.

- [x] Garder les métadonnées GPU hors des traitements logiciels.
  - [x] Modifier EmulationVideoPixelFunctions.cs pour valider la longueur et le pitch avant conversion ; conserver les gardes déjà présentes dans EmulationVideoSnapshotFunctions.cs. Modifier MachineVideoPresenter.cs pour n’alimenter l’historique et la file logicielle qu’avec des pixels valides, vider les champs périmés après une publication GPU/empruntée, et demander une capture à la surface si la capture hors affichage ne possède pas de trame logicielle. Prolonger le scénario de substitution existant avec des métadonnées entrelacées sans pixels et la capture de surface ; exécuter les 11 cas Debug.

8.4, troisième sous-tâche : les 11 cas passent en Debug (plan-8.4-metadata-tests.log). Les métadonnées entrelacées vides ne sont pas présentées comme des pixels, et le snapshot hors affichage est demandé à la surface. HasPixels valide le pitch minimal et la taille disponible ; les fonctions de snapshot possédaient déjà leur garde et restent inchangées. Les métadonnées continuent d’alimenter la cadence et les notifications.

- [x] Préserver l’acceptation après soumission de la copie GPU.
  - [x] Modifier src/RetroMediaLab.VideoPresentation/Windows/Rendering/Emulation/Surfaces/VeldridVideoSurface.cs : D3D11 marque la soumission réussie avant de rendre le mutex, journalise tout échec ultérieur de restitution/SwapBuffers et conserve true ; Vulkan conserve true après CopyTo même si SubmitCommands/SwapBuffers lève une exception. Garder les refus avant consommation et les nettoyages existants. Construire App en Debug.

8.4, quatrième sous-tâche : App Debug compile sans erreur (plan-8.4-gpu-status-build.log). Les refus avant consommation et les finally existants restent en place. Les échecs après soumission sont journalisés sans renvoyer false, ce qui empêche le cœur de recapturer cette même image en CPU.

- [x] Relever les trois présentations GPU natives et leurs captures.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-8.4-native.ps1 pour adapter le banc unique : refuser une seule publication pendant la chauffe, vérifier le repli propriétaire, garder la mesure native sans repli, capturer l’image GPU puis soumettre une dernière image avant fermeture immédiate. Construire Debug et restaurer Program.cs dans finally.
  - [x] Modifier ce seul script temporaire pour préserver le contexte WGL du cœur avant la création de la surface et le rétablir après window.UpdateLayout dans le banc STA. Le premier passage OpenGL perd ce contexte lors de BuildWindowCore, sur ce thread partagé par le banc ; ne pas modifier la production pour ce problème de raccordement du banc. Reprendre uniquement OpenGl, les résultats Vulkan déjà valides restent conservés.
  - [x] Exécuter Direct3D11, OpenGl et Vulkan sur Skies PAL 50 Hz avec 180 appels de chauffe et 120 mesurés ; écrire les journaux et PNG sous artifacts/dreamcast-memory-validation/gpu-native-close et reporter les résultats dans ce suivi et le relevé FPS. Conserver un éventuel échec de dépendances D3D11 pour la sous-tâche suivante, sans le contourner ici.
  - [x] Supprimer le script temporaire après usage en conservant les résultats ; la disposition privée D3D11 reste la sous-tâche suivante.

8.4, cinquième sous-tâche : OpenGl 45,96 / 46,28 / 46,60 FPS ; Vulkan 50,13 / 52,92 / 56,05 FPS. Chacun présente 120 images GPU, zéro image CPU mesurée, 120 VBlank et 479 999 744 cycles ; 105 472 trames audio par canal, même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Les captures GPU sont écrites dans les dossiers screenshots. Les deux journaux confirment un refus avant consommation avec repli propriétaire pendant la chauffe, puis une dernière soumission après le snapshot et avant fermeture normale. L’échec WGL initial du banc est conservé dans OpenGl/initial-context-failure.log ; seul le raccordement STA temporaire du banc a été corrigé. D3D11 s’arrête avec MissingFieldException Vortice.DXGI.AdapterDescription.VendorId dans le banc plat, comme décrit par la sous-tâche suivante. Program.cs restauré, script supprimé. La première recherche de fragment du script distinguait mal LF/CRLF : invocation corrigée sans changement de production.

- [x] Valider D3D11 avec le chargement privé du lanceur.
  - [x] Créer temporairement artifacts/dreamcast-memory-validation/gpu-native-close/private-bank : copier le lanceur existant et ses fichiers de démarrage, les dépendances du banc dans lib, lib/Veldrid et Dependencies du lanceur. Placer la DLL du banc comme point d’entrée lib/retromedialab.app.dll, sans nouveau projet ni modification de production ; utiliser ainsi le chargeur privé existant.
  - [x] Exécuter uniquement D3D11 avec les mêmes arguments et sondes que les deux autres backends ; écrire run.log et le PNG sous Direct3D11-private, reporter FPS, PCM, cycles, refus et fermeture dans ce suivi et le relevé FPS.
  - [x] Supprimer la copie temporaire dans finally après vérification de son chemin absolu ; restaurer le binaire du banc unique depuis Program.cs restauré après les contrôles.

8.4, sixième sous-tâche : D3D11 privé termine à 58,79 / 58,93 / 59,07 FPS, 120 images GPU et zéro CPU mesurée, 479 999 744 cycles, 120 VBlank et 105 472 trames audio par canal. Même PCM que Vulkan/OpenGL. PNG D436AE0A938CD46D7EB27B236AF47B7A06A18F4FA037BC5E97570B0B7BB3D55B, sous Direct3D11-private/screenshots ; run.log confirme le repli propriétaire sur refus pendant la chauffe, le snapshot GPU et la dernière soumission avant fermeture. La copie utilise le chargeur privé existant du vrai lanceur, sans nouveau chargeur ni modification de production. L’invocation initiale directe du .exe GUI n’attendait pas sa sortie ; elle a été arrêtée et son processus de test fermé avant nettoyage. L’invocation corrigée par dotnet retromedialab.dll attend la fin, puis finally supprime la copie, dont l’absence est vérifiée. Le banc unique est reconstruit depuis le Program.cs original restauré.

Validation finale 8.4 : génération capturée à la soumission CPU/GPU et revérifiée avant présentation et notification ; source précédente détachée, notification de séquence non doublée. Les 11 tests ciblés passent. Métadonnées sans pixels exclues des historiques/conversions logiciels et capture demandée à la surface. Les erreurs après copie soumise restent des publications acceptées et sont journalisées ; aucune seconde capture CPU de la même publication. Les trois backends ont vérifié un refus avant consommation avec repli propriétaire sur l’état de jeu repris, puis des présentations GPU, une capture et une fermeture après nouvelle soumission. Les compteurs de présentation restent distincts des cycles/VBlank/audio, identiques entre ces passages. Les timings et le cœur n’ont pas été modifiés. Les dépendances privées ont résolu l’échec du banc D3D11 plat ; pas de contournement dans le renderer.

## Point 9.1 — Lectures D3D11 vers WPF

- [x] Réutiliser les deux textures staging des écritures VRAM.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Renderer.cs : conserver une staging RTT et une staging framebuffer distinctes, recréer celle dont la description change, les libérer dans Term ; remplacer uniquement leurs allocations locales, en gardant CopyResource/Map synchrones, les copies par RowPitch et les Unmap en finally. Construire Chips en Debug.

9.1, première sous-tâche : Chips Debug compile sans erreur (plan-9.1-vram-staging-build.log). Deux ressources distinctes, comparaison de la description complète, remplacement de la ressource incompatible et destruction dans Term. La visibilité des écritures VRAM reste synchrone et les mappings sont toujours libérés dans finally.

- [x] Ajouter la copie directe de capture dans les conditions prescrites.
  - [x] Modifier PvrDx11Renderer.cs, TryMapFrame : copier FbTex directement seulement si dimensions identiques, rotation désactivée, BGRA UNORM, une sous-ressource et aucun MSAA ; conserver DrawCaptureTexture et son clear dans tous les autres cas. Construire Chips Debug puis exécuter le scanout synthétique entrelacé et son repli propriétaire existants. La comparaison en jeu avec trace du chemin reste la sous-tâche suivante.

9.1, deuxième sous-tâche : Chips Debug compile sans erreur (plan-9.1-direct-copy-build.log). Le scanout synthétique entrelacé, la comparaison des pixels empruntés/propriétaires, le refus et la sélection selon les abonnés passent dans le scénario existant (plan-9.1-direct-copy-scanout.log). Le quad et son clear restent le repli pour toute description incompatible. Le test ne prouve pas encore que la copie directe est utilisée en jeu ; cette preuve et les comparaisons normal/OIT appartiennent à la sous-tâche suivante, non cochée.

- [x] Comparer quad et copie sur le même état PAL.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-9.1-copy-ab.ps1 : instrumenter PvrDx11Renderer.cs avec un choix quad/copie fixé à la création du renderer et une trace de chaque chemin rencontré ; compiler Chips, restaurer immédiatement les octets du fichier dans finally, construire le banc unique et copier son binaire sous artifacts/dreamcast-memory-validation/d3d11-copy-ab/bin.
  - [x] Exécuter uniquement les quatre passages prescrits, D3D11 normal/OIT × quad/copie, sur Skies PAL 50 Hz en WPF Debug, 180 appels de chauffe et 120 mesurés. Conserver journaux/PNG, comparer les captures, le PCM et les cycles ; reporter les résultats dans ce suivi et le relevé FPS sans attribuer un gain à une seule paire.
  - [x] Supprimer le script et le dossier temporaire d3d11-copy-ab/bin après vérification des chemins ; conserver captures/relevés et restaurer le binaire Chips depuis la source non instrumentée.

9.1, troisième et quatrième sous-tâches : copie directe confirmée par CAPTURE_PATH,direct-copy dans les deux modes. D3D11 quad 43,96 / 46,36 / 49,03 FPS, copie 45,51 / 46,39 / 47,31 ; OIT quad 43,90 / 44,65 / 45,42, copie 40,94 / 42,10 / 43,32. PNG identiques par backend : 9397E6980113379394B31D7EE58B058BA3A3AE8D5F321E2CBD0A8C85B6B5030A en normal, A2299666F3449A4BD9D9BD9E102C1E0C68D6C7F051BD273E241B97B4379A5ACA en OIT. Les quatre passages retrouvent 120 images/VBlank, 479 999 744 cycles et 105 472 trames audio par canal, même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Une seule paire par backend : pas de gain démontré ni d’attribution certaine de l’écart OIT à cette modification. Sources restaurées immédiatement après compilation, dossier bin et script supprimés ; captures/relevés conservés aux emplacements prescrits.

- [x] Ajouter les deux slots FIFO de lecture D3D11.
  - [x] Modifier PvrDx11Renderer.cs : chaque slot possède staging, query Event, dimensions, séquence et timestamp ; mettre en file après CopyResource/End, sonder uniquement la tête avec GetData DoNotFlush et Map DoNotWait, conserver la tête sur WasStillDrawing, attendre seulement cette texture si le demandeur l’exige. Soumettre les commandes par Flush après End, sans flush dans le sondage : le WPF hors swapchain ne doit pas laisser ses deux slots dans un buffer D3D non soumis. Réutiliser la copie directe/quad existante et le fournisseur de destination, conserver la capture synchrone et libérer les deux slots dans Term. Construire Chips en Debug avant le raccordement des couches supérieures.

9.1, cinquième sous-tâche : Chips Debug compile sans erreur (plan-9.1-readback-slots-build.log). Deux slots en FIFO, descriptions et métadonnées indépendantes ; aucun retrait de la tête tant que GetData/Map indique une lecture non prête. Le mode wait mappe uniquement la staging de tête. Le chemin synchrone réutilise la même copie de lignes et garde son Unmap en finally. Les deux slots sont libérés dans finally de Term, y compris si une libération précédente échoue. Le raccordement n’est pas encore actif : les contrôles de séquence et de reset restent dans les sous-tâches suivantes.

- [x] Raccorder le chemin différé interne en gardant son activation explicite.
  - [x] Modifier PvrFrameOutput.cs pour sonder la tête puis mettre la nouvelle demande en file uniquement sur D3D11, en retournant les métadonnées de la tête terminée ; exposer son invalidation. Modifier Dreamcast.Video.Output.cs pour utiliser cette lecture seulement si elle est autorisée, conserver le span borné et créer le repli propriétaire depuis les pixels et métadonnées terminés. Modifier ManagedCore.Dreamcast.Video.cs pour porter une autorisation interne optionnelle, false par défaut. Construire Chips puis SegaEmu Debug ; le SDK étant inchangé, sa recompilation n’est pas nécessaire. Les interfaces publiques et l’activation WPF restent la sous-tâche prévue plus loin.

9.1, sixième sous-tâche : Chips et SegaEmu compilent en Debug sans erreur (plan-9.1-deferred-chips-build.log et plan-9.1-deferred-sega-build.log). Le chemin interne est opt-in, limité à D3D11 ; OpenGL/Vulkan conservent leur chemin existant. Une lecture non prête ne publie pas d’ancienne trame sous un nouveau numéro. Le refus du rappel produit la copie propriétaire de la trame terminée, avec ses métadonnées. Le passage au propriétaire synchrone ou au partage GPU invalide les demandes différées précédentes.

- [x] Invalider les demandes avant reset/restauration et vérifier leur identité.
  - [x] Modifier ManagedCore.cs avant DreamcastStateFiles.Restore et ManagedCore.Dreamcast.Lifecycle.cs après Stop et avant reset/rechargement pour invalider les lectures différées. Prolonger le scanout existant de Dreamcast.Boot.Tests.Current.Core.cs : première demande en file sans publication, rappel qui refuse la tête, pixels/numéro/timestamp exacts de cette première demande, copie propriétaire encore valide après la lecture suivante. Construire SegaEmu puis exécuter ce seul scénario Debug avant d’autoriser le différé dans WPF.

Le premier essai avait ajouté un contrôle SaveState/LoadState non demandé au scénario BIOS seul, dont la capacité SupportsSaveStates est désactivée. Ce contrôle ajouté a été retiré sans modifier la règle de production. Les assertions prescrites de pixels, numéro et timestamp du refus avaient passé avant cet appel ; elles sont toutes conservées. Les invalidations de production avant restauration/reset restent celles du plan.

9.1, septième sous-tâche : module Debug compilé et scénario scanout réussi (plan-9.1-invalidation-build.log, plan-9.1-deferred-sequence-test.log). La première demande n’appelle aucun présentateur immédiatement. Le premier refus restitue exactement les pixels et les métadonnées de cette demande, et sa copie propriétaire reste inchangée après la lecture suivante. Le rendu WPF différé n’est pas encore activé à ce stade.

- [x] Autoriser explicitement le différé sur la surface WPF asynchrone.
  - [x] Modifier IEmulationVideo.cs en conservant la signature existante et ajoutant une surcharge avec autorisation optionnelle ; modifier Machine.cs pour n’accorder cette permission qu’au seul abonné compatible. Modifier MachineVideoPresenter.cs pour la limiter au worker WPF asynchrone, machine courante, affichage actif et désentrelacement désactivé. Dans ManagedCore.Dreamcast.Video.cs, invalider sur le thread du cœur les lectures appartenant à un enregistrement de rappel remplacé. Construire SDK, SegaEmu et App Debug.

9.1, huitième sous-tâche : SDK, SegaEmu et App Debug compilent sans erreur (plan-9.1-deferred-sdk-build.log, plan-9.1-deferred-public-sega-build.log, plan-9.1-deferred-app-build.log). La signature précédente demeure disponible ; la nouvelle surcharge accorde une permission, sans imposer le différé aux implémentations qui gardent leur chemin synchrone. La permission vérifie le seul abonné et la surface WPF asynchrone courante. Les anciennes demandes sont invalidées par le thread producteur quand l’enregistrement du rappel change, sans manipuler le contexte D3D depuis le thread de la vue.

- [x] Mesurer coût et latence sur la paire A/B/B/A prescrite.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-9.1-deferred-ab.ps1 pour adapter le banc unique : WPF asynchrone identique, lecture synchrone/différée sélectionnée au lancement, compter les rappels réellement acceptés, mesurer allocations sur les 120 appels, temps vidéo et écart de séquence. Compiler Debug puis restaurer immédiatement Program.cs dans finally.
  - [x] Exécuter uniquement A1 synchrone, B2/B3 différés puis A4 synchrone sur Skies PAL 50 Hz, D3D11 sans OIT, rendu synchrone, 180 appels de chauffe et 120 mesurés. Conserver les captures et journaux sous artifacts/dreamcast-memory-validation/wpf-deferred-ab ; relever PCM/cycles/FPS/latence et distinguer les captures de séquences différentes dans le suivi et le relevé FPS.
  - [x] Supprimer le script et reconstruire le banc unique depuis Program.cs restauré ; aucun autre binaire instrumenté conservé.

9.1, neuvième sous-tâche : A1 38,31 / 38,64 / 38,97 FPS, 444 732 520 octets, 3,532 ms vidéo/trame ; B2 40,25 / 41,67 / 43,20 FPS, 418 024 840 octets, 2,022 ms ; B3 39,11 / 40,60 / 42,21 FPS, 427 400 928 octets, 2,261 ms ; A4 36,76 / 38,22 / 39,79 FPS, 454 889 400 octets, 3,553 ms. Moyennes A 38,43 et B 41,135 FPS (+7,04 % observés sur ce banc). Les quatre passages publient 120 images pour 120 VBlank et 479 999 744 cycles ; même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72, 105 472 trames audio par canal. Les synchrones finissent à la séquence 300 (délai 0), les différés à 299 (délai constant 1) : les PNG correspondent volontairement à des séquences différentes et ne sont pas déclarés identiques entre ces modes. Program.cs restauré, script supprimé et banc reconstruit. Le banc appelle la surface WPF directement : ces chiffres ne mesurent pas le présentateur complet de RML. La compilation initiale du script de mesure avait une collision de variable flags ; seule cette instrumentation temporaire a été corrigée.

- [x] Terminer les critères du paragraphe principal 9.1, avant sa validation.
  - [x] Modifier le scénario existant PowerVrInterlacedScanoutPublishesBothFields dans Dreamcast.Boot.Tests.Current.Core.cs : vérifier aussi les quatre bordures, mettre deux captures en file avec changement des dimensions hôtes entre elles, relire les deux dans l’ordre avec leurs dimensions/numéros/timestamps et vérifier qu’une troisième demande ne remplace pas la tête. Restaurer les dimensions et invalider les slots dans finally ; relever que le MSAA n’est pas actif dans ce scénario.
  - [x] Modifier le helper existant WithSyntheticBoot avec un rappel après la fermeture effective du propriétaire ; vérifier dans le même scénario qu’une sortie PvrFrameOutput fermée refuse les nouvelles lectures sans accéder à la surface détruite. Exécuter ce seul scénario Debug et reporter la preuve dans le suivi, sans nouvelle campagne de jeu.

Validation finale 9.1 : le scénario existant passe en Debug (plan-9.1-boundary-tests.log). Il conserve les deux champs entrelacés, vérifie les quatre bordures, puis les pixels et métadonnées des lectures différées. Deux slots simultanés gardent leurs dimensions propres malgré le doublement des dimensions de capture entre les mises en file ; la troisième demande est refusée sans remplacer la tête. Les deux lectures en attente sont relues dans l’ordre, la première conserve ses pixels et la seconde sa nouvelle taille. Le scénario confirme SampleDescription.Count=1 : pas de MSAA actif à tester sur ce chemin. Une demande demeure en file avant fermeture par le propriétaire ; après cette fermeture, PvrFrameOutput refuse les nouvelles demandes et retourne null pour la lecture synchrone. Les dimensions sont restaurées et les slots invalidés dans finally. Les ressources et dossiers temporaires prescrits sont supprimés, les savestates/captures/résultats sont conservés. Les timings RTT restent synchrones. Le gain A/B/B/A est propre au banc et s’accompagne d’une latence constante d’une trame, sans changement du PCM ni des cycles émulés.

- [x] Garantir la libération de toutes les nouvelles stagings même si une libération précédente échoue.
  - [x] Modifier PvrDx11Renderer.cs, Term : placer les deux textures staging RTT/framebuffer dans des finally imbriqués après l’invalidation des slots, pour que chaque nouvelle ressource possède sa libération garantie. Construire Chips Debug ; pas de nouveau scénario de jeu.

La compilation finale Chips Debug réussit sans erreur (plan-9.1-final-chips-build.log). Toutes les nouvelles ressources staging/query ont leur nettoyage en finally, même si une libération antérieure lève une exception.

## Point 9.2 — Deux slots D3D11 partagés

- [x] Transmettre les métadonnées et conserver deux imports côté surface.
  - [x] Modifier src/RetroMediaLab.Emulation/Interfaces/IEmulationVideo.cs : ajouter clé d’acquisition, emplacement et génération en propriétés de D3D11VideoFrame, toutes à zéro pour les offres existantes. Modifier src/RetroMediaLab.VideoPresentation/Windows/Rendering/Emulation/Surfaces/VeldridVideoSurface.cs : importer par emplacement et génération, réutiliser les deux imports, acquérir la clé transmise et restituer 0 ; attendre la fin GPU avant remplacement d’un import ou des cibles D3D11 redimensionnées, et libérer les deux imports en fermeture. Construire SDK et App Debug ; l’essai de bout en bout attend le raccordement producteur suivant.

9.2, première sous-tâche : SDK et App compilent en Debug sans erreur (plan-9.2-sdk-build.log et plan-9.2-imports-build.log). Deux imports conservés, remplacement après attente GPU et nettoyage des deux emplacements ; les offres antérieures restent à la clé/emplacement/génération zéro. La première compilation avait une faute dans le nom B8_G8_R8_A8_UNorm, corrigée dans cette modification.

- [x] Raccorder le producteur à deux slots tout en gardant le protocole ancien.
  - [x] Modifier PvrDx11Renderer.cs : remplacer l’unique texture partagée par deux slots possédant texture, cible, handle, génération et mutex ; proposer 0 → 1 → 0 au consommateur compatible, garder le slot zéro et la clé zéro pour l’ancien rappel. Reprendre la clé 1 uniquement si le consommateur ne l’a pas acquise ; attendre la restitution 0 avant remplacement/destruction. Ajouter à l’offre un acquittement d’acquisition réutilisé par slot, pour distinguer refus avant acquisition et exception après acquisition sans double restitution.
  - [x] Modifier PvrFrameOutput.cs, Dreamcast.Video.Output.cs, ManagedCore.Dreamcast.Video.cs, IEmulationVideo.cs, Machine.cs et MachineVideoPresenter.cs pour transporter cette offre et négocier explicitement le protocole compatible ; la surface Veldrid acquitte dès l’acquisition et rend 0 dans finally. Conserver les signatures précédentes et construire Chips, SDK, SegaEmu, App et le banc Debug avant les essais prescrits.

9.2, deuxième sous-tâche : les cinq builds Debug réussissent (plan-9.2-producer-{chips,sdk,sega,app,bank}-build.log). Deux slots avec génération monotone, acquittement réutilisé par slot et retour à 0 ; l’ancien protocole continue sur le seul slot zéro. Les remplacements et fermetures attendent la restitution GPU avant destruction. La signature Vortice ReleaseSync renvoie void et vérifie elle-même le résultat ; les appels CheckError ajoutés à tort ont été retirés avant la compilation réussie.

- [x] Mesurer les huit passages natifs prescrits avec le chargeur privé existant.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-9.2-keyed-ab.ps1 : adapter le banc unique pour choisir un slot ancien ou deux slots compatibles, compter les acquisitions par emplacement/génération et refuser le premier transfert de chaque slot uniquement en B2 pendant la chauffe. Construire Debug, restaurer immédiatement Program.cs et créer une copie temporaire utilisant le vrai lanceur et ses dépendances privées Veldrid.
  - [x] Exécuter A1/B2/B3/A4 pour D3D11 normal puis OIT sur le même état Skies PAL 50 Hz, 180 appels de chauffe et 120 mesurés. Vérifier les réutilisations après refus, l’absence de repli CPU pendant la mesure, PCM/cycles/PNG par backend et une dernière soumission avant fermeture ; écrire journaux et captures sous artifacts/dreamcast-memory-validation/d3d11-keyed-ab et les valeurs dans le suivi/relevé FPS.
  - [x] Supprimer copie binaire et script dans le nettoyage vérifié, puis reconstruire le banc original ; garder seulement les résultats prescrits. Les essais de redimensionnement et HandleDeviceLost restent la sous-tâche suivante.

9.2, troisième sous-tâche : D3D11 A1/B2/B3/A4 donnent 55,15 / 54,92 / 55,22 / 53,83 FPS moyens ; OIT 56,83 / 53,41 / 50,97 / 52,40. Les références OIT varient de 56,83 à 52,40 ; aucun gain de débit ni régression attribuable n’est établi sur ce lot. Les huit passages produisent 120 images GPU et zéro CPU pendant la mesure, 479 999 744 cycles et 105 472 trames audio par canal, même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Captures concordantes dans chaque backend : D436AE0A938CD46D7EB27B236AF47B7A06A18F4FA037BC5E97570B0B7BB3D55B en normal, CD7578A510E513FA1F446890F8CA15D331D221E5585FBE7D5E84027A693A541B en OIT. B2 refuse les deux premiers transferts, puis compte 149/148 acceptations par slot ; B3 compte 150/149. Les A restent sur le slot zéro. Les huit processus se ferment après une dernière soumission après snapshot. Sources restaurées après compilation, copie privée et script supprimés ; le banc original est reconstruit avant l’essai suivant.

- [x] Valider les redimensionnements et reproduire l’arrêt après HandleDeviceLost.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-9.2-keyed-lifecycle.ps1 pour instrumenter le banc unique : dimensions d’offre ×0,5, ×2 puis normales pendant la chauffe, restauration des champs hôtes après chaque capture ; déclencher HandleDeviceLost entre deux trames, relever backend/générations et vérifier si la publication reprend. Construire Debug, restaurer Program.cs dans finally, utiliser la disposition privée du lanceur et conserver journaux/captures sous d3d11-keyed-lifecycle, normal et OIT. Ne pas modifier le producteur avant ce constat.

Constat 9.2 : les deux backends acceptent les générations 1 à 8 et les dimensions 640×480, 320×240, 1280×960 puis 640×480. Le gestionnaire recrée PvrNoRenderer ; aucune nouvelle image GPU sur les cinq appels suivants. Journaux Direct3D11-before et Direct3D11Oit-before conservés.

- [x] Rétablir le backend précédent et terminer la validation prescrite.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Context.cs : mémoriser le type OIT avant Term, affecter explicitement la fabrique normale ou OIT après Init(true), puis initialiser ce backend. Construire Chips Debug et réexécuter le même script avec -Phase after.
  - [x] Supprimer artifacts/emulation-cadence/plan-9.2-keyed-lifecycle.ps1 et reconstruire le banc original après restauration de Program.cs ; conserver journaux et captures.

Validation finale 9.2 : les backends PvrDx11Renderer et PvrDx11OitRenderer reprennent après le déclenchement logiciel de HandleDeviceLost, avec générations 9/10. Chacun publie 60 images GPU sur 60 appels, zéro CPU, 239 999 872 cycles et 52 736 trames audio par canal ; PCM commun 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. FPS moyens : 53,99 normal et 60,65 OIT ; ce contrôle de reprise n’est pas un comparatif de gain. Redimensionnements acceptés sur les deux emplacements. Aucun reset réel du pilote ni du périphérique consommateur n’est revendiqué. Program.cs restauré, binaires privés et script supprimés ; banc original reconstruit sans erreur. Résultats sous artifacts/dreamcast-memory-validation/d3d11-keyed-lifecycle.

## Point 9.3 — Lecture OpenGL XRGB puis PBO, dans cet ordre

- [x] Réaliser la première sous-tâche XRGB directe.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGl.cs pour déclarer BGRA, les états pack/PBO/FBO/viewport requis ; modifier PvrGlesDraw.cs pour lire directement dans le buffer XRGB fourni, choisir BGRA desktop ou RGBA GLES à l’initialisation de la capture, permuter en place seulement en GLES et forcer X=255. Garder la lecture RGB et restaurer les états GL dans finally.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrFrameOutput.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Video.Output.cs pour router OpenGL normal/OIT vers la lecture XRGB ; construire Chips et SegaEmu Debug. La comparaison RGB/XRGB prescrite sera l’étape suivante, sans PBO ajouté avant elle.
- [x] Réaliser uniquement les contrôles RGB/XRGB prescrits avant les PBO.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-9.3-xrgb.ps1 : instrumenter Program.cs pour choisir RGB ou XRGB par variable d’environnement et vérifier une mire asymétrique sur un framebuffer GL créé par le test, avec restauration des objets empruntés dans finally. Construire un unique binaire Debug, restaurer Program.cs immédiatement, puis exécuter les quatre passages Skies PAL WPF synchrones, 180 appels de chauffe et 120 mesurés. Conserver PNG/PCM/cycles/FPS sous artifacts/dreamcast-memory-validation/gl-xrgb-ab ; supprimer script et copie binaire et reconstruire le banc original après l’essai.

9.3, XRGB : Chips et SegaEmu compilent en Debug. Mire 4×4 rouge/vert/bleu/jaune : canaux et orientation corrects, X=255, pack/FBO/viewport restaurés. Le premier lancement du test avait confondu le champ Instance de PvrGlCache avec une propriété ; invocation corrigée sans changement de production. Même binaire pour les quatre passages Skies PAL 50 Hz, 180 appels de chauffe puis 120 mesurés. OpenGL RGB : 48,71 / 49,90 / 51,15 ; XRGB : 53,11 / 55,13 / 57,30. OIT RGB : 43,07 / 45,79 / 48,88 ; XRGB : 51,22 / 51,75 / 52,29. Une seule paire par backend : aucun gain causal confirmé. Captures PNG identiques par backend (28360B1CF711F3D8F2C49BDB546C5E41B7C4C0F68CA218AFBE3C7BFC244A7220 en normal, 981B0C69D9B21356D2294D75F545F6D11EAFFC5CDFDF23809C7B8CCD91189F56 en OIT). Les quatre passages : 120 images/VBlank, 479 999 744 cycles, 105 472 trames audio par canal, PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Program.cs restauré, script et copie binaire supprimés, banc original reconstruit. Les PBO n’ont pas encore été ajoutés.

- [x] Réaliser la sous-tâche des deux PBO après la comparaison XRGB.
  - [x] Modifier PvrGl.cs pour détecter les fonctions desktop PBO/sync et exposer attente non bloquante, map et unmap ; modifier PvrGlesDraw.cs pour deux buffers FIFO réutilisés, fence et métadonnées par requête, lecture seulement de la tête prête, conversion XRGB en place et restauration du binding pack dans finally. Conserver la lecture synchrone sans ces capacités.
  - [x] Modifier PvrFrameOutput.cs pour router les requêtes différées OpenGL et leurs invalidations vers le renderer ; modifier PvrGles.cs et PvrGl4.cs pour libérer les deux PBO/fences avant destruction du contexte. Construire Chips et SegaEmu Debug. Le comparatif différé prescrit vient ensuite.

- [x] Réaliser le comparatif différé prescrit, sans autre campagne.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-9.3-pbo.ps1 : choisir lecture synchrone ou différée par paramètre du présentateur emprunté, utiliser la même surface WPF synchrone, compter les publications uniques, relever allocations et retard, comparer pixels/horodatages des séquences 220/221. Exécuter un passage par mode OpenGL normal/OIT sur Skies PAL 50 Hz, 180 appels de chauffe et 120 mesurés ; conserver journaux/captures dans gl-pbo-ab. Restaurer Program.cs, supprimer script et copie binaire, puis reconstruire le banc original.

9.3, PBO : deux buffers réutilisés FIFO, fence et dimensions/format/séquence/horodatage par requête. Seule la tête signalée est mappée ; timeout garde la tête, et la file pleine refuse une nouvelle requête. Map/unmap et restauration du PBO dans finally. Les fences et buffers ainsi que la capture sont libérés dans le contexte propriétaire sur normal et OIT ; un échec d’enqueue retire sa fence avant propagation. Détection desktop uniquement ; les autres contextes conservent la lecture synchrone. Chips et SegaEmu Debug compilent. Le nettoyage final reconstruit Chips puis le banc original.

Validation PBO non terminée : le premier script avait inséré le présentateur dans une autre boucle portant le même texte ; ancre corrigée dans le script temporaire, sans modification de production. La référence OpenGL synchrone donne 46,59 / 46,78 / 46,96 FPS, 120 images/VBlank, 479 999 744 cycles et 105 472 trames audio par canal, PCM identique au comparatif XRGB. Allocations sur les 300 appels : 114 179 872 octets. Les séquences 220 et 221 portent respectivement 44 000 000 et 44 200 000 ticks ; empreinte des pixels commune 2159EB470F26C15CFFE13D8D8D7F87939C05E2256FF0177B717BB1A425DAE458.

Le passage différé retrouve ces mêmes pixels et horodatages, mais une fence non prête fait passer le retard de 1 à 2 appels pendant la mesure. L’assertion de retard constant échoue : aucune valeur FPS différée valide n’est déclarée, aucun gain conclu et aucune case de validation différée cochée. Le second contrôle a borné explicitement cette assertion à la fenêtre mesurée et confirme la variation ; il ne s’agit pas seulement de la chauffe. Les passages OIT du comparatif PBO n’ont pas été lancés après cet échec. La lecture non bloquante demandée conserve les requêtes en attente ; imposer un retard fixe malgré une fence non signalée nécessiterait d’attendre ou d’abandonner des publications. Ce changement de comportement n’est pas appliqué sans instruction. Program.cs restauré, script et binaire privé supprimés ; journaux/captures conservés sous gl-pbo-ab. La décision sur ce critère est demandée à l’utilisateur, sans passage au 9.4.

## Reprise du 9.3 — Consigne utilisateur du 3 décembre : lecture non bloquante

Le retard fixe d’un appel n’est plus un critère imposé par l’utilisateur. Conserver les tâches originales sans les reformuler ; cette décision et les nouvelles vérifications sont consignées ici. Aucun appel bloquant à la fence ne sera ajouté. Les mesures de récupération GPU, de mise à jour WPF et de rendu du compositeur restent distinctes. Les tâches nouvelles suivent le comparatif 9.3 ouvert ; aucun passage au 9.4 avant sa conclusion.

- [x] Terminer la comparaison non bloquante et les contrôles supplémentaires demandés.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGlesDraw.cs : généraliser la libération/invalidation à la longueur du tableau de PBO afin de comparer deux et trois slots avec le même code de production. Conserver deux slots par défaut à ce stade ; une exception de nettoyage ne doit pas empêcher la libération des autres slots.
  - [x] Créer temporairement artifacts/emulation-cadence/plan-9.3-pbo-comparison.ps1 : instrumenter le banc unique, comparer sync/2 PBO/3 PBO puis dans l’ordre inverse, sur les mêmes deux backends OpenGL et OIT, état Skies PAL 50 Hz, Debug dynarec, 180 appels de chauffe et 120 mesurés. Relever FPS, allocations, séquences uniques/contiguës et empreintes des pixels, horodatages audio/vidéo, occupation des slots et latence de récupération. Drainer uniquement les requêtes déjà soumises en fin de passage sans exécuter de nouvelle trame émulée ; une séquence perdue ou dupliquée invalide le mode.
  - [x] Ajouter au même script les contrôles à cadence réelle des modes sync/2/3 PBO : pomper le Dispatcher et relever séparément mise à jour bitmap WPF et CompositionTarget.Rendering, avec les timestamps audio. Ne pas assimiler un événement du compositeur à une mesure du scanout physique ni les timestamps PCM à une écoute réelle. Si une sortie audio hôte existante est utilisable, relever aussi sa file réelle ; sinon documenter explicitement la limite.
  - [x] Modifier docs/emulation/dreamcast-fps-apres-corrections-memoire.md et le présent suivi avec les mesures réellement obtenues et la comparaison deux/trois buffers. Choisir le mode différé seulement si son bénéfice est reproductible et si l’ordre, la fidélité et la latence sont acceptables ; garder la lecture synchrone sinon. Modifier uniquement le raccordement concerné dans Dreamcast.Video.Output.cs/ManagedCore.Dreamcast.Video.cs si ce choix l’exige, sans modifier les timings invités.
  - [x] Restaurer Program.cs dans finally, supprimer le script et les binaires privés après utilisation, conserver captures/journaux, reconstruire le banc original et cocher le 9.3 uniquement après satisfaction des critères applicables avec la décision utilisateur ci-dessus. Commit du point terminé.

- [x] Garantir l’absence de perte à la saturation, conformément à la nouvelle demande.
  - [x] Modifier PvrGlesDraw.cs : supprimer l’abandon silencieux d’une demande quand les PBO restent tous occupés après tentative de lecture. Dans cette seule situation, conserver la capture courante dans une file CPU ordonnée et basculer cette file en lecture synchrone jusqu’à son invalidation. Lire d’abord les anciennes requêtes PBO, puis les captures CPU ; ne jamais attendre systématiquement une fence ni réordonner les timestamps. Ce repli de saturation peut bloquer dans glReadPixels, comme la voie synchrone déjà conservée, et doit être signalé explicitement. Les modes PBO usuels restent non bloquants.
  - [x] Ajouter au contrôle temporaire un cas de saturation explicite sur chacun des deux nombres de slots : remplir sans consommer, soumettre une demande supplémentaire, puis vérifier ordre, pixels et timestamps de toutes les demandes. Invalider après ce seul cas, sans nouvelle exécution de jeu ni nouveau benchmark global ; supprimer le code temporaire après usage.

- [x] Distinguer la surface WPF synchrone du chemin WPF asynchrone réellement autorisé dans RML, avant le choix final.
  - [x] Instrumenter temporairement WpfVideoSurface.UpdateBitmap uniquement dans une DLL de test : notifier séquence/horodatage après WritePixels via un rappel AppContext du banc. Restaurer immédiatement les octets source ; conserver la DLL installée intacte et supprimer la variante après usage.
  - [x] Modifier les seuls fichiers temporaires Plan93Probe.cs et plan-9.3-pbo-comparison.ps1 pour créer l’Application WPF possédée dans finally, utiliser le worker WPF normal et le présentateur emprunté existant, mesurer chaque bitmap réellement mis à jour puis l’événement du compositeur correspondant. Effectuer un passage sync/2/3 PBO par backend OpenGL normal/OIT à cadence réelle, même état et même fenêtre. Relever explicitement les coalescences propres au worker WPF, la file WASAPI et les limites de l’estimation de lecture audio. Fermer/join/libérer application, surface, worker, sortie audio et rappels en finally.

- [x] Corriger la famine de publication WPF mise en évidence par la vérification demandée de régularité.
  - [x] Modifier tests/RetroMediaLab.Tests/Interface/EmulationViews/HiddenMachineRenderingTests.cs : ajouter un cas autonome qui bloque le traitement de l’image 1, soumet l’image 2, puis exige les callbacks 1 et 2 dans l’ordre ; fermer le worker avant de libérer ses signaux dans finally. Vérifier ce cas avant/après la correction, sans campagne générale.
  - [x] Modifier src/RetroMediaLab.VideoPresentation/Windows/Rendering/Emulation/Processing/SoftwareVideoFrameProcessingWorker.cs : publier une image terminée même lorsqu’une autre attend, puis consommer la demande suivante sur le même worker ; conserver la coalescence des demandes non commencées et les contrôles de version de WpfVideoSurface. Garder _running vrai tant que la boucle possède le worker ; remettre l’état et libérer la demande pendante si le callback échoue. Cette correction commune vise le gel confirmé, pas une optimisation CPU spéculative du scaler.
  - [x] Relancer uniquement le groupe existant HiddenMachineRenderingTests puis les six passages WPF asynchrones sync/2/3 PBO avec la même instrumentation, état et fenêtre. Conserver les anciens résultats comme preuve du défaut et les nouveaux dans un dossier distinct ; ne pas refaire les douze mesures de récupération GPU, dont le chemin ne change pas.

Conclusion de reprise 9.3 : la décision utilisateur autorise le retard variable ; aucun critère original n’est réécrit. Les douze comparatifs de débit sont terminés, puis les six contrôles WPF synchrones, les six contrôles WPF asynchrones avant correction, les quatre cas de saturation courts et les six contrôles WPF asynchrones après correction. Les séries restent séparées : seules les vérifications directement affectées par la correction du worker ont été reprises. Les 299 images réellement produites (séquences 2–300) ont des pixels/timestamps identiques aux références synchrones sur tous les passages ; 120 publications pendant chaque fenêtre mesurée, 479 999 744 cycles et 105 472 trames audio par canal, même PCM. Aucun saut ni doublon dans la récupération GPU après drainage ; le premier appel sans image est commun à toutes les variantes.

Comparaison deux/trois PBO : deux restent le défaut de production. Gain observé du débit de capture/publication sur les paires aller/retour, pas de supériorité reproductible nette du troisième. En WPF asynchrone après correction, OpenGL sync/2/3 publie à 43,92 / 48,85 / 45,35 images/s ; OIT à 42,12 / 47,16 / 49,43. Un passage par mode à cadence cible 50 Hz : ne pas confondre ces nombres avec les FPS affichés ni déclarer tous les modes à vitesse réelle. La présentation logicielle conserve un coût de traitement important en Debug ; aucun changement spéculatif du scaler n’est ajouté ici.

Défaut WPF confirmé et corrigé à la source commune : le worker supprimait les résultats terminés tant que de nouvelles demandes arrivaient. Nouveau test autonome rouge avant correction, 12 tests ciblés verts après. Il publie maintenant les résultats terminés dans leur ordre, garde la coalescence uniquement pour les demandes non commencées et ne relâche pas son état running entre deux traitements. En cas d’exception du callback, la demande pendante est détachée et libérée. Les surfaces continuent de refuser les résultats de versions anciennes. Les contrôles WPF passent de 3–8 bitmaps à 177–201 mises à jour sur le passage complet. Les intervalles du compositeur restent irréguliers : environ 50–55 ms en moyenne dans la fenêtre mesurée ; la fluidité à 50 images réellement affichées par seconde n’est pas déclarée acquise.

Audio : la vraie sortie WasapiAudioOutput est démarrée et fermée dans les contrôles à cadence cible. L’identité du PCM et des timestamps invités est conservée. Les files audio, bitmaps et événements du compositeur sont relevés distinctement dans stages.csv. L’estimation de lecture déduite des échantillons en file exclut la file du périphérique/pilote ; aucun contrôle acoustique ni mesure physique du scanout n’est prétendu. Les valeurs et leurs limites sont détaillées dans dreamcast-fps-apres-corrections-memoire.md. La latence source PBO de 20–40 ms n’est pas présentée comme la latence totale WPF (environ 75–81 ms supplémentaires de récupération à bitmap, selon le passage).

Absence de perte à la saturation : le retour silencieux quand la file est pleine est retiré. Uniquement dans ce cas, une capture synchrone possédée est conservée derrière les demandes GPU anciennes ; les suivantes restent sur cette file jusqu’à invalidation. Ce repli peut attendre dans glReadPixels mais n’introduit aucune attente systématique de fence dans le parcours PBO. Quatre contrôles courts : 2 slots + 1 demande et 3 slots + 1 demande, normal/OIT ; toutes les images, pixels et timestamps sont restitués dans l’ordre et sans doublon. Les tableaux de slots sont libérés intégralement, quelle que soit la longueur testée.

Les changements supplémentaires sont justifiés par les critères explicites de la nouvelle demande : garantie de conservation à saturation et régularité WPF. Ils ne modifient ni les timings invités, ni SH-4/ARM7/AICA, ni les tâches originales du plan. La voie synchrone demeure disponible ; les présentateurs qui n’autorisent pas la lecture différée et les contextes incompatibles la conservent. Les captures non bloquantes restent activées seulement sur le parcours déjà explicitement autorisé par le présentateur.

Nettoyage : Program.cs et WpfVideoSurface.cs restaurés octet pour octet après instrumentation ; variante de DLL seulement dans le dossier privé du test, aucun hook laissé en production. Plan93Probe.cs et plan-9.3-pbo-comparison.ps1 supprimés ; bin et video-probe-bin temporaires supprimés. Les savestates, journaux, captures et relevés par étape sont conservés. Reconstructions finales SegaEmu et banc original effectuées en Debug.

## Point 9.4 — OpenGL natif, première sous-tâche

- [x] Étendre l’offre et le consommateur pour le retour d’une fence.
  - [x] Modifier src/RetroMediaLab.Emulation/Interfaces/IEmulationVideo.cs : ajouter emplacement, génération et rappel de remise de fence à OpenGlVideoFrame, en conservant le constructeur et les valeurs nulles/zéro des anciens appels. Le rappel true transfère la propriété de la fence au producteur ; false laisse sa destruction au consommateur.
  - [x] Modifier src/RetroMediaLab.VideoPresentation/Windows/Rendering/Emulation/Surfaces/OpenGlVideoSurface.cs : après une copie soumise, créer une fence dans le contexte partagé, flush et proposer son transfert. Garder glFinish si aucune remise compatible n’est possible ; supprimer la fence refusée dans finally après achèvement. Restaurer le contexte précédent dans tous les cas. Construire SDK et VideoPresentation Debug. La production à deux slots et les tests de bout en bout viennent ensuite, dans l’ordre du plan ; ne pas modifier encore la présentation CPU.

9.4, première sous-tâche : SDK et VideoPresentation Debug compilent sans erreur. Offre compatible conservant le constructeur ; le consommateur peut remettre une fence flushée au producteur. Si la remise est absente, indisponible ou refusée, glFinish et destruction locale restent garantis dans finally, puis le contexte producteur est restauré. L’import glFlush manquait à la première compilation et a été ajouté dans ce même fichier. Aucun essai natif supplémentaire n’est lancé avant le raccordement des deux slots producteur. Le 9.4 reste ouvert et non commité ; prochaine action : deuxième sous-tâche du plan, PvrGl/PvrGlesDraw/PvrFrameOutput/DreamcastVideoOutput.
- [x] Raccorder le producteur OpenGL à deux slots, deuxième sous-tâche du 9.4.
  - [x] Modifier PvrGl.cs pour détecter et exposer glWaitSync et l’achèvement final ; modifier PvrGlesDraw.cs pour deux framebuffer/textures partagés, générations monotones, rappel de retour possédé par slot et attente GPU avant réécriture. Au remplacement/arrêt seulement, attendre l’achèvement avant destruction ; libérer toutes les fences et textures dans finally. Garder la capture CPU/PBO distincte et la voie ancienne sans rappel de retour.
  - [x] Modifier PvrFrameOutput.cs et Dreamcast.Video.Output.cs pour transporter texture, fence prête, slot, génération et rappel de retour via une offre typée compatible avec l’ancienne surcharge. Construire Chips, SDK, SegaEmu et le banc Debug avant les validations natives prescrites. Aucun changement de cycles, audio, OIT ou présentation CPU à cette étape.

- [x] Réaliser le contrôle natif de changement de backend du 9.4.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan94NativeProbe.cs et plan-9.4-native.ps1 pour instrumenter le banc unique : créer la surface native avant le cœur afin de ne pas effacer son contexte WGL sur le thread partagé du banc, exécuter OpenGL → Direct3D11 → OpenGL OIT dans un même processus, compter retours de fences/slots/générations et vérifier la fermeture d’une surface pendant la remise de fence puis sa réouverture. Conserver les contextes empruntés autour des opérations de fenêtre du banc. En cas de défaut de destruction confirmé, corriger la libération du contexte propriétaire avant de valider ce cas. Restaurer Program.cs après compilation ; conserver journaux/captures sous gl-native-switch, supprimer les binaires privés en finally. Les refus suivis d’une présentation CPU seront traités seulement à la sous-tâche suivante du plan.

9.4, changement de backend : même processus OpenGL → Direct3D11 → OpenGL OIT. Après 180 appels de chauffe, chaque backend publie 60 images GPU et zéro CPU pendant la mesure, 239 999 872 cycles et 52 736 trames audio par canal ; même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. Moyennes 53,60 / 59,65 / 53,96 images GPU/s, sans limiteur hôte, émulation PAL 50 Hz. Les deux backends GL restituent une fence sur chacun des deux slots. Une surface est détruite à l’intérieur de la remise de fence puis recréée ; le contexte partagé retiré est effectivement détruit et les transferts suivants reprennent. Aucun correctif de destruction non justifié n’est ajouté. La première compilation du script avait supprimé un finally en laissant son try ; invocation d’instrumentation corrigée, sans toucher les sources de production pour ce problème de banc. Les sources du banc sont restaurées et le binaire privé est supprimé.

- [x] Restaurer le contexte après la présentation CPU et comparer glFinish/fence, sous-tâches suivantes du 9.4.
  - [x] Modifier OpenGlVideoSurface.PresentCore pour capturer le contexte WGL/DC emprunté avant activation du contexte de présentation et le restaurer dans finally au lieu de détacher arbitrairement vers zéro. Construire VideoPresentation Debug.
  - [x] Exécuter uniquement les quatre passages prescrits OpenGL/OpenGL OIT × glFinish/fence avec refus du premier transfert de chaque slot pendant la chauffe, 180 appels de chauffe et 120 mesurés. Vérifier 120 publications GPU et zéro CPU pendant la mesure, pixels identiques par backend, PCM/cycles identiques et fermeture normale ; conserver les résultats sous gl-native-fence, restaurer le banc et supprimer les sources/binaires temporaires après usage.

Validation finale 9.4 : les deux slots partagés ont chacun framebuffer/texture, génération monotone et propriété de la fence de retour. Le producteur émet une attente GPU puis détruit sa référence de sync avant réécriture ; le remplacement et l’arrêt attendent l’achèvement avant destruction des objets possédés. Les captures CPU/PBO restent séparées. La voie précédente et glFinish sont conservés sans remise compatible de fence. Le SDK, Chips, SegaEmu, VideoPresentation et le banc compilent en Debug.

Après le contrôle de changement de backend, PresentCore a été modifié exactement comme prescrit pour restaurer le contexte/DC WGL précédent dans finally. Les refus warmup des deux slots sont suivis d’une présentation CPU valide puis d’une reprise native ; les quatre mesures donnent 120 publications GPU et zéro CPU pendant la mesure. Chaque mode produit les mêmes cycles et PCM, et les deux captures d’un même backend sont identiques. OpenGL glFinish/fence : 49,92 / 51,52 / 53,22 contre 52,02 / 52,21 / 52,40 images GPU/s ; OIT : 46,41 / 48,93 / 51,73 contre 51,86 / 52,22 / 52,58. Un passage par mode, aucun gain reproductible conclu. Les deux slots rendent 148/149 fences dans les modes modernes. Périmètre : Dreamcast entière SegaEmu, Debug normal, dynarec SH-4/ARM7, DSP désactivé, Skies PAL 50 Hz, présentation OpenGL native du banc, pas l’interface RML complète ni le scanout de l’écran.

Program.cs restauré après les compilations ; Plan94NativeProbe.cs, plan-9.4-native.ps1 et copies binaires supprimés. Le banc original est reconstruit avec succès ; seuls les journaux et captures prescrits sont conservés. Le plan ne reçoit que les changements de cases ; les données historiques n’ont pas été remplacées. Aucun correctif de cycle, d’audio ou de traitement OIT n’est ajouté. Point 9.4 terminé ; prochaine tâche originale : 9.5, première sous-tâche sur le mapping et l’invalidation des plages Vulkan non cohérentes.
## Point 9.5 — Vulkan vers WPF, dans l’ordre du plan

- [x] Réaliser la première sous-tâche : lecture de mémoire non cohérente.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanMemoryAllocator.Contracts.cs pour ajouter un mapping de lecture distinct : mapping persistant ou temporaire, invalidation de toute mémoire non cohérente sur la plage relative à l’allocation, vérification du résultat VMA et unmap garanti si l’invalidation échoue. La fin de lecture ne flush pas de données CPU.
  - [x] Modifier PvrVulkanBuffer.Contracts.cs pour exposer le mapping/fin de lecture et les utiliser dans Download ; modifier PvrVulkanContext.ReadLastFrame pour utiliser ces opérations sur le staging après sa fence. Construire Chips Debug ; ne pas ajouter encore de file asynchrone ni lancer de benchmark avant la sous-tâche suivante.

9.5, première sous-tâche : Chips Debug compile sans erreur. Invalidation avec offset relatif à l’allocation, applicable aussi aux mappings persistants et à toute mémoire non cohérente, sans condition HostCached supplémentaire. Le mapping créé localement est retiré si l’invalidation échoue. Download et la capture après fence utilisent cette lecture et une fin sans flush CPU. Les chemins d’upload existants ne sont pas modifiés dans cette sous-tâche.

- [x] Réaliser la file Vulkan à deux captures, deuxième sous-tâche.
  - [x] Modifier PvrVulkanContext.cs : partager pipeline/render pass compatibles par orientation, garder drawer/descripteurs, attachment/staging, commande/pool et fence propres à chaque slot. Factoriser soumission et lecture des pixels pour conserver le rendu synchrone. Dépiler strictement la tête signalée avec son propre format, ses dimensions, séquence et timestamp ; ne réinitialiser que les objets dont la fence a terminé. Les slots en file restent valides lors d’un changement de taille/orientation ou d’une recréation de swapchain. À saturation, conserver la capture via la voie synchrone ordonnée plutôt que perdre une demande. Libérer les slots avant les pipelines partagés et le pool de descripteurs, dans finally, après achèvement.
  - [x] Modifier PvrFrameOutput.cs pour router le polling, la soumission et les invalidations Vulkan, en conservant la présentation cachée existante (sa suppression appartient au 9.6). Construire Chips, SegaEmu et le banc Debug avant les seuls contrôles Vulkan prescrits.
- [x] Réaliser les contrôles prescrits du 9.5.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan95ReadbackProbe.cs et plan-9.5-readback.ps1 : un même banc Debug pour Vulkan/Vulkan OIT, lecture synchrone/différée, même état Skies PAL 50 Hz, 180 appels de chauffe puis 120 mesurés. Activer puis annuler Rotate90 pendant la chauffe, relever dimensions par séquence, pixels/horodatages 220/221, compteurs, PCM et allocations ; conserver journaux/captures dans vk-readback-ab. Le retard variable reste autorisé selon la décision utilisateur, sans attente artificielle de fence.
  - [x] Réutiliser ce script pour le seul contrôle de recréation demandé : avec une requête encore en file après publication de 90, appeler CreateSwapChain, vérifier la conservation de la file et la publication de 91 à 1,82 s. Mesurer 60 publications en normal/OIT ; laisser une capture soumise à la fermeture afin de vérifier le nettoyage propriétaire. Conserver journaux/captures dans vk-readback-recreate. Restaurer les sources et supprimer sources/binaires temporaires après les deux contrôles ; reconstruire le banc original.

Le contrôle de lecture explicite à séquence courante, demandé à la racine du 9.5, doit aussi être effectué avant le nettoyage final des mêmes sources temporaires.
- [x] Modifier les seuls fichiers temporaires Plan95ReadbackProbe.cs et plan-9.5-readback.ps1 pour un contrôle court par backend : après le RunFrame numéro 40, avec la capture différée encore en file et la rotation active, lire explicitement la trame courante par ReadVideoFrame. Exiger les dimensions/pixels de la séquence 40 de la référence synchrone et conserver le nombre de requêtes en file. Aucun nouveau benchmark de 120 images ; 42 appels au total par backend. Conserver les résultats sous vk-readback-explicit, puis supprimer les sources/binaires temporaires et reconstruire le banc original.

Conclusion des contrôles 9.5 : les deux lectures partagent les mêmes pipelines/render passes par orientation, mais disposent de drawer/descripteurs, attachment/staging, commande/pool et fence propres. La tête non prête n’est ni mappée ni remise à zéro ; ses dimensions, format, séquence et timestamp ne sont pas repris depuis la trame courante. L’invalidation et l’arrêt attendent les soumissions avant retrait des ressources ; les slots sont détruits avant leurs programmes partagés et avant le pool global de descripteurs. L’upload existant n’est pas modifié ; le mapping de lecture invalide les plages VMA relatives et n’effectue aucun flush CPU à la sortie.

Le contrôle initial d’initialisation a échoué avant tout rendu, parce que la copie privée du lanceur n’incluait pas lib/vma et lib/glslang. L’invocation du banc a été corrigée en copiant ces dépendances déjà installées ; aucun contournement du code Vulkan de production n’a été ajouté. Chips, SegaEmu et le banc Debug compilent.

Comparatif synchrone/différé : Vulkan 45,20 / 45,72 / 46,25 contre 47,79 / 48,35 / 48,93 publications CPU/s ; OIT 46,55 / 46,99 / 47,44 contre 49,48 / 49,77 / 50,06. Un passage par mode, aucun gain reproductible conclu. Les quatre passages ont les mêmes 120 VBlank, 479 999 744 cycles et 105 472 trames audio par canal, même PCM. Les publications reçues pendant la fenêtre sont 120/120 en normal et 120/119 en OIT : le dernier passage change de profondeur de pipeline, sans perdre d’image. Le débit VBlank OIT différé distinct vaut 50,19/s. Le relevé conserve ce 119 réel, au lieu de reprendre le résultat historique de 120 du plan. Avec le retard variable autorisé par l’utilisateur, l’intégrité est contrôlée sur le flux complet après drainage : mêmes 297 images 4–300, mêmes pixels, dimensions et timestamps, sans saut ni duplication dans les deux modes. Les 3 premiers appels n’ont pas encore de vue dans la référence synchrone non plus. Les captures 220/221 et les changements 640×480/480×640/640×480 concordent. La capture finale concorde ici après drainage ; l’ancienne divergence de dernière séquence du plan n’est pas fabriquée.

Recréation : dans les deux backends, la tête 91 est en file après publication de 90 ; le compte vaut 1 avant et après CreateSwapChain. La lecture suivante porte bien 91 et 1,82 s. Les passages mesurent 60 publications, mêmes cycles et PCM ; ils ferment avec une capture supplémentaire soumise et en file. Le signal de fence pouvait déjà être disponible ; aucune panne réelle du périphérique ni réinitialisation de pilote n’est simulée.

Capture explicite : le premier contrôle court vérifie ReadVideoFrame directement ; le même contrôle a ensuite été affiné pour passer par DreamcastVideoOutput.Capture avec les vraies séquence/horodatage du cœur, sans refaire les benchmarks. Dans les deux backends, la trame courante 40 (0,8 s, 480×640) restitue les pixels de la référence synchrone pendant qu’une demande reste en file. Le nombre de requêtes avant/après reste 1. Les 42 appels de ce contrôle ne servent pas à conclure sur les FPS.

Nettoyage final 9.5 : les deux sources temporaires sont absentes ; le banc original compile en Debug avec zéro erreur et zéro avertissement (plan-9.5-final-restored-bank-build.log). Point terminé ; seules les cases du plan sont modifiées.

## Point 9.6 — Première sous-tâche, deux offres Vulkan

- [x] Raccorder deux emplacements indépendants, avant toute suppression de swapchain.
  - [x] Modifier PvrFrameOutput.cs et IEmulationVideo.cs : ajouter Slot et Generation aux offres Vulkan sans casser les constructeurs existants ; transmettre ces propriétés dans Dreamcast.Video.Output.cs.
  - [x] Modifier PvrVulkanContext.cs : alterner deux ressources partagées autonomes, génération monotone à chaque allocation, attente et drainage propres au slot ; libérer les deux ressources en finally.
  - [x] Modifier VulkanSharedVideoFrame.cs et VeldridVideoSurface.cs : conserver deux imports autonomes, comparer allocation et génération, refuser une génération antérieure sur un même slot avant consommation des sémaphores, détruire les deux imports à la fermeture.
  - [x] Construire App et tous les modules Debug par scripts/local-building.cmd --building=debug --modules=A ; vérifier le lanceur et les modules. Les contrôles natifs prescrits sont la sous-tâche suivante ; ne pas anticiper la voie hors swapchain.

Première sous-tâche 9.6 : build complet Debug terminé avec code 0 ; lanceur et 24 modules vérifiés dans build/Debug/Retro Media Lab. Les deux offres ont Slot/Generation, les deux imports ont chacun commande/pool/fence et sémaphores propres ; une génération antérieure est refusée avant import ou attente. Aucun retrait de la swapchain cachée à ce stade.

- [x] Valider les refus des deux slots, sous-tâche suivante du 9.6.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan96SlotsProbe.cs et plan-9.6-slots.ps1 : intercepter le présentateur du banc unique, refuser la première offre de chaque emplacement pendant la chauffe, vérifier une ancienne génération refusée après import sans consommer la vraie offre. Exécuter uniquement Vulkan/Vulkan OIT, Skies interactive-reference-stage4 PAL 50 Hz, Debug dynarec SH-4/ARM7, DSP désactivé, rendu synchrone, présentation native ; 180 appels de chauffe puis 60 mesurés. Conserver compteurs, PCM, captures et observations sous artifacts/dreamcast-memory-validation/vk-shared-slots. Restaurer Program.cs après compilation et dans finally ; supprimer les sources et binaires temporaires après les deux passages, reconstruire le banc original.

Validation des slots 9.6 : le premier lancement utilisait une ancienne DLL SegaEmu du dossier sans RID du banc ; génération zéro détectée immédiatement, avant mesure. Le script privé a été corrigé pour charger les quatre DLL courantes du build complet (dont SegaEmu depuis Modules/sega), puis exiger explicitement la fin des assertions : le lanceur ne propageait pas à lui seul l’échec du point d’entrée. Aucun correctif de production pour ce problème d’invocation. Journal initial conservé sous Vulkan/initial-stale-bank.log.

Les deux passages définitifs, Skies interactive-reference-stage4 PAL 50 Hz, Debug normal, dynarec SH-4/ARM7, DSP désactivé, rendu synchrone et présentation Vulkan native du banc, ont chacun 60 publications GPU, zéro CPU, 239 999 872 cycles SH-4 et 52 736 trames audio par canal. Même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. Moyennes 60,01 et 62,30 publications/s (un seul intervalle de 60 images, aucun gain avant/après attribué). Après les refus initiaux, 118/117 offres acceptées par slot sur le passage entier ; rejet d’une génération antérieure sur chaque slot. Les imports possèdent effectivement des images, pools, fences et sémaphores distincts. Fermeture normale. Captures PNG sous vk-shared-slots/Vulkan/screenshots et VulkanOit/screenshots, journaux run.log. Ce ne sont ni des FPS de puce seule ni du scanout de l’interface RML complète.

Les sources temporaires et le dossier binaire privé sont supprimés ; Program.cs restauré et banc original reconstruit en Debug, zéro erreur. Les corrections de production n’incluent encore aucun retrait de l’acquisition/présent caché : prochaine sous-tâche originale, chemin hors swapchain.

- [x] Raccorder la sortie hors swapchain, sous-tâche suivante du 9.6.
  - [x] Modifier PvrVulkanContext.cs et PvrFrameOutput.cs : sélectionner avant le rendu le partage compatible ; conserver l’image/vue résolue hors swapchain, omettre ensemble NewFrame/acquisition et Present pour cette trame seulement. Le slot exporté reste la cible de sortie GPU importée par RML. Conserver la voie fenêtre si partage indisponible, la vue pour capture CPU après refus, les barrières Nvidia de visibilité de la source et les vérifications existantes d’API/format/UUID. Consommer tout ancien présent acquis avant de changer de voie.
  - [x] Modifier Dreamcast.Video.Output.cs et ManagedCore.Dreamcast.Lifecycle.cs pour transmettre la disponibilité effective du présentateur avant machine.Render, sans modifier cycles, résolution de jeu, OIT, scheduler ou réglages utilisateur. Construire SegaEmu Debug puis le banc ; ne pas lancer encore les comparaisons avant réussite de ces builds.

- [x] Réaliser le comparatif hors swapchain prescrit au 9.6.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan96OffscreenProbe.cs et plan-9.6-offscreen.ps1 ; instrumenter PvrVulkanContext.PrepareSharedPresentation uniquement dans la DLL privée pour forcer le témoin caché. Exécuter un passage par backend Vulkan/Vulkan OIT et voie cachée/hors swapchain sur la même sauvegarde Skies PAL Debug dynarec, 180 appels de chauffe puis 120 mesurés. Relever offres, indicateur hors swapchain et variations de l’index de sémaphore ; forcer un refus pendant la chauffe et vérifier la capture CPU correspondante. Conserver compteurs/PCM/captures dans vk-offscreen-ab. Restaurer Context et Program après compilation et dans finally ; supprimer sources/binaires temporaires après les quatre passages et reconstruire Chips, SegaEmu et le banc originaux.

Comparatif hors swapchain 9.6 : quatre passages réalisés. Vulkan caché/hors swapchain : 60,95 / 61,40 / 61,87 contre 62,14 / 62,78 / 63,43 publications GPU/s ; OIT : 60,26 / 60,94 / 61,63 contre 54,88 / 56,81 / 58,88. Un passage par mode ; la baisse OIT observée n’est pas assimilée à une régression confirmée avant la comparaison répétée prescrite ensuite. Chaque passage mesure 120 GPU, zéro CPU, 120 VBlank, 479 999 744 cycles et 105 472 trames audio par canal, même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72.

Les 297 offres des deux passages hors swapchain ont l’indicateur de cette voie actif et zéro variation d’index de sémaphore caché ; les témoins ont zéro offre hors swapchain et 148 variations. Refus forcé à la séquence 13 : capture CPU de cette même séquence, mêmes pixels entre voies pour chaque backend. PNG finaux identiques par backend : Vulkan 1F67EDC44C60891B9077F7EDCCD64E4D0632CFCA86D264548F0DEB9D4140CC77 ; OIT A628FBD938CBCE407922495C45F0CFF6F5FFEEDB94D08828C30E94F86ED92447. La capture Vulkan inspectée montre le combat jouable, pas un écran de démarrage. Fermeture normale des quatre passages. Sources et binaires privés supprimés ; Context et Program restaurés. Les builds ordinaires de restauration sont consignés dans les journaux plan-9.6-offscreen-restored-*.log. Prochaine sous-tâche : comparaison répétée et mesures des attentes/temps GPU, sans modifier les critères du plan.

- [x] Réaliser la comparaison répétée prescrite au 9.6.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan96TimingProbe.cs et plan-9.6-timing.ps1 ; instrumenter PvrVulkanContext.cs pour cumuler uniquement pendant la mesure le temps CPU de AcquireNextImage et des attentes de fences du producteur, en conservant la sélection témoin/hors swapchain dans la DLL privée. Exécuter A/B/B/A pour Vulkan puis Vulkan OIT, même état PAL Debug dynarec, 120 appels de chauffe et 120 mesurés. Utiliser un cache applicatif initial identique par backend, vérifier 120 GPU/zéro CPU, PCM/cycles/PNG par backend ; consigner les limites de ces mesures CPU, qui n’incluent ni les autres threads ni le temps GPU. Conserver journaux/captures dans vk-offscreen-abba. Restaurer Context et Program après compilation et dans finally ; supprimer les sources/binaires temporaires après les huit passages, reconstruire les binaires originaux.
  - [x] Créer artifacts/dreamcast-memory-validation/vk-offscreen-abba/validation-layer.txt avec la disponibilité effective de vulkaninfo et des couches Vulkan installées ; activer la couche Khronos pour les contrôles suivants seulement si elle est disponible. Ne pas annoncer une validation par couche absente.

Comparaison répétée 9.6 (120 chauffe + 120 mesurés, A/B/B/A, A=caché, B=hors swapchain) : Vulkan 53,12 / 58,25 / 57,97 / 55,71 publications GPU/s ; OIT 53,99 / 56,50 / 57,26 / 57,99. Débits agrégés par somme des publications / somme des durées A→B : 54,38→58,11 en normal, 55,92→56,88 en OIT. La baisse OIT du premier comparatif ne se reproduit pas ; aucun retrait de correction sur un seul passage. Attente CPU mesurée dans AcquireNextImage et fences du producteur : 13,41→9,93 µs/trame en normal, 12,41→9,22 en OIT. Cela exclut les autres threads, les autres attentes CPU et l’exécution GPU.

Les huit mesures ont 120 GPU/zéro CPU, 120 VBlank, 479 999 744 cycles et 105 984 trames audio par canal ; même PCM 3C57C21FC7BFD2F29229F5688D9A5207B69B72A547675294D0B802AA39E334B6. Cache applicatif initial identique dans les quatre passages de chaque backend ; captures identiques par backend (A29BCAFD8F990FB38B5A1C5F22DFB4CADACA5F3AF7A5ABD4378685E7A3412B7A normal, 9EDCBD5CA6702ABEAECBB7AB08A736AF3079ECDB903DE7EFE4311DA5786EC173 OIT). Ces captures/PCM diffèrent du comparatif à 180 appels de chauffe car la fenêtre est celle explicitement prescrite ici, 120 appels de chauffe. Sources temporaires et binaires privés supprimés ; Context/Program restaurés ; SegaEmu et banc ordinaires reconstruits sans erreur.

vulkaninfo --summary exécuté avec succès : neuf couches listées, aucune VK_LAYER_KHRONOS_validation. Sortie intégrale et registre dans vk-offscreen-abba/validation-layer.txt. Pas de validation Khronos annoncée ; prochaine sous-tâche prescrite : timestamps GPU, sans relancer WPR dont le refus historique est déjà consigné.

- [x] Mesurer les soumissions GPU, dernière sous-tâche du 9.6.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan96GpuProbe.cs et plan-9.6-gpu.ps1 ; instrumenter PvrVulkanContext.cs avec un pool de requêtes timestamps possédé par le contexte, plages distinctes non réutilisées avant lecture après WaitIdle, compteur séparé passe cachée/passe partagée. Réinitialiser les plages hors render pass, écrire les timestamps début/fin dans les commandes, appliquer timestampPeriod et timestampValidBits de la famille réelle ; détruire le pool dans finally avant le périphérique, y compris si le test échoue. Exécuter uniquement les quatre passages caché/hors swapchain × Vulkan/Vulkan OIT, 120 chauffe + 120 mesurés, même état PAL Debug dynarec ; comparer pixels/PCM/cycles/120 GPU, consigner le périmètre des commandes mesurées et les effets de l’instrumentation. Conserver journaux/captures dans vk-offscreen-gpu. Restaurer Context et Program après compilation et dans finally ; supprimer sources/binaires temporaires après les quatre passages et reconstruire les binaires originaux.

Timestamps GPU 9.6 : quatre passages terminés, compteur matériel 64 bits, timestampPeriod=1 ns. Après 120 appels de chauffe, 120 mesurés : le témoin contient 60 passes cachées (20,43 µs par soumission en Vulkan ; 24,81 µs en OIT) et 120 passes partagées (22,54 et 28,00 µs). La sortie hors swapchain supprime les 60 passes cachées, conserve 120 passes partagées (24,01 et 26,72 µs). Intervalles enregistrés dans les commandes du producteur, hors WSI et hors RML ; ils ne constituent pas le temps GPU total ni le délai écran. Le débit instrumenté normal passe de 60,25 à 59,14 publications/s ; OIT de 59,85 à 59,51. Ces passages instrumentés uniques ne remplacent pas le comparatif A/B/B/A ni ne prouvent une régression.

Les quatre mesures ont 120 GPU/zéro CPU, mêmes 479 999 744 cycles et 105 984 trames audio par canal, même PCM et mêmes captures par backend que le lot A/B/B/A. Les plages de requêtes sont distinctes et réinitialisées hors render pass ; lecture après WaitIdle, prise en compte du nombre de bits valides, destruction en finally avant le périphérique. La première compilation temporaire utilisait le nom incorrect WaitBit ; corrigé en ResultWaitBit après consultation de l’énumération Silk installée. Aucun changement de production pour cette erreur de sonde. WPR n’est pas relancé ; couche Khronos toujours absente. Les sources de sondes et copies binaires sont supprimées, Context/Program restaurés ; builds finaux ordinaires consignés dans plan-9.6-final-sega-build.log et plan-9.6-final-bank-build.log.

Clôture 9.6 : builds finaux SegaEmu et banc réussis ; aucun hook plan96 dans les sources, aucune source temporaire ni dossier bin privé conservé dans les quatre lots de contrôle. Seules les cases originales du plan sont cochées ; ses textes et chiffres historiques restent intacts. Le point 9.6 est terminé. Prochaine tâche originale : 9.7, première sous-tâche OpenGL OIT.

## Point 9.7 — Première sous-tâche, compteur OIT OpenGL

- [x] Rendre le compteur OIT lisible après achèvement, sans changer les passes.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGl.cs : exposer les cibles de copie et glCopyBufferSubData, la détection des fonctions fence/map requises et le mapping en lecture d’une petite plage de buffer, sans détour par les PBO d’image.
  - [x] Modifier PvrGl4ABuffer.cs : conserver la taille réellement allouée après plafonnement, deux buffers de quatre octets avec fences et capacité mémorisée ; copier le compteur avant son zéro, ne mapper que les copies signalées et journaliser demande/capacité en cas d’overflow. Restaurer les bindings de copie ; ne pas réutiliser un slot encore occupé. Si les deux slots sont occupés, conserver leurs requêtes et signaler explicitement l’échantillon diagnostic non prélevé, sans attendre ni changer le rendu. À l’arrêt, achever puis détruire toutes les fences/buffers dans finally. Conserver intégralement shaders, tri, volumes, stencil et resolves.
  - [x] Construire Chips Debug et consigner le résultat ; les trois passages normal/diagnostic/limité viennent à la sous-tâche suivante, pas avant la réussite de ce build.

Référence consultée : Flycast core/rend/gl4/abuffer.cpp, checkOverflowAndReset, où la lecture glGetBufferSubData est commentée et seul le zéro est actif. Le plan prescrit ici une copie différée, pas la réactivation d’une lecture CPU bloquante ni un redimensionnement automatique des couches.

Première sous-tâche 9.7 réalisée : Chips Debug compile avec 112 avertissements existants et zéro erreur (plan-9.7-gl-counter-build.log). Deux slots alternés, capacité plafonnée réellement allouée, polling sans attente et conservation des requêtes occupées ; seul le diagnostic est ajouté, aucun shader ou resolve modifié. Les validations de rendu et de débordement restent à exécuter à la sous-tâche suivante. Le point 9.7 reste ouvert.

- [x] Réaliser les trois passages OpenGL OIT prescrits au 9.7.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan97GlProbe.cs et plan-9.7-gl.ps1 : conserver une DLL Chips de référence compilée avec les seuls PvrGl.cs/PvrGl4ABuffer.cs de HEAD (9.6), puis restaurer leurs octets et compiler la DLL courante. Les autres sources et SegaEmu restent identiques. Instrumenter uniquement le banc pour placer sa fenêtre avant l’initialisation WGL, écouter les avertissements OIT et sélectionner la capacité normale ou 1 Kio. Exécuter trois passages référence/diagnostic/limité, Skies PAL Debug dynarec SH-4/ARM7, DSP désactivé, rendu synchrone et présentation GL native, 180 appels de chauffe puis 60 mesurés. Vérifier 60 GPU/zéro CPU, cycles/PCM identiques, capture normale identique, capacité 64 et dépassement réellement relevé pour 1 Kio ; conserver journaux/captures dans gl-oit-overflow. Restaurer les sources après chaque compilation et dans finally ; détacher/libérer l’écouteur Trace après fermeture du cœur et de la fenêtre. Supprimer sources/binaires temporaires après les trois passages, puis reconstruire Chips et le banc originaux.

Validation OpenGL OIT 9.7 : les trois passages prescrits ont chacun 60 publications GPU/zéro CPU, 60 VBlank, 239 999 872 cycles et 52 736 trames audio par canal, même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. Référence et diagnostic normal donnent exactement le même PNG F03C153ABE314C8A2686626C565FF729BA03D4ECB9A556BF478F72B22A5668AF. Aucun overflow signalé à capacité normale. À 1 Kio, 118 échantillons de débordement, capacité 64 fragments et demande maximale 216 283 sur la sauvegarde disponible ; la valeur historique 824 082 du plan n’est pas reproduite ni substituée aux observations actuelles. La capture limitée diffère, comme attendu quand on force la saturation.

Périmètre : Dreamcast entière SegaEmu, Skies interactive-reference-stage4 PAL 50 Hz, Debug normal, dynarec SH-4/ARM7, DSP désactivé, rendu synchrone et GL natif dans le banc, 180 appels de chauffe puis 60 mesurés. Moyennes référence/diagnostic/limité 53,07 / 48,32 / 55,22 publications/s ; un seul intervalle par mode, aucun gain ou régression confirmé sur ces seuls essais. La diminution du mode diagnostic reste visible dans les résultats. Deux buffers réellement alloués et utilisés, shaders/passes identiques. La référence a été compilée avec les seuls deux fichiers GL de HEAD 9.6 ; leurs octets courants ont été restaurés immédiatement, puis la DLL courante reconstruite. Pas d’ancien SegaEmu ni d’ancienne MMU dans le témoin.

Sources temporaires et variantes binaires supprimées ; Program.cs restauré et banc ordinaire reconstruit sans erreur. Écouteur Trace détaché et libéré après fermeture du cœur et de la fenêtre. Journaux et captures dans artifacts/dreamcast-memory-validation/gl-oit-overflow. Prochaine sous-tâche originale : compteur UAV Direct3D 11 OIT.

- [x] Réaliser le diagnostic UAV Direct3D 11 OIT du 9.7.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11OitBuffers.cs : mémoriser NumElements réellement alloué après repli éventuel de taille ; avant Bind et son compteur initial zéro, dépiler les deux staging par Map(Read,DoNotWait), conserver les slots occupés, copier le compteur UAV dans un slot libre avec CopyStructureCount et sa capacité. Préserver tous les shaders/UAV/passes existants ; journaliser dépassements et éventuelle saturation du diagnostic. Libérer staging et query possédés en finally, après achèvement à l’arrêt/réinitialisation, sans détruire le device/context empruntés ; ne pas attendre un périphérique déjà perdu.
  - [x] Construire Chips Debug ; les trois passages D3D11 référence/diagnostic/limité seront réalisés ensuite et seuls leurs résultats permettront de cocher la sous-tâche originale complète.

Référence API consultée : https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11devicecontext-copystructurecount — destination autorisée pour les autres copies, source UAV Counter/Append et copie d’un uint à offset aligné. Les staging de quatre octets conservent les lectures hors de la boucle de rendu bloquante.

Implémentation D3D11 9.7 : Chips Debug compile sans erreur. Les staging et la query de fin appartiennent à OitBuffers ; Map est non bloquant dans Bind et la query est attendue uniquement à la libération. Le device et son contexte restent empruntés. La première compilation a demandé de qualifier Vortice.DXGI.ResultCode pour lever une ambiguïté de nom ; corrigé dans le fichier concerné. La validation des trois passages reste à réaliser avant de cocher la sous-tâche originale D3D11.

- [x] Valider les trois passages Direct3D 11 OIT du 9.7.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan97DxProbe.cs et plan-9.7-dx.ps1 : compiler la référence avec le seul PvrDx11OitBuffers.cs de HEAD, restaurer ses octets courants puis compiler le diagnostic ; le reste du cœur est identique. Instrumenter le banc pour écouter le diagnostic et sélectionner capacité normale/1 Kio. Exécuter uniquement référence, diagnostic normal et capacité limitée sur le même état Skies PAL Debug dynarec, 180 chauffe + 60 mesurés, D3D11 OIT natif synchrone. Vérifier 60 GPU/zéro CPU, cycles/PCM et image normale, capacité réelle et dépassement forcé ; conserver les résultats sous d3d11-oit-overflow. Restaurer les sources après compilation et dans finally ; détacher/libérer Trace à la sortie, supprimer sources/binaires temporaires après les trois passages, reconstruire le banc original.

Validation D3D11 OIT 9.7 : référence, diagnostic normal et capacité limitée ont chacun 60 publications GPU/zéro CPU, 239 999 872 cycles SH-4, 60 VBlank et 52 736 trames audio par canal ; même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. PNG normal identique avec/sans diagnostic C5A6FBF14C24C15D031D9F884BC4E27C43EE16E88C409B80640678EA48F14A9D ; aucun débordement signalé. À 1 Kio, 118 dépassements, capacité réelle 64 et maximum 216 282 sur la scène actuelle. La valeur historique 824 082 n’est pas reproduite et reste inchangée dans le plan ; aucun résultat n’est fabriqué pour la rejoindre.

Moyennes référence/diagnostic/limité : 58,40 / 57,00 / 58,53 publications GPU/s ; Debug normal, dynarec SH-4/ARM7, DSP désactivé, Skies PAL 50 Hz, D3D11 OIT natif synchrone dans le banc, 180 chauffe + 60 mesurés. Un intervalle par passage, aucune conclusion de gain/régression. Les deux staging sont réellement alloués. Fermeture normale avec la query de fin et libération des ressources possédées ; ni device ni contexte empruntés détruits. Le premier diagnostic s’arrêtait dans la sonde, qui cherchait Backend comme propriété au lieu de champ ; son invocation a été corrigée, puis seuls les deux passages restants relancés. Journal failed-probe.log conservé, aucun correctif de production pour cette erreur de test.

Program.cs et PvrDx11OitBuffers.cs restaurés après compilation, sources et binaires temporaires supprimés, banc original reconstruit sans erreur. La DLL de référence différait par le seul fichier de compteur D3D11 de HEAD, le reste de Chips et SegaEmu était identique. Journaux et captures dans d3d11-oit-overflow. Prochaine sous-tâche originale : copie du compteur OIT Vulkan et lecture au recyclage de la commande.

- [x] Réaliser le diagnostic du compteur Vulkan OIT du 9.7.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanOitBuffers.cs : ajouter TransferSrc au compteur, copier quatre octets vers un staging hôte à la fin de chaque passe translucide triée ; préserver les dépendances shader→transfert→hôte et transfert→remise à zéro. Réutiliser un pool de petits staging possédés par OitBuffers ; leurs leases IPvrVulkanDeletable sont rendues au recyclage du PvrVulkanCommandPool après sa fence. Lire par Download/MapMemoryForRead du 9.5, capacité issue du buffer réellement alloué, journaliser les dépassements ; détruire toutes les allocations dans finally à l’arrêt après achèvement, et rendre inoffensives les anciennes leases déjà rendues.
  - [x] Modifier PvrVulkanOitDrawer.cs pour enregistrer cette copie hors render pass après les passes AutoSort contenant des translucides, sans modifier draws, sous-passes, volumes ou resolves. Construire Chips Debug avant les trois contrôles prescrits suivants.

Référence consultée : Flycast core/rend/vulkan/oit/oit_buffer.h pour l’allocation/réinitialisation du compteur, et le recyclage existant de PvrVulkanCommandPool pour attendre la soumission déjà suivie par sa fence, sans en ajouter une dans la boucle de rendu.

Implémentation Vulkan 9.7 : Chips Debug compile sans erreur. Compteur copiable, staging réutilisés, lecture liée à la fence déjà attendue par le recyclage du pool ; aucune nouvelle attente par passe. Les copies sont hors render pass et la remise à zéro tient compte des lectures de transfert précédentes. Les trois contrôles prescrits restent à exécuter avant de cocher la sous-tâche originale Vulkan.

- [x] Valider les trois passages Vulkan OIT du 9.7.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan97VkProbe.cs et plan-9.7-vk.ps1 : compiler la référence avec les seuls PvrVulkanOitBuffers.cs/PvrVulkanOitDrawer.cs de HEAD, restaurer leurs octets puis compiler le diagnostic ; conserver les autres composants identiques. Instrumenter le banc pour écouter le compteur jusqu’au retrait du cœur et choisir capacité normale/1 Kio. Exécuter uniquement référence, diagnostic normal et capacité limitée sur le même état Skies PAL Debug dynarec, 180 chauffe + 60 mesurés, Vulkan OIT natif synchrone. Vérifier 60 GPU/zéro CPU, cycles/PCM et image normale, capacité réelle et dépassement forcé ; conserver les résultats sous vk-oit-overflow. Restaurer les sources après compilation et dans finally ; détacher/libérer Trace à la sortie, supprimer sources/binaires temporaires après les trois passages, reconstruire le banc original.

Validation Vulkan OIT 9.7 : les trois passages prescrits ont chacun 60 publications GPU/zéro CPU, 60 VBlank, 239 999 872 cycles et 52 736 trames audio par canal, même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. Référence et diagnostic normal donnent le même PNG 9EDCBD5CA6702ABEAECBB7AB08A736AF3079ECDB903DE7EFE4311DA5786EC173, également celui du contrôle natif normal de 9.6. Aucun overflow signalé avec le buffer de 536 870 912 octets. À 1 Kio, deux staging réutilisés, capacité 64 et maximum 216 283 sur la scène actuelle ; 118 dépassements avant arrêt et 120 après le recyclage final, sans nouveau RunFrame. La valeur historique 824 082 n’est pas reproduite ni substituée aux résultats présents.

Moyennes référence/diagnostic/limité : 61,38 / 62,48 / 64,84 publications GPU/s ; Debug normal, dynarec SH-4/ARM7, DSP désactivé, Skies PAL 50 Hz, Vulkan OIT natif synchrone, 180 chauffe + 60 mesurés. Un intervalle par mode, aucun gain de cadence démontré. Chaque lecture intervient dans la restitution de sa lease après la fence du pool ; aucune nouvelle attente CPU par passe. Fermeture normale, y compris les deux dernières lectures différées. Shaders, passes et résolution restent identiques. La référence diffère par les deux seuls fichiers Vulkan du compteur de HEAD, le reste de Chips et SegaEmu étant courant.

Sources et binaires temporaires supprimés, PvrVulkanOitBuffers.cs/PvrVulkanOitDrawer.cs et Program.cs restaurés, banc original reconstruit sans erreur. Écouteur Trace libéré après fermeture du cœur et de la fenêtre. Journaux et captures dans vk-oit-overflow. Prochaine sous-tâche originale : examen des resolves sans translucence, puis vérification des critères de la racine 9.7 avant sa clôture.

- [x] Consigner le contrôle des resolves sans translucence, dernière sous-tâche originale du 9.7.
  - [x] Modifier docs/emulation/dreamcast-suivi-validation.md avec les lectures/écritures réellement présentes dans PvrDx11OitRenderer.Resolve/DrawStrips, PvrGl4Draw/RenderABuffer et les sous-passes Vulkan OIT ; conserver les draws lorsqu’ils transfèrent la couleur opaque ou alimentent une passe suivante. Vérifier les critères de validation de la racine 9.7 à partir des preuves existantes avant de la cocher ; ne pas assimiler un test sur Skies à tous les cas de volumes/passes et de présentation.

Examen des resolves sans translucence 9.7 :
- PvrDx11OitRenderer.RenderABuffer lit _opaqueTextureView et écrit dans _multipassRenderTarget, RttRenderTarget ou FbRenderTarget. DrawStrips échange ensuite les textures/vues multipass avec les opaques. Retirer le draw sur une liste translucide vide supprimerait aussi le transfert de couleur opaque ou l’entrée de la passe suivante.
- PvrGl4Draw.DrawStrips lie OpaqueTextureId[1] en entrée et GeometryFbo[0] pour les passes intermédiaires, puis échange les textures. La passe finale lie outputFbo avant RenderABuffer(true). Le shader conserve la couleur de la texture opaque même si fillAndSortFragmentArray renvoie zéro.
- PvrVulkanOitRenderPass.MakeRenderPass : le troisième sous-passage lit colorInput (attachement 1) et écrit swapChainReference (attachement 0, cible résolue du drawer). PvrVulkanOitDrawer maintient le draw final de quad et les écritures alimentant la passe suivante. Une liste de fragments vide n’autorise donc pas de supprimer cette passe.
Aucun de ces draws, shaders, sous-passes ou échanges de cibles n’a été supprimé.

Vérification de la racine 9.7 : les neuf passages réels valident Skies natif, les capacités et les compteurs ; ils ne prouvent pas à eux seuls les cas explicitement demandés de transparences imbriquées, deux volumes, deux passes et la comparaison WPF/native. Les contrôles 7.1 disponibles portaient notamment sur des bindings sans draw : ils ne constituent pas une preuve de rendu de ces cas. La racine 9.7 reste donc non cochée ; aucun passage au 9.8 avant d’avoir couvert ces critères. Ces contrôles complémentaires sont demandés par la racine originale, pas une nouvelle optimisation.

- [x] Couvrir les cas de rendu explicitement demandés à la racine du 9.7 avant clôture.
  - [x] Créer temporairement src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Plan97OitFixtureProbe.cs et instrumenter seulement la fin de PowerVr2Ta.Parse dans PowerVr2Ta.Vertices.cs pour une fixture contrôlée après décodage : conserver les métadonnées/viewport et les données de fond du contexte réel, ajouter des rectangles translucides imbriqués, deux volumes modificateurs et des paramètres à deux volumes, répartis en deux RenderPass cumulatifs AutoSort. Utiliser TaVertex/PolyParam/ModifierVolumeParam/ModTriangle/RenderPass existants et les conventions de couleur de chaque backend ; ne jamais détruire le contexte emprunté. La fixture est uniquement une entrée de contrôle et doit disparaître intégralement des sources de production après usage.
  - [x] Créer temporairement artifacts/emulation-cadence/Plan97FixtureProbe.cs et plan-9.7-fixtures.ps1 pour rejouer cette même fixture sur D3D11 OIT, OpenGL OIT et Vulkan OIT, avec/sans les diagnostics 9.7, en WPF et en natif. Contrôler que les cas ont réellement été générés et rendus, sauvegarder les captures dans artifacts/dreamcast-memory-validation/oit-fixtures, comparer les pixels bruts d’une même séquence par backend et vérifier les captures de présentation ; ces passages courts servent à la fidélité, pas à une nouvelle campagne de FPS. Réutiliser la sauvegarde PAL conservée et fermer/libérer tous les propriétaires en finally. Restaurer les sources après compilation et dans finally, retirer toutes les sondes/variantes binaires après usage, reconstruire les sources ordinaires. Consigner ce qui est effectivement couvert avant de cocher la racine 9.7.

- [x] Vérifier l’écart de présentation D3D11 OIT mis en évidence par les critères du 9.7.
  - [x] Modifier les seuls fichiers temporaires Plan97FixtureProbe.cs et plan-9.7-fixtures.ps1 pour rejouer uniquement D3D11 OIT diagnostic WPF : sauvegarder la trame réellement publiée avant la capture explicite, son identifiant et ses pixels, ainsi que la capture explicite courante. Conserver la capture de présentation initiale qui perd le rectangle bleu. Cette comparaison doit distinguer un problème de capture/publication d’un traitement WPF ; ne modifier aucune source de production avant cette preuve.

Validation des cas de la racine 9.7 : douze passages courts terminés, D3D11 OIT/OpenGL OIT/Vulkan OIT × référence/diagnostic × WPF/natif. La fixture temporaire conserve viewport et fond, ajoute trois rectangles translucides imbriqués, deux volumes modificateurs, deux polygones à deux volumes et deux RenderPass AutoSort cumulatifs. Elle est appliquée sur 21 rendus par passage. Les captures montrent les couches imbriquées et les bandes affectées par les volumes. Ces entrées contrôlées ne sont pas un nouveau relevé de performances.

À la séquence 42 (0,84 s), les douze sorties brutes ont le SHA256 9527DFC95756690DCF2BE9A58C885C58AEDC21273F6C77AC0ECF9468E1E74A14 ; les trois régions distinctes valent 400000 / 208000 / 204080. Dans chaque backend et présentation, les PNG avec/sans diagnostic sont identiques. PNG WPF : 3E1FC3B4D8A6DD64DA090F3DD0C287365AD12313A0D185ACE78535CF83446A09 ; PNG natif redimensionné : E2F07533BCE77F5C17D4C9AE6DEE84CF54EF40DAFF6BCB41E5F95DD9DC230F80. Les six présentations ont été inspectées ; les dimensions diffèrent selon la surface, pas les données source. Chaque fenêtre de contrôle a 30 VBlank et 119 999 936 cycles, même PCM EDE2D4F2495ACB6DDA2D9E431A56B48A844C1A498EA5129268CF1E88EF38BCD7. Captures et journaux : artifacts/dreamcast-memory-validation/oit-fixtures.

L’aperçu D3D11 WPF semblait omettre le rectangle bleu. Un seul passage ciblé supplémentaire a sauvegardé la trame publiée avant la capture explicite : même séquence et mêmes pixels. Les PNG publié, brut et présenté initial ont en réalité le même SHA256 3E1FC3B4D8A6DD64DA090F3DD0C287365AD12313A0D185ACE78535CF83446A09 ; leur décodage donne tous 80-40-20-FF au centre. L’interprétation de l’aperçu était erronée ; aucun défaut applicatif établi, aucun correctif de production ajouté sur cette base.

Clôture 9.7 : fixture C# temporaire dans Chips, sondes du banc, scripts et binaires privés supprimés. PowerVr2Ta.Vertices.cs et Program.cs restaurés ; aucun hook conservé. SegaEmu et banc ordinaires reconstruits en Debug sans erreur (plan-9.7-final-sega-build.log et plan-9.7-final-bank-build.log). Les contrôles requis sont terminés ; les valeurs historiques du plan restent intactes. Prochaine tâche originale : 9.8.

## Exécution du point 9.8 — Descripteurs Vulkan

- [x] Réaliser exclusivement le point 9.8.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs : conserver le span vide sans appel, construire les descripteurs image et buffer unitaires dans des locaux, extraire UpdateMultipleDescriptorSets et utiliser ref readonly dans sa boucle. Conserver les capacités bornées existantes des appelants.
  - [x] Compiler Chips et vérifier les écritures réelles 0/1 image/1 buffer/2/3/4/17 sous Vulkan normal et OIT avec instrumentation temporaire ; conserver les journaux et captures, restaurer les sources et supprimer les binaires temporaires après usage.
  - [x] Enregistrer les désassemblages Debug et DebugOptimized dans artifacts/dreamcast-memory-validation/vk-descriptor-write ; vérifier la séparation des réservations dynamiques. Consigner les validations et cocher seulement les critères effectivement satisfaits.

Validation 9.8 — écritures réelles : sur Vulkan normal et OIT, les sept cas 0, 1 image, 1 buffer, 2/3/4 mixtes et 17 écritures passent. Les ensembles temporaires possèdent leurs propres layouts et pools ; les images et buffers du rendu sont empruntés. La sonde vérifie SType, pNext nul, set, binding, élément de tableau non nul (1), nombre, type, handles, offset/range et pointeurs exclusifs avant chaque appel natif. Le cas vide ne déclenche aucun appel. Les ensembles, pools et layouts sont détruits dans finally ; sources restaurées après compilation et après exécution.

Skies of Arcadia PAL à 50 Hz, sauvegarde interactive-reference-stage4.state conservée, SH-4/ARM7 dynarec, DSP désactivé, présentation native, rendu synchrone, 180 appels de chauffe puis 60 mesurés. Chaque passage : 60 publications GPU, 60 VBlank, 239 999 872 cycles, 52 736 trames audio, PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. Vulkan Debug : 64,92 publications/s ; Vulkan OIT Debug : 64,55 ; Vulkan DebugOptimized : 186,68 (seul Chips est DebugOptimized dans ce dernier passage, banc et autres composants Debug : ce n’est pas une mesure intégrale DebugOptimized). Ce sont des contrôles instrumentés, sans comparaison A/B ni gain de cadence attribué. Capture Vulkan A29BCAFD8F990FB38B5A1C5F22DFB4CADACA5F3AF7A5ABD4378685E7A3412B7A, capture OIT 9EDCBD5CA6702ABEAECBB7AB08A736AF3079ECDB903DE7EFE4311DA5786EC173, identique au passage normal de capacité du 9.7. Journaux, images et désassemblages instrumentés : artifacts/dreamcast-memory-validation/vk-descriptor-write.

État des appelants : les deux managers utilisent déjà WritePolySet, avec au plus trois entrées en normal (image + deux buffers) et quatre en OIT (deux images + deux buffers). Le helper commun réserve quatre éléments ; aucune capacité ni fonctionnalité supprimée. Le code courant ne possédait plus le chemin image unique cité par le texte du plan : celui-ci est rétabli avec le cas buffer unique.

Désassemblages ordinaires (sondes absentes) : jit-ordinary-Debug.txt et jit-ordinary-DebugOptimized.txt. Préparation JIT explicite des deux méthodes, sans exécuter de nouveau le jeu. Debug MinOpts : réservation fixe de 704 octets dans UpdateDescriptorSets, 1 257 octets de code ; DebugOptimized FullOpts : réservation fixe de 360 octets, 815 octets de code. Aucun NEWARR ni réservation dépendant de updates.Length dans cette méthode. Les trois réservations dynamiques et les trois replis CORINFO_HELP_NEWARR_1_VC sont exclusivement dans UpdateMultipleDescriptorSets (2 198 octets Debug, 1 060 DebugOptimized). Il ne s’agit pas d’un gain de FPS mesuré.

Clôture 9.8 : compilation Chips ordinaire Debug et DebugOptimized réussie ; banc ordinaire Debug reconstruit sans erreur. Sondes C#, template, scripts et dossiers binaires privés supprimés ; Program.cs restauré. Les journaux, captures et désassemblages restent dans artifacts/dreamcast-memory-validation/vk-descriptor-write. Le plan ne reçoit que les coches des actions réalisées.

## Exécution du complément 17.2 associé au 9.8

- [x] Terminer 17.2 avant le groupe GD-ROM, selon la table d’exécution.
  - [x] Modifier src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs selon le diff 17.2 : corps unitaire commun avec locaux image/buffer et extraction UpdateDescriptorSetBatch, seuil et ordre multiples inchangés.
  - [x] Instrumenter temporairement ce fichier et artifacts/emulation-cadence/Program.cs pour vérifier les descripteurs réels 0/1 image/1 buffer/2/16/17 sous Vulkan et OIT ; enregistrer les résultats dans artifacts/dreamcast-memory-validation/vk-descriptor-write/point17.2. Restaurer les sources et supprimer sondes, scripts et binaires privés après usage.
  - [x] Enregistrer les désassemblages ordinaires Debug et DebugOptimized des deux méthodes dans le même dossier ; reconstruire le banc ordinaire et consigner les vérifications, sans attribuer un gain de FPS.

Validation 17.2 : diff unitaire commun appliqué, méthode multiple nommée UpdateDescriptorSetBatch conformément au patch. Les deux backends passent les six cardinalités 0, 1 image, 1 buffer, 2 mixtes, 16 et 17 sur de vrais ensembles Vulkan. Même contrôle complet des champs/pointeurs que 9.8, DstArrayElement=1 ; zéro appel natif pour zéro entrée, un appel pour chaque lot non vide. Pas de couche Khronos installée (limite déjà relevée au 9.6) : les preuves présentes sont les assertions pré-appel, les appels réels et leur exécution, pas un journal de validation Khronos.

Deux contrôles courts Skies PAL, Debug, SH-4/ARM7 dynarec, DSP désactivé, natif synchrone, 12 appels de chauffe puis 12 contrôlés : chacun 12 GPU / 12 VBlank, 48 000 064 cycles, 10 752 trames audio, même PCM 2EFE5C76952E7614D27754C6E359B3AD9213B48E1842C9CD7D5385B9DD6594AB. Débits instrumentés Vulkan 44,34 / OIT 35,63 publications/s : fenêtres courtes de contrôle, pas une comparaison de gains. Sources, captures et désassemblages : artifacts/dreamcast-memory-validation/vk-descriptor-write/point17.2.

JIT ordinaire après retrait des sondes : UpdateDescriptorSets réserve une pile fixe de 608 octets en Debug (1 003 octets de code), 296 octets en DebugOptimized (555 octets de code). Les trois allocations dynamiques restent dans UpdateDescriptorSetBatch ; seuil 16 et ordre inchangés. Le désassemblage du 9.8 précédent donne respectivement 704/360 octets et 1 257/815 octets : le corps commun prescrit réduit ici le code et la réservation fixe, sans établir un gain de cadence. Aucun benchmark Sonic supplémentaire ni attribution de gain ; le critère de paires avant attribution reste respecté par absence d’attribution.

Clôture 17.2 : Chips ordinaire compilé Debug et DebugOptimized, banc ordinaire Debug compilé sans erreur ; Program.cs restauré, toutes les sondes/templates/scripts/binaires privés supprimés. Les tests nécessitant des fichiers externes ne restent pas dans les sources. Les résultats restent dans le suivi ; le plan reçoit uniquement sa coche.

## Exécution 10.1 et réalisation 14.2 — cache GD-ROM

- [x] Terminer 10.1 avec le patch 14.2, avant Maple.
  - [x] Modifier src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs, GdRomInterface.cs et src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastDiscDrive.cs selon le diff 14.2 : Memory<byte> finale pour secteurs complets, contrôles 64 bits, voie pointeur/2340 conservée et lecteurs liés une fois au montage.
  - [x] Créer tests/RetroMediaLab.Chips.Tests/Controllers/Sega/GdRom/GdRomMediaTests.cs avec les contrôles autonomes prescrits : tailles, pistes données/audio et limites FAD, trous, disque retiré, lectures partielles/repli brut et sous-canal. Vérifier que la destination est le tableau fourni à son offset exact et que stopOnMiss conserve son comportement.
  - [x] Exécuter les tests ciblés avec les projets existants ; si le projet temporaire prescrit artifacts/gdrom-media-validation est nécessaire, le créer, conserver son journal puis supprimer ce projet et ses binaires. Valider aussi les deux scénarios DMA existants (frontière RAM et annulation) dans le cœur actuel ; consigner les octets, compteurs/IRQ et le contrôle CDDA dans le suivi sans modifier les critères du plan.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec le vecteur 14.2 de piste données suivie de piste audio : motifs distincts, échec brut partiel puis repli, sous-canal alterné et publication après remplissage du secteur. Exécuter uniquement ce vecteur après son ajout ; les douze cas DMA/PIO/CDDA déjà passés ne nécessitent pas de répétition.

Validation 10.1 / 14.2 terminée. Le diff 14.2 a été extrait du plan et appliqué aux trois fichiers, sans changement de contenu du plan. La surcharge Memory<byte> vérifie count × sectorSize en ulong ; 2048 et 2352 reçoivent directement la tranche du cache. Les pointeurs HLE et les 2340 octets conservent le scratch et la sélection de fin de secteur. Un échec brut suivi de données conserve le remplissage à zéro des 304 octets finaux. Les trois lecteurs asynchrones sont liés une seule fois au montage ; ReadSector conserve son unique achèvement ValueTask et aucun pointeur n’est retenu pendant l’attente.

Cinq tests autonomes GdRomMediaTests passent en Debug dans le projet Chips.Tests complet : trois tailles et passage données/audio, identité du tableau/offset final, lecture pointeur équivalente, repli après écriture partielle, absence de repli CDDA/2340, sous-canal 96 octets ou absent, trous et média retiré, taille non gérée, FAD de fin et stopOnMiss, contrôle de capacité 64 bits, Fill DMA et compteurs sans seconde lecture. Le vecteur demandé dans DreamcastMemoryTests passe également : motifs brut/données/audio distincts, notification de sous-canal après remplissage complet de chaque secteur, FAD et ordre de callbacks exacts à la jonction des pistes.

Douze cas existants du projet LocalEmulationTests complet passent en Debug : six DMA (interpréteur/dynarec × normal/frontière/annulation), un PIO couvrant secteurs 2048/2340/2352 et commandes TOC, cinq CDDA couvrant PCM AICA gauche/droite et reprise après pause, relance, arrêt et disque échangé. Ils vérifient les adresses, compteurs, octets RAM, IRQ Holly/SH-4, acquittement et échantillons PCM attendus. Aucune temporisation ni politique d’échec modifiée. Les anciennes erreurs de compilation indiquées historiquement dans le plan ne sont plus présentes : les deux projets complets compilent. Le banc temporaire BootTests disparu n’a pas été recréé : ces cas tournent directement sur le cœur SegaEmu courant dans son projet de tests existant.

Le projet temporaire demandé artifacts/gdrom-media-validation a aussi exécuté les cinq cas média avec AssemblyName RetroMediaLab.Chips.Tests, puis a été supprimé avec obj/bin dans finally. Aucun fichier de test externe nouveau n’est conservé. Les nouveaux tests permanents sont autonomes en mémoire ; les tests préexistants utilisant des firmwares synthétiques restent inchangés. Construction SegaEmu Debug sans erreur (39 avertissements préexistants). Journaux : artifacts/dreamcast-memory-validation/gdrom-media-tests.log, gdrom-core-dma-tests.log ; vecteur 14.2 et contrôle temporaire : artifacts/emulation-cadence/plan-14.2-memory-tests.log et plan-10.1-temporary-tests.log. Aucun gain de FPS annoncé : ce point ne prescrit pas de campagne de cadence.

## Exécution 10.2 et réalisation 14.3 — réponses Maple différées

- [x] Terminer 10.2 et 14.3 avant la commande LCD 10.3.
  - [x] Modifier src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs et MapleConfiguration.cs selon 14.3 : triplets adresse/début/longueur, tableau réutilisable, réservation vérifiée, curseur remis à zéro aux abandons et format de sauvegarde inchangé. Conserver les protections RAM déjà présentes dans Schedule et vérifier aussi la dernière adresse ; livrer via WriteBlockWithoutMmu au même instant.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs avec les contrôles prescrits de réponses vides, croissance, bornes/longueur refusée, abandon et restauration avant IRQ dans les deux modes d’endianness. Réutiliser les cinq tests existants de manette/périphérique absent/frontière RAM ; ne pas recréer le banc supprimé.
  - [x] Exécuter uniquement les tests Maple concernés avec le projet complet, consigner le format binaire, les octets/IRQ et résultats dans ce suivi et artifacts/dreamcast-memory-validation/maple-dma-tests.log. Ne cocher les deux points qu’après validation de tous leurs critères.
  - [x] Restaurer après usage le contenu préexistant de Dreamcast.Boot.Tests.Current.Core.cs et reconstruire le projet de tests ordinaire : les nouveaux contrôles machine utilisent les fichiers BIOS temporaires de WithSyntheticBoot ; ils doivent donc être retirés après exécution avec leurs scripts/artefacts temporaires, conformément aux règles de fabrication. Conserver uniquement leurs journaux de validation.

Validation 10.2 / 14.3 : tableau de mots réutilisable et liste (adresse, début, longueur) en place. Réservation bornée à DmaOutputWordCount et addition vérifiée ; croissance géométrique ; copies immédiates des mots issus de la pile. Tous les anciens sites Clear remettent aussi le curseur à zéro. Sérialisation inchangée : adresse, longueur, mots, puis périphériques, avec validation de longueur avant réservation au chargement.

La voie Schedule possédait déjà une correction par WriteBlockWithoutMmu et une protection de l’aire RAM 0C–0F. Le contexte ancien du diff 14.3 ne correspondait donc plus exactement. Cette correction existante est conservée ; le triplet et la tranche remplacent le tableau par réponse, et la dernière adresse est vérifiée en plus du début. Zéro adresse lève toujours MapleOverrun ; une réponse vide valide n’écrit rien. Aucune modification du délai calculé, de MDAPRO, de l’ordre des réponses ou du thread de livraison.

Sept contrôles réussis au premier passage : les cinq cas préexistants MapleDmaReadsControllerAndReportsDisconnectedPort et deux nouveaux cas (stockage/format/croissance/refus, abandon/curseur). Trois nouveaux contrôles ont initialement échoué à cause des tests : attente d’une sentinelle située sur le même octet physique qu’une écriture valide par miroir ; utilisation de ManagedCore.SaveState non disponible pour ce BIOS synthétique ; MMSEL écrit à 6C80 au lieu du registre réel 6CE8. Les tests ont été corrigés, sans modifier la production sur cette base. Les trois seuls cas concernés ont ensuite passé : frontière et dernière aire RAM, restauration avant IRQ en MMSEL=1 et MMSEL=0. Les deux reprises utilisent le sérialiseur Dreamcast existant comme les autres tests synthétiques du cœur.

Preuves nouvelles : quatre réponses de tailles 1/0/256/256, 513 mots conservés après croissance ; format adresse/longueur/mots lu explicitement et snapshot re-sérialisé identique ; 257 et -1 refusés avant réservation, longueur 257 en sauvegarde refusée avant ajout ; écritures 0CFFFFFC → 0D000000 correctes, réponse franchissant 0FFFFFFF refusée avec MapleOverrun et sans écriture partielle ; deux réponses différées restaurées avant IRQ dans chaque ordre d’octets, RAM inchangée avant livraison puis mêmes 128 octets et réponse de périphérique absent, MapleDma et curseur zéro après livraison ; abandon sans écriture ni IRQ et nouvelle réservation depuis le début. Les tests existants confirment manette, périphérique absent, déclenchement direct/VBlank, table et réponse sur miroir RAM, arrêt par MDEN et acquittement IRQ.

Journaux : artifacts/dreamcast-memory-validation/maple-dma-tests.log (sept réussites, trois échecs initiaux de tests), maple-dma-failed-details.log (diagnostic précis), maple-dma-recheck.log (les trois reprises réussies). Les dix cas attendus ont donc chacun une exécution réussie ; aucun critère affaibli. Dreamcast.Boot.Tests.Current.Core.cs restauré byte pour byte dans finally, nouveaux tests utilisant les fichiers externes du BIOS synthétique et scripts supprimés, projet LocalEmulationTests ordinaire reconstruit en Debug sans erreur (plan-10.2-final-tests-build.log). Les tests préexistants sont conservés. Aucun gain FPS revendiqué ni campagne supplémentaire.

## Exécution 10.3 — commande LCD VMU

- [ ] Terminer les critères du 10.3 sans modifier la réponse compatible en l’absence de preuve matérielle.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs avec un périphérique VMU en mémoire : motifs flash/LCD distincts, réponse actuelle de BlockRead LCD, écran initial blanc, écriture LCD, restauration et notifications port/logement sans trame vidéo. Le périphérique de test ne doit ouvrir aucun fichier et doit être libéré dans finally.
  - [x] Consigner dans ce document le résultat ciblé et la provenance du paquet physique demandé au 10.3 ; si aucun paquet n’est disponible, indiquer explicitement la preuve manquante sans inventer de réponse matérielle ni cocher le point original.
  - [x] Restaurer Dreamcast.Boot.Tests.Current.Core.cs après le contrôle LCD : le projet n’autorise pas unsafe par défaut ; utiliser AllowUnsafeBlocks=true uniquement pour ce contrôle temporaire de l’API native existante, retirer ensuite la sonde et reconstruire le projet ordinaire sans changer son csproj.
  - [x] Créer temporairement tests/RetroMediaLab.LocalEmulationTests/Interface/EmulationViews/Plan103PeripheralScreenTests.cs pour vérifier le présentateur RML sans nouvelle trame principale : quatre coins et logements, notifications, raccourci de visibilité et changement de machine. Fermer et détacher fenêtre, présentateur, surface et vue dans finally ; réutiliser le Dispatcher de tests existant. Supprimer ce test et reconstruire le projet ordinaire après usage ; conserver son journal.

Validation logicielle 10.3 : le contrôle VMU en mémoire passe pour les huit couples port 0–3 / logement 0–1, sans ouvrir de fichier de VMU. Flash remplie de 0x5A et LCD de 0xFF : BlockRead (commande 0x0B, fonction 0x04000000, paramètre 0) renvoie actuellement DataTransfer 0x08, 200 octets de payload dont fonction, paramètre et les 192 octets 0x5A de flash. Ceci vérifie uniquement la compatibilité actuelle et ne prouve pas la réponse du matériel. L’écran initial est blanc, l’écriture 0x0C de LCD 0xFF publie 1 536 pixels noirs, l’ancien instantané blanc reste inchangé ; remise à zéro et restauration republient les pixels attendus sans trame vidéo. Dispose publie le retrait, et tous les callbacks conservent le port et le logement.

Le contrôle du présentateur RML passe : aucun événement FrameReady, quatre notifications d’écrans disposés aux coins 1 bas gauche / 2 bas droite / 3 haut gauche / 4 haut droite, masquage et réaffichage via TogglePeripheralScreens, remplacement des pixels, changement de machine avec désabonnement de l’ancienne, retrait final et aucun abonné après Dispose. La route du raccourci existant dans MachineController appelle cette méthode ; aucun nouveau raccourci ajouté. Fenêtre, popup, vue, présentateur et travailleur sont libérés en finally ; le Dispatcher de tests existant est fermé par sa fixture. Aucun test de scanout physique ou de manette réelle prétendu.

Journaux : artifacts/dreamcast-memory-validation/vmu-lcd-compatibility-tests.log et vmu-lcd-presentation-tests.log. Le test bas niveau nécessitait AllowUnsafeBlocks=true uniquement pour sa compilation temporaire ; le csproj n’a pas été modifié. Les deux sondes ont été retirées, CurrentCore.cs restauré, puis le projet ordinaire reconstruit en Debug sans erreur (plan-10.3-final-tests-build.log).

Preuve manquante du 10.3 : aucun paquet de réponse de VMU physique avec motifs flash/LCD distincts n’est disponible dans les références identifiées ; le plan indique déjà cette absence. La commande de production reste donc strictement inchangée, conformément à sa branche conditionnelle. Une demande de paquet et de code de commande est présentée à l’utilisateur. Le point original reste non coché ; aucune tâche ultérieure n’a été exécutée à sa place.
  - [ ] Compléter docs/emulation/dreamcast-suivi-validation.md avec le paquet de réponse matériel et sa provenance lorsqu’ils sont fournis, puis appliquer uniquement la branche du 10.3 établie par ce paquet ; ne pas inventer ce résultat ni cocher le point avant la preuve requise.
