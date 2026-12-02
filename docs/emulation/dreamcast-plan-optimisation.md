# Dreamcast dans SegaEmu et RML — audit et plan d’optimisation

**Worktree examiné les 1er et 2 décembre 2026.** La branche est `osd-support`. Les résultats ci-dessous proviennent des relevés existants. Les cases correspondent au travail à réaliser par le prochain intervenant. L’ordre d’exécution privilégie l’interpréteur SH-4, l’ARM7 interprété, les chemins partagés, puis les recompilateurs. Les renvois conservent leurs identifiants. Le [tableau d’ordre d’application](#ordre-execution) indique quand appliquer chaque correctif et regroupe les sections qui décrivent la même modification.

## Références de comparaison

| État | Modifications à considérer | Risque ou conclusion du diff |
|---|---|---|
| A · `e5f7604d41ead4fd780ffa224567049ff2f0c9f5` | Référence Git du grand tableau de cadence. Le dépôt contient les résultats et le code des modules. | Le binaire exact du banc, son état de jeu original et ses paramètres effectifs ne sont pas tous identifiés par ce commit. |
| A → B · `529df64d6f1b2381442d78db6d730d4d3f02f638` | En production, `Sh4.StoreQueueWriteback.cs`, `PvrTextureCache.cs`, `PvrVulkanDrawer.cs` et `PvrVulkanDrawer.Contracts.cs`. Préparation et invalidation avant écriture SQ, adressage/clipping/retour en début de VRAM du RTT, durée de vie des framebuffers Vulkan. Remplacement de tests utilisant l’ancien cœur. | Les trois premiers chemins changent les octets visibles ou le moment où une ressource peut être détruite. Restaurer l’ancienne boucle entière réintroduirait des défauts mémoire. Les tests de compatibilité décrivant un écart matériel ne constituent pas une spécification de la console. |
| B → C · `67d8e08da189839b1ea9f63baeb88f5f0f12da0a` | SH-4 · `BlockManager`, `CoreRegisters`, `Cycles`, `Interface`, `Interpreter.Execution/Fpu/IntegerOpcodes`, `Memory` et `OpcodeTable.Contracts`. Bus · `Holly/Sh4AddressSpace.cs`. Vidéo · `PowerVr2Ta.Constants/Vertices`, `PvrRenderer`, `PvrVulkanDevice` et les deux `PvrVulkan*Pipeline.Contracts`. App · `WpfVideoSurface`, `SoftwareVideoFrameProcessingWorker`, `EmulationVideoPixelFunctions`. | Examiner séparément l’état flottant du thread, les alias RAM, les frontières du DMA, les cycles et le décodage, la lecture 16 bits, l’identité des délégués TA, le stockage des descripteurs, le format et la propriété des images WPF. Ces modifications touchent des charges différentes. |
| C → worktree | `Arm7Di.cs`, `.Interpreter`, `.Recompiler`, `.X64Recompiler` ; SH-4 `BlockManager`, `Cycles`, `FastMmu`, `Memory`, `Mmu.Contracts`, `OpcodeTable.Contracts`, `X64Recompiler.MainLoop` ; `PvrTextureCache` et `PvrVulkanDevice`. Test `DreamcastMemoryTests` et deux relevés Markdown. | Le diff de contenu montre la séparation du dispatch ARM, le passage natif de sa boucle, la traduction d’instruction et l’ASID, l’indexation FPCB, le retour partiel du calcul des cycles, la remise à zéro des protections, la copie DMA contiguë, les segments RTT et le descripteur image unitaire. Le diff de contenu de `Sh4.Interpreter.Fpu.cs` est vide dans cet intervalle. |
| Composants hors de ces diffs | SegaEmu machine, firmware, GD-ROM, Maple, réseau, AICA/DSP, pilotes D3D11 et OpenGL. | Une modification d’un consommateur commun peut les affecter. Un défaut dans leur implémentation préexistante demande une preuve indépendante avant de l’attribuer à A → C. |

### Pourquoi le chiffre de 201,58 FPS ne suffit pas à identifier un changement fautif

| Taxi 2, dynarec Release | Conditions ou comparaison | FPS observés |
|---|---|---:|
| Tableau historique · D3D11 natif synchrone sans OIT | Référence à 59,945 Hz, 300 appels de chauffe, 600 mesurés en 10 fenêtres de 60 | 146,05 / **201,58** / 249,53 (min / moy / max) |
| Même sauvegarde PAL disponible, même fenêtre dans cette comparaison | `quick-Release` / version avant restauration / lot restauré | 105,85 / 118,13 / 117,83 (trois moyennes) |
| Code historique recompilé / lot restauré | Même état PAL, 90 + 120 appels, quatre fenêtres de 30, ordre A/B/B/A | 94,94 / 102,54 (deux moyennes) |
| Code historique recompilé / version comparée | Même autre sauvegarde disponible à 59,945 Hz, 300 + 600 appels | 166,81 / 170,44 (deux moyennes) |

Les 201,58 FPS restent le relevé historique. Les 166,81 et 170,44 FPS comparent deux codes sur le même état disponible. La seule attribution soutenue par cette dernière paire est l’absence de baisse moyenne sur **cette** comparaison. La cible de 200 FPS correspond à 5 ms de temps hôte par image effectivement produite. Le PAL du jeu, le budget du SH-4 et les fréquences audio et vidéo émulées restent des entrées du banc. [Campagne par jeu](dreamcast-fps-par-jeu.md) · [Comparatifs, protocoles et restaurations](dreamcast-fps-apres-corrections-memoire.md).

## 1. Établir la référence avant les changements de code

- [x] **1.1 — P0 · sans dépendance. Modifier le banc existant** `artifacts/dreamcast-memory-validation/Program.cs`, point d’entrée qui lit `args[4]`, boucle de chauffe et publication `VIDEO`. L’entrée valide déjà la casse des six backends et refuse une présentation native qui publie des images CPU. Garder ces deux contrôles. Ajouter au début du relevé les empreintes SHA-256 du disque ou de son manifeste de pistes vérifié, de l’état, de la séquence d’entrées, du banc et des DLL effectivement chargées ; relever `Assembly.Location` et le MVID pour distinguer module installé et module compilé. Inscrire séparément région, cadence **effective** lue après restauration, SH-4, ARM7, DSP, backend, OIT, présentation, multithreading, résolution, état des caches, configuration JIT et limiteur. Refuser toute paire avec un champ différent en dehors de la variable testée. Pour un réglage absent de l’ancien binaire, inscrire « inconnu » et exclure la paire du calcul causal. La référence externe de cette tâche est le banc RML lui-même. Flycast ne possède pas le contrat de présentation WPF.
  - [x] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour publier `BENCHMARK_IDENTITY` avec les empreintes des fichiers, le MVID, les chemins des assemblages chargés et la cadence effective. Le comparateur lit l’objet JSON via `RML_BENCH_REFERENCE_IDENTITY` et accepte uniquement les différences explicites de `RML_BENCH_CHANGED_FIELDS`.
  - [x] Compléter le banc Cadence avec les réglages lus après restauration, les modes JIT des assemblages et le cache shader initial. Rejet de effective.region vérifié sur Taxi 2 PAL.
  - [x] Modifier le banc pour relever le SHA-256 des pistes résolues par MediaEngine et rejeter une référence dont la fenêtre diffère. Rejet `totalCalls` vérifié en passant de 36 à 37 appels sur la même sauvegarde PAL de Taxi 2.
  - [x] Modifier Program.cs pour vérifier le type du backend PowerVR2 initialisé avant la mesure. Taxi 2 confirme le backend Direct3D 11 réel. Le contrôle rejette Vulkan, Direct3D 11 OIT et le backend sans rendu quand Direct3D 11 normal est demandé.
  - [x] Relever le cache applicatif initial, la synchronisation de la surface hôte et les réglages effectifs du PowerVR2. Le banc appelle directement le cœur sans attente de cadence hôte. Le contrôle rejette une paire dont le cache Direct3D 11 est froid dans un seul passage. Le cache pilote OpenGL est inconnu et exclut la comparaison causale. Les anciennes identités incomplètes restent documentées.
- [ ] **1.2 — P0 · après 1.1. Distinguer les compteurs dans ce même fichier.** Dans la boucle qui incrémente `completedFrames`, `cpuFrames` et `nativeFrames`, garder quatre grandeurs séparées : appels à `RunFrame`, VBlank émulés, images CPU nouvelles, publications GPU acceptées. Pour le débit présenté, compter une publication unique à partir de son identifiant ou de son callback consommé ; pour le débit d’émulation, prendre le delta de VBlank et les cycles. Mesurer les deux sur la même durée murale. Calculer `moyenne = somme(images) / somme(secondes)`, minimum et maximum sur fenêtres de même taille ; afficher l’unité et les deux numérateurs. Un polling répétant la dernière image ne compte pas deux fois. Une mesure `none` porte l’unité « appels/s » ou « VBlank/s » selon le compteur. Tester sur une fenêtre connue avec une image dupliquée, une publication manquée, puis un nom de backend mal orthographié. Critère : compteur et rejet exacts pour chaque cas.
  - [ ] Modifier le banc pour publier les compteurs d’émulation distincts des compteurs vidéo. Essai court Taxi 2 PAL en Debug dynarec sur D3D11 capture après 12 appels de chauffe : 24 appels, 24 VBlank, 24 publications CPU, 96 000 128 cycles et 50 Hz effectifs. Ce passage valide la remontée des compteurs sur une scène jouable. Le scénario de duplication reste à vérifier.
  - [ ] Modifier artifacts/dreamcast-memory-validation/Program.cs pour séparer les bornes par fenêtres entières, le PCM mesuré et les publications uniques, et refuser le mode none si le binaire ne peut pas désactiver la capture.
  - [ ] Modifier temporairement Program.cs dans Cadence pour répéter une lecture et sauter une publication sur Taxi 2, puis restaurer le fichier et sa DLL après le contrôle.
  - [ ] Modifier le relevé de cadence avec le contrôle des publications dupliquées et absentes, des fenêtres incomplètes et du rejet des modes invalides.
- [ ] **1.3 — P0 · après 1.2. Ajouter la référence retenue au relevé existant** `docs/emulation/dreamcast-fps-apres-corrections-memoire.md`, dans le tableau du jeu concerné. Rejouer *ultérieurement* uniquement les modes touchés, même sauvegarde jouable conservée et mêmes entrées. Comparer A/B/B/A après chauffe, sans limiteur et sans modèle local chargé. Pour un résultat dans la dispersion de deux binaires identiques (6,8 % déjà observés dans un essai), répéter dans l’ordre inverse, donner les valeurs par paire avec les empreintes audio/vidéo et les cycles. Aucune conclusion de gain si l’effet change de signe sans séparation de la dispersion. Garder les références non appariables avec leurs conditions. Cela évite de sacrifier les progrès de l’interpréteur pour tenter de reproduire un chiffre obtenu sur une autre charge.

  - [ ] Ajouter les relevés de référence Taxi 2 PAL au document de cadence avec les journaux sources, la fenêtre et les limites du protocole historique. Appliquer le lot A/B/B/A aux prochains changements évalués.

Les points suivants utilisent les noms de fichiers du worktree. Les chemins abrégés `SH4/`, `ARM7/`, `PVR/` et `DC/` désignent respectivement `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/`, `src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/`, `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/` et `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/`.

## 2. Interpréteur SH-4 — retirer le travail hôte qui se répète, puis corriger les écarts architecturaux

- [ ] **2.1 — P1 · après 1. Supprimer la table de fermetures inutilisée.** Dans `SH4/Sh4.AddressSpace.Machine.cs`, `Sh4AddressSpace.InterpreterHandlers` appelle `Array.ConvertAll` sur les 65 536 entrées, capture `handler` et construit un délégué par encodage, même quand les entrées partagent leur descripteur. Dans `SH4/Sh4.Interface.cs`, `Sh4Context.GetInterpreterOpcode` est sa seule lecture dans `src`. Supprimer ce membre et cet accesseur ensemble après recherche de leurs deux noms dans la solution, tests et appels par réflexion compris. Si un consommateur de test doit exécuter un opcode, y appeler `OpcodeTable[opcode].InterpreterOpcode!(interpreter, context, opcode)` avec son instance explicite. Garder `Sh4OpcodeTable.OpcodeDescriptors` et `NativeOpcodeHandlers`, utilisés respectivement dans la boucle et les fallbacks natifs. L’effet attendu porte sur la construction d’une machine, les allocations et la rétention, pas sur les FPS en régime établi. Valider le démarrage, `Step` et un bloc avec fallback sur deux créations/destructions successives. [Dispatch Flycast][int].
  - [ ] Supprimer la table `InterpreterHandlers` de `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.AddressSpace.Machine.cs` et son unique accesseur dans `Sh4.Interface.cs`. La recherche dans les sources et les tests ne trouve aucun autre usage.
  - [ ] Vérifier deux créations et fermetures successives en Debug. Le démarrage et le pas à pas interprétés ainsi que le repli du dynarec sur LDTLB dans un slot passent dans chaque session. Le test temporaire a été retiré et le banc recompilé. Journal sh4-dispatch-lifecycle.log dans artifacts/dreamcast-memory-validation.
- [ ] **2.2 — P1 · après 2.1. Spécialiser le point d’appel géré de la boucle, à sémantique inchangée.** Dans `SH4/Sh4.OpcodeTable.Contracts.cs`, faire de `InterpreterOpcode` un pointeur **managed** typé `delegate* managed<Sh4Interpreter, Sh4Context, uint, void>` ; rendre le descripteur `unsafe`. Dans `SH4/Sh4.OpcodeTable.cs`, pour chaque cible distincte des lambdas `static (interpreter, context, opcode) => interpreter.Execute_…(context, opcode)`, déclarer un relais statique possédant ces trois paramètres et exactement ce corps. Remplacer la lambda par `&NomDuRelais`, y compris pour `MissingOpcode` et le piège du firmware. Garder le décodage SHIL et les entrées natives séparés. Dans `SH4/Sh4.Interpreter.Execution.cs`, `Run` et `ExecuteOpcode`, appeler ce pointeur dans un contexte `unsafe` ; conserver le même descripteur local pour `CountCycles`, l’avancement du PC avant fetch et la garde FD avant exécution. Le but est de supprimer l’invocation du délégué en MinOpts. Le `calli` reste indirect. L’alternative n’est retenue que si le désassemblage du nouveau `Run` élimine bien le transit et si Debug progresse sans perte démontrée en DebugOptimized. En cas d’échec conserver 2.1 et la boucle aplatie de C. Valider les 65 536 associations contre `Mask/Value`, les PC de l’opcode illégal et du HLE, puis les mêmes cycles et sorties sur Chaos 0. [Table Flycast][ops] · [boucle reicast][rei].
  - [ ] Modifier les trois fichiers SH-4 de 2.2 pour émettre un appel indirect managé. Les 214 descripteurs reconstruits correspondent exactement à ceux de HEAD, ordre, masques, cibles et initialisation des 65 536 entrées compris. Taxi 2 PAL en Debug a exécuté 24 trames mesurées avec 24 VBlank, 24 images CPU et 96 000 128 cycles. La comparaison A/B et le désassemblage restent à produire.
  - [ ] Restaurer les appels par délégué dans les trois fichiers de 2.2. Sur Taxi 2 PAL en Debug, après 24 appels de chauffe, A/B/B/A donne 6,09 / 6,08 / 5,98 / 5,94 FPS. Les quatre passages publient 48 images pour 48 VBlank et 192 000 256 cycles avec le même PCM. Le gain requis pour garder le pointeur managé est absent sur cette scène.
  - [ ] Consigner la décision de conserver les délégués. Le candidat ne franchit pas le critère Debug sur Taxi 2, ce qui arrête son évaluation avant les essais réservés à une adoption. Onze cas Debug sur le chemin conservé passent pour les opcodes illégaux, le PC de reprise et le repli LDTLB en slot. Journal sh4-dispatch-retained.log dans artifacts/dreamcast-memory-validation.
- [ ] **2.3 — P1 · après 2.2. Déplacer uniquement les lectures invariantes du calcul des cycles.** Dans `Sh4Cycles.CountCycles(Sh4OpcodeDescriptor)` le code consulte `IsMemoryOperation[opcode.ExecutionType]` puis relit `opcode.Unit` dans trois comparaisons. Ajouter au descripteur un booléen immuable calculé à la création depuis l’unique table existante ; exposer son calcul dans `Sh4Cycles` sous la même compilation conditionnelle `SH4_STRICT_MODE`. Dans `CountCycles` lire `var unit = opcode.Unit` une fois, utiliser ce booléen pour entrer dans le bloc actuel. Garder littéralement `++_memoryOperations < 4`, `_context.Mmu.Enabled ? 5 : 2`, le traitement de `CO/MT`, `IssueCycles`, `_lastUnit` et la multiplication finale par `_cpuRatio`. Séparer cette modification de toute nouvelle représentation de la table. Le regroupement précédemment essayé gagnait en Debug et perdait en DebugOptimized sur une paire ; inspecter les deux JIT et mesurer en ordre inversé. Critère fonctionnel : même suite de deltas sur 1 à 5 accès, alternance MT/EX/CO, bascule MMU entre deux opcodes et slot inclus. Ne pas aligner arbitrairement sur les cycles par bloc du dynarec. [Cycles Flycast][cycles].
  - [ ] Modifier Sh4.Cycles.cs et Sh4.OpcodeTable.Contracts.cs pour calculer la classe mémoire une fois et lire l’unité d’exécution une fois par opcode. Le banc compile en Debug. Taxi 2 PAL reproduit les 48 publications, 48 VBlank, 192 000 256 cycles et le PCM de référence. Mesure exploratoire de 6,04 FPS, dans la dispersion de la référence. Les tests de transitions et la comparaison DebugOptimized restent à faire.
  - [ ] Consigner dans ce document le test A/B/B/A du changement de cycles. Taxi 2 PAL, 24 appels de chauffe, 48 mesurés. Debug : 5,48 / 5,33 / 5,71 / 5,48 FPS. DebugOptimized : 41,56 / 39,82 / 41,96 / 39,64 FPS. Les huit passages ont les mêmes cycles SH-4 (192 000 256), VBlank (48), images publiées (48) et empreinte PCM. Le débit ne démontre aucun gain reproductible sur cette scène. La décision finale attend les tests de transitions prévus par 2.3.
  - [ ] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs avec un contrôle autonome de cinq accès à travers les bascules MMU et de l’alternance MT/EX/CO. Compiler cette classe seule si les autres tests empêchent la compilation.
  - [ ] Restaurer dans Sh4.OpcodeTable.Contracts.cs les champs readonly convertis en propriétés hors prescription. Conserver les changements demandés aux points 2.3 et 2.5.
  - [ ] Modifier temporairement DreamcastBootTests.CurrentCore.cs pour vérifier le débit du compteur de cycles lors du pas à pas sur une branche avec lecture en slot. Restaurer le fichier et recompiler le banc après le contrôle.
- [ ] **2.4 — P0 fidélité · après 2.3. Rétablir la banque du slot de `RTE`.** `Sh4Interpreter.ExecuteReturnFromExceptionDelaySlot` lit l’opcode puis fait `StatusRegister.SetFull(Context.Ssr)` et l’exécute. Le swap de banque dans `Sh4Context.UpdateStatusRegister()` arrive après le slot, dans `Execute_i0000_0000_0010_1011`. Capturer `target = SPC`, faire le fetch du slot sous **l’ancien MD**, restaurer SSR, appliquer immédiatement `UpdateStatusRegister()` **avant** `ExecuteOpcode`, conserver la demande de réévaluation IRQ dans un booléen et la traiter **après** pose du PC cible. Les formes LDC qui chargent SR figurent dans les instructions illégales en slot, y compris en mode privilégié. Les reconnaître au décodage selon 2.5. Garder les exceptions de fetch et d’exécution distinctes. Dans le décodeur, préserver la même distinction d’accès instruction/données. Modifier `TrapSavesStateAndReturnExecutesDelaySlotUsingRestoredBank` pour attendre la banque restaurée dans les deux moteurs, en testant séparément ancienne banque, nouvelle banque, fetch privilégié et données en mode utilisateur ; reprendre le cas d’interruption pendante. Renesas impose au programme d’éviter une exception dans le slot de RTE. Valider le cas défini de banque restaurée avec une instruction de slot autorisée. Bénéfice fonctionnel. [Renesas, description de RTE et traitement des exceptions][shman] · [interpréteur Flycast][int].
  - [ ] Modifier Sh4.Interpreter.Execution.cs et Sh4.Interpreter.IntegerOpcodes.cs pour lire le slot de RTE avant la restauration de SSR, changer de banque avant son exécution et livrer l’interruption après la pose du PC cible. Aligner les assertions du test existant sur la banque restaurée pour les deux moteurs.
  - [ ] Consigner les deux cas RTE validés en Debug avec le projet existant artifacts/dreamcast-core-test-validation/BootTests.csproj. L’interpréteur comme le dynarec incrémentent le R0 de la banque restaurée et préservent celui de la banque du gestionnaire. Les scénarios IRQ pendante et fetch privilégié restent ouverts.
- [ ] **2.5 — P0 fidélité · après 2.4. Générer l’exception invitée pour les slots interdits.** `SH4/Sh4.Decoder.cs` lève `InvalidOperationException("Fatal: SH4 branch instruction in delay slot")` dès que `IsDelaySlot && descriptor.SetsPc`, y compris pour le descripteur utilisé par le test du port avec `0xFFFF`. Utiliser l’opération existante `shop_illegal` avec le PC du slot et `delaySlot=1` ; terminer le chemin qui faute au vecteur d’exception. Conserver les effets architecturaux de la branche qui précèdent le slot. Dans `Sh4.Interpreter.Execution.cs`, soumettre aussi le slot à la règle de légalité avant d’invoquer le handler. Dans `Sh4.OpcodeTable.Contracts.cs`, définir un prédicat commun au moyen des masques architecturaux des branches, `TRAPA`, `LDC Rm,SR`, `LDC.L @Rm+,SR`, `MOV.W/L @(disp,PC)`, `MOVA`, mot indéfini `0xFFFD` et instructions privilégiées lorsque SR.MD=0 ; traiter `BF/S` et `BT/S` aussi quand la condition est fausse. Garder FD comme exception distincte. Le PC visible après exception est le vecteur. Tester PR séparément pour les branches à lien, dont la définition écrit PR avant le slot. Pour un autre mot indéfini, notamment `0xFFFF`, documenter la politique de compatibilité du port : Renesas garantit le cas `0xFFFD`. Remplacer les deux tests d’exception **hôte** par assertions invitées EXPEVT `0x1A0`, SPC de la branche, SSR/SGR et VBR+`0x100` ; vérifier aussi `0x820` pour FD en slot. Conserver un cas exécutable de slot autorisé et réviser explicitement le test actuel qui accepte le MOV PC-relatif en slot. [Renesas, exceptions de slot et instructions retardées][shman] · [décodeur Flycast][decoder] · [redream, traduction et slot][redjit].
  - [ ] Modifier le décodeur, les émetteurs x64 et x86 et l’allocateur SSA pour tester FD au premier opcode FPU et à chaque opcode FPU en slot. Les effets antérieurs sont matérialisés avant la garde. Les quatre cas Debug vérifient 0x800, 0x820 et SPC dans les deux moteurs sur x64. Le chemin x86 et le coût de la garde sur les scènes de référence restent à vérifier.
- [ ] **2.6 — P0 fidélité · après 2.5. Implémenter `MAC.W/L` sous SR.S.** Dans `SH4/Sh4.Interpreter.IntegerOpcodes.cs`, `Execute_i0100_nnnn_mmmm_1111` contient `Die(...S=1)` et `Execute_i0000_nnnn_mmmm_1111`, `Verify(!context.StatusRegister.S)`. Garder les deux lectures signées, les adresses successives lorsque `m==n` et le traitement des fautes avant publication du résultat. Garder l’addition modulo 64 sous S=0. Sous S=1 pour MAC.W, faire `long sum = (int)context.Macl + (long)rm * rn`, borner entre `int.MinValue` et `int.MaxValue`, écrire MACL ; porter le bit de dépassement de MACH selon la description SH-4 de MAC.W (le point sur MACH doit être testé à part). Pour MAC.L, partir des 48 bits signés de l’accumulateur, en ajoutant le produit signé sur 64 bits, borner à `[-(1L<<47), (1L<<47)-1]` ; publier les mots selon l’opération SH-4, y compris les bits définis de MACH. Faire passer le dynarec par les mêmes handlers pour ces encodages tant qu’il ne possède pas une émission équivalente. Étendre `Sh4MultiplyAccumulateReadsTwoOperandsWhenRegistersAlias` aux quatre bornes, sommes négatives sans saturation, MACH initial non nul, registres distincts/alias et faute au deuxième accès. WashingtonDC traite la saturation mais lit les deux adresses avant post-incrément et décrit une incertitude sur MACH : ne pas copier ce corps en entier. [Renesas, MAC.L et MAC.W][shman] · [WashingtonDC, calculs et commentaire sur MACH](https://github.com/washingtondc-emu/washingtondc/blob/3ec558bef53215c4bf346fff4b564b7f75e0618e/src/libwashdc/hw/sh4/sh4_inst.c#L4710).
  - [ ] Modifier Sh4.Interpreter.IntegerOpcodes.cs selon 14.7 et étendre DreamcastBootTests.CurrentCore.cs. Les 16 cas Debug passent dans les deux moteurs, avec saturation aux deux bornes, produit négatif représentable et alias des adresses. La validation matérielle d’une faute au deuxième accès reste ouverte.
- [ ] **2.7 — P1 fidélité · après 2.6. Appliquer les effets FPSCR là où le résultat flottant est produit.** Dans `SH4/Sh4.Interpreter.Fpu.cs`, les handlers `Execute_i1111_nnnn_mmmm_0000…0101` et `Execute_i1111_nnnn_0110_1101` calculent un résultat ou T sans produire systématiquement `Cause/Flag/Enable`. Introduire une fonction commune qui reçoit résultat et masque de causes **avant** modification de FR/DR/T/FPUL. Construire le masque par opération selon les tables du chapitre 6 du manuel Renesas (I, U, O, Z, V, E ; tenir compte de RM, PR, DN et des NaN du SH-4). Remplacer les bits Cause de cette instruction ; accumuler les flags selon le tableau « exception handling » ; si la cause déclenche un trap, lever l’exception FPU invitée au PC original avant écriture du résultat. Les MOV, FABS, FNEG et changements de banque gardent leur traitement bit à bit. Pour l’inexactitude impossible à lire directement en C# managé, utiliser la comparaison du résultat arrondi avec le résultat exact sur significandes entières pour l’addition, le produit et les conversions, quotient/reste pour la division et égalité exacte du carré pour la racine ; réserver le calcul aux opérations qui définissent ces indicateurs. Inclure SS/DS, ±0, infinis, qNaN/sNaN avec le **codage invité**, subnormaux, flags collants, trap activé et slot. Ne pas substituer un changement global d’arrondi du processus au `RestoreHostRoundingMode` par thread. Réutiliser le même traitement sur les fallbacks natifs ; une émission SSE/FMA optimisée devra passer les mêmes vecteurs avant activation. Bénéfice de précision ; chiffrer séparément le coût. [FPU Flycast][fpu] · [règles FPU du chapitre 6 du manuel Renesas][shman].

### Couverture des autres familles SH-4

La table `Sh4OpcodeTable.OpcodeDescriptors` est le point d’énumération commun. Le contrôle suivant vise aussi les familles dont le corps n’a pas changé entre A et le worktree.

  - [ ] Modifier Sh4.Interpreter.Fpu.cs et DreamcastBootTests.CurrentCore.cs pour FCMP/EQ et FCMP/GT. Six cas Debug valident SR.T, les NaN au format SH-4, l’effacement de Cause, la conservation de Flag et le vecteur 0x120 avec SPC et T préservés. La double précision et le chemin natif restent à couvrir.
  - [ ] Étendre le traitement FPSCR commun à FCMP, FDIV et FMUL dans Sh4.Interpreter.Fpu.cs et raccorder les émetteurs x64 et x86. Les cas Debug x64 couvrent les comparaisons, la division et la multiplication en simple et double précision. Le jeu de vecteurs double PR=1 couvre le débordement et le sous-dépassement avec DN=0 et DN=1. Les autres opérations, le chemin x86 en exécution et le coût en jeu restent ouverts.
  - [ ] Modifier Sh4.Interpreter.Fpu.cs et le routage SHIL pour FSQRT avec publication FPSCR avant écriture du résultat. Les 14 cas Debug x64 passent dans les deux moteurs, en simple et double précision. Le trap d’inexactitude conserve la destination et sauvegarde le PC de FSQRT.
- [ ] **2.8 — P1 · après 2.7. Étendre** `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs`, **sur le cœur actuel**. Pour chaque famille ci-dessous, réutiliser les handlers `Execute_i…` associés par masque dans `Sh4.OpcodeTable.cs`. Ajouter seulement les vecteurs manquants aux tests nommés dans ce fichier. Comparer à l’état attendu de la machine, registres non cibles compris ; un simple accord entre deux moteurs peut reproduire la même erreur. [Opcodes et interpréteur Flycast][ops] · [spécification SH-4][shman].

| Famille | Actions et résultats à vérifier |
|---|---|
| MOV immédiat, registre, B/W/L, indexé R0, GBR, PC, pré/post-incrément, MOVA, MOVT | Signer B/W, zéro-étendre les déplacements non signés, aligner la base PC pour MOV.L/MOVA ; faire fauter lecture/écriture avant les effets visibles. Dans `Execute_i0010_nnnn_mmmm_0100` (MOV.B pré-décrément), réutiliser le local `addr` déjà calculé au lieu de recalculer `GeneralRegister(n) + uint.MaxValue` ; couvrir `n==m` avec l’ancienne valeur du registre source. |
| ADD/SUB, ADDC/SUBC/NEGC, ADDV/SUBV, NEG, DT ; AND/OR/XOR/TST/NOT, immédiats et RMW sur GBR ; comparaisons signées, non signées, CMP/STR | Victimes aliasées et frontières `0x7fffffff/0x80000000`, propagation de T, conservation de T sur les opcodes neutres ; un seul read/write MMIO pour les RMW. |
| EXTS/EXTU, SWAP, XTRCT ; ROTL/R, ROTCL/CR, SHLL/SHLR/SHAR, SHAD/SHLD et décalages de 2/8/16 | Signes, ordres des octets et T entrant/sortant ; cas décalage dynamique 0, ±1, ±31 et multiples de 32. |
| MUL.L, MULS/U.W, DMULS/U.L, MAC.W/L, DIV0S/U, DIV1, CLRMAC | MACH/MACL, séquence de divisions avec Q/M/T, S et alias ; comparer à un vecteur de résultat complet, pas seulement au quotient final. |
| BRA/F, BSR/F, JMP/JSR, RTS, BF/T, BF/S, BT/S ; TRAPA, RTE, SLEEP et illégales | Cible capturée avant slot, PR, SR/SSR, SPC, VBR, EXPEVT, ordre des IRQ ; inclure prise/non prise et le réveil par Holly. |
| STC/LDC, STS/LDS, versions mémoire, banques, SGR/DBR, FPSCR/FPUL, SET/CLRT, SET/CLRS, DIV0U, NOP | Lire et incrémenter dans la banque sortante avant d’activer l’entrante. Conserver les bits réservés et l’effet de MD/FD. |
| TAS.B, PREF/SQ, MOVCA.L, OCBI/OCBP/OCBWB, LDTLB | Contrôler lecture-modification-écriture, mapping cache et non caché, writeback des seules lignes sales, exception avant destination, recompilation après changement de traduction. |
| FMOV mémoire et FR/DR/XD sous SZ, FLDI0/1, FSTS/FLDS, FLOAT/FTRC/FCNV ; FADD/SUB/MUL/DIV, FMAC, FNEG/ABS, FSQRT/FSRRA, FCMP/EQ/GT | Comparer les bits FR/DR, T et FPUL ; deux moitiés distinctes pour le FMOV 64 et les deux banques FR ; arrondis, NaN, modes illicites et traps de 2.7. |
| FIPR, FTRV, FSCA, FRCHG, FSCHG | Prélever tous les opérandes avant écrasement (vecteurs aliasés), lire la matrice dans la banque opposée, FSCA sur les 16 bits bas de FPUL, préserver FR/SZ hors opcodes concernés. Valider aussi sur le premier paquet TA de Chaos 0 ayant divergé historiquement. |

## 3. Interpréteur ARM7DI — réduire la taille du dispatch sans déplacer l’audio dans le temps

- [ ] **3.1 — P1 · après 2.8. Mutualiser d’abord la famille STM/LDM.** `ARM7/Arm7Di.Interpreter.cs`, `DispatchMultipleTransfer`. Les suites de seize `if ((opcode & bit) != 0)` répètent lecture/écriture, cycles du premier accès et des suivants pour chaque variante. Le désassemblage MinOpts de cette méthode seule compte **314 914 octets** ; `DispatchDataAndSingleTransfer` en compte 483 407. Le worktree a déjà découpé en trois le dispatch autrefois à 813 482 octets. Conserver le hash 12 bits et la séparation. Dans chaque cas de transfert multiple, conserver son prologue P/U/S/W/L, son épilogue et le traitement distinct de r15. Remplacer **seulement** la séquence des registres ordinaires par une itération des bits à 1 en ordre croissant (`register = BitOperations.TrailingZeroCount(mask); mask &= mask - 1`). Employer le mode de banque déjà codé par ce cas ; conserver au même transfert l’écriture intermédiaire de la base si elle figure dans la liste. Incrémenter `address` après chaque transfert et appliquer `1 + CPUUpdateTicksAccess32(address)` au premier, la forme `Seq32` aux suivants, dans le même ordre par rapport à l’appel mémoire. Ne pas faire passer r15, `SPSR→CPSR`, la liste vide ou les formes `^` par le chemin ordinaire. Essayer d’abord les groupes STM sans `^`, puis appliquer le même remplacement aux groupes restants après égalité du journal (adresse, sens, valeur, tick). Tester les 32 modes de transfert, listes `0000/0001/8000/8001/ffff`, base première/médiane/dernière et FIQ. Bénéfice attendu : réduire le code à compiler et la pression sur le cache d’instructions. [Macros ARM7 de Flycast][armop].
  - [ ] Mutualiser les lectures et écritures de R0 à R14 dans Arm7Di.Interpreter.cs, y compris les groupes avec banque utilisateur et FIQ. Les 12 cas ciblés Debug de DreamcastMemoryTests.cs vérifient les adresses, cycles, writeback, sélection de banques et restauration SPSR/CPSR avec R15. Le média de référence et les traces exhaustives restent à comparer.
- [ ] **3.2 — P1 · après 3.1. Extraire les opérandes décalés communs de `DispatchDataAndSingleTransfer`.** Les groupes logiques et arithmétiques recodent le calcul du registre source et du carry (par exemple cas `0x000/008` et `0x002/00a`). Remplacer les corps identiques du calcul de l’opérande par deux fonctions statiques, l’une pour le déplacement immédiat, l’autre pour le déplacement par registre ; paramètres valeur, type à deux bits, quantité, carry entrant et `out bool carry`. Transcrire les quatre opérations LSL, LSR, ASR et ROR/RRX à partir des cas **existants** ; distinguer quantité immédiate nulle, quantité de registre nulle, égale à 32, supérieure à 32 et rotation modulo 32. Laisser dans chaque appelant le temps de décalage par registre, la valeur PC pipeline, l’arithmétique, la mise à jour des drapeaux et l’écriture exceptionnelle de r15. Garder les encodages qui se chevauchent (multiply, swap, PSR) dans leurs cas spécialisés. Banc de vecteurs avant/après sur Rd/Rn/Rm/r15, quantités 0/1/31/32/33/255 et deux carries ; comparer registres, drapeaux, budget, séquence bus. Attribuer le gain à cette transformation seulement si la taille JIT et le débit le confirment. [ARM7 Flycast][armop].
  - [ ] Modifier Arm7Di.Interpreter.cs pour mutualiser 224 calculs de décalage et DreamcastMemoryTests.cs pour vérifier MOVS. Les 21 tests ARM7 ciblés passent en Debug, dont la lecture de R15 après son incrément et RRX avec les deux carries entrants. La validation PCM et le comparatif de taille JIT restent à faire.
  - [ ] Consigner le contrôle PCM et le débit A/B/B/A à partir de Taxi 2 PAL, 24 appels de chauffe, 96 mesurés, DebugOptimized, SH-4 dynarec, ARM7 interpréteur, capture D3D11. Référence monolithique HEAD adaptée à la signature actuelle de fetch : 18,63 et 17,50 FPS. Dispatch actuel : 28,33 et 28,47 FPS. 384 000 064 cycles, 96 publications, 96 VBlank et 105 984 échantillons par passage avec PCM identique. Ce comparatif mesure ensemble le découpage du dispatch et les deux mutualisations ARM7.
- [ ] **3.3 — P0 de validation · après 3.2. Fixer la frontière ARM7/AICA dans les tests existants.** `ARM7/Arm7Di.cs`, `RunInterpreter` et `Run`, puis `Arm7Di.Recompiler.cs`, `RunDynarec` ou son point d’appel dans la classe partielle. L’interpréteur déduit le budget, boucle tant que `Arm7ClockTicks < 0`, consulte `INTR_PEND` avant fetch, expose r15=PC+8 et avance `R15_ARM_NEXT` de 4. Même une condition fausse coûte les 6 cycles de base de `ExecuteInstruction`. Après **chaque échantillon** `Run` appelle `AicaInterface.TimeStep()`. Ajouter des assertions de séquence pour FIQ juste avant/après l’échéance, instruction conditionnelle non exécutée, branche, SWI, MMIO AICA à la frontière et report du reste au prochain échantillon. Comparer *interpréteur à interpréteur*, *recompilateur à recompilateur* de Flycast sur Space Channel 5, même programme ARM7. Les historiques rapportent une divergence entre les deux moteurs de Flycast eux-mêmes, et un résidu entre homologues de 0,028 % des positions PCM (amplitude maximale 2 sur 16 bits). Pour une optimisation censée être neutre, exiger un PCM identique à sa propre référence et une reprise continue identique depuis savestate. [ARM7 Flycast][arm] · [recompilateur ARM7][armrec].

## 4. Mémoire, MMU et protections — chemins communs aux deux moteurs

- [ ] **4.1 — P0 · défaut de code confirmé · après 2 et 3. Corriger la validité des traductions rapides.** Dans `SH4/Sh4.FastMmu.cs`, `SynchronizeUnifiedFast` appelle `SetRecent` puis `CacheEntry` même si `entry.Valid` est faux. `LookupFast` teste page, ASID ou SH ; `FindEntryByPageSize` teste VPN, taille et ASID/SH. Aucun de ces deux tests ne vérifie V. `EmitRecentInstructionTranslation` dans `Sh4.X64Recompiler.MainLoop.cs` lit aussi directement le pointeur. Avant publication, effacer la récente et retirer les copies mises en cache pour la traduction invalidée ; pour une mise à jour utiliser l’ancienne et la nouvelle identité de la case UTLB. Maintenir par case la dernière identité publiée (VPN masqué, taille, SH et ASID), uniquement pour retirer du seau de la table existante les nœuds correspondants. Retourner après retrait si V=0. Ne publier la nouvelle entrée qu’après avoir normalisé ses bases. Tester V dans `LookupFast` et dans chaque nœud candidat ; en x64 tester `(Data & 0x100) != 0` avant d’utiliser PPN et renvoyer sinon au résolveur. Purger la récente, la traduction d’instructions dérivée et les pointeurs virtuels associés sur TI, reset et restauration. Tester A→B puis V=0, réutilisation de la case avec autre VPN, fetch/lecture/écriture après invalidation, avec et sans bloc précompilé. Critère : aucune exécution du bloc ancien. [MMU rapide Flycast][fastmmu] · [Renesas, chapitre 3 sur la MMU][shman].
  - [ ] Modifier Sh4.FastMmu.cs et Sh4.X64Recompiler.MainLoop.cs pour publier un nœud par case UTLB et vérifier V. Le test Debug vérifie le changement de VPN, le rejet après invalidation, la conservation d’une autre entrée et la restauration des traductions à partir du savestate.
  - [ ] Modifier Sh4.FastMmu.cs et DreamcastMemoryTests.cs pour effacer les entrées de données natives par pages de 4 Kio dans les plages UTLB ancienne et nouvelle. Le test Debug couvre les deux extrémités d’une plage de 64 Kio, la conservation de la page voisine et la seconde invalidation. Deux tests ciblés réussis.
  - [ ] Compléter DreamcastBootTests.CurrentCore.cs avec un scénario exécutant un bloc natif avant et après le remplacement du mapping d’instructions. Le test Debug confirme que la même adresse virtuelle exécute le code de la seconde page physique après le remappage.
- [ ] **4.2 — P0 · défaut de clé confirmé · après 4.1. Rendre les pages partagées indépendantes de l’ASID.** `CacheEntry` choisit le seau avec `entry.Asid` ; `FindEntryByPageSize` choisit le seau avec l’ASID courant, puis accepte `entry.Shared` **dans ce seul seau**. Après éviction de la récente, une page SH peut donc disparaître au changement d’ASID. Calculer le seau sur VPN masqué et taille seulement, pour insertion **et** recherche (supprimer `asid` de `BucketIndex` et de ses appels). Garder ASID dans le filtrage des candidats et appliquer le prédicat de `Sh4Mmu.Match`, y compris MD et MMUCR.SV. Garder les entrées privées des deux ASID dans le même seau ; une réécriture remplace uniquement l’identité concernée par 4.1. Appliquer le même prédicat au raccourci natif, ou l’envoyer au résolveur pour SV=1 en mode privilégié. Tester deux ASID privés sur le même VPN, une entrée partagée insérée sous A et relue sous B **après** utilisation d’une autre page, et SV en utilisateur/superviseur. Mesurer aussi la longueur des chaînes sur Sega Rally 2 ; une collision coûte des comparaisons mais ne doit jamais changer la traduction. Le hachage ASID est aussi observable dans Flycast. [Recherche et seaux Flycast][fastmmu].
  - [ ] Modifier Sh4.FastMmu.cs et Sh4.MmuCore.cs pour indexer par VPN et taille et appliquer Match aux recherches. Le chemin natif renvoie les ASID différents au résolveur, qui tient compte de MD et SV. DreamcastMemoryTests.cs vérifie deux ASID privés, une entrée partagée après éviction de la traduction récente et SV dans les deux modes. Trois tests Fast TLB passent en Debug.
  - [ ] Consigner la mesure des longueurs de chaînes sur Sega Rally 2. Depuis le savestate PAL de course en interpréteur Debug avec Vulkan WPF, les 3 265 768 publications UTLB observées avaient une chaîne de longueur 1. La trace synchrone à chaque publication invalide le chiffre FPS comme référence de performances. La sonde et les fichiers temporaires ont été retirés.
- [ ] **4.3 — P0 · limitation héritée confirmée · après 4.2. Traiter les pages de 1 Kio et leurs droits.** `CacheEntry` exclut `entry.PageSize == 0` et `FindEntry` sonde seulement les tailles 1, 2 et 3. Accepter 0, utiliser `PageMasks[0]` et le décalage 0 déjà prévu dans `FindEntryByPageSize`. Le cache virtuel indexé par `VA >> 12` couvre quatre sous-pages : pour une traduction 1 Kio, sauter toute installation ou consultation qui la présenterait comme valide sur 4 Kio ; utiliser la récente avec son masque 1 Kio ou résoudre avec l’adresse complète. Dans `Sh4.MmuCore.cs`, réutiliser les contrôles de `TranslateData`/`TranslateInstructionAccurate` pour les entrées **architecturales** du mode rapide (V, U/S, PR, D, alignement, P4 et SQ). Passer `Sh4MmuAccess` au chemin rapide ; le premier write sur D=0 doit atteindre `FirstWrite`. Si le résolveur WinCE matérialise des entrées pour sa propre politique de compatibilité, garder son étape distincte après un véritable miss et sa pénalité de 164 cycles. Ne pas traiter une violation comme un miss. Pour multi-hit parmi les entrées UTLB matérielles, reprendre la règle de `LookupFull` ; ne pas compter des copies historiques comme des UTLB supplémentaires. Test : quatre physiques différents dans un même VA de 4 Kio, attributs distincts, modification du deuxième sous-bloc en cours d’exécution, privilège et droits RO/dirty, TEA/PTEH/EXPEVT exacts. [MMU Flycast][fastmmu] · [Renesas, chapitre 3 sur la MMU][shman].
  - [ ] Modifier Sh4.FastMmu.cs et Sh4.Mmu.Contracts.cs pour résoudre les pages de 1 Kio et exclure leur traduction de la table de données native de 4 Kio. DreamcastMemoryTests.cs vérifie quatre traductions physiques distinctes, le fetch et la lecture, puis appelle le résolveur natif et vérifie que la case de 4 Kio reste vide. Les quatre tests Fast TLB passent en Debug.
  - [ ] Modifier Sh4.FastMmu.cs, Sh4.MmuCore.cs et Sh4.Mmu.Contracts.cs pour appliquer PR et D aux accès de données et publier seulement les pages accessibles en lecture et écriture dans les deux modes. DreamcastMemoryTests.cs vérifie la lecture d'une page RO, le premier accès en écriture et l'entrée native d'une page RW déjà marquée D. DreamcastBootTests.CurrentCore.cs utilise un mapping 4 Kio effectivement inscriptible dans son scénario de lecture-écriture. Sept tests Fast TLB et sept essais de démarrage ciblés passent en Debug.
  - [ ] Modifier Sh4.FastMmu.cs et DreamcastMemoryTests.cs pour détecter les chevauchements UTLB, écarter les raccourcis récents susceptibles de masquer une correspondance multiple et tester le fetch, la lecture, l'écriture et la reprise après invalidation. Huit tests Fast TLB passent en Debug. Le mode de recherche des chevauchements reste actif jusqu'à la purge du cache dérivé.
  - [ ] Ajouter à DreamcastBootTests.CurrentCore.cs quatre essais vérifiant TEA, PTEH, EXPEVT, SPC et l'absence d'écriture après un accès protégé ou un premier accès en écriture. Les quatre passent en Debug, en interpréteur et en dynarec.
  - [ ] Modifier Sh4.Mmu.Contracts.cs et Sh4.FastMmu.cs pour purger la plage native utilisée quand PTEH change d'ASID et ne pas publier les pages privées accessibles seulement grâce à SV. DreamcastMemoryTests.cs vérifie qu'une traduction à 128 Mio survit à un changement de VPN seul et disparaît au changement d'ASID. Neuf tests Fast TLB passent en Debug.
  - [ ] Modifier Sh4.Mmu.Contracts.cs, Sh4.MmuCore.cs et Sh4.X64Recompiler.MainLoop.cs pour vérifier PR et SR.MD lors du fetch traduit. DreamcastMemoryTests.cs vérifie qu'une page déjà trouvée en superviseur devient protégée en mode utilisateur. Dix tests Fast TLB et neuf essais d'intégration ciblés passent en Debug.
  - [ ] Modifier Sh4.Mmu.Contracts.cs, Sh4.FastMmu.cs, Sh4.X64Recompiler.MainLoop.cs, Sh4.X64Recompiler.Memory.cs et Sh4.X86Compiler.Opcodes.cs pour appliquer les restrictions des régions hautes lorsque la MMU est active. Le fetch P4 est interdit. Les données P3 passent par le résolveur au lieu de prendre l'identité de la table native. DreamcastMemoryTests.cs vérifie le refus de P3 en utilisateur. Dix tests Fast TLB et onze essais d'intégration ciblés passent en Debug sur x64. Exécution x86 à vérifier.
  - [ ] Étendre DreamcastBootTests.CurrentCore.cs aux adresses P3 et vérifier le fetch, la lecture et l'écriture traduits en interpréteur et en dynarec x64.
  - [ ] Modifier Sh4.MmuCore.cs et Sh4.FastMmu.cs pour partager les contrôles d'alignement, SQMD et de protection du chemin Store Queue. Les treize tests Fast MMU et Store Queue ciblés passent en Debug.
  - [ ] Modifier Sh4.WindowsCe.cs et DreamcastMemoryTests.cs pour traiter les misses en RAM absente et conserver les quatre octets d'une lecture Windows CE dans la RAM invitée, y compris à sa limite. Onze tests Fast TLB passent en Debug. Vérifier encore le chemin à succès sur une scène Windows CE.
  - [ ] Modifier Sh4.FastMmu.cs et DreamcastMemoryTests.cs pour distinguer à l'exécution l'origine Windows CE d'une entrée, donner la priorité à l'UTLB matériel et réserver le conflit aux correspondances matérielles. Le test Store Queue vérifie le repli, ses 164 cycles et le remplacement par un mapping matériel. Douze tests Fast TLB passent en Debug.
  - [ ] Modifier Sh4.MmuCore.cs, DreamcastStateSerializer.Contracts.cs et DreamcastMemoryTests.cs pour enregistrer la provenance Windows CE par case UTLB à partir de V60. Le test vérifie la priorité matérielle après restauration. Les formats précédents restent lisibles avec la provenance matérielle par défaut. Douze tests Fast TLB et onze essais d'intégration passent en Debug.
  - [ ] Consigner dans ce document la validation sur une scène Windows CE.
  - [ ] Modifier Sh4.FastMmu.cs, Sh4.MmuCore.cs et les chemins natifs pour appliquer les droits matériels, distinguer la résolution Windows CE et traiter le multi-hit. Ajouter les contrôles d'exceptions à DreamcastMemoryTests.cs et DreamcastBootTests.CurrentCore.cs.
- [ ] **4.4 — P1 · optimisation justifiée · après 4.3. Conserver la lecture 16 bits directe et étendre uniquement le cas prouvé contigu.** `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Sh4AddressSpace.cs`, `Sh4AddressSpace.Read16` et `Read<T>/Write<T>`. Utiliser `MemoryInformation[address >> 24]` une fois ; en mapping direct, réutiliser le masque/décalage de `GetBlockMapping` et le pointeur de base. Pour tout accès de plusieurs octets dont le dernier octet pourrait sortir de la vue, utiliser le chemin par portions contiguës uniquement pour mémoire ordinaire ; aux registres conserver exactement la largeur demandée et les deux accès 32 bits ordonnés déjà prévus pour 64 bits. Conserver `ReadGuestInstruction` sélectionné par `SetMmuState` et le cache d’instructions quand il est activé. N’appliquer les spécialisations 8/32 qu’aux appelants effectivement chauds en MinOpts ; le critère de sélection est la comparaison au chemin générique sur la même scène, sans régression DebugOptimized. La lecture 16 bits a déjà gagné sur Sonic et Skies dans les deux builds. Garder les tests des alias, de l’extension de signe, de la dernière unité et des effets MMIO. [Mémoire Flycast][memory].
  - [ ] Modifier Sh4AddressSpace.cs et DreamcastMemoryTests.cs pour limiter les accès directs à la vue contiguë et scinder les accès aux frontières. La branche MMIO initiale conserve ses largeurs et son ordre. Les deux cas Debug vérifient la copie DMA puis la lecture et l'écriture directes au franchissement de miroir.
  - [ ] Consigner le coût de la vérification de frontière sur les scènes de référence Debug et DebugOptimized.
- [ ] **4.5 — P0 · protection à préserver et lacune de test · après 4.4. Fermer les frontières du DMA/SQ.** `SH4/Sh4.Memory.cs`, `CopyBlockWithoutMmu`/`WriteBlockWithoutMmu`/`GetWritableMemoryPointer`, et `Sh4.StoreQueueWriteback.cs`, `WriteTranslatedStoreQueue`. Conserver la copie unique si *les deux* longueurs contiguës couvrent `size`, et `PrepareManagedWrite` avant toute écriture ; sinon avancer au minimum des deux longueurs disponibles. Dans la branche source handler (`Verify(length % 4 == 0)`), distinguer les utilisateurs uniquement word/rafale, qui doivent valider l’alignement à l’entrée du contrôleur, des tailles arbitraires réellement acceptées : pour ces dernières, compléter les mots par lecture/écriture 16 puis 8 seulement si le bus accepte ces largeurs. Conserver la direction de transfert programmée ; tester le recouvrement sur le canal qui l’admet, le comparer à son ordre de lecture/écriture matériel avant d’employer une copie en bloc. Un pointeur source issu d’un tableau managé ou d’un span reste sous `fixed` jusqu’au retour de la copie. Tester accès nul, limites simultanées source et destination, changements RAM→handler, page verrouillée vide de blocs, P1/P2 et deux banques SQ QACR/MMU ; vérifier octets, blocs invalidés et compte d’interruptions. [Copies DMA et SQ Flycast][memory] · [routage SQ][sq].
  - [ ] Modifier Sh4.Memory.cs et DreamcastMemoryTests.cs pour limiter chaque copie directe par la source et la destination, conserver la préparation des écritures et traiter les fins périphériques en mots, demi-mots et octets. Les deux tests Debug couvrent un franchissement à chaque extrémité et deux frontières simultanées à des offsets différents. Recouvrement matériel, largeurs acceptées par les contrôleurs et cas RAM vers périphérique à vérifier.
  - [ ] Étendre DreamcastMemoryTests.cs au passage RAM vers périphérique. Les deux cas Debug vérifient la partie RAM, puis la suite ordonnée de transactions 32, 16 et 8 bits au périphérique factice. Les registres de longueur Holly imposent des multiples de 32 octets aux DMA PVR et G2. Le test d'appoint couvre le helper, et l'ordre matériel en cas de recouvrement reste à établir par canal.
- [ ] **4.6 — P1 · optimisation justifiée · après 4.5. Déprotéger seulement les suites de pages verrouillées lors du reset.** `Sh4BlockManager.Reset` utilise déjà `Array.IndexOf(_lockedCodePages,true)` pour le cas vide, puis `SetRamProtection(0, addressSpace.RamSize, false)` sur toute la RAM s’il y a un seul bit. Parcourir la bitmap jusqu’au premier bit vrai, grouper les bits vrais contigus, appeler `SetRamProtection(first * pageSize, count * pageSize, false)` pour chaque suite et les effacer après succès. Si toute la RAM est verrouillée, faire un seul appel par miroir comme aujourd’hui. Garder `RamWriteAccess` pour les écritures normales et la distinction entre `_blocksPerPage` et la protection effectivement posée ; un `DiscardReferences` ne rend pas à lui seul la page inscriptible. Tests Windows avec `VirtualQuery` sur **tous** les alias avant et après reset/écriture, cas aucun, un, contigus, disjoints et reset après erreur. POSIX conserve son chemin de faute. Gain attendu au reset/rechargement, pas une explication automatique du débit en jeu. [Protection et invalidation Flycast][bm].
  - [ ] Modifier Sh4.BlockManager.cs pour déprotéger chaque suite de pages verrouillées et effacer ses bits après succès. Cinq tests Debug couvrant restauration, démarrage avec miroirs et invalidation par Store Queue passent.
  - [ ] Ajouter à DreamcastBootTests.CurrentCore.cs la vérification VirtualQuery de chaque miroir Windows x64, avec deux pages contiguës, une page disjointe, une page témoin et un second reset à vide. Le test Debug passe avec la mémoire virtuelle activée.
  - [ ] Vérifier le reset après un échec de protection. Le chemin Windows appelle Die puis DebugBreak si VirtualProtect échoue. Une injection dans le processus de tests interromprait son exécution.
- [ ] **4.7 — P1 fidélité · après 4.5. Protéger la distinction cache, RAM et MMIO contre les changements de dispatch.** Dans `DreamcastBootTests.CurrentCore.cs` compléter `Sh4InstructionCacheRetainsOldCodeUntilCcrInvalidatesIt`, `OperandCacheMaintenanceControlsVisibilityOnTheBus` et `OperandCacheArraysWriteBackDirtyLines`. Écrire un opcode par P2, lire par P1 avec I-cache activé, invalider CCR, relire. Écrire en O-cache, observer via DMA avant/après OCBWB, OCBP et OCBI ; alterner index ORA/OIX et les tableaux P4. Vérifier données et transactions externes via `SH4/Sh4.Cache.cs` (`ReadMemory`, `WriteBack`, `Read/WriteAddressArray` et `Read/WriteDataArray`). Garder l’OC et l’IC présents dans le mode strict ; aucune substitution par une lecture RAM directe dans ces branches. [Caches Flycast][cache].
  - [ ] Étendre DreamcastBootTests.CurrentCore.cs avec deux lectures directes de RAM après la maintenance du cache opérandes. Les quatre tests de cache ciblés passent en Debug avec SH4_STRICT_MODE défini dans Chips et le projet de validation. Les fichiers projet ont été restaurés.

## 5. Ordonnancement, interruptions, Holly et DMA

- [ ] **5.1 — P1 · risque de réentrance confirmé dans la structure · après 4.** `SH4/Sh4.Scheduler.cs`, `Tick` capture `entryCount` puis `HandleCallback` appelle du code pouvant `Unregister` et `Register`. `Unregister` peut enlever le dernier élément et `Register` réutilise des cases. Pendant le tick conserver les indices stables : annuler une entrée en posant `Callback=null, End=-1` sans réduire la liste parcourue ; différer la réutilisation des cases libérées et la suppression du suffixe vide jusqu’à la fin du tick. Dans `HandleCallback` capturer callback/tag/argument et une génération de la case avant l’appel ; si l’inscription a changé, ne pas réarmer l’ancienne génération depuis la valeur de retour. Garder l’ordre croissant des slots existants, le jitter, la sémantique actuelle des demandes émises par le callback, les opérations modulo 32 bits et `TimeSlice=448`. Ne garder aucune référence dans un `Span` de la List à travers le callback. Tests simultanéité, annulation du dernier slot depuis le premier, désinscription/réinscription sur le même id et retour positif, rebouclage 32 bits et savestate. Le profil de `Tick` est surtout inclusif (temps propre ≤0,01 % sur les relevés cités) ; remplacer la liste par un tas n’est pas justifié. [Scheduler Flycast][sched].
  - [ ] Modifier Sh4.Scheduler.cs et DreamcastBootTests.CurrentCore.cs pour préserver les indices pendant Tick et contrôler la génération au réarmement. Le test annule le dernier slot et sa propre inscription, puis inscrit un remplacement et renvoie un délai positif. Six tests Debug passent en incluant l'ordre, le jitter et la restauration dans les deux moteurs.
  - [ ] Ajouter à DreamcastMemoryTests.cs un test direct du franchissement du compteur 32 bits. Le test Debug confirme l’ordre des échéances, un jitter de 10 cycles et une horloge 64 bits monotone.
- [ ] **5.2 — P1 · défaut potentiel de lecture hors de la vue contiguë · après 4.5 et 5.1. Corriger l’accès au paquet du tri DMA.** `PVR/PvrSystemBusRegisters.cs`, `DoSortDma` fait `link=(uint*)Unsafe.AsPointer(ref MainRam[effectiveAddress])` puis lit `link[7]`, `link[6]` et appelle `PowerVr2Ta.VertexData(...link, link[6])`. Le masque appliqué au premier octet ne couvre pas la totalité du paquet. Lire les deux mots de l’entête via accès RAM circulaires si les 32 octets chevauchent la limite, mémoriser le prochain lien **avant** l’envoi. Émettre le nombre de *blocs de 32 octets* déclaré, en tranches bornées par la fin réelle de RAM ; assembler un bloc qui chevauche dans un `Sh4StoreQueueBuffer` local. Garder les marqueurs 1/2, l’alignement SDLAS, l’incrément SDSTAW et l’IRQ finale unique. Ne pas transformer une liste cyclique en transfert réussi ; dans le débogueur signaler le chaînage cyclique, permettre l’arrêt de la machine sans inventer une IRQ. Adapter `HollySortDmaFollowsLinkedPacketsBeforeCompleting` avec un paquet dont l’entête ou la suite traverse la fin. [DMA SH-4][dmac] · [TA Flycast][ta].
  - [ ] Modifier PvrSystemBusRegisters.cs et DreamcastBootTests.CurrentCore.cs pour lire la longueur et le lien dans la RAM circulaire et borner les segments remis au TA. Cinq tests Debug passent, dont deux paquets démarrant dans la dernière rafale de RAM, les deux formats de lien et les tests IRQ.
  - [ ] Modifier PvrSystemBusRegisters.cs et DreamcastBootTests.CurrentCore.cs pour détecter les cycles par adresse du paquet et position de la table. Le transfert reste occupé sans IRQ de fin ni progression du pointeur de départ. Le gestionnaire rend la main. Les six tests du tri DMA passent en Debug.
- [ ] **5.3 — P1 · correction de frontières partagée · après 5.2. Couvrir les autres maîtres de bus.** Dans `SH4/Sh4.DmaRegisters.cs` (`StartChannel2`, `WriteChannelControl`), `PvrSystemBusRegisters.DoPvrDma`, `src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs` (`DoDma`) et `…/Controllers/Sega/GdRom/GdRomInterface.cs` (`ScheduleGdRom`), remplacer tout prêt de pointeur couvrant plusieurs rafales par un prêt borné à la longueur contiguë du mapping. Une rafale assemble ou écrit dans l’ordre du canal : FIFO TA, fenêtres texture 32/64 bits, RAM, réponses Maple et payload GD. Pour les canaux déjà bornés/préparés garder l’appel existant et ajouter le vecteur de test correspondant. Préserver DMAOR/CHCR, TCR, précisions des registres ST/LEN et acquittement IRQ du périphérique ; G1, G2, CH2 et sort-DMA ne partagent pas un délai de fin commun. Étendre les tests palette, CH2, Maple et GD avec un début dans la dernière rafale, deux canaux le même tick et abandon en cours. Critère : valeurs bus et journal IRQ par maître à l’identique sur les cas normaux, données circulaires correctes sur les limites. [DMAC Flycast][dmac] · [GD-ROM Flycast][gd] · [Maple Flycast][maple].
  - [ ] Modifier Sh4.DmaRegisters.cs et DreamcastBootTests.CurrentCore.cs pour borner les prêts RAM du canal 2 au TA, reprendre au début du miroir et vérifier TCR, CHCR, C2DLEN, C2DST et IRQ après 64 octets depuis la dernière rafale. Les sept tests ciblés CH2 et tri DMA passent en Debug.
  - [ ] Étendre DreamcastBootTests.CurrentCore.cs au DMA PVR vers la palette depuis la dernière rafale du miroir RAM. DoPvrDma utilise déjà CopyBlockWithoutMmu. Les quatre cas Debug vérifient les données, le retour à zéro de PDST et le comportement de la ligne IRQ.
  - [ ] Modifier MapleInterface.cs et DreamcastBootTests.CurrentCore.cs pour vérifier la plage de réponse puis écrire avec WriteBlockWithoutMmu et un tampon épinglé. Le test SegaEmu Debug vérifie une réponse réelle qui commence à la dernière rafale du miroir, son absence avant échéance, les données après échéance et la ligne IRQ. Le test couvre aussi deux réponses différées et la désactivation de MDEN avant échéance.
  - [ ] Ajouter à DreamcastBootTests.CurrentCore.cs deux scénarios GD-ROM avec un secteur injecté dans le tampon DMA. ScheduleGdRom épingle déjà ce tampon et appelle WriteBlockWithoutMmu. Les deux tests Debug vérifient la sortie de miroir, GDLEND, IRQ et abandon par GDEN avant échéance.
  - [ ] Ajouter à DreamcastBootTests.CurrentCore.cs un transfert manuel SH-4 de mots avec destination décalée de quatre octets dans la plage source. Le test Debug confirme l'ordre séquentiel du port, TCR et TE. L'ordre physique au recouvrement reste à mesurer avant toute substitution par une copie en bloc.
- [ ] **5.4 — P1 fidélité · après 5.3. Isoler la limitation G2/AICA.** `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaInterface.cs`, `WriteSbAdst` fait `CopyBlockWithoutMmu(dst, src, len)` immédiatement, puis appelle `DmaEndScheduled` ou programme son échéance. `WriteDmaStart` des autres canaux G2 suit ses propres règles. Conserver comme référence le total et l’ordre des IRQ Flycast ; exposer dans le test ADSTAR/ADSTAG/ADLEN, ADSUSP et les deux moitiés de la destination **avant**, **pendant** et **après** une échéance. Pour intégrer un DMA progressif, stocker src/dst de départ, direction, restant, octets livrés, cycle de départ et crédits résiduels ; débiter les octets dus au cycle invité courant au même point avant tout accès concurrent à la plage, lecture de registre, suspension, sauvegarde ou IRQ finale. Reprendre du même octet au réveil ; sérialiser ce progrès avec une version et traiter les anciens états comme des copies déjà effectuées lorsque ADST était actif. Le matériel fixe la taille des rafales, la priorité et la signification d’ADSUSP : la comparaison Flycast ne les mesure pas. **Verrou de fidélité** : tant qu’aucune trace de matériel ou spécification G2 n’établit des valeurs intermédiaires, conserver l’implémentation actuelle en production et garder les cas matériels à part. Aucun gain FPS dû à cette émulation fine n’est présumé. [G2 Flycast][aicaif].
  - [ ] Étendre DreamcastBootTests.CurrentCore.cs pour vérifier deux mots opposés de la destination dès le départ et avant échéance, avec ADSTAR, ADSTAG, ADLEN, ADSUSP et IRQ. Les quatre tests AICA DMA ciblés passent en Debug. Le port copie immédiatement puis termine par IRQ différée. Le comportement progressif reste conditionné à une trace matérielle.
- [ ] **5.5 — P2 · risque d’intégration · après 5.1. Conserver l’ordre des niveaux et des acquittements.** Dans les tests de `HollyInterruptController` (`RaiseInterrupt`, `CancelInterrupt`, `WriteSbIstnrm/WriteSbIstext/WriteSbIsterr`) programmer une IRQ normale et une IRQ de niveau externe, changer successivement les masques de RL2/4/6, acquitter la première et abaisser matériellement la seconde. Vérifier les trois banques `SB_IST*`, la priorité SH-4, le vecteur et le réveil de SLEEP à chaque étape ; ajouter DMAC, timers TMU et VBlank sur le même tick. Dans `HollySystemBus` garder les lectures avec effet lors d’un polling. La trace détaillée d’accès Holly a déjà été sortie du chemin par défaut ; conserver son activation à la demande et les points d’arrêt. Bénéfice : protéger une optimisation commune substantielle déjà mesurée en Debug, sans masquer les transitions aux outils. [Interruptions Holly Flycast][holly] · [INTC SH-4][intc].

  - [ ] Étendre DreamcastBootTests.CurrentCore.cs avec deux sources simultanées AICA et tri DMA. Le test vérifie l'acquittement de la source normale, le maintien de la ligne externe et de son résumé jusqu'au relâchement par AICA et la stabilité de la banque erreur. Quatre essais Debug ciblés réussissent, dont le réveil de SLEEP dans les deux moteurs.

## 6. AICA, CDDA et DSP Yamaha

- [ ] **6.1 — P1 · optimisation structurelle conditionnelle · après 3 et 5.** `AicaSoundGenerator.Channel.cs`, `Channel.StepAll/Step`, `AicaSoundGenerator.Mixer.cs`, `Sample`. Le mixeur traverse 64 voix et appelle, pour chaque voix active, les fonctions d’enveloppe, filtre, flux et LFO ; le callback `AicaUpdate` inclut aussi l’ARM7. Un profil de callback inclusif ne mesure pas ce mixeur seul. Ne pas reprendre la liste de voix actives déjà essayée sans gain fiable. Fusionner seulement la voie active actuellement dédoublée : déplacer le contenu de `Step(out left,out right,out dsp)` dans `Step(ref mixLeft,ref mixRight)`, remplacer son `return false` par `return`, et son `return true` par la fin commune de mixage actuelle. Préserver le calcul du sample **avant** la progression des enveloppes et, après `_stepAeg(this)`, le second test `Enabled` avant filtre/flux/LFO. Garder l’ordre croissant des 64 canaux, y compris les contributions DSP, gauche/droite, EXTS, CDDA, mono, DAC18B et beeper. Séparer dans le profil coût propre/ARM7. Tester voix PCM8/16, ADPCM, boucle, note-off dans le sample, panning opposé, DSP aux trois réglages ; comparer bit à bit le PCM continu de Space Channel 5 aux mêmes entrées. L’intérêt est de retirer des appels et sorties par référence en Debug ; abandonner cette fusion si le JIT optimisé perd de façon reproductible. [Générateur Flycast][sound] · [mixeur public de redream][redaudio].
  - [ ] Modifier AicaSoundGenerator.Channel.cs pour fusionner le calcul de la voix et le mixage sans changer l'ordre des canaux ni celui de la progression des enveloppes. Les neuf tests AICA ciblés du projet de validation passent en Debug.
  - [ ] Consigner le comparatif de la fusion sur le savestate Chaos 0 de Sonic Adventure. En dynarec et Vulkan WPF, avec 60 appels de chauffe et 120 images mesurées, les FPS moyens de chaque passage A/B/B/A sont 27,22 / 28,24 / 27,99 / 27,77 en Debug et 100,64 / 112,25 / 104,23 / 98,92 en DebugOptimized. Les huit passages donnent 132 608 échantillons par canal et le même SHA-256 PCM `3A7932C8A1D118D594D1F42A2F59F8B9D53623B9C99EAF5CFEDD9EB85C36700B`. Les fenêtres courtes donnent une indication du débit global.
  - [ ] Reprendre le comparatif de fidélité sur une scène rythmique de Space Channel 5. Le savestate historique `artifacts/dreamcast-arm7-ab/space-channel-rhythm.state` est absent.
- [ ] **6.2 — P1 fidélité · après 6.1. Verrouiller le routage des deux IRQ et les trois timers.** `Aica.cs`, `AicaUpdate/TimeStep/UpdateArmInterrupts/UpdateSh4Interrupts`. Garder `Arm7Di.Run(1)`, `AicaTick=4535`, `StepTimer(1)` pour chacun des trois timers, les bits SAMPLE_DONE puis `Sample` et les lignes d’interruption dans leur ordre actuel. Ajouter à `DreamcastBootTests.CurrentCore.cs` une écriture SCIEB/MCIEB et SCIPD/MCIPD entre deux samples, plusieurs sources avec priorités SCILV différentes, passage à zéro, acquittement d’un seul côté et débordement à chaque division de timer. Inclure le DMA interne activé par DEXE/DGATE, qui est autre chose que le DMA G2. Vérifier les transitions FIQ ARM et IRQ SH-4 numérotées par sample. Toute avance en lots s’arrête au premier write horodaté ou à la première IRQ visible ; aucun découplage sur un thread audio libre. [AICA Flycast][aica] · [horloge et IRQ WashingtonDC][washaudio].
  - [ ] Étendre DreamcastBootTests.CurrentCore.cs aux timers A, B et C et aux bits 6, 7 et 8. Les trois tests Debug confirment le débordement à la division testée, les bits pendants des deux côtés et le relâchement de la ligne SH-4 par MCIRE.
  - [ ] Ajouter à DreamcastMemoryTests.cs la vérification des 24 couples timer/diviseur. Le test Debug confirme que SCIPD et MCIPD restent à zéro pendant les échantillons précédents et prennent le bit du timer au débordement exact.
  - [ ] Ajouter à DreamcastBootTests.CurrentCore.cs la vérification SCILV des sources SCPU et SAMPLE_DONE. Le test Debug confirme la sélection du premier bit pendant, le passage du niveau 1 au niveau 4 à son acquittement et le maintien de la source côté SH-4.
  - [ ] Modifier Aica.cs et DreamcastBootTests.CurrentCore.cs pour borner le DMA interne à la quantité de mots réellement disponible en RAM audio. Trois cas Debug couvrent DGATE, la copie RAM vers registres et la copie registres vers RAM au dernier mot, avec sentinelles, DEXE et les deux bits DMA_END.
- [ ] **6.3 — P0 si changement de mode à chaud · après 6.2. Invalider le DSP à la transition interpréteur → natif.** `AicaMachine.ConfigureDsp` affecte `AicaDsp.UseDynarec` ; `AicaDsp.Step` recompile seulement si `State.Dirty`, puis saute dans `RunDynarecStep` si le mode le demande. Une exécution interprétée peut avoir consommé `Dirty` après un write MPRO, en laissant le code natif absent ou périmé. Dans `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaMachine.cs`, comparer les modes avant affectation et poser `AicaDsp.State.Dirty = true` lors de l’entrée en mode natif. Appliquer le changement au point d’arrêt/configuration de la machine ; ne jamais publier du code pendant `Step`. Garder l’invalidation existante sur MPRO, RBL/RBP et chargement d’état. Dans les tests, écrire P1, passer en interpréteur, écrire P2, exécuter, passer au natif et comparer EFREG/MEMS/MIXS, mémoire délai, MDEC_CT et PCM au même P2 interprété. Tester programme vide, désactivé et DSP disponible/indisponible sur l’architecture hôte. SegaEmu raccorde déjà les trois réglages indépendants via `ManagedCore.Dreamcast.Configuration.cs` → `AicaMachine.ConfigureArm7/ConfigureDsp`. Garder ces options persistantes. [DSP interprété Flycast][dspi] · [DSP x64 Flycast][dspx].
  - [ ] Modifier AicaMachine.cs et DreamcastMemoryTests.cs pour invalider le programme DSP à l'entrée en mode natif. Le test Debug vérifie l'invalidation à la transition et la stabilité lorsque le mode reste identique.
  - [ ] Vérifier dans DreamcastMemoryTests.cs le second programme DSP après exécution interprétée. Le test Debug Windows x64 confirme les 16 registres EFREG et MDEC_CT après retour au natif, avec une sortie non nulle sur un registre différent du premier programme.
  - [ ] Étendre DreamcastMemoryTests.cs aux entrées MIXS, au résultat MEMS et à la mémoire de délai. Le programme utilisant MRD, MWT et EWT a révélé un plantage Windows x64. Modifier AicaDsp.X64.cs pour employer les emplacements du cadre de pile, préserver l’alignement et recharger l’échantillon avant Pack après Unpack. Le test Debug confirme ensuite l’identité des sorties et du mot de délai.
  - [ ] Comparer le PCM DSP depuis une scène audio de référence.
- [ ] **6.4 — P2 · exactitude de reprise · après 6.3. Empêcher la régression du tampon audio partiel.** `DC/DreamcastStateSerializer.cs`, `Serialize/Deserialize`, possède l’extension `RMLPCM01`. Étendre le test de continuité aux coupures à 0, 1, capacité−1 et sur frontière du tampon, aux trois modes DSP et à une lecture CDDA en cours. Comparer les échantillons **après** reprise à une exécution continue, nombre et contenu ; un simple hash qui comprend la chauffe ne localise pas un décalage. Garder la lecture des états sans extension, l’index CDDA et les compteurs d’enveloppe/ADPCM tels que les écrit la version du format. Bénéfice de reproductibilité audio/vidéo et de détection des régressions. [Sérialisation et mixage Flycast][sound].
  - [ ] Ajouter à DreamcastMemoryTests.cs la comparaison échantillon par échantillon du tampon continu et du tampon restauré aux coupures 0, 1, 511 et 512. Les quatre cas Debug passent.
  - [ ] Ajouter à DreamcastBootTests.CurrentCore.cs la restauration du savestate complet SegaEmu avec un échantillon stéréo non nul en attente. Sur trois trames après reprise, le PCM est identique à la lecture continue dans chacun des trois modes DSP en Debug.
  - [ ] Ajouter à DreamcastBootTests.CurrentCore.cs une piste CDDA déterministe montée par le contrat GD-ROM. Le test démarre la piste par commande et vérifie que le savestate est pris au milieu du secteur. Les échantillons non nuls et la suite des secteurs lus concordent sur trois trames après restauration. Quatre essais de reprise audio passent en Debug.

## 7. PowerVR2 commun — TA, VRAM, textures, framebuffer et balayage

- [ ] **7.1 — P0 · risque structurel vérifié · après 4.5 et 5.2. Donner une identité stable aux descripteurs Vulkan.** `PVR/Vulkan/PvrVulkanPipeline.Contracts.cs` et `PvrVulkanOitPipeline.Contracts.cs`, deux surcharges `BindPerPolyDescriptorSets`, indexent `Dictionary<nuint, DescriptorSet>` par `Unsafe.AsPointer(ref Unsafe.AsRef(in poly))` ou `in modifier`. Les paramètres proviennent de `List<PolyParam>` et `List<ModifierVolumeParam>` du contexte TA ou d’une variable de travail ; leur adresse n’est pas une identité persistante .NET. Effet possible : second descripteur pour le même polygone ou réutilisation d’un autre jeu de textures/uniformes. Remplacer la clé par un `readonly record struct` formé des *valeurs effectivement écrites* : catégorie polygon/modifier, pour chaque binding image couple sampler/vue, pour chaque binding UBO handle, offset effectif et range. Champ inutilisé = zéro ; appliquer la variante OIT à la deuxième image et aux deux volumes. Construire la clé avec les valeurs calculées une seule fois et réutiliser ces mêmes valeurs pour les écritures. Garder la portée actuelle de la table et ses remises à zéro avec le pool ; aucune conservation d’un set au-delà de sa génération. Un index de polygone seul serait ambigu entre listes, et l’appel normal utilise `index=0` hors Naomi 2. Tester deux textures et samplers différents au même index relatif, variantes punch-through/volume, compactage GC entre deux binds, puis même clé à deux passes OIT. Vérifier contenu des sets et image, compter allocations de sets et mises à jour. C++ peut employer une adresse stable pendant la vie du tableau ; l’équivalence disparaît dans le port. [Descripteurs Flycast][vkdesc] · [TA Flycast][tavtx].
  - [ ] Modifier PvrVulkanPipeline.Contracts.cs pour identifier les descripteurs polygonaux et modificateurs par les valeurs Vulkan écrites. Le projet Chips compile en Debug.
  - [ ] Modifier PvrVulkanOitPipeline.Contracts.cs et PvrVulkanPipeline.Contracts.cs pour partager une clé de valeurs Vulkan, avec la seconde image OIT et les bindings des volumes. Le projet Chips compile en Debug.
  - [ ] Ajouter à DreamcastMemoryTests.cs la vérification d’identité des clés. Le test Debug confirme la réutilisation d’une clé équivalente et la distinction des samplers, vues, seconde texture, buffers, offsets, tailles et catégories.
  - [ ] Consigner le contrôle de Chaos 0 en DebugOptimized depuis le même savestate. Pour les options de banc Vulkan et VulkanOit, les deux variantes donnent chacune 45 images mesurées, 44 544 échantillons par canal et les mêmes SHA-256 PCM et PNG final. Le débit indicatif passe de 31,09 à 30,34 FPS pour Vulkan et de 29,67 à 28,03 pour VulkanOit. Un passage court par variante ne suffit pas pour isoler un écart de performances. Les fichiers temporaires ont été retirés.
  - [ ] Vérifier les ressources effectivement liées sous Vulkan et Vulkan OIT sur un scénario à deux textures ou volumes, avec compteurs de descripteurs.
- [ ] **7.2 — P1 · concurrence à risque · après 4.5. Sérialiser la décision d’invalidation VRAM.** Dans `PvrTextureCache.PrepareManagedWrite`, `locks[mapped / PageSize].Count` est lu avant le verrou pris dans `VramLockedWriteOffset`. Dans `PvrBaseTextureCacheData.ProtectVram/UnprotectVram`, les listes sont modifiées sous `VramLock`. Mettre la consultation et l’invalidation sous la même exclusion que l’ajout/la suppression ; extraire du corps actuel un helper qui suppose le verrou détenu pour éviter de le reprendre pour chaque page. Pour un transfert à cheval sur la fin, parcourir deux intervalles bornés, un seul verrou par intervalle, zéro acquisition pour `size==0`. Cette exclusion ne couvre pas la période entre déverrouillage et copie effective : en multithread, protéger aussi la transaction « préparer + écrire » contre une reprotection concurrente, via la même section critique jusqu’au dernier octet copié, ou via le propriétaire unique du contexte TA défini en 8.1. Utiliser la section critique pour les copies gérées de petite durée ; pour un long RTT, limiter la transaction à un segment contigu. Aucune attente GPU sous le verrou. Test simultané (`Barrier` de test) entre protection d’une texture et écriture sur la même page, plus alias VRAM et rebouclage. Critère : ni stale texture, ni violation d’accès, ni deadlock. [Cache et verrouillage texture Flycast][tex].
  - [ ] Modifier PvrTextureCache.cs pour consulter les listes et invalider les pages sous VramLock. La plage est bornée à la VRAM et traitée en deux segments si nécessaire. Le test RTT avec rebouclage passe en Debug.
  - [ ] Modifier PvrTextureCache.cs pour garder VramLock jusqu’à la fin de chaque segment RTT, y compris les deux octets d’un pixel répartis aux extrémités. Le test RTT avec rebouclage passe en Debug.
  - [ ] Modifier PvrMemory.cs et PvrTextureCache.cs pour couvrir la préparation et l’écriture des chemins Area4, Store Queue 64 bits, accès VRAM 32 bits et YUV. Quatorze tests PowerVR et canal 2 passent en Debug.
  - [ ] Modifier Sh4AddressSpace.cs, Sh4.Memory.cs et PvrTextureCache.cs pour que les écritures directes SH-4 et DMA conservent le verrou jusqu’à la copie du segment VRAM. Dix-huit tests PowerVR, canal 2, GD-ROM et Maple passent en Debug.
  - [ ] Ajouter à DreamcastMemoryTests.cs un scénario de reprotection VRAM concurrente avec mémoire virtuelle Windows. Le test vérifie que l’écriture attend, invalide ensuite la texture et publie le mot par l’alias. Il passe en Debug avec le test RTT de rebouclage.
- [ ] **7.3 — P1 · chemin rapide existant à préserver · après 7.2. Supprimer l’appel d’interface par pixel du RTT.** `PvrTextureCache.WriteTexture/WriteTextureToVram` récupère déjà les limites clip/stride, découpe en segments, traite le pixel 16 bits chevauchant deux extrémités, puis `LineWriter0555/565/4444/1555.Write` appelle `IPixelWriter.Write<T>`. Pour la **seule destination texture 16 bits**, sélectionner une fois le packer par `FB_W_CTRL`, garder les formules existantes (arrondi, dithering, KVAL, alpha, indices RGB) et lui passer `ushort* dst, byte* src, int xmin, int xmax, int y`. Dans les quatre boucles écrire `*dst++ = packed`, utiliser l’abscisse absolue pour le dithering et avancer la source de quatre octets. Pour le pixel partagé réutiliser ce packer sur un `ushort` local puis écrire ses deux octets. Garder le writer distinct du framebuffer 24/32 bits. Tester tous packmodes, stride nul/paddé, clip sur chaque côté, rangée vide, destination paire/impaire et dernière adresse de VRAM ; comparer toute la VRAM y compris les sentinelles. Mesurer sur un état **qui exécute du RTT**, en isolant coût de lecture GPU et conversion. [Formats et conversion Flycast][tex].
  - [ ] Modifier PvrTextureCache.cs pour spécialiser les quatre boucles virtuelles RTT avec le writer de type valeur. Les formules et le chemin framebuffer partagent toujours les mêmes boucles de conversion. Chips compile et le test RTT RGB565 de découpage et rebouclage passe en Debug.
  - [ ] Étendre DreamcastMemoryTests.cs aux quatre formats RTT avec stride implicite ou paddé, clipping et destinations paire et impaire. Les quatre cas Debug vérifient les pixels et les sentinelles au franchissement de la VRAM.
  - [ ] Consigner le contrôle JIT des quatre packers RTT dans ce document. Avec le tiering désactivé pour examiner le code, Debug (MinOpts) appelle directement le writer spécialisé dans les quatre packers. DebugOptimized ne contient plus cet appel. Aucun dispatch IPixelWriter dans les deux builds. Les 52 tests DreamcastMemoryTests passent dans chaque build.
  - [ ] Consigner dans ce document les limites du relevé RTT historique. Les quatre passages Sonic Adventure en Debug et Direct3D 11 WPF comparent une ancienne variante du writer. Ils donnent 68,76 et 66,45 FPS, mais le relevé ne fournit ni nombre de transferts RTT ni temps de conversion ou de lecture GPU. Ces chiffres ne valident pas la spécialisation actuelle.
  - [ ] Consigner le passage de qualification dans ce document. Skies of Arcadia PAL, premier combat, Direct3D 11 WPF synchrone, dynarec Debug : 900 appels, 600 images après chauffe, 17,94 / 21,17 / 23,65 FPS. Aucun listing JIT WriteTextureToVram. Le débit est celui de la scène complète. Ce passage ne qualifie pas la scène pour un comparatif du writer. Capture et relevé sous artifacts/dreamcast-memory-validation/rtt-skies-probe.
  - [ ] Consigner la qualification RTT de Shenmue PAL CD1 avec references/shenmue/validated/play.pal.state. Sur Direct3D 11 WPF synchrone en dynarec Debug, 480 appels dont 300 de chauffe, 180 images à 16,50 / 16,77 / 17,11 FPS. Aucun listing WriteTextureToVram, donc scène insuffisante pour isoler le writer. Capture et relevé sous artifacts/dreamcast-memory-validation/rtt-shenmue-probe.
  - [ ] Consigner la qualification de Grandia II PAL. Le démarrage termine 900 appels, dont 600 images après chauffe, à 13,00 / 38,41 / 132,90 FPS. Le jeu reste à 59,945 Hz dans ce passage et aucun listing WriteTextureToVram ne confirme la copie. Écarter ce démarrage du comparatif PAL à 50 Hz. Capture et relevé sous artifacts/dreamcast-memory-validation/rtt-grandia-probe.
  - [ ] Ajouter à ce document un relevé du writer spécialisé sur une scène RTT. Utiliser Direct3D 11 WPF synchrone sans OIT. Le disque Sonic Adventure Europe porte MK-5100050, absent de la liste des exceptions de DreamcastEmulator.cs. RenderToTextureBuffer vaut false par défaut et le banc historique ne le force pas. Utiliser le premier combat de Skies of Arcadia, disque PAL MK-51052, avec artifacts/dreamcast-memory-validation/skies-combat/play.state. Son identifiant figure dans les exceptions RTT. Grandia II PAL (T17715D) et Shenmue PAL (MK-5105950) sont également disponibles et activent cette copie. Si le combat ne déclenche aucun transfert, choisir une scène de ces jeux dont le compteur RTT est non nul. Confirmer dans ReadRttRenderTarget le nombre de lectures et de pixels réellement convertis par WriteTextureToVram. Chronométrer séparément CopyResource et Map, puis WriteTextureToVram, aux limites de ces appels. Exclure les rendus RTT conservés en texture GPU du décompte des conversions. Utiliser les mêmes instruments dans les deux variantes.
- [ ] **7.4 — P1 · protection de données · après 7.2. Aligner région décodée et région surveillée.** `PvrBaseTextureCacheData.ProtectVram` calcule `MipmapStartAddress + Size - 1` et borne la fin à `VramSize - 1`. Avant d’ajouter une seconde zone de protection, distinguer les formats dont `Update` tronque déjà le décodage de ceux qui lisent en miroir. Définir les intervalles en partant des *octets réellement lus* par le décodeur : codebook VQ, niveaux mip, indices pal4/pal8, stride linéaire et pixels twiddlés. Remplacer dans `ProtectVram` la borne calculée indépendamment par les mêmes intervalles ; enregistrer et retirer toutes les pages d’un bloc texture, sans doublon si la région couvre la VRAM. Pour un format explicitement tronqué, conserver sa borne, y compris au niveau 1×1. Test : modifier séparément codebook, plus petit mip, palette sélectionnée et page au début après wrap ; une texture dépendante devient sale, une texture sur une autre palette reste valide. Conserver les clés palette et la distinction ARGB/BGRA par backend. [Cache et mipmaps Flycast][tex].
  - [ ] Modifier PvrTextureCache.cs pour utiliser la taille de rangée du décodeur planaire, y compris les indices VQ à stride / 4. Borner les rangées complètes avant de décoder, exclure les formats twiddlés de cette troncature et protéger la plage effectivement décodée. Chips compile en Debug.
  - [ ] Modifier DreamcastMemoryTests.cs pour couvrir une texture planaire VQ dont seules certaines lignes complètes tiennent en VRAM. Vérifier les invalidations après écriture du codebook et des indices, puis le rejet de la texture twiddlée hors plage. Les 53 tests mémoire Dreamcast passent en Debug et DebugOptimized.
  - [ ] Modifier DreamcastMemoryTests.cs pour vérifier que la modification du premier mip VQ invalide une texture dont le dernier niveau se trouve sur une autre page. Les 53 tests mémoire Dreamcast passent dans les deux configurations.
  - [ ] Modifier DreamcastMemoryTests.cs pour vérifier la sélection PAL4/PAL8 et le maintien du cache des textures qui utilisent une autre palette. Les 55 tests mémoire Dreamcast passent en Debug et DebugOptimized. La décision de rafraîchissement est testée au niveau des empreintes de palette, sans rendu GPU.
- [ ] **7.5 — P1 · optimisation commune conditionnelle · après 7.4. Isoler la préparation TA indépendante du backend.** `PowerVr2Ta.Vertices.cs`, `ParseDreamcast/ParseRenderPass`, et `PowerVr2Ta.Context.cs`, `QueueRender/DequeueRender/FinishRender`. `ParseDreamcast` utilise un état mutable de parseur et résout la texture de fond par `PvrRenderer.Backend.GetTexture`. Scinder en deux phases dans le **même contexte TA** : décoder les commandes en sommets/listes, consigner TSP/TCW/zone/passe pour les textures nécessaires ; résoudre les textures dans l’ordre actuel sur le thread propriétaire du backend, après synchronisation VRAM. Déplacer les champs mutables du parseur global (dont `_vertexContext` et le curseur de commande courant) dans l’état du travail en vol avant de faire chevaucher deux contextes. Réutiliser les listes réservées du `TaContext`, la table de délégués statiques introduite en C et le recyclage après consommation. Ne pas paralléliser des fragments d’une même strip/liste, les commandes 64 octets reçues en deux paquets et l’ordre des passes. Test : paquets bruts et nombre de sommets identiques sur Chaos 0, plus sprites, volumes de modification, transparence, YUV420/422 reçu par SQ/CH2 et changement de palette entre deux listes. Gain possible pour les deux moteurs CPU et tous les backends ; n’activer le chevauchement que si les dépendances VRAM sont satisfaites. [TA et contexte Flycast][tavtx] · [file des contextes][tactx].
  - [ ] Modifier PowerVr2Ta.Vertices.cs pour isoler la consommation des paquets bruts et préparer la séparation des accès texture. Préserver la continuité du curseur entre les passes et le traitement des erreurs TA. Chips compile en Debug.
  - [ ] Modifier PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs pour mémoriser les demandes de texture dans leur ordre de réception et les résoudre avant le tri et la fusion de chaque passe. Build Debug du banc réussi.
  - [ ] Consigner dans ce document les empreintes des captures de référence après séparation du décodage TA. Écrire le relevé et la capture dans artifacts/dreamcast-memory-validation/ta-skies-check. Skies of Arcadia PAL, D3D11 WPF synchrone, dynarec Debug : 600 images après chauffe, 793600 échantillons audio par canal, 2399999616 cycles SH-4 et même empreinte PCM ACEA7CF16C54C179ED7E373323CEBFDADEDC823A5362C9E9E674E26F4F651580. Débit de 19,34 / 21,28 / 23,36 FPS sur ce passage. Le binaire de référence précède aussi la correction de taille planaire VQ. Les captures RGB diffèrent dans le rectangle x=308..528, y=156..352.
  - [ ] Construire la variante TA de HEAD dans artifacts/dreamcast-memory-validation/ta-skies-baseline/bin avec les autres sources courantes. Restaurer les deux fichiers TA immédiatement après la compilation, puis produire le PNG et le relevé pour la comparaison RGB. La variante HEAD restitue exactement les pixels du relevé initial. La variante différée diverge dans le rectangle x=308..528, y=156..352. PCM et cycles identiques. Débits moyens 21,57 et 21,28 FPS sur cette paire.
  - [ ] Restaurer PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs à la version testée avec la résolution dans le décodeur. Garder ouverte la séparation TA tant que la cause de la divergence reste à isoler. Les deux fichiers correspondent à HEAD.
  - [ ] Modifier PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs pour que les copies de PolyParam héritent des identifiants de demandes texture. EndPolygonStrip et la fin des sprites copient la structure entière sans émettre une nouvelle demande. Résoudre chaque demande une fois dans son ordre original puis appliquer le résultat à chaque polygone qui en hérite avant le tri. Skies of Arcadia PAL, D3D11 WPF synchrone, dynarec Debug : 600 images après chauffe, 793600 échantillons par canal et 2399999616 cycles SH-4. PCM et RGB final identiques à la référence TA de HEAD. Moyenne 21,50 contre 21,57 FPS sur cette paire. Relevé et capture sous artifacts/dreamcast-memory-validation/ta-skies-inherited.
  - [ ] Modifier PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs pour placer le curseur de commande et la collecte des textures dans le contexte TA. Garder un curseur distinct pour la réception Naomi 2 dont les commandes arrivent avec AddTaData. Chips compile en Debug.
  - [ ] Consigner une comparaison des captures, du PCM et des cycles sur Sonic Chaos 0 entre les deux implémentations TA, sous artifacts/dreamcast-memory-validation. D3D11 WPF synchrone, dynarec Debug, savestate de Chaos 0 à 59,945 Hz. Les deux passages publient 600 images après chauffe, 662016 échantillons par canal et 2001825280 cycles SH-4, avec PCM et RGB final identiques. FPS min / moy / max : 24,03 / 28,04 / 32,59 avant et 22,83 / 27,09 / 30,54 après. Le savestate historique est à 60 Hz. Pas de conclusion sur le débit PAL à 50 Hz ni sur la dispersion à partir de cette seule paire. Relevés ta-sonic-baseline et ta-sonic-current.
  - [ ] Modifier PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs pour attribuer les couleurs de face, le clip, les listes et le curseur de sommets à chaque contexte de décodage Dreamcast. Conserver les valeurs et le chemin de réception Naomi 2. Build Debug du banc réussi. Le clip est transmis du contexte précédent au suivant, car ParseReset ne le remet pas à zéro.
  - [ ] Consigner une comparaison des captures, du PCM et des cycles sur Skies of Arcadia PAL après la mise en contexte des champs de décodage. Enregistrer les sorties sous artifacts/dreamcast-memory-validation/ta-skies-context. D3D11 WPF synchrone, dynarec Debug, 50 Hz : 600 images après chauffe, 793600 échantillons par canal, 2399999616 cycles SH-4, empreinte PCM et pixels RGB finaux identiques à la référence TA de HEAD. 18,80 / 20,94 / 23,11 FPS sur ce passage.
  - [ ] Modifier PowerVr2Ta.Vertices.cs et PowerVr2Ta.Context.Contracts.cs pour échantillonner les paramètres de région dans Parse, au début du travail de rendu et avant AllowRollback. Chaque contexte enfant porte les paramètres de sa passe physique, même si la passe est vide. Naomi 2 conserve NewRenderPass. Chips compile en Debug.
  - [ ] Modifier DreamcastMemoryTests.cs pour construire trois contextes TA et vérifier le tri, la profondeur et le partage des volumes de la troisième région quand le contexte intermédiaire est vide. Le flux contient un triangle dans la troisième passe. La deuxième région est lue, sa passe vide est écartée, et le tri, la profondeur et le partage de volumes de la troisième région sont conservés. Les 56 tests mémoire Dreamcast passent en Debug et DebugOptimized.
  - [ ] Modifier PowerVr2Ta.Context.cs pour protéger la publication de la file TA et réveiller le producteur seulement après recyclage du contexte ou demande de sortie. Garder la capacité et la politique de saut existantes. Publication avec Volatile.Write et admission sous le verrou de fin de trame. Le réveil teste de nouveau la condition. Chips compile en Debug.
  - [ ] Modifier DreamcastMemoryTests.cs pour vérifier la remise en file après consommation et le réveil via FinishRender(null), appelé par CancelEmulationWait, sans activer de second contexte de rendu. En Debug et DebugOptimized, les 58 tests passent. Les deux scénarios vérifient que le second producteur reste en attente, puis que la consommation lui cède la place et que le signal de sortie lui fait abandonner son contexte.
  - [ ] Consigner une comparaison des paramètres de région et du rendu pour des contextes TA multipasses comprenant une passe vide, puis valider le chevauchement uniquement après vérification des autres lectures VRAM.
- [ ] **7.6 — P1 de validation · après 5.1. Séparer cadence SPG et débit de présentation.** `PVR/PvrScanGenerator.cs`, `CalculateSync/GetNextSpgInterrupt/LineScheduleCallback/ScheduleRenderDone`. Ajouter aux tests de `PowerVrVBlankInterruptsLatchAndAcknowledgeIndependently` les cycles du comparateur de ligne, VBlank-in/out, champs pair/impair, pistolet et IRQ de fin de rendu, après changement à chaud de hcount/vcount/entrelacé. Garder les arrondis entiers de `_lineCycles` et le jitter ; ne pas convertir la cadence invitée en minuterie murale à 50/60 Hz. Distinguer une répétition normale de champ et une nouvelle image. Critère : mêmes échéances SPG dans les deux modes de rendu et restauration du même champ depuis savestate. [SPG Flycast][spg].
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour vérifier dans les deux moteurs SH-4 le comparateur HBlank, les deux IRQ VBlank et le champ visible après changement de géométrie SPG. Les deux moteurs alternent les champs et relèvent les trois IRQ après acquittement. Les 15 tests PowerVR du banc Dreamcast passent en Debug.
  - [ ] Modifier DreamcastMemoryTests.cs pour faire passer ScheduleRenderDone par le scheduler SH-4 et contrôler les délais sans contexte, avec deux passes et au plafond. Délais vérifiés : 4096, 459600 et 1500000 cycles. Aucun rappel avant le terme. Le rappel instrumenté reçoit le délai demandé et le jitter attendu de 1 cycle au premier passage après échéance. 61 tests mémoire passent en Debug et DebugOptimized. La livraison des trois IRQ Holly reste à valider via le vrai rappel.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour vérifier la fin de rendu via STARTRENDER et les trois IRQ Holly en interpréteur et en dynarec. Les trois bits restent à zéro pendant la commande, sont levés après exécution du scheduler et peuvent être acquittés séparément. 17 tests PowerVR passent en Debug.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour sauvegarder le champ entrelacé et une mesure pistolet en attente, puis comparer leur reprise et les IRQ avec la lecture continue. Les deux moteurs restaurent le champ, les IRQ acquittées et la mesure en attente. Le champ suivant, les trois IRQ de balayage et SPG_TRIGGER_POS concordent avec la lecture continue. Le test utilise DreamcastStateFiles, comme les autres tests BIOS seul.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour exécuter le scénario SPG et savestate dans les deux modes de rendu, avec les deux moteurs SH-4. Quatre combinaisons confirmées en Debug, avec assertion du mode de rendu appliqué. Les champs, interruptions et coordonnées pistolet reprennent comme attendu dans chacun des cas.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour comparer les bornes de livraison HBlank et VBlank par sondes du scheduler, entre les deux modes de rendu pour chaque moteur SH-4. Les six sondes encadrent les lignes 4, 8 et 16. Les cycles observés et les masques Holly concordent entre rendu synchrone et multithread pour chacun des deux moteurs SH-4. Deux tests Debug passent.

## 8. Producteur SH-4, file de rendu et publication dans RML

- [ ] **8.1 — P1 · nouvelle architecture à mesurer · après 5.1, 7.2 et 7.5. Remplacer la tâche récurrente par un producteur persistant avec budget.** `DC/DreamcastEmulator.cs`, `RenderVblankBudget` crée `Task.Run(()=>Run())`, capture `producerStopped`, consomme les messages puis joint la tâche à chaque appel. À l’activation du mode threadé et cadencé, créer un seul worker propre à l’instance, un signal de demande, un signal d’arrêt et deux numéros de génération `requested/completed`. Une demande autorise exactement un passage de `Run` jusqu’au VBlank existant ; le worker restaure le contexte actif et l’arrondi de son thread, enregistre l’exception via `ExceptionDispatchInfo`, publie la génération terminée avec barrière mémoire, puis `WakeRenderConsumer()` dans `finally`. Le consommateur utilise `RenderUntilProducerStops` avec le test de génération ; il peut présenter le travail N déjà prêt pendant l’exécution autorisée de N+1, sans donner de crédit N+1 avant l’appel correspondant. Une seule demande SH-4 en vol. Garder `SingleFrame` et le mode synchrone actuels. Sur arrêt/erreur : demander `Stop` au SH-4, annuler les attentes PVR, réveiller les deux côtés, joindre le worker puis libérer les signaux en `finally` ; ne jamais joindre son propre thread. Sur changement de mode, reset et chargement, drainer la génération avant de toucher la VRAM, le savestate ou la surface. Le test d’un thread permanent déjà tenté n’a pas démontré à lui seul un gain majeur. Valider cycles par appel, horodatage VBlank, PCM, RTT lu par le CPU et images de chaque séquence, exception des deux côtés, fermeture/redémarrage répétés ; vérifier le nombre de tâches et le coût propre plutôt que le seul débit. [File Flycast][render].
  - [ ] Créer DreamcastVblankProducer.cs sous Machines/Dreamcast pour exécuter un Run par génération sur un thread permanent et propager les erreurs.
  - [ ] Modifier DreamcastEmulator.cs pour utiliser le producteur dans RenderVblankBudget et le joindre avant pause, arrêt et libération de la mémoire. 21 tests PowerVR du banc Dreamcast passent en Debug.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour vérifier la réutilisation du thread entre deux VBlank et sa fermeture lors de deux pauses successives. Interpréteur et dynarec passent en Debug.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour injecter une exception côté producteur et vérifier sa propagation et la fermeture du thread. RunFrame relaie la même exception et le thread est joint avant le retour. Les trois tests du producteur passent en Debug.
  - [ ] Consigner dans ce document le comparatif de débit, des cycles SH-4, du PCM et des captures entre la tâche par trame et le producteur permanent.
    - [ ] Construire les deux variantes dans artifacts/dreamcast-memory-validation/vblank-producer-ab/old et new. Restaurer les octets du fichier de production après la compilation de la référence. Les DLL Chips et App concordent. Les deux variantes utilisent la même DLL du banc.
    - [ ] Consigner les quatre passages A/B/B/A Skies of Arcadia PAL à 50 Hz en D3D11 WPF multithread Debug. Enregistrer final.png et run.log dans chaque dossier A1, B2, B3 et A4. FPS min / moy / max : A1 20,26 / 22,69 / 27,05 ; B2 20,70 / 23,33 / 28,87 ; B3 20,38 / 23,26 / 28,70 ; A4 20,93 / 23,48 / 28,88. Moyennes A 23,09 et B 23,30 FPS, dans la variation entre les références. Les quatre passages concordent sur 300 images, les pixels RGB de la capture finale, 1199999808 cycles et 423424 échantillons par canal, avec PCM identique.
- [ ] **8.2 — P2 · allocation confirmée · après 8.1. Éviter la liste vide à chaque passage.** `DC/DreamcastThreadRunner.cs`, `ExecuteTasks` échange `localTasks=_tasks; _tasks=[]` même si elle est vide. Dans le `lock` faire `if (_tasks.Count == 0) return;` avant le swap ; exécuter la liste extraite hors verrou pour autoriser les ajouts réentrants. Dans `Term`, invalider l’ancienne génération et drainer/annuler sous le même verrou les actions destinées à l’ancienne machine ; les actions indépendantes qui doivent s’achever sont drainées avant destruction par leur propriétaire. Tester une action qui réenfile, et une fermeture après mise en file. Bénéfice au repos ; aucune attente supplémentaire sur la boucle rendue. [Cycle de vie et file Flycast][render].
  - [ ] Modifier DreamcastThreadRunner.cs pour conserver la liste au repos et annuler les actions en file lors de Term, y compris les actions restantes dans un lot extrait. Validé par les quatre tests ciblés en Debug.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour vérifier la réentrance et la fermeture après mise en file. Validé par les quatre tests ciblés en Debug.
- [ ] **8.3 — P1 · surcoût mesuré · après 7.6. Donner au destinataire logiciel un tampon dont la durée de vie est explicite.** `DC/DreamcastVideoOutput.cs` (`Capture`), `PVR/PvrFrameOutput.cs` (`ReadVideoFrame`), `src/RetroMediaLab.Emulation/Contracts/VideoFrame.cs` et `src/RetroMediaLab.App/Rendering/Emulation/Processing/SoftwareVideoFrameProcessingWorker.cs` (`WorkItem`). La capture possède un tableau plein écran ; le chemin WPF direct a déjà retiré une conversion, mais un `VideoFrame` public peut être conservé après le rappel. Ajouter un chemin **optionnel** de présentation CPU empruntée, à callback synchrone `bool Present(ReadOnlySpan<byte> pixels,int width,int height,int pitch,long sequence,TimeSpan timestamp)` via un délégué nommé ; la durée de vie du span se termine au retour. Pour les traitements asynchrones, louer un tampon au moment de la soumission et le rendre dans `finally` après le **dernier** consommateur, y compris remplacement d’un travail en attente, annulation et erreur. Conserver `VideoFrame` immuable et propriétaire pour les abonnés existants, captures explicites, historique ou rétention ; ne jamais leur transmettre un tableau remis au pool. Employer le chemin emprunté seulement si tous les consommateurs de cette image le permettent. Faire écrire le backend dans le tampon de destination sans créer une seconde image intermédiaire. Tester pitch avec padding, offset non nul, deux trames en vol dont la première reste lisible, snapshot retardé et changement de taille ; trames WPF finales pixel-identiques et zéro tableau plein écran créé par trame sur le chemin synchrone après chauffe. Le profil ancien contenait environ 3,06 Go de `byte[]` sur 3,69 Go alloués ; cela établit la pression d’allocation, pas le pourcentage de temps dû au GC. [Profil et contrôles WPF](dreamcast-fps-apres-corrections-memoire.md).
  - [ ] Modifier PvrFrameOutput.cs, PvrDx11Renderer.cs et PvrVulkanContext.cs pour écrire les pixels XRGB dans le tableau fourni par le destinataire, avec la taille exacte de la trame et un chemin propriétaire inchangé. Chips compile en Debug. Le callback peut rendre un tableau plus grand, mais les backends écrivent exactement la taille mesurée.
  - [ ] Modifier IEmulationVideo.cs, DreamcastVideoOutput.cs et ManagedCore.Dreamcast.Video.cs pour proposer un rappel synchrone borné. Sur refus, créer la trame propriétaire à partir de la capture déjà lue. SegaEmu compile en Debug.
  - [ ] Modifier IEmulationVideo.cs et Machine.cs pour enregistrer un présentateur emprunté avec son abonné de repli. La présence de tout autre abonné impose le chemin propriétaire. Module Sega compilé en Debug.
  - [ ] Modifier SoftwareVideoFrameProcessingWorker.cs pour copier un span emprunté dans un tampon loué dès la soumission et le restituer en cas de remplacement, suspension ou échec. App compile en Debug. Le traitement produit toujours un résultat propriétaire avant de restituer le tampon. La mesure des allocations du résultat reste ouverte.
  - [ ] Modifier MachineVideoPresenter.cs et WpfVideoSurface.cs pour raccorder le rappel au worker WPF et détacher le rappel au changement de machine. Désactiver ce chemin quand le désentrelacement demande un historique ou quand le ratio exige une nouvelle disposition. App compile en Debug.
  - [ ] Modifier SoftwareVideoFrameProcessingWorker.cs et WpfVideoSurface.cs pour transférer le tampon loué au résultat uniquement si le pipeline restitue une vue XRGB sur ce tampon. Le rendre après WritePixels ou abandon du résultat, et utiliser directement les tableaux propriétaires du pipeline. App compile en Debug. Les résultats écartés sont libérés par le worker. Le dispatcher libère le tampon après WritePixels ou abandon du rappel.
  - [ ] Modifier HiddenMachineRenderingTests.cs pour soumettre deux trames avec données empruntées, offset, pitch paddé et changement de taille. Vérifier la lisibilité de la première avant sa libération. Les deux résultats gardent leur pitch et leurs pixels après réutilisation de la source. Le contrat SourceFrame est préservé. 10 tests HiddenMachineRendering passent en Debug.
  - [ ] Modifier WpfVideoSurface.cs pour annuler explicitement les publications en attente lors de la suspension et de la fermeture, et rendre leurs tampons au pool. Les publications en attente sont suivies et annulées à la suspension ou après arrêt du worker. Les 10 tests HiddenMachineRendering passent en Debug.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour comparer les pixels du rappel CPU SegaEmu à un VideoFrame propriétaire et vérifier le repli sur refus. Le scanout Direct3D 11 du BIOS synthétique fournit la même image avec ou sans emprunt. Un rappel qui refuse déclenche le repli propriétaire et ses pixels restent valides après la trame suivante. Test Debug réussi.
  - [ ] Modifier DreamcastBootTests.CurrentCore.cs pour vérifier la sélection du chemin emprunté avec le seul abonné de présentation, puis le retour aux trames propriétaires tant que le second abonné est actif. Le scanout Direct3D 11 passe en Debug : le rappel est actif avec le seul présentateur, le second abonné force LatestFrame propriétaire, puis son retrait rétablit le rappel. Pixels identiques.
  - [ ] Adapter temporairement artifacts/dreamcast-memory-validation/Program.cs pour comparer WPF asynchrone propriétaire et emprunté sur Skies of Arcadia PAL. Restaurer Program.cs après compilation et enregistrer les captures et mesures sous wpf-borrowed-ab. Sur le même binaire Debug, dynarec D3D11 WPF asynchrone, rendu synchrone, 180 appels de chauffe et 300 mesurés. Propriétaire : 17,30 / 19,64 / 23,96 FPS, 2452044912 octets alloués. Emprunté : 17,74 / 20,19 / 25,32 FPS, 2063679880 octets, 479 rappels acceptés sur le passage entier. Économie 388365032 octets (15,8 %). Captures RGB finales de 625 × 443 identiques, PCM et 1199999808 cycles identiques. Une seule paire de débit. Le banc appelle la surface directement et ne couvre pas MachineVideoPresenter. Program.cs restauré.
  - [ ] Consigner dans ce document la vérification des snapshots WPF, du repli avec un second abonné et des changements de taille. Vérifier la réutilisation des tableaux et éliminer les copies résiduelles du résultat WPF qui sont dues uniquement à la restitution du tampon.
- [ ] **8.4 — P1 · fidélité de la publication · après 8.3. Préserver la séquence réelle et le contrat GPU.** `ManagedCore.Dreamcast.Video.cs` appelle `TryPresentD3D11/OpenGl/Vulkan` avant `Capture`. Dans `MachineVideoPresenter.cs`, conserver un couple (`génération machine/surface`, `Sequence`) jusqu’à `FrameCompleted` ; une publication acceptée doit fermer cette séquence une fois. Si une surface refuse **avant** consommation, autoriser le repli logiciel explicite de la même séquence ; si le travail GPU est déjà soumis, terminer ou annuler ce travail avant de rendre le handle. Le `VideoFrame` de métadonnées GPU peut avoir `Pixels.IsEmpty`. Dans le snapshot, l’historique, les filtres et la lecture logicielle, n’y accéder qu’avec `Pitch*Height` octets disponibles ; sinon demander une capture à la surface propriétaire. Conserver journalisation des refus/erreurs et détachement des callbacks sur `SetMachine`, déjà présents dans le présentateur. La fin de publication n’avance ni VBlank ni audio. Tester refus de partage à chaud, fermeture avec copie en vol, substitution de machine et snapshot pendant une image GPU. [Publication machine et FIFO Flycast][render].
  - [ ] Modifier MachineVideoPresenter.cs pour conserver la génération au moment de la soumission CPU/GPU et rejeter les notifications différées pour une autre machine ou surface. Les notifications mises en file sont revérifiées sur le dispatcher. Les 10 tests HiddenMachineRendering passent en Debug. Ajouter un scénario ciblé de substitution avant le traitement de la notification.
  - [ ] Modifier HiddenMachineRenderingTests.cs pour remplacer la machine entre réception et présentation WPF et vérifier que seule la trame de la nouvelle machine apparaît. 11 tests HiddenMachineRendering passent en Debug.
  - [ ] Modifier EmulationVideoPixelFunctions.cs, EmulationVideoSnapshotFunctions.cs et MachineVideoPresenter.cs pour écarter les métadonnées sans pixels des traitements logiciels et demander la capture à la surface. Les métadonnées restent utilisables pour la cadence. Les 11 tests HiddenMachineRendering passent en Debug.
  - [ ] Modifier VeldridVideoSurface.cs pour conserver le statut accepté après soumission de la copie partagée, même si la présentation de la swapchain échoue. Journaliser cette erreur dans le chemin propriétaire du handle. D3D11 et Vulkan journalisent un échec post-soumission sans refaire une capture CPU. OpenGL attend déjà la fin de la copie et restaure le contexte avant de rendre la main. App compile en Debug.
  - [ ] Consigner les passages GPU natifs et les captures dans ce document. Construire le banc Debug et écrire les captures et relevés Direct3D 11, OpenGL et Vulkan sous artifacts/dreamcast-memory-validation/gpu-native-close. OpenGL et Vulkan ont présenté 120 images partagées chacun à 50 Hz, moyennes 31,04 et 33,69 FPS, PCM et cycles identiques. PNG écrits et processus terminés. Le banc plat Direct3D 11 a chargé Vortice incompatible avec Veldrid (champ VendorId absent).
  - [ ] Reprendre Direct3D 11 avec la disposition lib/Veldrid et Dependencies du lanceur RML dans une copie temporaire du banc. Enregistrer le PNG et le relevé, puis supprimer la copie temporaire. Avec les dépendances privées du lanceur, 120 images GPU, aucune trame CPU, 33,10 / 33,40 / 33,70 FPS à 50 Hz. PCM et cycles identiques aux passages Vulkan et OpenGL. Capture enregistrée, sortie normale et copie temporaire supprimée.

## 9. Backends graphiques — modes normaux et OIT

**Sortie à valider pour chacun** : `Direct3D11`, `Direct3D11Oit`, `OpenGl`, `OpenGlOit`, `Vulkan` et `VulkanOit` ; pour chacun, présentation GPU native et WPF, synchrone et multithread. WPF affiche le résultat OIT du backend choisi. Direct3D 9 n’est pas un backend de la sélection actuelle. Conserver l’OSD/historique/capture lorsqu’ils sont demandés.

- [ ] **9.1 — P1 · attente confirmée, gain hypothétique · après 8.3. D3D11 normal et OIT vers WPF.** `PVR/Direct3D11/PvrDx11Renderer.cs`, `TryMapFrame/ReadVideoFrame/EnsureCaptureTextures`. Les textures persistent déjà ; `DrawCaptureTexture`, `CopyResource` et `Map(...Read, None)` restent en chaîne. Créer deux slots de staging par dimension/format, chacun avec texture, événement D3D11 et identifiant de trame. Après CopyResource terminer la query ; tenter la lecture du slot **le plus ancien** avec GetData sans flush ou Map `DoNotWait`. Si le consommateur exige cette image précise, attendre uniquement ce slot ; pour le flux asynchrone conserver la séquence demandée jusqu’à disponibilité, sans réétiqueter une ancienne image. Copier les lignes par RowPitch vers la cible de 8.3, Unmap en finally. Éviter le quad de recapture uniquement si taille, orientation, couleur, aspect et composition correspondent exactement, source copiable et sous-ressource résolue ; sinon garder DrawCaptureTexture et son clear des marges. La lecture **RTT visible à la machine** reste synchrone à sa frontière matérielle ; pour ce chemin réutiliser la staging compatible créée actuellement à chaque appel dans `WriteFramebufferToVRAM` sans retarder la visibilité en VRAM. Tester marges, interlacing, resize, MSAA si actif, deux lectures successives et surfaces perdues. [D3D11 Flycast][dx] · [MapFlags Microsoft](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/ne-d3d11-d3d11_map_flag).
  - [ ] Modifier PvrDx11Renderer.cs pour réutiliser les textures staging des copies RTT et framebuffer vers la VRAM. Garder les copies synchrones et traiter les changements de description. RTT et framebuffer gardent chacun leur texture staging. Le readback reste bloquant, tient compte de RowPitch et libère le mapping dans finally. Chips compile en Debug.
  - [ ] Modifier PvrDx11Renderer.cs pour copier directement FbTex dans le staging lorsque la capture est de même taille, sans rotation, en BGRA UNORM et sans MSAA. Conserver le quad pour les autres cas. Le scanout synthétique entrelacé et le repli propriétaire passent en Debug. La comparaison des captures en jeu avec le chemin direct effectivement emprunté reste à faire.
  - [ ] Construire dans artifacts/dreamcast-memory-validation/d3d11-copy-ab un banc instrumenté avec choix du quad ou de la copie. Restaurer PvrDx11Renderer.cs après compilation. Comparer les PNG, le PCM et les cycles en D3D11 normal et OIT. Skies of Arcadia PAL, D3D11 WPF Debug, 180 appels de chauffe et 120 mesurés. Copie confirmée par la trace dans les deux modes. Captures RGB identiques par backend, PCM et cycles identiques. FPS moyens quad → copie : 29,18 → 28,62 en normal et 28,02 → 29,28 en OIT. Une paire par mode.
  - [ ] Supprimer le dossier temporaire d3d11-copy-ab/bin après restitution de PvrDx11Renderer.cs. Garder les captures et relevés.
  - [ ] Modifier PvrDx11Renderer.cs pour ajouter deux slots de lecture avec ordre FIFO, séquence, horodatage et Map DoNotWait. Préserver la capture synchrone et libérer les slots lors de la fermeture. Chips compile en Debug. Chaque slot conserve ses dimensions et métadonnées même si la capture suivante change de taille. WasStillDrawing garde le slot en tête.
  - [ ] Modifier PvrFrameOutput.cs, DreamcastVideoOutput.cs et ManagedCore.Dreamcast.Video.cs pour consommer les slots uniquement quand la surface autorise la lecture différée, avec retour synchrone si elle exige la trame courante. Compilation Sega Debug réussie. Activation explicite pour les appels internes. La trame terminée garde ses métadonnées et le refus crée une copie propriétaire de cette même trame.
  - [ ] Modifier ManagedCore.cs et ManagedCore.Dreamcast.Lifecycle.cs pour invalider les lectures différées avant restauration ou reset. Ajouter le contrôle de séquence dans DreamcastBootTests.CurrentCore.cs avant activation dans la surface WPF. Le scanout Debug vérifie que la première trame différée reste en file, puis que le refus du rappel conserve les pixels, le numéro et le timestamp de cette première trame.
  - [ ] Modifier IEmulationVideo.cs, Machine.cs et MachineVideoPresenter.cs pour autoriser explicitement le différé uniquement sur la surface WPF asynchrone. La disponibilité reste conditionnée au seul abonné compatible et au désentrelacement désactivé. App compile en Debug.
  - [ ] Consigner le coût et la latence de la lecture WPF. Comparatif A/B/B/A sur le même état PAL de Skies of Arcadia, dynarec Debug, D3D11 sans OIT, rendu synchrone. Surface WPF du banc, 180 appels de chauffe et 120 appels mesurés. Les quatre passages produisent 480 000 192 cycles SH‑4 et le même PCM (264 704 octets, même SHA-256). Les captures et journaux sont dans `artifacts/dreamcast-memory-validation/wpf-deferred-ab`. Les binaires instrumentés ont été supprimés.

    | Lecture WPF | FPS moyens des deux passages | Octets alloués pendant les 120 appels | Temps vidéo par trame (ms) | Décalage de séquence rapporté |
    | --- | --- | --- | --- | --- |
    | Synchrone | 23,82 / 23,90 | 738 102 880 / 736 866 944 | 18,366 / 13,530 | +1 |
    | Différée | 24,50 / 24,46 | 727 500 744 / 727 529 808 | 15,491 / 14,791 | −1 |

    L'écart de séquence entre modes est de deux appels, sans dépassement de cet écart pendant l'essai. Les captures finales sont donc à des séquences différentes. Le test de scanout vérifie la restitution de la séquence et de ses pixels après refus du rappel. Le gain de cadence observé est de 2,6 % sur ce banc. Le temps vidéo varie entre les deux passages synchrones et le présentateur complet de RML reste à mesurer.
- [ ] **9.2 — P1 · optimisation de synchronisation · après 8.4. D3D11 natif.** `PvrDx11Renderer.TryPresentSharedFrame` prend le keyed mutex, dessine dans `_sharedCaptureTarget`, flush, relâche, puis appelle `present`. `VeldridVideoSurface.TryPresentD3D11` consomme la texture. Remplacer la ressource unique par deux slots partagés dont chacun conserve handle, texture, génération et mutex. Protocole d’un slot : acquisition producteur clé 0, écriture/flush requis par le partage, publication clé 1, acquisition consommateur clé 1, copie soumise, restitution clé 0. Un refus avant acquisition de la clé 1 impose une reprise explicite de cette clé côté producteur, puis restitution 0 ; éviter toute double restitution en cas d’erreur. Ne remplacer ou détruire le slot qu’une fois la dernière utilisation GPU terminée. Aucun Map dans une présentation réussie. Contrôler les performances avec la même surface/adaptateur ; tester refus, fermeture, device removed et OIT multipasse. [Rendu D3D11 Flycast][dx].
  - [ ] Modifier `src/RetroMediaLab.Emulation/Interfaces/IEmulationVideo.cs` et `src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VeldridVideoSurface.cs` pour transmettre la clé et la génération de chaque offre et réutiliser les deux imports. Les offres existantes continuent d’utiliser la clé et l’emplacement zéro. La validation de bout en bout suit le raccordement producteur.
  - [ ] Modifier `PvrDx11Renderer.cs`, `PvrFrameOutput.cs`, `DreamcastVideoOutput.cs`, `ManagedCore.Dreamcast.Video.cs`, `Machine.cs` et `MachineVideoPresenter.cs` pour publier les deux slots sur le chemin compatible et conserver le protocole des présentateurs existants. La surface RML active le transfert 0 → 1 → 0. Une offre refusée sans acquisition rend la clé au producteur. Build Debug de l’application et du banc réussi.
  - [ ] Consigner ici le comparatif de présentation native, le refus et la fermeture normale. Banc Debug avec dépendances privées Veldrid du lanceur RML, même savestate de Skies of Arcadia PAL à 50 Hz, dynarec SH‑4 et ARM7, 180 appels de chauffe et 120 appels mesurés. Un slot en A, deux en B. B2 refuse le premier transfert de chaque slot pendant la chauffe. Les deux slots servent ensuite à nouveau.

    | Backend | A1 | B2 avec refus | B3 | A4 |
    | --- | ---: | ---: | ---: | ---: |
    | Direct3D 11 | 31,85 | 29,41 | 31,20 | 31,19 |
    | Direct3D 11 OIT | 31,13 | 30,99 | 30,47 | 30,18 |

    FPS moyens de présentation native. Les huit passages se ferment normalement après 120 publications GPU et zéro repli CPU pendant la mesure. Ils ont produit le même PCM et 480 000 192 cycles SH‑4 chacun. Les quatre captures d’un même backend sont identiques octet pour octet. Les résultats se recouvrent et aucun gain de débit n’est établi. Captures et journaux dans `artifacts/dreamcast-memory-validation/d3d11-keyed-ab`. Binaire temporaire supprimé.
  - [ ] Consigner ici la validation du changement de taille des textures importées et du gestionnaire de perte du périphérique D3D11. Les offres changent de génération à chaque redimensionnement et sont acceptées sur les deux emplacements. Après déclenchement direct de `HandleDeviceLost`, les générations 9 et 10 remplacent les anciens imports. Les deux backends publient 60 images GPU sur 60 appels, sans repli CPU, avec les mêmes cycles et le même PCM. Relevés et captures dans `artifacts/dreamcast-memory-validation/d3d11-keyed-lifecycle`. Déclenchement logiciel du gestionnaire producteur, sans réinitialisation réelle du pilote ou du périphérique de la surface hôte.
    - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs` pour faire varier les dimensions d’une offre et déclencher la procédure de recréation du périphérique PowerVR2 entre deux trames. Les deux backends acceptent les nouvelles tailles. Les deux cessent de publier après la recréation du périphérique.
    - [ ] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11Context.cs` pour recréer explicitement le backend précédent dans `HandleDeviceLost`. La fabrique implicite dépend de `PVR_USE_DX11`, absent du projet Chips. Reprise normale et OIT vérifiée avec le même banc.
    - [ ] Restaurer `artifacts/dreamcast-memory-validation/Program.cs` et supprimer les binaires temporaires après les essais, avec conservation du journal et des captures.
- [ ] **9.3 — P1 · double conversion confirmée · après 8.3. OpenGL normal et GL4 OIT vers WPF.** `PVR/PvrGlesDraw.cs`, `ReadLastFrame` lit du RGB dans une `List<byte>` ; `DreamcastVideoOutput.Capture` réordonne ensuite octet par octet. Ajouter la sortie XRGB à `PvrOpenGlRenderer` et la router par `PvrFrameOutput.ReadVideoFrame` puis le test `_directXrgb`. Choisir à l’initialisation BGRA/UNSIGNED_BYTE si le contexte le garantit ; sinon lire RGBA dans le même buffer puis permuter B/R en place. Imposer l’octet X=255 lorsque le contrat l’exige, vérifier les canaux et l’orientation des rangées avec une mire asymétrique. Sur contexte desktop avec PBO/sync, alterner deux PBO pack, associer une fence et une séquence à chacun et mapper le plus ancien prêt. Conserver le chemin de lecture synchrone sur contexte dépourvu de ces capacités. Sauver/restaurer PACK_ALIGNMENT, PBO, FBO et viewport dans `finally`, y compris en cas d’échec. Traiter le tampon OIT après résolution. [Capture GLES Flycast][gl] · [OIT GL4 Flycast][gl4].
  - [ ] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGlesDraw.cs`, `PvrGl.cs`, `PvrFrameOutput.cs` et `DreamcastVideoOutput.cs` pour lire les images OpenGL résolues directement au format XRGB. Choix BGRA sur GL desktop, RGBA avec permutation en place sur GLES. L’octet X est forcé à 255. Restauration du PBO, de l’alignement, des FBO de lecture et dessin et du viewport. La capture RGB reste disponible.
  - [ ] Comparer RGB et XRGB avec les mêmes binaires Debug sur Skies of Arcadia PAL, dynarec, WPF, rendu synchrone. Après 180 appels de chauffe, chaque mode publie 120 images. Les captures finales RGB/XRGB sont identiques octet pour octet par backend. Les quatre passages produisent les mêmes cycles SH‑4 et le même PCM. Un passage par mode donne 26,91 → 28,63 FPS en OpenGL et 26,86 → 27,67 FPS en OIT. Ces écarts restent à confirmer par répétition. Images et journaux dans `artifacts/dreamcast-memory-validation/gl-xrgb-ab`. Script restauré et binaire temporaire supprimé.
  - [ ] Modifier `PvrGlesDraw.cs`, `PvrGl.cs`, `PvrFrameOutput.cs`, `PvrGles.cs` et `PvrGl4.cs` pour ajouter deux PBO, restituer les métadonnées à SegaEmu et libérer les ressources sur les deux backends. Le build Sega Debug réussit.
  - [ ] Consigner ici la comparaison WPF synchrone et différée. Même état PAL de Skies of Arcadia, dynarec Debug, 180 appels de chauffe puis 120 appels mesurés. Un passage par mode. OpenGL donne 24,17 → 24,70 FPS et OpenGL OIT 24,43 → 24,34 FPS. Les allocations cumulées passent de 746 233 976 à 724 078 216 octets et de 755 052 824 à 726 989 552 octets respectivement. Aucun gain de cadence établi avec cette répétition.
    - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs`. Le PBO ajoute un appel de retard constant. Les séquences 220 et 221 ont les mêmes pixels et les mêmes horodatages par backend. Les quatre passages publient 120 images durant la mesure, avec les mêmes cycles et le même PCM. Script restauré, binaire temporaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/gl-pbo-ab`.
- [ ] **9.4 — P1 · synchronisation globale confirmée · après 8.4. OpenGL natif.** Dans `PvrOpenGlRenderer.TryPresentSharedFrame/ReadLastFrame` et `OpenGlVideoSurface.TryPresentSharedOpenGl`, la fence producteur couvre les writes, mais le consommateur fait `GlFinish()` dans `finally` après la copie. Étendre l’offre GL avec un signal de **retour** par slot : attendre la fence « prêt » dans le contexte partagé, émettre la copie puis `glFenceSync` et `glFlush` ; le producteur attend côté GPU cette fence de retour avant de réécrire la même texture. Deux slots avec identifiant de génération, destruction des syncs et des textures par le contexte propriétaire après achèvement, restauration du contexte précédent dans `finally`. Conserver la voie synchrone si le partage de sync ou `glCopyImageSubData` est indisponible. Tester deux contextes, surface fermée pendant le callback et changement de backend. Une capture vaut pour les deux chemins GL seulement si ses pixels de sortie concordent. [GL Flycast][gl] · [sync objects OpenGL](https://registry.khronos.org/OpenGL-Refpages/gl4/html/glFenceSync.xhtml).
  - [ ] Modifier `IEmulationVideo.cs` et `OpenGlVideoSurface.cs` pour permettre la remise d’une fence de retour au producteur. Garder glFinish si la remise est indisponible.
  - [ ] Modifier `PvrGl.cs`, `PvrGlesDraw.cs`, `PvrFrameOutput.cs` et `DreamcastVideoOutput.cs` pour alterner deux textures, attendre la fence de retour côté GPU et libérer les ressources dans le contexte propriétaire.
  - [ ] Consigner dans ce document la parité des pixels et la reprise après refus, fermeture et changement de backend.
    - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs`. Le même processus ouvre et ferme OpenGL, Direct3D 11 puis OpenGL OIT. Les deux backends GL restituent une fence sur chacun de leurs deux emplacements. Chaque passage rend 60 images GPU à 50 Hz émulés, sans repli CPU, avec le même PCM et les mêmes cycles. Captures et journal dans `artifacts/dreamcast-memory-validation/gl-native-switch`. Script restauré et binaire supprimé.
    - [ ] Modifier `OpenGlVideoSurface.cs` pour restaurer le contexte précédent après présentation CPU quand une offre partagée est refusée.
    - [ ] Comparer les modes sur Skies of Arcadia PAL en dynarec Debug, 180 appels de chauffe, 120 appels mesurés. Une offre par emplacement est refusée pendant la chauffe dans les deux modes. En OpenGL, glFinish et fence donnent 29,20 et 30,16 FPS. En OIT, ils donnent 27,77 et 31,20 FPS. Une mesure par mode. Les quatre passages publient 120 images GPU sans repli pendant la mesure et se ferment normalement. Cycles SH‑4 et PCM identiques, SHA‑256 des captures finaux identiques pour un même backend. Les deux générations restituent une fence. Copies du banc supprimées, script restauré. Captures et journaux dans `artifacts/dreamcast-memory-validation/gl-native-fence`.
- [ ] **9.5 — P1 · attente confirmée · après 8.3. Vulkan normal et OIT vers WPF.** Dans `PvrVulkanContext.ReadLastFrame`, pool, framebuffer, pipeline, buffer et fence sont déjà réutilisés ; `SubmitCommandBuffers` est immédiatement suivi de `WaitForFences(...ulong.MaxValue)`. Donner à chaque slot en vol ses propres attachment, staging, command buffer/pool et fence ; garder pipeline/render pass compatibles partagés. Soumettre puis dépiler strictement par séquence, `GetFenceStatus` pour le chemin asynchrone ; aucune remise à zéro du pool ou fence encore soumis. Pour mémoire hôte non cohérente, invalider la plage alignée sur `nonCoherentAtomSize` après signal avant lecture. Garder les transitions écriture couleur → transfert → lecture hôte, et le redraw quand rotation/aspect/format le requièrent. Le raccourci de copie GPU→CPU déjà mesuré négatif sur Space Channel 5 n’est pas le changement proposé. Vérifier resize, rebuild de swapchain, fence en vol au stop, résultat OIT et lecture explicite à séquence exacte. [Capture Vulkan Flycast][vk] · [synchronisation Vulkan][vkspec].
  - [ ] Modifier `PvrVulkanMemoryAllocator.Contracts.cs`, `PvrVulkanBuffer.Contracts.cs` et `PvrVulkanContext.cs` pour mapper la capture en lecture et invalider la plage relative à l’allocation avant de lire les données non cohérentes. VMA prend en charge l’alignement de la plage. La fin de lecture ne déclenche aucun flush CPU. Le build Chips Debug réussit.
  - [ ] Modifier `PvrVulkanContext.cs` et `PvrFrameOutput.cs` pour la file de deux lectures, les fences et les métadonnées. Les emplacements partagent le pipeline par orientation et conservent leurs ressources en vol. La capture synchrone reste disponible. Build Sega Debug réussi.
  - [ ] Consigner la comparaison des sorties WPF sur Skies of Arcadia PAL en dynarec Debug, 180 appels de chauffe et 120 appels mesurés. Un passage par mode. Vulkan passe de 22,56 à 23,14 FPS et Vulkan OIT de 22,30 à 24,09 FPS. Les cycles et le PCM concordent. Les mesures doivent être répétées pour établir un gain.
    - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs`. La rotation et son annulation pendant la chauffe produisent les mêmes dimensions aux mêmes séquences. Le différé ajoute un appel de retard constant. Les pixels et l’horodatage concordent pour les séquences 220 et 221 sur chaque backend. La capture finale Vulkan diffère, les derniers appels présentant des séquences différentes selon le mode. Les quatre passages se ferment normalement. Script restauré et binaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/vk-readback-ab`.
  - [ ] Consigner la recréation de la swapchain avec une capture soumise et encore en file. Vulkan et Vulkan OIT remplacent la swapchain après la publication de la séquence 90, puis publient la séquence 91 à son horodatage de 1,82 s. Les deux passages publient 60 images pendant la mesure, avec les mêmes cycles SH‑4 et le même PCM. La file d’une capture a été vérifiée avant et après l’appel à la procédure de recréation. Le signal de fence pouvait déjà être disponible.
    - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs`. Script restauré et binaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/vk-readback-recreate`.
- [ ] **9.6 — P1 · piste structurelle · après 8.4 et 9.5. Vulkan natif et swapchain cachée.** `VulkanSharedVideoFrame.CopyTo` attend `_fence` sur CPU avant de réinitialiser son pool. `PvrFrameOutput.TryPresentSharedVulkanFrame` appelle `context.Present()` même après partage réussi. Rendre chaque slot importé autonome (pool, commande, fence, paire binaire Ready/Released, texture), conserver les objets par allocation et génération, attendre la fence du slot uniquement à sa vraie réutilisation. Faire le transfert de propriété externe → famille de copie → externe et les layouts dans le command buffer ; une seule attente et un seul signal par sémaphore binaire. Pour supprimer le présent caché, introduire une cible **hors swapchain** seulement pour un hôte en partage : rendre/résoudre dans les images possédées par RML, retirer ensemble l’acquisition et la présentation de l’image cachée de ce cycle. Supprimer seulement `Present()` épuiserait les images acquises. Maintenir le chemin fenêtré/capture actuel, la sélection d’adaptateur et les vérifications d’extension/format ; utiliser la voie existante en cas d’incompatibilité. Tester validation Vulkan sans erreur, image identique, handle externe d’ancienne génération refusé, arrêt avec images en vol ; mesurer CPU en attente et temps GPU utile. [Contexte Vulkan Flycast][vk] · [propriété/fences Vulkan][vkspec].
  - [ ] Modifier `PvrVulkanContext.cs`, `PvrFrameOutput.cs`, `IEmulationVideo.cs`, `DreamcastVideoOutput.cs`, `VulkanSharedVideoFrame.cs` et `VeldridVideoSurface.cs` pour alterner deux offres partagées et conserver deux imports autonomes. Sémaphores et attente de réutilisation par emplacement. RML refuse une offre dont la génération est antérieure à celle déjà importée sur le même emplacement. Build App Debug réussi.
  - [ ] Consigner la reprise native après refus sur les deux emplacements et le refus d'une génération antérieure. Vulkan et Vulkan OIT en dynarec Debug publient chacun 60 images GPU et zéro repli CPU pendant la mesure, à 32,96 et 32,38 FPS respectivement. Les deux sorties se ferment normalement. Cycles SH‑4 et PCM identiques entre backends. Aucun gain avant/après attribué à cette mesure. Captures et journaux dans `artifacts/dreamcast-memory-validation/vk-shared-slots`.
    - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs`. Le script est restauré et le binaire temporaire supprimé.
  - [ ] Modifier `PvrVulkanContext.cs`, `PvrFrameOutput.cs`, `DreamcastVideoOutput.cs` et `ManagedCore.Dreamcast.Lifecycle.cs` pour rendre hors swapchain cachée en mode partage compatible et conserver le parcours fenêtré quand indisponible. Le chemin partagé conserve la vue résolue pour une capture CPU si le présentateur refuse l’offre. Build Sega Debug réussi.
  - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs`. Sur Skies of Arcadia PAL en dynarec Debug, les 297 offres de chaque passage hors swapchain empruntent cette voie sans variation de l’index de sémaphore de la swapchain cachée. Le témoin enregistre 148 variations et aucune offre hors swapchain. Chaque passage reprend après un refus forcé pendant la chauffe, publie 120 images GPU pendant la mesure et se ferme normalement. Le débit mesuré est de 30,83 → 30,60 FPS en Vulkan et 31,59 → 30,17 FPS en OIT, sur un passage par mode. Les pixels finaux concordent par backend, le PCM et les cycles concordent sur les quatre passages. Captures et journaux dans `artifacts/dreamcast-memory-validation/vk-offscreen-ab`. Script restauré et binaire supprimé.
  - [ ] Consigner ici une comparaison répétée avec mesure de l’attente CPU et du temps GPU. Vérifier également sous la couche Vulkan Khronos lorsque disponible. `vulkaninfo --summary` ne répertorie pas cette couche sur l’hôte actuel.
    - [ ] Instrumenter temporairement `artifacts/dreamcast-memory-validation/Program.cs` et `PvrVulkanContext.cs`. Skies of Arcadia PAL en dynarec Debug, 120 appels de chauffe puis 120 mesurés. A conserve la swapchain cachée, B utilise la sortie hors swapchain. Vulkan donne 32,58 / 32,88 / 33,58 / 31,82 FPS. Vulkan OIT donne 32,89 / 33,40 / 32,78 / 34,01 FPS. Moyennes A → B de 32,20 → 33,23 FPS en Vulkan et de 33,45 → 33,09 en OIT. Le temps écoulé dans l’acquisition et l’attente des fences du producteur passe de 8,68 à 6,18 µs par trame en Vulkan et de 8,35 à 6,27 µs en OIT. Cette mesure exclut les autres attentes CPU et le temps d’exécution GPU. Les huit passages publient 120 images GPU, sans repli CPU, avec les mêmes cycles et le même PCM. Les quatre captures d’un même backend sont identiques. Fichiers restaurés et binaire temporaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/vk-offscreen-abba`.
    - [ ] Instrumenter temporairement `PvrVulkanContext.cs` et `artifacts/dreamcast-memory-validation/Program.cs` avec des timestamps Vulkan, après refus de WPR (0xc5585011). Même état PAL, dynarec Debug, 120 appels de chauffe et 120 mesurés. La passe cachée représente 60 soumissions à 39,24 µs chacune en Vulkan et 39,65 µs en OIT. Le chemin hors swapchain en supprime les 60. La passe vers l’image partagée reste autour de 42 à 44 µs par soumission. Ces intervalles concernent les commandes du producteur, hors WSI et hors RML. Le débit instrumenté passe de 33,43 à 32,17 FPS en Vulkan et de 33,28 à 33,83 en OIT. Les quatre passages publient 120 images GPU. Cycles, PCM et captures par backend concordent. Fichiers restaurés et binaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/vk-offscreen-gpu`. [Timestamps Vulkan](https://docs.vulkan.org/refpages/latest/refpages/source/vkCmdWriteTimestamp.html).
- [ ] **9.7 — P1 de fidélité · après 7.1 et 9.1–9.6. Préserver les passes OIT sur les trois API.** `PvrDx11OitRenderer.cs`/`PvrDx11OitBuffers.cs` (profondeur, opaque, liste de fragments, résolution et stencil), `PvrGl4Draw.cs`/`PvrGl4ABuffer.cs` (`CheckOverflowAndReset`, barrières image/SSBO) et `PvrVulkanOitDrawer.cs`/`PvrVulkanOitPipeline.Contracts.cs` (subpasses, images de stockage et descripteurs). Conserver le tri/profondeur, volumes modificateurs, punch-through et ordre des render passes du jeu. Rendre l’aide de détection d’overflow exploitable **après** achèvement du slot : copier seulement le compteur dans un petit staging, lire au recyclage, journaliser capacité demandée/obtenue, sans baisse silencieuse de couches. Allouer les buffers par capacité et taille réelle, les remplacer après la fence de leur dernière passe. Dans une passe sans fragments translucides, omettre la résolution uniquement si aucun volume, stencil ou pass suivant ne lit ses résultats et que la cible finale est déjà celle de sortie ; garder sinon la séquence de référence. Cas de validation : transparences imbriquées, deux volumes, deux passes, taille réduite du buffer pour forcer le dépassement ; comparer chaque backend à sa **propre** image de référence OIT et à sa sortie WPF/native. [D3D11 OIT Flycast][dxoit] · [GL4][gl4] · [Vulkan OIT][vkoit].
  - [ ] Modifier `PvrGl.cs` et `PvrGl4ABuffer.cs` pour relever le compteur OIT OpenGL avant sa remise à zéro, via deux petits buffers suivis par fence. Comparaison à la capacité réelle de l’allocation. Build Chips Debug réussi.
  - [ ] Consigner l’essai normal et le débordement forcé OpenGL OIT. Sur Skies of Arcadia PAL en dynarec Debug, les trois passages publient 60 images GPU et ont les mêmes cycles et PCM. Avec un tampon de 1 Kio, la capacité loguée est de 64 fragments et la demande atteint 824 082. Aucun débordement signalé avec la capacité normale.
    - [ ] Modifier temporairement `artifacts/dreamcast-memory-validation/Program.cs` pour comparer la référence, le diagnostic et la capacité limitée. Script restauré et binaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/gl-oit-overflow`.
  - [ ] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Direct3D11/PvrDx11OitBuffers.cs` pour relever le compteur UAV avant sa remise à zéro, dans deux buffers staging lus sans attente. À capacité normale, le diagnostic donne la même capture que la référence et aucun dépassement. Avec 1 Kio, il relève 824 082 fragments demandés pour 64 places. Les trois passages publient 60 images GPU à 50 Hz émulés, avec le même PCM et les mêmes cycles. [Copie du compteur UAV](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11devicecontext-copystructurecount).
    - [ ] Instrumenter temporairement `PvrDx11OitBuffers.cs` et `artifacts/dreamcast-memory-validation/Program.cs`. Fichiers restaurés et binaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/d3d11-oit-overflow`.
  - [ ] Modifier `PvrVulkanOitBuffers.cs` et `PvrVulkanOitDrawer.cs` pour copier le compteur à la fin de chaque passe translucide triée et le lire au recyclage du pool de commandes. La capture normale concorde avec la référence. À 1 Kio, la demande atteint 824 082 fragments pour 64 places. Les trois passages publient 60 images GPU à 50 Hz émulés, avec le même PCM et les mêmes cycles.
    - [ ] Instrumenter temporairement `PvrVulkanOitDrawer.cs` et `artifacts/dreamcast-memory-validation/Program.cs`. Fichiers restaurés et binaire supprimé. Captures et journaux dans `artifacts/dreamcast-memory-validation/vk-oit-overflow`.
  - [ ] Consigner l’examen des resolves sans translucence. La passe finale D3D11 lit `_opaqueTextureView` et écrit dans `FbRenderTarget` ou `RttRenderTarget`. GL4 lit `OpaqueTextureId[1]` et écrit dans `outputFbo`. Vulkan termine par un sous-passage qui lit l’attachement intermédiaire et écrit le résultat final. Ces parcours assurent le transfert de la couleur opaque même quand la liste translucide est vide. Les résolutions intermédiaires D3D11 et GL4 alimentent également les textures des passes suivantes. Aucune suppression de ces draws dans le parcours actuel.
- [ ] **9.8 — P2 · micro-optimisation mesurable · après 7.1. Vulkan, mises à jour de descripteurs.** Dans `PvrVulkanDevice.UpdateDescriptorSets` garder le cas image unique du worktree ; pour un seul buffer construire un `WriteDescriptorSet` local avec `PBufferInfo=&singleBuffer` comme le cas image utilise `PImageInfo`. L’appel Vulkan consomme le pointeur dans la portée du local. Dans la voie multiple remplacer `PvrVulkanDescriptorWrite update = updates[i]` par `ref readonly ... = ref updates[i]`, extraire cette voie dans une méthode privée pour que ses trois `stackalloc` dynamiques n’affectent pas le prologue du cas unitaire. Garder zéro écriture pour un span vide, mêmes types/bindings/array element et pinning jusqu’au retour. Dans les appelants conserver `stackalloc` borné à la capacité réelle de **chaque** pipeline, y compris la deuxième image OIT. Les essais Sonic montrant moins d’allocations et des FPS dispersés n’autorisent pas d’attribuer un gain de débit à cette seule modification. Tester 0/1 image/1 buffer, 2/3/4 mixtes et >16 ; comparer les writes transmis et le désassemblage en Debug/DebugOptimized. [Descripteurs Flycast][vkdesc].


  - [ ] Modifier `PvrVulkanDevice.cs` pour séparer les écritures unitaires du traitement multiple. Relire les appelants à capacité fixe. Le pipeline normal peut produire trois écritures et le pipeline OIT quatre, seconde image comprise. Les deux tailles sont déjà correctement dimensionnées.
  - [ ] Vérifier la compilation et les chemins unitaires et multiples dans Vulkan normal et OIT.
    - [ ] Instrumenter temporairement `PvrVulkanDevice.cs` et `artifacts/dreamcast-memory-validation/Program.cs`. Sur les deux backends, le banc soumet 0, 1 image, 1 buffer, 2, 3, 4 et 17 écritures sur des descripteurs réels. Il vérifie les champs et pointeurs avant l’appel Vulkan. Skies of Arcadia PAL publie ensuite 60 images GPU par backend avec le même PCM et les mêmes cycles. La capture OIT concorde avec le passage de capacité normale antérieur. Fichiers restaurés et binaires temporaires supprimés.
    - [ ] Enregistrer les désassemblages JIT Debug et DebugOptimized sous `artifacts/dreamcast-memory-validation/vk-descriptor-write`. La réservation des trois tableaux et les chemins d’allocation de repli sont limités à `UpdateMultipleDescriptorSets`. Le chemin unitaire conserve seulement sa pile fixe. Aucun gain de cadence déduit de ces vérifications.

## 10. Lecteur, périphériques, firmware, réseau et état de la machine

- [ ] **10.1 — P1 · coût de copie confirmé · après 4.5. Alimenter directement le cache GD-ROM.** Dans `src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.cs`, `DmaBuffer.Fill` épingle `_cache` et appelle `GdRomMedia.ReadSector(byte*,…)`. Dans `GdRomMedia.cs`, `TryReadSector` relit dans `scratch` puis recopie chaque secteur. Ajouter une surcharge interne de `ReadSector` recevant `Memory<byte> destination` avec contrôle de capacité en 64 bits. Dans `Fill` lui passer `_cache.AsMemory(0, checked((int)_size))`. Pour 2 048 octets de données et 2 352 octets bruts/audio, appeler le délégué existant avec la tranche finale de taille exacte. Si un délégué brut échoue, appliquer à l’identique la relecture des données, le remplissage et la sélection de fin du secteur utilisés actuellement. Garder la voie avec tampon temporaire pour les sorties partielles ou non gérées. Conserver la politique d’échec, de secteurs restants, de zéros et de `stopOnMiss`. Dans `DC/DreamcastDiscDrive.cs`, `Mount`, lier les trois groupes de méthodes `disc.Read…SectorAsync` une fois au montage, en dehors des lambdas par secteur. Un seul achèvement par `ValueTask`, même si le fournisseur est asynchrone. Ne garder aucun pointeur natif pendant une attente. Comparer octet pour octet FAD initial/final, piste de données, CDDA, brut, trous, disque retiré, lecture incomplète et DMA interrompu. Effet attendu sur les copies à l’intérieur du lecteur, commun aux deux CPU. [GD-ROM Flycast][gd].
  - [ ] Modifier `GdRomMedia.cs`, `GdRomInterface.cs` et `DreamcastDiscDrive.cs` pour lire les secteurs complets directement dans le cache DMA et lier les lecteurs au montage.
  - [ ] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/GdRom/GdRomMediaTests.cs`. Cinq cas passent pour les tailles, les trous, le disque absent, le seuil FAD et le contrôle de capacité. Les deux tests DMA du cœur actuel passent dans `artifacts/dreamcast-core-test-validation/BootTests.csproj`, avec transfert à cheval sur le miroir RAM et annulation. La compilation des projets complets est bloquée dans `Upd780C1Tests.cs` et l’ancien `DreamcastBootTests.cs`. Relevés `gdrom-media-tests.log` et `gdrom-core-dma-tests.log` dans `artifacts/dreamcast-memory-validation`.
    - [ ] Créer un projet de test temporaire sous `artifacts/gdrom-media-validation` avec le même nom d’assembly que Chips.Tests. Projet et binaires supprimés après l’essai.
- [ ] **10.2 — P1 · allocations confirmées · après 5.3 et 10.1. Réutiliser la mémoire des réponses Maple différées.** Dans `src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs` remplacer `DmaOut.Add((header2, new ReadOnlySpan<uint>(output,…).ToArray()))` et `[uint.MaxValue]` par une liste persistante de triplets `(Address, Start, Count)` et un unique tableau de mots réutilisable. Réserver la place de chaque réponse en arithmétique vérifiée, agrandir géométriquement au besoin, copier immédiatement les mots de la pile, puis avancer le curseur. L’interruption de fin lit les tranches **dans l’ordre** et uniquement à l’échéance actuelle. Aux sites actuels de `DmaOut.Clear()` remettre aussi le curseur à zéro. Dans `MapleConfiguration.SerializeDevices/DeserializeDevices` garder exactement le format actuel adresse, longueur, mots, y compris les réponses en vol. Contrôler les longueurs avant de réserver au chargement ; tester une réponse vide, un périphérique absent, une série de tailles différentes, la fin de RAM, les deux modes d’endianness existants, un abandon et une restauration avant l’IRQ. Ce lot enlève des tableaux transitoires sans regrouper les écritures invitées dans le temps. [DMA Maple][maple].
  - [ ] Modifier `MapleInterface.cs` et `MapleConfiguration.cs` pour stocker les réponses différées dans un tableau de mots réutilisable. Le format adresse, longueur et mots reste identique octet pour octet. La longueur des réponses est vérifiée avant réservation.
  - [ ] Modifier `DreamcastBootTests.CurrentCore.cs`. Cinq cas Debug passent avec le banc du cœur courant. Ils couvrent l’écriture à cheval sur le miroir RAM, l’abandon, le périphérique absent, la reprise avant IRQ dans les deux modes d’endianness, ainsi que la conservation des réponses vides, l’agrandissement et le refus d’une réponse surdimensionnée. Journal `artifacts/dreamcast-memory-validation/maple-dma-tests.log`.
- [ ] **10.3 — P2 · incohérence héritée, commande matérielle à établir · après 10.2. Séparer lecture de stockage et lecture du LCD.** `DC/DreamcastMapleVmu.cs`, `Dma`, branche de lecture `MFID_2_LCD` renvoie `FlashData.AsSpan(0, 192)`. La même instruction figure dans Flycast. Ajouter au test Maple deux motifs distincts, un dans la flash et un dans `LcdData`, et conserver le paquet ayant obtenu la réponse d’une VMU physique avec son code de commande. Si la VMU restitue le LCD, remplacer **uniquement** l’argument de `WBytes` par `LcdData.AsSpan(0, 192)` ; si elle rejette la commande, retourner son code et son format de réponse. Tant que le résultat matériel manque, garder la réponse compatible. **Validation matérielle en attente :** il manque un paquet de réponse capturé sur VMU physique avec deux motifs distincts. L’initialisation blanche est déjà présente (`Array.Fill(_lcdDataDecoded, (byte)0xff)`). Le canal de notification `ManagedCore.PublishDreamcastPeripheralScreen → PeripheralScreensChanged → MachineVideoPresenter` est déjà indépendant de l’image principale. Vérifier branchement/retrait, écran vierge et actualisé, changement de machine, chargement, raccourci de visibilité et attribution port/logement. [VMU de Flycast][vmud].
- [ ] **10.4 — P2 · allocation confirmée · après 10.3. Éviter la reconstruction de la liste des LCD pour une mise à jour sans effet.** `Services/ManagedCore.Dreamcast.Input.cs`, `PublishDreamcastPeripheralScreen`, utilise `Where/Append/ToArray` sous verrou pour chaque notification. Rechercher une fois l’index du couple port/logement dans l’instantané courant. Si suppression d’un couple absent, retourner. Si remplacement, allouer un tableau de la longueur courante, copier et remplacer cet index ; si ajout/retrait, copier les segments utiles dans le tableau de longueur ajustée. Publier par `Volatile.Write` sous le verrou existant et notifier après libération. Garder un instantané immuable pour les lecteurs ; ne supprimer une republication que si l’identité **et la génération des pixels** attestent que rien n’a changé. Garder clavier, souris, manette, gâchettes, vibreur, pistolet, microphone et stockage physique dans leurs implémentations de machine. Comparer les paquets d’entrée, les changements de connexion et les écrans en l’absence de toute publication vidéo principale. [Périphériques Maple][vmud].
- [ ] **10.5 — P1 · coût de restauration confirmé, hors régime établi · après 6.4 et 8.** `Services/ManagedCore.cs`, `LoadState(ReadOnlySpan<byte>)` fait `DreamcastStateFiles.Restore(dreamcast, state.ToArray())`. Fournir une surcharge propriétaire acceptant la mémoire/flux effectivement détenu par l’appelant de l’API tableau ; lire la tranche exposée sans recopier une seconde fois. Conserver une copie à l’entrée `ReadOnlySpan` si aucun propriétaire couvrant toute la désérialisation n’est démontré. **Application partielle :** le lecteur RML transmet son tableau à `LoadOwnedState` et le désérialiseur Dreamcast le lit directement. Six tests Debug passent (registres SH‑4 et RAM, PCM en attente, reprise CDDA). Le raccordement RML en lecture réelle et la première image publiée restent à vérifier. Garder la frontière audio partielle, les réponses Maple et le cache GD-ROM. Au changement d’état, attendre le travailleur rendu en vol, vider les publications hôtes de l’ancienne génération, restaurer les registres et RAM, puis rebâtir uniquement les caches dérivés. Garder format et version `DC/DreamcastStateSerializer.Serialize/Deserialize` ; ne sérialiser aucun pointeur, shader ou descripteur hôte. Sur les fichiers déjà conservés, comparer octets PCM, commandes TA, cycles, identités des périphériques et première image effectivement nouvelle. Mesurer séparément le coût de chargement, le premier bloc compilé, le premier shader et la première texture. [État des appareils Flycast][render].
- [ ] **10.6 — P1 de fidélité · après 10.5. Verrouiller le démarrage et le stockage persistant.** **Validation partielle.** Deux cas Debug avec BIOS synthétique (interpréteur et dynarec) restaurent chaque octet de la flash après modification des octets région, langue et balayage et passage du profil IPv4 statique au DHCP. Deux essais Debug sur copies du BIOS commercial et de la flash installés passent après trente appels sans disque : le sérialiseur interne restaure le PC et les premiers 4 Kio de RAM, puis une nouvelle trame est exécutée. Deux essais Debug sur Sonic Adventure PAL sans BIOS vérifient les vecteurs système et flash du bootstrap HLE, la restauration exacte des deux pages de RAM qui contiennent les vecteurs et les routines associées, puis la reprise avec une nouvelle trame. Dans les cas BIOS/HLE de `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` ajouter à la vérification de restauration les empreintes des pages invitées réellement modifiées par `DC/DreamcastReios.cs` et les valeurs de région, langue, PAL et paramètres réseau restituées par `src/RetroMediaLab.Chips/Memory/Flash/DreamcastFirmwareStorage.cs`. Prendre le même firmware et la même flash initiale pour les deux moteurs ; fichiers temporaires propres au test. Garder `LoadFiles` et `LoadHle` distincts, les commandes d’effacement/programmation et limites des partitions dans `DreamcastFlash.cs`. Une flash configurée ne doit pas être réécrite à chaque redémarrage quand les paramètres sont identiques (`TryWriteBroadbandSettings` le vérifie déjà). Laisser la HLE GD-ROM convertir les adresses invitées via le chemin mémoire du lot 4. Ne pas supprimer du démarrage la séquence qu’un banc prétend mesurer. [BIOS HLE][reios] · [flash][flash].
- [ ] **10.7 — P2 · hypothèse conditionnée au profil réseau · après 5.** Dans `DC/DreamcastNetwork.cs`, `Poll`, et `DC/DreamcastSwitchTransport.cs`, `Poll`, conserver la borne de 32 trames par appel et exécuter `ModemBbaPort.ReceiveBroadbandFrame` sur le thread d’émulation. Si le profil montre des réveils à vide dans `EmulationNetworks.Shared.Poll(name)`, exposer au service commun un indicateur atomique de données **ou de minuterie échue**. Le producteur arme l’indicateur après publication dans la file ; le consommateur désarme, contrôle de nouveau la file et l’échéance, et réarme s’il reste du travail après le lot. Garder la cadence de protocole du modem et les temporisations du transport même sans Ethernet. Aucune entrée directe du thread réseau dans les registres RTL8139. Valider deux machines, MAC distinctes, DHCP et IPv4 statique, trames de diffusion et unicast, anneau RX plein, IRQ acquittée, liaison coupée et fermée. Ne pas activer un adaptateur absent pour le benchmark CPU. Effet attendu seulement sur les sessions réseau concernées. [BBA][bba] · [RTL8139][rtl] · [modem][modem].

## 11. Dynarec SH-4 — compilation SHIL, code émis et sortie des blocs

Le profil AMD uProf de Space Channel 5 attribue 1 655 des 2 994 échantillons de la plage de code à des blocs encore identifiables à la fin de la capture. Les blocs `8C0640D8` et `8C0640F4` ont reçu 55 et 53 échantillons. Le relevé du désassemblage donne respectivement 25/30 et 19/25 instructions hôtes SegaEmu/Flycast. Pour `8C075130`, il donne 208/225 instructions et 28/28 appels. Un échantillon peut tomber dans n’importe quelle instruction du bloc. Un `call` désassemblé peut cibler un stub natif ou le runtime C#. Le profil ne donne donc ni le nombre d’exécutions du bloc ni le nombre de transitions CLR. Les deux premiers blocs isolent le coût de sortie. Le troisième isole les appels et la visibilité mémoire. [Relevé et désassemblages](dreamcast-fps.md#blocs-x64-chauds-de-space-channel-5) · [générateur x64 Flycast][x64] · [traducteur SH-4 de redream public][redjit].

- [ ] **11.1 — P1 · surcoût de compilation confirmé · après 2 et 4. Supprimer le double parcours et spécialiser la destination scalaire.** Implémenté. Onze tests Debug de réutilisation de code natif, slots de délai et invalidation RAM passent. La comparaison des stores émis et du coût de compilation reste ouverte. Fichier `SH4/Sh4.SsaRegisterAllocator.cs`, classe `Sh4SsaRegisterAllocator`. À l’entrée de `EndOperation`, les writebacks des opérations antérieures ont déjà été émis. `AllocateSource` crée une allocation propre, `AllocateDestination` peut demander le writeback, `SpillRegister` écrit la victime avant de la retirer. Le `foreach` parcourt pourtant toute la table et la parcourt deux fois pour la dernière opération. Flycast fait lui aussi ce parcours. **Remplacer la méthode entière par le corps ci-dessous.** Le cas général conserve l’ordre par registre pour les doubles destinations et les vecteurs. Le dernier passage matérialise toute valeur restante, y compris au rejeu `SetOperationIndex`. Critère déterministe avant mesure : séquence des stores x64, allocations et contenu final du contexte identiques sur les blocs du profil et les replis. Le gain recherché porte sur la compilation des blocs et la chauffe. [OpEnd et gestion des spills][reg].

```csharp
internal void EndOperation(Sh4ShilOpcode opcode)
{
    foreach (var register in _pendingFlushes)
    {
        Sh4HostRuntime.Verify(!_allocations[register].WriteBack);
        _allocations.Remove(register);
    }
    _pendingFlushes.Clear();

    if (ReferenceEquals(opcode, _block.Opcodes[^1]))
    {
        FlushAllRegisters(hard: false);
        _finalOperationEnded = true;
        return;
    }

    var destination = opcode.Destination;
    if (destination.IsRegister && destination.Count == 1 && !opcode.Destination2.IsRegister)
    {
        FlushRegister(destination.Register, hard: false);
        return;
    }

    FlushAllRegisters(hard: false);
}
```

- [ ] **11.2 — P1 · conception structurelle · après 11.1. Éliminer les recherches répétées de prochaine utilisation.** Index paresseux de 16.1 implémenté. Onze tests Debug de réutilisation native et invalidation passent. La comparaison des victimes et du code émis reste à effectuer sur des blocs sous pression. NeedsWriteBack conserve son parcours en attendant un profil qui justifie son éventuelle indexation. `Sh4SsaRegisterAllocator.Allocate/NeedsWriteBack/SpillRegister` utilisent des balayages avant imbriqués dans des boucles d’allocation. Créer dans le même fichier, par compilation, un index des **usages scalaires** par couple `(Sh4Register, ushort Version)`. Après `AddVersionPass`, visiter `block.Opcodes` par ordre croissant ; pour `Source1…3` enregistrer les indices que l’actuel `UsesRegister(parameter,register,version,vector:false)` accepterait, supprimer les doublons à indice identique. Pour `SpillRegister` remplacer **uniquement** le `for` recherchant `firstUse` par la recherche du premier indice ≥ `_operationIndex + (source ? 0 : 1)` ; renvoyer `-1` quand la liste est épuisée. Conserver l’ordre du `SortedDictionary`, le choix du premier registre sans usage, la protection des destinations courantes et des `_pendingFlushes`. Le rejeu d’une opération passée doit pouvoir interroger l’index sans curseur destructif. Ensuite seulement, mettre en cache le résultat de `NeedsWriteBack` par **(indice de définition, registre, version)** au sein de ce même bloc avec la valeur du drapeau MMU à la compilation. Ne partager aucun index entre blocs. Valider pour chaque décision contre l’ancien algorithme, y compris sources vectorielles, registres réaffectés, MMU et `SetOperationIndex`. Libérer/réutiliser les tableaux à `Cleanup`. Critère : code émis identique et temps de compilation ou allocations en baisse. [Allocation SSA Flycast][reg].

```csharp
private static int NextUse(List<int> sortedUses, int firstAllowed)
{
    int index = sortedUses.BinarySearch(firstAllowed);
    if (index < 0)
        index = ~index;
    return index < sortedUses.Count ? sortedUses[index] : -1;
}
```

- [ ] **11.3 — P1 · réduction des stores du code émis · après 11.2. Traiter les résultats temporaires à visibilité strictement locale.** Le cas scalaire est déjà pris en charge par NeedsWriteBack, AllocateDestination et SpillRegister. Deux essais Debug vérifient la consommation de la valeur intermédiaire puis son écrasement, dans les deux moteurs. La vérification des stores émis et du cas avec éviction forcée reste ouverte. `Sh4SsaOptimizer.Optimize/RemoveDeadRegisters/RemoveDeadCode` et `Sh4SsaRegisterAllocator.BeginOperation/AllocateDestination`. Conserver les opérations ayant un effet architectural implicite. Cas activable : deux définitions complètes du **même registre scalaire et de la même banque** dans une séquence de `mov32/add/sub/and/or/xor` entièrement native, aucune sortie entre elles. Le code de la première définition peut alimenter des sources scalaires allouées dans la séquence. Son store contexte est mort seulement si la seconde écrase cette version avant toute lecture non allouée. Attribuer à la première définition le statut « utilisable dans le registre hôte, store contexte différé ». À une éviction avant la dernière utilisation, écrire la valeur **avant** de réattribuer le registre hôte ; si une utilisation intermédiaire lit le contexte, matérialiser avant cette lecture. À la dernière définition reprendre la politique de `NeedsWriteBack`. Couper la séquence sur entrée/sortie de bloc, flag ou banque, alias de paire/vecteur, accès mémoire, appel canonique, repli, mode pas à pas, exception possible ou modification de PC. Commencer par les blocs sans pression de registres ; si l’analyse ne peut pas garantir l’usage, emprunter `11.1`. Ne jamais reporter globalement tous les writebacks à la fin du bloc. Valider état architectural à chaque frontière observable, cas d’éviction provoquée et même PC/registre pendant un arrêt du débogueur. Bénéfice attendu dans le code **exécuté**. [SSA][ssa] · [allocateur][reg].
- [ ] **11.4 — P1 · appels mémoire natifs identifiés · après 4.1–4.7 et 11.1. Intégrer d’abord une lecture RAM avec garde sémantique.** Chemin P1 32 bits de 16.3 implémenté. Douze cas Debug de réutilisation native, invalidation RAM et MMU passent. Les vecteurs de frontière propres au chemin rapide et le comparatif de coût sur Sonic et Taxi 2 restent à vérifier. `SH4/Sh4.X64Recompiler.cs`, `Sh4X64BlockCompiler.Compile`, cas `shop_readm` ; `Sh4.X64Recompiler.Memory.cs`, `GenerateMmuLookup/GenerateMemoryHandlers/RewriteMemoryAccess`. L’adresse constante en RAM possède déjà une voie immédiate. Pour une adresse **variable**, conserver dans la voie lente l’appel existant et son site de cinq octets exploité par `RewriteMemoryAccess`. Pour la première tranche du changement, n’émettre la garde rapide que pour les lectures de 32 bits naturellement alignées en RAM principale P1, AT désactivé et voie directe autorisée par la configuration des caches et du débogueur. Émettre dans cet ordre : calculer l’adresse invitée une fois ; tester ses deux bits bas ; contrôler la plage P1 area 3 à partir du décodeur mémoire existant ; contrôler `offset <= ramSize - 4` avec l’offset du miroir RAM ; lire un DWORD depuis la base stable de la RAM avec cet offset ; rejoindre le point commun qui affecte la destination SHIL. Chaque échec rejoint le **début du chemin actuel**, avec l’adresse invitée d’origine intacte. Utiliser une base stable pendant la vie du bloc, ou invalider le bloc au changement de mapping. Les autres régions, MMU, caches stricts et observateurs continuent d’utiliser leurs handlers. Étendre à 8/16/64 bits uniquement après comparaison de l’extension de signe et de l’ordre des moitiés de FMOV. Pour l’écriture, réserver un lot ultérieur avec invalidation assurée sur tous les alias ; ne copier aucun test de lecture sur le chemin d’écriture. Valider RAM première/dernière adresse, SQ/MMIO/VRAM, P0–P4, MMU basculée, point de surveillance et faute dans le slot. Distinguer « call vers stub évité » de « transition CLR évitée » dans le désassemblage. [Mémoire Flycast][memory] · [génération native][x64].
- [ ] **11.5 — P1 · piste ciblée sur deux blocs chauds · après 11.3. Réutiliser les flags et chaîner la branche prise dans le même candidat.** Candidat conservateur de 16.4 implémenté. Six tests Debug des branchements, slots et boucles passent. Les vecteurs ciblés des six prédicats et les comparatifs de scènes restent ouverts. `Sh4.X64Recompiler.Integer.cs` et `Sh4.XbyakBaseCompiler.cs` à l’émission des comparaisons qui définissent `SR.T` ; `Sh4.X64Recompiler.cs`, fins `BET_Cond_0/1` dans `Compile` et `EmitStaticBlockChain`. Conserver la matérialisation de `SR.T`. À la dernière comparaison enregistrer (version SSA de T, condition x64, position). Invalider ce témoin sur chaque instruction écrivant EFLAGS, appel, repli, génération d’une garde et sur toute opération dont les effets hôtes ne sont pas explicitement connus. `MOV`, `SETcc` et les stores n’altèrent pas les flags. À la sortie, exploiter `Jcc` seulement si le témoin est encore valide, `!block.HasConditionalJump` et la même version de T commande la branche. Dans les autres cas, conserver le test de la valeur architecturalement capturée. Émettre deux sorties exclusives qui écrivent **une seule fois** le vrai PC invité. Pour la branche prise sans MMU reprendre les contrôles du chaînage statique : budget restant positif, cible enregistrée, génération vivante, repli FPCB en cas de lien absent ; conserver le dispatch pour la non prise. Dans `Sh4BlockManager.DiscardReferences` et `Sh4X64RuntimeBlockInfo.Relink` garder le patch de retour sur **le site** enregistré et retirer la référence inverse avant récupération du code. Conditions d’arrêt, interruption et budget identiques avec/sans lien. Un épisode MMU, un changement de FPSCR pertinent, le pas à pas et les conditions du slot respectent le chemin ordinaire. Ne pas augmenter la longueur des blocs en traversant ces frontières. Valider la cible invalidée pendant une chaîne, une boucle sur elle-même, T modifié dans le slot, exception et budget expiré. Les anciens candidats individuels (+4,2 % et +1,8 %) et le chaînage des deux sorties (+9,9 % sur Space Channel 5, −6,1 % sur Taxi 2) motivent une comparaison du **candidat combiné** sur les deux scènes. [Bloc natif][x64] · [liens inverses de nullDC, backend x86][nullbm].
- [ ] **11.6 — P1 de sûreté · après 4.5 et avant tout élargissement de bloc. Vérifier la totalité du code automodifiable.** **Application partielle.** La comparaison scalaire choisit une largeur accessible à chaque fragment et évite la recherche après le dernier fragment. Cinq tests Debug existants sur les invalidations par miroir passent. Le test de frontière exacte et le repli de construction hors RAM restent ouverts. `SH4/Sh4.X64Recompiler.BlockChecks.cs`, `CheckBlock`. La voie scalaire teste `pointer != null` seulement avant la boucle et recalcule le pointeur après chaque fragment, même quand `size == 0`. Si le premier pointeur est nul, aucune vérification scalaire n’est émise ; si un pointeur suivant est nul, l’émetteur peut le déréférencer. L’accessibilité de ces cas dépend du décodeur amont. Pour `forceChecks` segmenter avant émission par limite de mapping physique. Pour chaque portion vérifiable, choisir une largeur entière légale (2, 4, 8 puis 16/32/64 selon capacités) entièrement comprise dans la portion. Si aucun pointeur direct de 2 octets n’est disponible, **dès la phase de construction** terminer le bloc à la dernière instruction complète qui peut être vérifiée ; pour le tout premier opcode, utiliser l’interpréteur sur cette instruction avec la voie normale de fetch et d’exception. Un couple branche/slot indivisible emprunte l’interpréteur pour les deux. Exclure les blocs non vérifiables des liens directs. Émettre le snapshot vectoriel seulement pour une plage réellement contiguë ; ne pas relire le pointeur après le dernier fragment. La sélection ISA à la compilation est déjà présente. Comparer tous les octets et invalider si un seul change, y compris de part et d’autre d’une limite, dans la dernière demi-instruction et après un DMA. Recours à un hachage seul exclu pour cette vérification. [Code et invalidation Flycast][bm] · [backend x64][x64].
- [ ] **11.7 — P1 ABI et repli · après 11.4. Spécialiser les appels d’après les effets réellement observés.** `SH4/Sh4.X64Recompiler.Registers.cs`, `SaveXmmRegisters/RestoreXmmRegisters/GenerateCall` ; `Sh4.X64Recompiler.cs`, `CanonicalCall` et `shop_ifb` ; `Sh4.X64RegisterAllocator.cs`. Les pools actuels utilisent XMM6–15 sous Windows et XMM8–11 sous System V. Conserver sur Windows la sauvegarde entière des registres non volatils au passage entre l’hôte et `GenerateMainLoop`, le shadow space et l’alignement de pile. `CanonicalCall` utilise déjà la position globale Windows et deux compteurs System V. Décrire chaque cible générée dans une table fermée d’effets pour les registres de travail, la mémoire invitée, le PC et les erreurs. Toute cible inconnue reçoit les effets complets. Pour une cible native dont le désassemblage prouve les registres altérés, sauver exactement l’intersection « vivant après l’appel ∩ altéré » ; materialiser les pointeurs FR/XF avant FIPR/FTRV et recharger chaque destination aliasée. Les traces synchrones et callbacks .NET conservent l’ABI complète. Étendre les volatils **par intervalle de vie** uniquement pour les séquences natives dont toutes les opérations déclarent les registres scratch ; ne pas reproduire le candidat global R10/R11/XMM4/5 déjà mesuré à −0,3 %. Valider appels mixtes, FPU simple/double, recouvrement source/destination, contextes rechargés sur deux threads, exception C# traduite à la frontière native et unwind. Étiqueter les sites `shop_ifb`, canonique, stub mémoire et callback dans le relevé existant ; commencer l’inlining par les cibles les plus coûteuses attestées, sans supprimer le fallback architectural. [Générateur canonique][shil] · [ABI et backend Flycast][x64].

## 12. Dynarec ARM7DI — cache natif, invalidation et instructions de l’ARM audio

- [ ] **12.1 — P0 · défaut de bornage confirmé dans le port · après 3.3. Empêcher la publication anticipée et le dépassement du cache ARM7.** Capacité, réserve unwind et publication après copie implémentées. Trois tests Debug de reprise PCM passent. Un essai Debug a forcé un octet libre dans la zone des blocs : le cache a recompilé depuis sa première entrée, exécuté le bloc et conservé sans modification le dispatcher et les 128 octets de métadonnées unwind. La remontée des erreurs natives est vérifiée avec le cas décrit en 12.2. `ARM7/Arm7Di.Recompiler.cs`, `Compile` écrit l’entrée dans `EntryPoints` **avant** `CompileX64Backend`. `ARM7/Arm7Di.X64Recompiler.cs`, `X64ArmCompiler.Ready` construit une destination de longueur `code.Length` sans la comparer au reste de la région native de 4 Mio. `ARM7/Arm7Di.Recompiler.Contracts.cs`, `SpaceLeft` convertit la différence en `uint` sans contrôle. Le constructeur Xbyak de Flycast reçoit la taille restante. La fin de région contient également les données d’unwind déposées par `X64Unwinder.End`. Une scène qui n’a pas rempli le cache ne teste pas ce défaut. [Compilation ARM7 Flycast][armrec] · [capacité Xbyak][armx].

  1. Dans `Arm7Di.Recompiler.Contracts.cs` ajouter `private const uint UnwindReserve = 128;` et `private static byte* _firstBlock;`. Remplacer `SpaceLeft` et `Advance` par les méthodes ci-dessous. La capacité physique totale reste utilisée pour la création de l’unwind. La capacité des **blocs** exclut la fin réservée. Au retour réussi de `GenerateMainLoop` assigner `_firstBlock = IcPtr;`. À `Term` remettre aussi `_firstBlock = null;`.
  2. Dans `X64ArmCompiler` remplacer la copie inconditionnelle de `Ready`, **pour les blocs**, par `TryWriteBlock` ci-dessous. Utiliser un second chemin vérifié pour la construction initiale du dispatcher ; sur échec de création, remonter l’erreur depuis `Init` avant toute exécution native. Dans `Compile` interne retourner `bool`, remplacer les trois dernières instructions après émission du saut par `_regAlloc = null; return TryWriteBlock();`. `CompileX64Backend` retourne ce booléen et rétablit toujours la permission d’exécution dans `finally`.
  3. Dans `Arm7DiRecompiler.Compile` garder le décodage, les cycles et `BlockSsaPass`. Mémoriser l’index calculé à partir du PC initial, retirer l’affectation anticipée de `EntryPoints`. Conserver `result=IcPtr` avant chaque tentative. Si la tentative manque de place, remettre tous les `EntryPoints` à `ArmCompileCode`, affecter `IcPtr=_firstBlock` et réémettre **depuis cette nouvelle base** avec un nouveau `X64ArmCompiler`. Le dispatcher/unwind qui a appelé `CompileCallback` reste vivant à la même adresse. Après écriture, fermeture de la fenêtre d’écriture et synchronisation des caches, publier `EntryPoints[index]=(nuint)WriteToExec(result)`. Un bloc impossible à loger dans la région vide constitue une erreur interne explicite. L’issue passe par le retour au code géré du point 12.2, jamais par un saut vers des octets incomplets.
  4. Dans `src/RetroMediaLab.Chips/Common/Compilation/X64/X64Emitter.cs` ajouter le corps complet `CopyTo` ci-dessous. Il est également utilisable pour les deux compilateurs DSP au lot 13. Un appel de compilation reste propriétaire de son émetteur jusqu’à la copie.

```csharp
// Arm7Di.Recompiler.Contracts.cs — membres de Arm7DiRecompiler
internal static uint SpaceLeft()
{
    long used = IcPtr - ICache;
    if (used < 0 || used > ICacheSize)
        throw new InvalidOperationException(nameof(IcPtr));
    return ICacheSize - (uint)used;
}

private static uint BlockSpaceLeft()
{
    uint remaining = SpaceLeft();
    return remaining > UnwindReserve ? remaining - UnwindReserve : 0;
}

internal static void Advance(uint size)
{
    if (size > BlockSpaceLeft())
        throw new ArgumentOutOfRangeException(nameof(size));
    IcPtr += size;
}

// X64Emitter.cs — membre de X64Emitter
internal void CopyTo(Span<byte> destination) =>
    System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_code).CopyTo(destination);

// Arm7Di.X64Recompiler.cs — membre de X64ArmCompiler, blocs ordinaires
private bool TryWriteBlock()
{
    int length = _emitter.Position;
    if ((uint)length > BlockSpaceLeft())
        return false;

    _emitter.CopyTo(new Span<byte>((void*)_code, length));
    Advance((uint)length);
    return true;
}
```

  **Validation.** Cache juste plein, un octet de moins que le prochain bloc, puis nombreuses générations ; comparer les octets sentinelles de la zone d’unwind, tous les points d’entrée de la nouvelle génération, les registres et le PCM de l’ARM7. Vérifier également arrêt/reprise après défaillance de compilation simulée et ramasse-miettes entre compilation et exécution. Bénéfice attendu : sûreté du cache et suppression du tableau de publication temporaire. Aucune conclusion de FPS à partir du seul bornage.

- [ ] **12.2 — P0 · erreur de choix de vue lorsque RW et RX diffèrent · après 12.1. Publier exclusivement les adresses exécutables.** Implémenté, y compris le retour du trampoline vers son épilogue sur erreur et la relance gérée. Les décalages du prologue sont relatifs à la base inscrite dans la table unwind. Trois tests Debug de reprise PCM passent. Un curseur de cache nul injecté avant compilation confirme la remontée de InvalidOperationException côté géré, sans publication du bloc. Le rétablissement du curseur permet de publier et exécuter le bloc. Sous Windows x64, deux sessions successives compilées avec SH4_NO_RWX_PAGES ont confirmé un déplacement RX non nul et exécuté un bloc écrivant 42 en RAM AICA. Le déroulage de pile dans un bloc reste à vérifier. `Arm7Di.X64Recompiler.cs` utilise `_code` à la fois pour copier les octets, pour calculer les appels relatifs et pour `ArmMainLoop/ArmCompileCode/_armDispatch`. `Sh4.VirtualMemory.Windows.cs/Posix.cs` renvoient explicitement `executableOffset = executable - writable`. Garder `_code` comme base écrivable ; ajouter `private nuint ExecutableBase => (nuint)WriteToExec((void*)_code);`. Dans `Call` et le `JumpRelativeAddress` vers `_armDispatch` utiliser `ExecutableBase` en origine. Dans `GenerateMainLoop` publier `ArmCompileCode=ExecutableBase`, `ArmMainLoop=(delegate* unmanaged<nint,void>)(ExecutableBase+(uint)mainLoopOffset)` et `_armDispatch=ExecutableBase+(uint)dispatchOffset`. Pour l’unwind, `Start` garde la base écrivable et `End` reçoit `RxOffset` en deuxième argument. Dans `SH4/Sh4.UnwindInfo.Windows.cs`, `EndWindows`, enregistrer `RtlAddFunctionTable(table, 1, unchecked(_startAddress + (nuint)writableToExecutableOffset))` ; conserver le même pointeur de table pour `RtlDeleteFunctionTable`. Posix matérialise déjà cette différence dans le FDE. Garder la base retournée par la réservation et la paire de vues pour leur libération selon le contrat de plateforme. Mettre `X64Unwinder.Clear()` **avant** la libération des vues quand la machine est arrêtée, y compris à `Term`. En cas d’exception du compilateur appelée depuis `[UnmanagedCallersOnly] CompileCallback`, stocker l’exception de cette instance à la frontière, faire emprunter au trampoline l’épilogue d’arrêt ; au retour de `ArmMainLoop` la relancer côté géré avant de continuer la tranche. Utiliser un témoin d’erreur distinct de `CYCL_CNT` pour garder le reliquat de cycles au diagnostic. Tester adresse de copie ≠ adresse d’exécution, deux créations/destructions successives, déroulage de pile dans un bloc et défaillance de compilation. Pour le mapping unique, le déplacement zéro conserve les adresses d’origine. [ARM7 x64][armx].
- [ ] **12.3 — P1 fidélité · après 12.1. Invalidation des programmes ARM modifiés en RAM AICA.** Garde x64 implémentée sur les mots physiques du bloc avant débit des cycles. Une différence retire son entrée et rejoint le trampoline de compilation. Cinq tests Debug de reprise PCM et DMA AICA passent. Deux essais Debug valident un bloc entre 0xffc et 0x1008 : une écriture SH-4 par le miroir à +2 Mio change le résultat ARM de 0x11 à 0x22 sans réinitialiser le cœur. Les autres voies de modification et le coût de la garde restent à vérifier. `Arm7DiRecompiler.Compile` lit à `pc & AicaInterface.RamMask` et publie à l’index fondé sur `AramSizeMax`. Le cache est remis à zéro au reset/chargement. Une écriture dans un échantillon ne doit pas invalider tout le programme sonore. Enregistrer pour chaque bloc compilé l’intervalle exact occupé par ses opcodes sur **les pages physiques de la RAM audio**, après application du masque de la machine ; conserver toutes les entrées virtuelles qui renvoient à cette plage. Pour la première version, vérifier les octets originaux à l’entrée du bloc si la page contient du code modifiable. Au premier désaccord, remplacer l’entrée par `ArmCompileCode` et rejoindre le dispatcher **avant** de débiter les cycles du bloc. Cette solution couvre aussi les écritures effectuées par un pointeur natif ou le DSP. Une future substitution par notifications d’écriture n’est valide que lorsque les producteurs ARM, SH-4, G2 DMA, DSP et restauration utilisent tous ce protocole. Respecter l’effet matériel d’une instruction déjà préchargée ; ne pas reculer arbitrairement le PC. Cibler un microprogramme qui change l’opcode d’un bloc futur via chacun des producteurs, activer le miroir physique et un bloc à cheval sur deux pages. Avec RAM inchangée comparer les tracés de registres/PCM au même moteur Flycast. [Cache et décodeur ARM7][armrec].
- [ ] **12.4 — P1 · coût mesurable · après 12.3. Éviter les callbacks ARM7 pour les lectures de RAM déjà classifiées.** LDRB et LDR directs implémentés, avec rotation du mot non aligné et conservation du callback pour les registres. Cinq tests Debug de reprise PCM et DMA AICA passent. Deux essais Debug valident LDR aux offsets 0 à 3, LDRB par miroir et LDRNE sans writeback lorsque la condition est fausse. Le facteur indexé de LDRB a été corrigé suite au premier essai. Les cas FIQ/MMIO et le gain restent à vérifier. `Arm7Di.X64Recompiler.cs`, `EmitMemoryOperation` ; `Arm7Di.Recompiler.cs`, `GetMemOp/DoMemOp` ; `AicaArmMemory.ReadMemory/WriteMemory` et leurs partiels. Commencer par `LDRB` : effectuer une fois le calcul d’adresse, le pré/post-index et le writeback selon `DecodeArmOp` ; pour l’espace RAM reconnu par le décodeur ARM existant aller chercher l’octet à `AicaInterface.Ram + (adresse & RamMask)` avec extension zéro. Les adresses de registres gardent `GetMemOp(true,true)` et ses effets IRQ. La destination et les registres de base ne sont écrits qu’aux endroits où le chemin actuel le fait. Pour `LDR` 32 bits reprendre **l’alignement et la rotation ARM** de la méthode actuelle, y compris offsets 1, 2, 3. Ajouter les stores seulement après 12.3. Une condition ARM fausse ne doit déclencher ni MMIO, ni writeback, ni accès RAM. Les drapeaux et changements de mode terminent les groupes conditionnels comme dans Flycast. Comparer les quatre combinaisons CPU sur le même état, tester FIQ, transferts STM/LDM, IRQ déclenchée par MMIO et précision du début d’un son. [Instructions ARM interprétées][armop] · [émetteur natif][armx].
- [ ] **12.5 — P2 · coût hôte de diagnostic · après 12.1. Restaurer une trace activable sans formater chaque opération.** Implémenté. Cinq tests Debug de reprise PCM et DMA AICA passent. Le texte en mode trace et le coût de compilation froide restent à mesurer. Dans `Arm7Di.Recompiler.cs` et `Arm7Di.X64Recompiler.cs` remplacer les quatre `Debug.WriteLine` de « Block », « Block End », « Block split », « compile done » et le `Debug.WriteLine($"-> {operation}")` par des appels au membre ci-dessous dans `Arm7DiRecompiler`, avec le même argument. Le compilateur supprime aussi l’interpolation quand le symbole est absent. Conserver assertions, débogueur, mémoire de profils et diagnostics d’erreur. Le littéral `0x41474553` et le plafond de 32 instructions dans `Compile` existent aussi chez Flycast : ne pas les étendre ou retirer sur une simple différence de FPS. Vérifier longueur des blocs, dette `CYCL_CNT`, nombre de FIQ et PCM avant/après, puis le texte de la trace avec le symbole. Ce changement vise le coût du compilateur Debug lors des défauts de cache. [ARM7 Flycast][armrec].

```csharp
[System.Diagnostics.Conditional("ARM7_DYNAREC_TRACE")]
private static void TraceCompilation(string message) => System.Diagnostics.Debug.WriteLine(message);
```

- [ ] **12.6 — P0 · défauts arithmétiques identifiables, également présents dans le backend Flycast étudié · après 12.2. Corriger SUB/SBC/RSB/RSC et le chevauchement des registres.** Implémenté dans le backend x64. Trois tests Debug de reprise PCM passent. Deux essais Debug vérifient RSBS r1,r1,r1 et le résultat NZCV=0110 dans les deux moteurs. Les autres alias et les variantes SUB/SBC/RSC restent ouverts. Dans `ARM7/Arm7Di.X64Recompiler.cs`, `X64ArmCompiler.EmitDataProcessing`, le cas `SUB/SBC` avec `arg1 == rd` calcule dans `arg0` puis copie vers `rd`. Un `arg0` alloué qui reste vivant est ainsi écrasé. `RSB` utilise `SETB` après SUB pour le cas aliasé, et un couple NEG/ADD dans l’autre cas. ARM définit C comme **absence d’emprunt** pour les quatre opérations. Par exemple `RSBS r1,r0,r1` avec deux valeurs identiques doit mettre Z=C=1. Remplacer les quatre branches entières du switch par le premier bloc et ajouter le membre du second bloc. RAX, R10, R11 sont hors du pool `X64AllocationRegisters` ; `GetOperand` prépare les sources dans des registres alloués ou R8/R9. Les MOV après l’arithmétique préservent les flags pour `SaveFlags`. `RSC` inverse les opérandes, puis applique la même convention d’emprunt. Test ciblé d’abord en interpréteur et sur le manuel ARM, puis sur le x64 : C d’entrée 0/1, tous alias Rd/Rn/Rm, source vivante réutilisée par l’instruction suivante, immédiats, condition fausse, 0, 1, `0x7fffffff`, `0x80000000`, `0xffffffff`. Comparer N/Z/C/V et les registres non destinations. Le coût ici est secondaire à la correction. [Backend ARM7 x64][armx] · [interpréteur de référence][armop].

```csharp
case ArmOp.OpType.SUB:
case ArmOp.OpType.SBC:
case ArmOp.OpType.RSB:
case ArmOp.OpType.RSC:
    EmitSubtract(operation, rd, arg0, arg1);
    break;
```

```csharp
private void EmitSubtract(ArmOp operation, X64Register rd,
    X64Register? arg0, X64Register? arg1)
{
    bool reverse = operation.Type is ArmOp.OpType.RSB or ArmOp.OpType.RSC;
    bool borrow = operation.Type is ArmOp.OpType.SBC or ArmOp.OpType.RSC;
    X64Register? left = reverse ? arg1 : arg0;
    X64Register? right = reverse ? arg0 : arg1;

    if (left is { } leftRegister)
        Move(Rax, leftRegister);
    else
        Move(Rax, operation.Arg[reverse ? 1 : 0].GetImmediate());

    if (borrow)
    {
        LoadArmRegister(R11, Arm7Register.RN_PSR_FLAGS);
        Binary(X64Arithmetic.And, R11, CarryFlag);
        _emitter.Unary(X64Unary.Negate, R11, Dword);
        _emitter.Append([0xf5]); // CMC : CF hôte = 1 - C invité
    }

    var instruction = borrow ? X64Arithmetic.SubtractBorrow : X64Arithmetic.Subtract;
    if (right is { } rightRegister)
        Binary(instruction, Rax, rightRegister);
    else
        Binary(instruction, Rax, operation.Arg[reverse ? 0 : 1].GetImmediate());

    Move(rd, Rax);
    if (_setFlags)
    {
        _emitter.SetCondition(X64Condition.NoCarry, R10);
        _setCarryBit = true;
    }
}
```

- [ ] **12.7 — P0 · perte d’information au décodage · après 12.6. Préserver la retenue du shifter immédiat ARM.** Implémenté dans le décodeur et le backend x64. Trois tests Debug de reprise PCM passent. Deux essais Debug valident MOVS #0 avec C initial à 1 : rotation nulle conserve C, rotation non nulle efface C. Les autres opérations logiques et les conditions fausses restent à valider. `Arm7Di.Recompiler.cs/DecodeArmOp` calcule la valeur immédiate tournée et perd le fait que la rotation encodée était non nulle. `EmitDataProcessing` en déduit un changement de C via `GetImmediate() > 255`. Deux encodages de `MOVS r0,#0`, avec C initial à 1, doivent respectivement garder 1 (rotation nulle) et l’effacer (rotation non nulle). Dans `Arm7Di.Recompiler.Contracts.cs` ajouter au struct `ArmOp` le membre `internal byte ImmediateCarry;` : 0 = conserver, 1 = écrire 0, 2 = écrire 1. Dans `DecodeArmOp` au seul décodage de l’opérande immédiat des opérations de traitement de données, remplacer les deux lignes calculant `op.Arg[argumentIndex]` par le premier bloc ci-dessous. Dans `EmitDataProcessing` remplacer **tout** le premier `if (_logicalOperationSetsFlags)` qui teste la valeur >255 par le second bloc. La voie de décalage d’un registre continue de calculer sa propre retenue ; `BlockSsaPass` doit préserver ce champ d’instruction quand un opérande devient une constante. Tester MOVS, MVNS, TST, TEQ, ANDS, EORS avec deux encodages de la même valeur et C initial opposé. Vérifier V inchangé pour ces opérations logiques, et l’absence d’effet en condition ARM fausse. [Décodeur][armrec] · [interpréteur][armop].

```csharp
int rotate = (int)bits.Rotate * 2;
uint value = System.Numerics.BitOperations.RotateRight(bits.Immediate8, rotate);
op.Arg[argumentIndex] = new Operand(value);
if (rotate != 0 && op.IsLogicalOp() && (op.Flags & OP_SETS_FLAGS) != 0)
    op.ImmediateCarry = (byte)(1u + (value >> 31));
```

```csharp
if (_logicalOperationSetsFlags && operation.ImmediateCarry != 0)
{
    _setCarryBit = true;
    Move(R10, (uint)(operation.ImmediateCarry - 1));
}
```

## 13. AICA et DSP — programme, compilateur DSP, flux audio et moteurs homologues

- [ ] **13.1 — P0 · application exacte de 6.3.** Dans `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaMachine.cs` remplacer `ConfigureDsp` en entier. Dans `AicaDsp.Step`, lors d’un échec de recompilation, réarmer `State.Dirty` avant de propager pour permettre une nouvelle tentative au prochain démarrage. Maintenir le choix effectif affiché dans SegaEmu même quand le mode est désactivé ; la configuration reste indépendante du SH-4 et de l’ARM7. L’appel est fait à l’arrêt ou sur le propriétaire AICA à la frontière de configuration. Ne lire ou écrire aucun état DSP sur le thread WPF. Scénario de validation au lot 6.3. [DSP interprété][dspi] · [DSP natif][dspx].

```csharp
public static void ConfigureDsp(bool enabled, bool useDynarec)
{
    AicaConfiguration.DspEnabled = enabled;
#if !AICA_DSP_DYNAREC_NONE
    if (useDynarec && !AicaDsp.UseDynarec)
        AicaDsp.State.Dirty = true;
    AicaDsp.UseDynarec = useDynarec;
#endif
}
```

- [ ] **13.2 — P1 · coût de décodage confirmé · après 13.1. Prédécoder les 128 instructions MPRO une fois par changement du programme.** Implémenté, avec invalidation lors de toute restauration des registres AICA. Trois cas Debug de reprise PCM passent. La comparaison par échantillon sur des microprogrammes actifs et le coût de décodage restent à mesurer. `AicaDsp.Interpreter.cs/RunInterpreterStep` relit et masque les quatre mots à chaque micro-étape de chaque échantillon. `AicaDsp.DecodeInstruction` produit déjà le même struct `Instruction` pour les émetteurs. Ajouter dans `AicaDsp.cs` les membres du premier bloc. Dans `Step` remplacer depuis `State.Dirty = false` jusqu’à la fin du `#endif` de la branche `if (State.Dirty)` par le deuxième bloc. Dans `RunInterpreterStep` remplacer la déclaration `uint* instruction = …` par `ref readonly Instruction op = ref _decodedProgram[step];` et le test des quatre zéros par `if (_emptyInstruction[step])`. Le troisième bloc donne toutes les expressions à substituer aux déclarations d’extraction. Conserver la **valeur exacte** du raccourci micro-instruction vide : elle met à jour l’accumulateur et n’est pas un NOP. Les coefficients, MADRS, EXTS, RBL/RBP, l’état de filtre et la mémoire délai restent lus au moment indiqué par le programme. Effectuer `State.Dirty=true` à toute restauration qui peut remplacer MPRO, y compris rollback si sa mémoire est restaurée par un autre composant. Ces tables hôtes ne figurent pas dans un savestate. [Interpréteur et temporaires du DSP Flycast][dspi].

```csharp
private static readonly Instruction[] _decodedProgram = new Instruction[128];
private static readonly bool[] _emptyInstruction = new bool[128];

private static bool DecodeProgram()
{
    bool stopped = true;
    uint* program = AicaMemory.DspData->MPRO;
    for (int step = 0; step < _decodedProgram.Length; step++)
    {
        uint* words = program + step * 4;
        bool empty = (words[0] | words[1] | words[2] | words[3]) == 0;
        _emptyInstruction[step] = empty;
        if (!empty)
        {
            DecodeInstruction(words, out _decodedProgram[step]);
            stopped = false;
        }
    }
    return stopped;
}
```

```csharp
State.Stopped = DecodeProgram();
#if !AICA_DSP_DYNAREC_NONE
if (UseDynarec && !State.Stopped)
    Recompile();
#endif
State.Dirty = false; // Reste vrai si la compilation échoue.
```

| Variable de `RunInterpreterStep` | Champ exact de `op` | Variable | Champ exact |
| --- | --- | --- | --- |
| temporaryReadAddress | TRA | writeTemporary | TWT |
| temporaryWriteAddress | TWA | selectX | XSEL |
| selectY | YSEL | inputReadAddress | IRA |
| writeInput | IWT | inputWriteAddress | IWA |
| writeEffect | EWT | effectWriteAddress | EWA |
| loadAddress | ADRL | loadFraction | FRCL |
| shift | SHIFT | loadY | YRL |
| negateB | NEGB | zero | ZERO |
| selectB | BSEL | writeMemory | MWT |
| readMemory | MRD | table | TABLE |
| memoryAddressSelection | MASA | addAddressRegister | ADREB |
| nextAddress | NXADR | coefficient | garder `(uint)step` |

  Comparer après **chaque échantillon** MEMS, MIXS, TEMP, EFREG, RAM et MDEC_CT sur les mêmes programmes, parités des étapes, lectures suivies deux étapes après, write+read simultanés et changement MPRO au milieu d’un tampon audio. La boucle des 128 étapes conserve son ordre et ses arrondis entiers. Le bénéfice concerne surtout le DSP interprété ; mesurer aussi le coût de prédécodage au chargement sur la voie native.

- [ ] **13.3 — P1 · conversion entière commune à l’interprétation et aux callbacks du DSP.** Implémenté. Le test Debug confirme les 16 777 216 mots PACK, avec extension de signe et bits hauts supplémentaires, ainsi que les 65 536 encodages UNPACK. Dans `AicaDsp.cs` remplacer `Pack` en entier par le bloc suivant. La boucle de recherche de l’exposant itère jusqu’à douze fois dans la version actuelle. Pour un mot de 24 bits, les huit zéros de tête du `uint` ne font pas partie de cette recherche. Un mot normalisé à zéro donne l’exposant 12 ; le décalage de la mantisse est alors 11 comme dans Flycast. Aucune conversion flottante. Le validateur compare les 2²⁴ entrées sur les 24 bits significatifs avec la méthode actuelle, ainsi que les 65 536 encodages d’`Unpack` avant tout changement des émetteurs. Vérifier également l’entrée signée et les bits hauts de l’accumulateur avec le calcul précédent. Attendu : disparition de la boucle dépendante de la donnée. [Conversion du DSP Flycast][dspi].

```csharp
internal static ushort Pack(int value)
{
    uint word = unchecked((uint)value);
    uint transition = (word ^ (word << 1)) & 0x00ff_ffffu;
    int exponent = Math.Min(12, System.Numerics.BitOperations.LeadingZeroCount(transition) - 8);
    int leftShift = Math.Min(exponent, 11);
    uint mantissa = ((word << leftShift) >> 11) & 0x7ffu;
    uint sign = (word >> 23) & 1u;
    return (ushort)((sign << 15) | ((uint)exponent << 11) | mantissa);
}
```

- [ ] **13.4 — P0 · double mapping DSP x64 et permission après erreur · après 12.2 et 13.1.** Implémenté. Trois cas Debug de reprise PCM passent. Le programme DSP actif est validé sous Windows avec vues distinctes en 15.2. Un programme de 128 étapes actives avec 64 lectures et 64 écritures simultanées tient dans le cache x64. Les 64 mots correspondent au premier échantillon. Au deuxième, le mot 1 donne 0x6000 en interpréteur et 0xe7ff en natif. HEAD montre déjà un tampon MEMVAL effacé par échantillon côté interpréteur et conservé dans le contexte natif. Flycast confirme cette divergence entre son interpréteur et son backend x64. Voir 19.3 pour la validation temporelle. Un essai Debug a injecté une capacité de 1 octet : Ready a rejeté le code avant copie et laissé les 16 octets sentinelles intacts. Le contrôle des permissions et de la reprise après un échec depuis RecompileX64 reste ouvert. `AicaDsp.X64.cs` appelle `_x64CodeBuffer` pour exécuter alors que `PrepareJitBlock` peut renvoyer une vue écrivable distincte. La méthode `GenerateCall` tient déjà compte de `_x64ExecutableOffset`. Remplacer `RunStepX64` et `RecompileX64` en entier comme ci-dessous. Dans `TerminateX64` vérifier la paire `(writable, executable)` attendue par la plateforme ; libérer ses vues d’après les deux adresses effectivement obtenues, remettre `_x64CodeBuffer` et `_x64ExecutableOffset` à zéro. Pour `AicaDsp.X86.cs` garder la voie réellement allouée par son `PrepareJitBlock` à un seul pointeur. Dans les deux `Ready`, conserver le test `(nuint)_emitter.Position > size` et remplacer le couple `ToArray/CopyTo` par `_emitter.CopyTo(new Span<byte>((void*)codeBuffer, _emitter.Position))`. Le test doit précéder la copie. Ne pas déclencher du code compilé si la capacité est insuffisante. Valider programme de 128 étapes, compilation fautive puis redémarrage, protection effective des deux vues et vie des ressources sur deux sessions. Le code publié a les mêmes cycles et effectue les mêmes opérations audio. [Émetteur DSP x64][dspx].

```csharp
internal static void RunStepX64()
{
    nuint entry = unchecked(_x64CodeBuffer + (nuint)_x64ExecutableOffset);
    ((delegate* unmanaged<void>)entry)();
}

internal static void RecompileX64()
{
    Sh4VirtualMemory.SetJitExecutable(_x64CodeBuffer, X64CodeBufferSize, false);
    try
    {
        var assembler = new X64DspAssembler(_x64CodeBuffer, X64CodeBufferSize);
        assembler.Compile((DspState*)StateAddress);
        nuint rx = unchecked(_x64CodeBuffer + (nuint)_x64ExecutableOffset);
        Sh4VirtualMemory.FlushCache(rx, rx + X64CodeBufferSize,
            _x64CodeBuffer, _x64CodeBuffer + X64CodeBufferSize);
    }
    catch (X64EmitterException exception)
    {
        Trace.TraceError($"Xbyak error: {exception.Message}");
        throw new InvalidOperationException($"DSP recompilation error: {exception.Message}", exception);
    }
    finally
    {
        Sh4VirtualMemory.SetJitExecutable(_x64CodeBuffer, X64CodeBufferSize, true);
    }
}
```

- [ ] **13.5 — P1 · transitions audio identifiées · après 13.3 et 13.4. Compiler PACK/UNPACK dans les étapes mémoire du DSP.** Routines locales x64 implémentées avec sélection LZCNT/BSR à la génération. Trois tests Debug de reprise PCM passent. Sous Windows x64, les routines natives émises ont donné les mêmes résultats que C# pour les 16 777 216 entrées PACK avec et sans extension de signe, et pour les 65 536 encodages UNPACK. Un microprogramme actif a donné le mot attendu 0x0800 via MRD, IWT puis MRD/MWT simultanés, en interpréteur et en natif. Le test passe également avec les intrinsics désactivées et Lzcnt.IsSupported vérifié faux. Space Channel 5 PAL, démarrage HLE en Debug et D3D11 synchrone : les deux moteurs DSP ont chargé un MPRO non nul et fourni un PCM non silencieux identique sur les 360 premiers appels. La séquence jouable reste à vérifier. `AicaDsp.X64.cs/X64DspAssembler.Compile` appelle `GenerateCall(UnpackEntry)` à MRD et `GenerateCall(PackEntry)` à MWT. Le plan de lowering exact pour PACK est l’expression entière du lot 13.3 ; à la génération, utiliser `LZCNT` si le CPU hôte le supporte, sinon `BSR` avec chemin zéro explicite, `leading = 31 - bsr(transition)` quand la valeur est non nulle. Pour UNPACK, extraire `s=raw>>15`, `e=(raw>>11)&15` et `m=(raw&2047)<<11` ; mettre `m |= s<<22`, si `e<=11` faire `m ^= 1<<22` sinon `e=11`, faire `m |= s<<23` puis `result = ((int)(m<<8)>>8)>>e`. Émettre un seul exemplaire de chaque routine entière **interne au cache DSP** par génération si la duplication par étape dépasse la capacité de 32 Kio ; appeler ce label sans passer par le CLR. Donner aux deux stubs la convention privée suivante : entrée et sortie EAX, seules ECX/EDX et EFLAGS sont temporaires. Ainsi les valeurs invitées actuellement mappées sur R8–R15, RBX et RBP survivent. Pour la lecture et l’écriture simultanées, conserver l’ordre lecture puis écriture et la destination `(step+2)&3`. Même test exhaustif et même empreinte PCM que 13.3, aucun appel .NET à ces deux adresses sur le désassemblage du programme. Garder la version C# pour l’interpréteur et le x86 tant que son propre émetteur n’a pas passé ces vecteurs. [DSP Flycast][dspx].
- [ ] **13.6 — P1 de fidélité · limitation commune aux sources · après 13.2. Isoler NOFL et les écarts PCM.** Quatre cas Debug confirment que les deux moteurs x64 et interprété donnent les mêmes couples RAM/EFREG, NOFL à 0 puis 1 puis 0 : entrée 0x0000 → 0x0800 / 0x2000, entrée 0x8000 → 0x8800 / 0xc000. Aucun changement de sémantique sans vecteur matériel. `DecodeInstruction` conserve le bit `NOFL`, tandis que `RunInterpreterStep` et l’émetteur x64 utilisent systématiquement PACK/UNPACK pour la mémoire. L’interpréteur de Flycast commente aussi ce cas. Introduire dans les tests un microprogramme qui alterne NOFL avec des échantillons positifs/négatifs connus, lit deux étapes plus tard et enregistre EFREG et la mémoire brute. Conserver le comportement actuel jusqu’à disposer d’un vecteur matériel validant le format fixe. Si ce vecteur confirme le transfert linéaire signé 16 bits, implémenter dans les trois moteurs la lecture `(int)(short)rawWord << 8` et la sortie `unchecked((ushort)(shifted >> 8))` exclusivement quand NOFL est positionné. Pour les écarts homologues résiduels d’au plus deux unités PCM déjà relevés, relever sur **le premier échantillon différent** la contribution avant/après enveloppe, filtre, DSP, panoramique et écrêtage. Appliquer le changement au premier calcul entier divergent seulement ; conserver l’ordre des contributions, l’extension de signe et les seuils du modèle matériel. [DSP interprété][dspi] · [AICA de WashingtonDC][washaudio] · [AICA de redream public][redaudio].

## 14. Correctifs complets pour les chemins communs et les périphériques

Ce chapitre donne les remplacements applicables aux points 2, 6, 7 et 10. Les appliquer avec leurs lots respectifs dans l’ordre des dépendances. Les listings et patchs portent sur le worktree examiné.

- [ ] **14.1 — P1 · réalisation de 6.1 · mixeur des 64 canaux.** Dans `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs`, remplacer les deux surcharges `Step(out …)` et `Step(ref …)` par la méthode suivante. `StepAll` continue d’appeler cette dernière dans l’ordre matériel. Les délégués modifiés lors d’un changement d’enveloppe ou de format gardent leurs points d’appel. Contrôler le dernier sample d’une voix dont l’AEG désactive le canal et le chemin DSP désactivé sur une somme stéréo nulle. Conserver les assertions `CLIP_WARN`. L’effet attendu porte sur les appels et écritures temporaires du JIT Debug ; les empreintes des trois modes DSP et l’ordre des IRQ font partie de la validation de 6.1. [Référence Flycast][sound].

```csharp
internal void Step(ref int mixLeft, ref int mixRight)
{
    if (!Enabled)
        return;

    int sample = InterpolateSample() << 4;
    sample = LowPassFilter(sample);

    uint offsetAttenuation;
    if (Ccd->VOFF == 1)
    {
        offsetAttenuation = 0;
    }
    else
    {
        offsetAttenuation = unchecked((uint)(Lfo.Alfo + (Aeg.GetValue() >> 2)));
        offsetAttenuation = Math.Min(offsetAttenuation, 255u);
    }

    uint maxAttenuation = ((16 << 4) - 1) - offsetAttenuation;
    uint dl = Math.Min(VolMix.DlAtt, maxAttenuation);
    uint dr = Math.Min(VolMix.DrAtt, maxAttenuation);
    uint ds = Math.Min(VolMix.DspAtt, maxAttenuation);

    int left = (int)FPMul((long)sample, TlLut[offsetAttenuation + dl], 19);
    int right = (int)FPMul((long)sample, TlLut[offsetAttenuation + dr], 19);
    int dsp = (int)FPMul((long)sample, TlLut[offsetAttenuation + ds], 15);

#if CLIP_WARN
    Sh4HostRuntime.Verify((short)left == left);
    Sh4HostRuntime.Verify((short)right == right);
    Sh4HostRuntime.Verify((dsp << 12) >> 12 == dsp);
    Sh4HostRuntime.Verify((long)sample * left >= 0);
    Sh4HostRuntime.Verify((long)sample * right >= 0);
    Sh4HostRuntime.Verify((long)sample * dsp >= 0);
#endif

    _stepAeg(this);
    if (Enabled)
    {
        _stepFeg(this);
        _stepStream(this);
        Lfo.Step();
    }

    *VolMix.DspOut += dsp;
    if (left + right == 0 && !AicaConfiguration.DspEnabled)
        left = right = dsp >> 4;

    mixLeft += left;
    mixRight += right;
}
```

- [ ] **14.2 — P1 · réalisation de 10.1 · GD-ROM, DMA et interface MediaEngine.** Appliquer le patch aux trois fichiers ci-dessous. Le cache DMA reçoit directement les secteurs de 2 048 et 2 352 octets. Le tampon temporaire sert aux pointeurs invités et à l’extraction des 2 340 derniers octets. Le transfert physique et la notification du sous-canal sont terminés avant la publication du secteur. La lecture audio directe, les échecs de lecture et les secteurs chevauchant deux pistes conservent leurs effets. Dans `DreamcastMemoryTests`, fournir une piste de données suivie d’une piste audio avec un backend factice qui écrit des motifs distincts, échoue après écriture partielle et fournit alternativement 96 octets de sous-canal ou rien. Tester les trois tailles, la fin de piste, le média absent, la taille invalide, le pointeur HLE avec `stopOnMiss` et l’échec de la lecture brute suivi du repli sur la piste de données. Exiger les mêmes octets, FAD, compteurs, IRQ et PCM CDDA qu’avant ; sur le chemin DMA classique, vérifier que le lecteur reçoit le tableau du cache à l’offset du secteur. [GD-ROM Flycast][gd].

```diff
diff --git a/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs b/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs
--- a/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs
+++ b/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomMedia.cs
@@ -169,44 +169,74 @@
         ReadSector(CurrentDisc, destination, fad, count, sectorSize, stopOnMiss);

     internal static uint ReadSector(
-        MountedDisc? disc, byte* destination, uint fad, uint count, uint sectorSize, bool stopOnMiss = false)
+        MountedDisc? disc, byte* destination, uint fad, uint count, uint sectorSize, bool stopOnMiss = false) =>
+        ReadSectors(disc, destination, default, false, fad, count, sectorSize, stopOnMiss);
+
+    internal static uint ReadSector(Memory<byte> destination, uint fad, uint count, uint sectorSize)
     {
+        if ((ulong)count * sectorSize > (ulong)destination.Length)
+            throw new ArgumentOutOfRangeException(nameof(count));
+
+        return ReadSectors(CurrentDisc, null, destination, true, fad, count, sectorSize, false);
+    }
+
+    private static uint ReadSectors(MountedDisc? disc, byte* pointer, Memory<byte> managed, bool useManaged,
+        uint fad, uint count, uint sectorSize, bool stopOnMiss)
+    {
         int size = checked((int)sectorSize);
         if (disc is null)
         {
             if (stopOnMiss)
                 return 0;
-            NativeMemory.Clear(destination, (nuint)count * sectorSize);
+            if (useManaged)
+                managed.Span[..checked((int)((ulong)count * sectorSize))].Clear();
+            else
+                NativeMemory.Clear(pointer, (nuint)count * sectorSize);
             return count;
         }

-        byte[] scratch = ArrayPool<byte>.Shared.Rent(RawSectorSize);
+        bool direct = useManaged && size is DataSectorSize or RawSectorSize;
+        byte[]? scratch = direct ? null : ArrayPool<byte>.Shared.Rent(RawSectorSize);
         try
         {
-            for (uint i = 0; i < count; i++, fad++, destination += size)
+            for (uint i = 0; i < count; i++, fad++)
             {
                 if (stopOnMiss && fad >= GdRomEndFad)
                     return i;
-                Span<byte> output = new(destination, size);
-                if (!TryReadSector(disc, fad, output, scratch))
+
+                Memory<byte> target = useManaged ? managed.Slice(checked((int)((ulong)i * sectorSize)), size) : default;
+                Span<byte> output = useManaged ? target.Span : new Span<byte>(pointer, size);
+                Memory<byte> transfer = direct ? target : scratch!.AsMemory(0, RawSectorSize);
+                if (!TryReadSector(disc, fad, size, transfer))
                 {
                     output.Clear();
                     Array.Clear(Subchannel);
                 }
-                else if (disc.ReadSubchannel?.Invoke((int)fad) is { Length: 96 } subchannel)
-                    subchannel.CopyTo(Subchannel, 0);
                 else
-                    Array.Clear(Subchannel);
+                {
+                    if (!direct)
+                    {
+                        int offset = size == 2340 ? RawSectorSize - size : 0;
+                        transfer.Span.Slice(offset, size).CopyTo(output);
+                    }
+                    if (disc.ReadSubchannel?.Invoke((int)fad) is { Length: 96 } subchannel)
+                        subchannel.CopyTo(Subchannel, 0);
+                    else
+                        Array.Clear(Subchannel);
+                }
+                if (!useManaged)
+                    pointer += size;
             }
             return count;
         }
         finally
         {
-            ArrayPool<byte>.Shared.Return(scratch);
+            if (scratch is not null)
+                ArrayPool<byte>.Shared.Return(scratch);
         }
     }

-    private static bool TryReadSector(MountedDisc disc, uint fad, Span<byte> output, byte[] scratch)
+    private static bool TryReadSector(MountedDisc disc, uint fad, int size, Memory<byte> transfer)
     {
         GdRomMediaTrack? track = null;
         for (int i = disc.Tracks.Length - 1; i >= 0; i--)
@@ -222,27 +252,20 @@
             return false;

         int address = (int)fad;
-        if (output.Length == DataSectorSize)
-        {
-            if (track.Value.IsAudio || !disc.ReadData(address, scratch.AsMemory(0, DataSectorSize)))
-                return false;
-            scratch.AsSpan(0, DataSectorSize).CopyTo(output);
-            return true;
-        }
-
-        if (output.Length is not (RawSectorSize or 2340))
+        if (size == DataSectorSize)
+            return !track.Value.IsAudio && disc.ReadData(address, transfer[..DataSectorSize]);
+        if (size is not (RawSectorSize or 2340))
             return false;
+
         bool read = track.Value.IsAudio
-            ? disc.ReadAudio(address, scratch.AsMemory(0, RawSectorSize))
-            : disc.ReadRaw(address, scratch.AsMemory(0, RawSectorSize));
-        if (!read)
-        {
-            if (output.Length != RawSectorSize || track.Value.IsAudio
-                || !disc.ReadData(address, scratch.AsMemory(0, DataSectorSize)))
-                return false;
-            scratch.AsSpan(DataSectorSize, RawSectorSize - DataSectorSize).Clear();
-        }
-        scratch.AsSpan(RawSectorSize - output.Length, output.Length).CopyTo(output);
+            ? disc.ReadAudio(address, transfer[..RawSectorSize])
+            : disc.ReadRaw(address, transfer[..RawSectorSize]);
+        if (read)
+            return true;
+        if (size != RawSectorSize || track.Value.IsAudio || !disc.ReadData(address, transfer[..DataSectorSize]))
+            return false;
+
+        transfer.Span[DataSectorSize..RawSectorSize].Clear();
         return true;
     }

diff --git a/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.cs b/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.cs
--- a/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.cs
+++ b/src/RetroMediaLab.Chips/Controllers/Sega/GdRom/GdRomInterface.cs
@@ -81,8 +81,8 @@
             uint count = Math.Min(parameters.RemainingSectors, SectorCount);
             _size = count * parameters.SectorType;

-            fixed (byte* cache = _cache)
-                GdRomMedia.ReadSector(cache, parameters.StartSector, count, parameters.SectorType);
+            GdRomMedia.ReadSector(_cache.AsMemory(0, checked((int)_size)),
+                parameters.StartSector, count, parameters.SectorType);
             parameters.StartSector += count;
             parameters.RemainingSectors -= count;
         }
diff --git a/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastDiscDrive.cs b/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastDiscDrive.cs
--- a/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastDiscDrive.cs
+++ b/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastDiscDrive.cs
@@ -51,10 +51,13 @@
             GdRomMediaTrack[] tracks = disc.Tracks.Select(track => new GdRomMediaTrack(track.SessionNumber, track.TrackNumber,
                 checked((uint)(track.FirstSector + GdRomDisc.FirstFrameAddress)),
                 checked((uint)(track.FirstSector + track.SectorCount + GdRomDisc.FirstFrameAddress)), track.IsAudio)).ToArray();
+            Func<int, Memory<byte>, CancellationToken, ValueTask> data = disc.ReadDataSectorAsync;
+            Func<int, Memory<byte>, CancellationToken, ValueTask> audio = disc.ReadAudioSectorAsync;
+            Func<int, Memory<byte>, CancellationToken, ValueTask> raw = disc.ReadRawSectorAsync;
             GdRomMedia.Mount(disc, tracks,
-                (frame, destination) => ReadSector(disc.ReadDataSectorAsync, frame, destination),
-                (frame, destination) => ReadSector(disc.ReadAudioSectorAsync, frame, destination),
-                (frame, destination) => ReadSector(disc.ReadRawSectorAsync, frame, destination),
+                (frame, destination) => ReadSector(data, frame, destination),
+                (frame, destination) => ReadSector(audio, frame, destination),
+                (frame, destination) => ReadSector(raw, frame, destination),
                 disc.Tracks.Any(track => track.HasSubchannels) ? frame => ReadSubchannel(disc, frame) : null);
             _disc = disc;
             mounted = true;
```

- [ ] **14.3 — P0 pour la frontière RAM, P1 pour les allocations · réalisation de 10.2.** `GetWritableMemoryPointer(address,size)` peut renvoyer `null` lorsque la réponse chevauche la fin du mapping RAM contigu. `Schedule` utilise aujourd’hui le résultat sans le contrôler. Appliquer ce patch **après** le chemin de copie par segments de 4.5. Le compteur de mots maximal correspond au tampon réellement fourni à `RawDma`. Une réponse de cette taille ne peut traverser deux aires SH-4 entières ; les deux extrémités doivent être en RAM, y compris si elles appartiennent à deux miroirs contigus. Garder la validation MDAPRO de `DoDma` et le délai Maple calculé lors de la commande. Valider une écriture chevauchant deux miroirs RAM, une traversée de la dernière aire RAM, deux réponses différées, une sauvegarde intermédiaire et un abandon par MDEN. Comparer les IRQ et les octets au cas de référence par périphérique. [Protocole et livraison des réponses Flycast][maple].

```diff
diff --git a/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs b/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs
--- a/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs
+++ b/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleInterface.cs
@@ -24,7 +24,34 @@
     internal static int SchedulerId => _schedulerId;

     internal static bool DdtPendingReset;
-    internal static readonly List<(uint Address, uint[] Payload)> DmaOut = new();
+    internal static readonly List<(uint Address, int Start, int Count)> DmaOut = new();
+    private static uint[] _replyWords = [];
+    private static int _replyWordCount;
+
+    internal static void ClearDmaReplies()
+    {
+        DmaOut.Clear();
+        _replyWordCount = 0;
+    }
+
+    internal static Span<uint> ReserveDmaReply(uint address, int count)
+    {
+        if ((uint)count > DmaOutputWordCount)
+            throw new System.IO.InvalidDataException("Maple DMA reply length");
+        int start = _replyWordCount;
+        int end = checked(start + count);
+        if (end > _replyWords.Length)
+        {
+            int growth = _replyWords.Length <= Array.MaxLength / 2 ? _replyWords.Length * 2 : Array.MaxLength;
+            Array.Resize(ref _replyWords, Math.Max(end, Math.Max(DmaOutputWordCount, growth)));
+        }
+        DmaOut.Add((address, start, count));
+        _replyWordCount = end;
+        return _replyWords.AsSpan(start, count);
+    }
+
+    internal static ReadOnlySpan<uint> GetDmaReply(int start, int count) =>
+        _replyWords.AsSpan(start, count);
     internal static bool SdckbOccupied;

     internal static partial void VBlank()
@@ -179,7 +206,7 @@
                     {
                         Trace.TraceWarning($"MAPLE ERROR : INVALID SB_MDSTAR value 0x{address:X}");
                         SB_MDST = 0;
-                        DmaOut.Clear();
+                        ClearDmaReplies();
                         return;
                     }
                     uint frameHeader = swapMsb ? BinaryPrimitives.ReverseEndianness(data[0]) : data[0];
@@ -216,20 +243,21 @@
                         {
                             HollyInterruptController.RaiseInterrupt(MapleOverrun);
                             SB_MDST = 0;
-                            DmaOut.Clear();
+                            ClearDmaReplies();
                             return;
                         }
 #endif
                         if (swapMsb)
                             for (uint i = 0; i < outputLength / 4; i++)
                                 output[i] = BinaryPrimitives.ReverseEndianness(output[i]);
-                        DmaOut.Add((header2, new ReadOnlySpan<uint>(output, (int)(outputLength / 4)).ToArray()));
+                        int wordCount = checked((int)(outputLength / sizeof(uint)));
+                        new ReadOnlySpan<uint>(output, wordCount).CopyTo(ReserveDmaReply(header2, wordCount));
                     }
                     else
                     {
                         if (port != 5 && command != 1)
                             Trace.TraceInformation($"MAPLE: Unknown device bus {bus} port {port} cmd {command} reci {recipient}");
-                        DmaOut.Add((header2, [uint.MaxValue]));
+                        ReserveDmaReply(header2, 1)[0] = uint.MaxValue;
                     }

                     address += (2 + payloadLength) * sizeof(uint);
@@ -282,16 +310,27 @@
     {
         if ((SB_MDEN & 1) != 0)
         {
-            foreach (var (address, payload) in DmaOut)
+            foreach (var (address, start, count) in DmaOut)
             {
                 if (address == 0)
                 {
                     HollyInterruptController.RaiseInterrupt(MapleOverrun);
                     continue;
                 }
-                uint size = (uint)payload.Length * sizeof(uint);
-                uint* destination = (uint*)Sh4DreamcastRuntime.AddressSpace.GetWritableMemoryPointer(address, size);
-                payload.AsSpan().CopyTo(new Span<uint>(destination, payload.Length));
+                if (count == 0)
+                    continue;
+                uint size = (uint)count * sizeof(uint);
+                var memory = Sh4DreamcastRuntime.AddressSpace;
+                if (memory.GetMemoryPointer(address, 1) == null ||
+                    address > uint.MaxValue - (size - 1) ||
+                    memory.GetMemoryPointer(address + size - 1, 1) == null)
+                {
+                    HollyInterruptController.RaiseInterrupt(MapleOverrun);
+                    continue;
+                }
+                ReadOnlySpan<uint> payload = GetDmaReply(start, count);
+                fixed (uint* source = payload)
+                    memory.WriteBlockWithoutMmu(address, source, size);
             }
             SB_MDST = 0;
             HollyInterruptController.RaiseInterrupt(MapleDma);
@@ -301,7 +340,7 @@
             Trace.TraceInformation("WARNING: MAPLE DMA ABORT");
             SB_MDST = 0;
         }
-        DmaOut.Clear();
+        ClearDmaReplies();
         return 0;
     }

@@ -336,7 +375,7 @@
         SB_MSHTCL = 0;
         SB_MDAPRO = 0x00007f00;
         SB_MMSEL = 1;
-        DmaOut.Clear();
+        ClearDmaReplies();
         _reconnectTime = 0;
     }

diff --git a/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleConfiguration.cs b/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleConfiguration.cs
--- a/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleConfiguration.cs
+++ b/src/RetroMediaLab.Chips/Controllers/Sega/Maple/MapleConfiguration.cs
@@ -319,11 +319,11 @@
         writer.Write(MapleInterface.DdtPendingReset);
         writer.Write(MapleInterface.SdckbOccupied);
         writer.Write((uint)MapleInterface.DmaOut.Count);
-        foreach (var (address, payload) in MapleInterface.DmaOut)
+        foreach (var (address, start, count) in MapleInterface.DmaOut)
         {
             writer.Write(address);
-            writer.Write((uint)payload.Length);
-            foreach (uint value in payload)
+            writer.Write((uint)count);
+            foreach (uint value in MapleInterface.GetDmaReply(start, count))
                 writer.Write(value);
         }
         for (int bus = 0; bus < MapleDevices.PortCount; bus++)
@@ -349,15 +349,17 @@
         MapleInterface.DdtPendingReset = reader.ReadBoolean();
         if (version >= 842)
             MapleInterface.SdckbOccupied = reader.ReadBoolean();
-        MapleInterface.DmaOut.Clear();
+        MapleInterface.ClearDmaReplies();
         if (version >= 818)
         {
             uint size = reader.ReadUInt32();
             for (uint i = 0; i < size; i++)
             {
                 uint address = reader.ReadUInt32();
-                uint[] words = new uint[reader.ReadUInt32()];
-                MapleInterface.DmaOut.Add((address, words));
+                uint wordCount = reader.ReadUInt32();
+                if (wordCount > MapleInterface.DmaOutputWordCount)
+                    throw new InvalidDataException("Maple DMA reply length");
+                Span<uint> words = MapleInterface.ReserveDmaReply(address, (int)wordCount);
                 for (int word = 0; word < words.Length; word++)
                     words[word] = reader.ReadUInt32();
             }
```

- [ ] **14.4 — P2 · réalisation de 10.4 · affichage VMU indépendant.** Appliquer la méthode ci-dessous. Le tableau est trié par port/logement par le consommateur pour le placement. Une mise à jour conserve désormais l’index du logement existant. `DreamcastMapleVmu.PublishScreen` fait déjà une copie des pixels dans l’orientation d’affichage ; ne jamais republier directement `_lcdDataDecoded` mutable. Un écran vide initial doit refléter les bits LCD à zéro, déjà initialisés à `0xff` dans cette révision. Tester retrait absent, remplacement, branchement aux quatre ports, deux notifications à vidéo principale arrêtée, et lecture d’un ancien instantané après la mise à jour. Pour la commande LCD de lecture de 10.3, Flycast lit aussi la flash ; toute modification de cet octet doit attendre une réponse documentée du périphérique réel. [Périphérique et commandes][vmud].

```diff
diff --git a/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.Input.cs b/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.Input.cs
--- a/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.Input.cs
+++ b/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.Input.cs
@@ -19,8 +19,29 @@
     {
         lock (_dreamcastScreenGate)
         {
-            var remaining = _dreamcastPeripheralScreens.Where(item => item.Port != port || item.Slot != slot);
-            Volatile.Write(ref _dreamcastPeripheralScreens, screen is null ? remaining.ToArray() : remaining.Append(screen).ToArray());
+            EmulationPeripheralScreen[] current = _dreamcastPeripheralScreens;
+            int index = 0;
+            while (index < current.Length && (current[index].Port != port || current[index].Slot != slot))
+                index++;
+
+            bool found = index < current.Length;
+            if (screen is null && !found)
+                return;
+
+            EmulationPeripheralScreen[] next;
+            if (screen is null)
+            {
+                next = new EmulationPeripheralScreen[current.Length - 1];
+                Array.Copy(current, next, index);
+                Array.Copy(current, index + 1, next, index, current.Length - index - 1);
+            }
+            else
+            {
+                next = new EmulationPeripheralScreen[found ? current.Length : current.Length + 1];
+                current.CopyTo(next, 0);
+                next[index] = screen;
+            }
+            Volatile.Write(ref _dreamcastPeripheralScreens, next);
         }
         PeripheralScreensChanged?.Invoke(this, EventArgs.Empty);
     }
```

- [ ] **14.5 — P0 · données persistantes · complément de 10.6.** Implémenté dans DreamcastFlash.cs. Six tests Debug de sauvegarde et reprise passent. Le test ciblé Debug sur la SRAM commune confirme que le fichier tronqué laisse les octets en mémoire intacts, que le remplacement refusé préserve le fichier précédent sans résidu temporaire, et que la sauvegarde puis la réouverture réussissent après libération du fichier. Le contrôle BIOS/HLE et des paramètres régionaux de 10.6 reste ouvert. `DreamcastMemoryChip.Load(string)` écrit dans `Data` avant de savoir si le fichier était complet. `DreamcastWritableChip.Save(string)` tronque d’abord l’ancienne flash et sa surcharge journalise un succès même si l’écriture échoue. Appliquer le diff. Le tampon temporaire sert uniquement à l’ouverture du firmware ; seule la zone après `WriteProtectSize` est remplaçable. La publication sur disque intervient après fermeture du fichier voisin, sur le même volume. Garder la compatibilité avec les fichiers plus longs actuellement acceptés, le préfixe régional, le BIOS réel, le bootstrap HLE et les trois modes d’ouverture. Tester un fichier volontairement tronqué, un lecteur fermé en cours de chargement, l’échec du remplacement du fichier existant et la réouverture normale. L’image mémoire préalable et le dernier fichier valide doivent survivre à l’échec, un succès seul est journalisé. Contrôler aussi les consommateurs SRAM et flash d’arcade de cette classe commune. Bénéfice de fiabilité au démarrage et à la fermeture. [Flash de référence][flash] · [BIOS HLE][reios].

```diff
diff --git a/src/RetroMediaLab.Chips/Memory/Flash/DreamcastFlash.cs b/src/RetroMediaLab.Chips/Memory/Flash/DreamcastFlash.cs
--- a/src/RetroMediaLab.Chips/Memory/Flash/DreamcastFlash.cs
+++ b/src/RetroMediaLab.Chips/Memory/Flash/DreamcastFlash.cs
@@ -11,29 +11,30 @@
 {
     internal partial bool Load(string file)
     {
-        FileStream stream;
         try
         {
-            stream = File.OpenRead(file);
+            using var stream = File.OpenRead(file);
+            Span<byte> destination = Data[(int)WriteProtectSize..];
+            if (stream.Length < destination.Length)
+                return false;
+            byte[] staging = System.Buffers.ArrayPool<byte>.Shared.Rent(destination.Length);
+            try
+            {
+                Span<byte> bytes = staging.AsSpan(0, destination.Length);
+                stream.ReadExactly(bytes);
+                bytes.CopyTo(destination);
+                LoadFilename = file;
+                return true;
+            }
+            finally
+            {
+                System.Buffers.ArrayPool<byte>.Shared.Return(staging);
+            }
         }
         catch (Exception e) when (e is IOException or UnauthorizedAccessException)
         {
             return false;
         }
-
-        bool loaded;
-        try
-        {
-            Span<byte> data = Data[(int)WriteProtectSize..];
-            loaded = stream.ReadAtLeast(data, data.Length, false) == data.Length;
-        }
-        finally
-        {
-            stream.Dispose();
-        }
-        if (loaded)
-            LoadFilename = file;
-        return loaded;
     }

     internal partial void Load(ReadOnlySpan<byte> data)
@@ -58,38 +59,47 @@

 internal abstract partial class DreamcastWritableChip
 {
-    internal partial void Save(string file)
+    internal partial void Save(string file) => TrySave(file);
+
+    private bool TrySave(string file)
     {
-        FileStream stream;
+        string temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
+        bool ownsTemporary = false;
         try
         {
-            stream = File.Create(file);
+            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
+            {
+                ownsTemporary = true;
+                stream.Write(Data[(int)WriteProtectSize..]);
+                stream.Flush(flushToDisk: true);
+            }
+            File.Move(temporary, file, overwrite: true);
+            ownsTemporary = false;
+            return true;
         }
         catch (Exception e) when (e is IOException or UnauthorizedAccessException)
         {
-            Trace.TraceError($"Cannot save flash/nvmem to file '{file}'");
-            return;
-        }
-
-        try
-        {
-            stream.Write(Data[(int)WriteProtectSize..]);
-        }
-        catch (IOException)
-        {
-            Trace.TraceError($"Failed or truncated write to flash file '{file}'");
+            Trace.TraceError($"Cannot save flash/nvmem to file '{file}': {e.Message}");
+            return false;
         }
         finally
         {
-            stream.Dispose();
+            if (ownsTemporary)
+            {
+                try { File.Delete(temporary); }
+                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
+                {
+                    Trace.TraceWarning($"Cannot remove temporary flash file '{temporary}': {e.Message}");
+                }
+            }
         }
     }

     internal partial void Save(string prefix, string name, string title, Func<string, string, string> getSavePath)
     {
         string path = getSavePath(prefix, name);
-        Save(path);
-        Trace.TraceInformation($"Saved {path} as {title}");
+        if (TrySave(path))
+            Trace.TraceInformation($"Saved {path} as {title}");
     }
 }

```

- [ ] **14.6 — P0 · destination YUV confirmée non bornée · après 4.5 et 7.3.** Dans `PvrMemory.YuvConvertMacroBlock`, l’invalidation parcourt déjà les 16 rangées, mais la conversion calcule ses adresses sur `VramPointer + _yuvDest` sans reboucler. Les deux opérations peuvent porter sur des adresses physiques différentes près de la fin de VRAM. Appliquer le diff. La voie contiguë conserve la conversion existante et le pas de la texture ; à la frontière, seule la tuile de 512 octets est temporaire. Le verrou `PvrTextureCache.VramLock` couvre la préparation et la copie effective de chaque plage. Le bloc contigu verrouille ses 512 octets pendant la conversion, le cas fractionné tient le verrou pour une rangée. Aucune attente GPU sous ce verrou. Conserver les commandes de 32 octets partielles, l’ordre U/Y/V/Y, `TA_YUV_TEX_CNT` et le cycle d’IRQ. Tester un motif dont U, V et les quatre quadrants Y sont tous différents, deux macroblocs consécutifs, un départ à fin VRAM−32 et une ligne répartie sur les deux extrémités si le registre l’autorise. Comparer les 512 octets par leurs offsets matériels et l’état des deux textures préalablement protégées. Ne pas étendre le chemin 384 octets au format 512 actuellement signalé comme non pris en charge. [Conversion originale du PowerVR2](https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/pvr/pvr_mem.cpp).

```diff
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrMemory.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrMemory.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrMemory.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrMemory.cs
@@ -48,10 +48,10 @@
         _yuvIndex = 0;
     }

-    private static void YuvBlock8X8(byte* inputUv, byte* inputY, byte* output)
+    private static void YuvBlock8X8(byte* inputUv, byte* inputY, byte* output, uint widthInPixels)
     {
         byte* line0 = output;
-        byte* line1 = output + _yuvXSize * 2;
+        byte* line1 = output + widthInPixels * 2;
         for (int y = 0; y < 8; y += 2)
         {
             for (int x = 0; x < 8; x += 2)
@@ -76,29 +76,60 @@

             inputY += 8;
             inputUv += 4;
-            line0 += _yuvXSize * 4 - 8 * 2;
-            line1 += _yuvXSize * 4 - 8 * 2;
+            line0 += widthInPixels * 4 - 8 * 2;
+            line1 += widthInPixels * 4 - 8 * 2;
         }
     }

-    private static void YuvBlock384(byte* input, byte* output)
+    private static void YuvBlock384(byte* input, byte* output, uint widthInPixels)
     {
         byte* inputUv = input;
         byte* inputY = input + 128;
         byte* destination = output;

-        YuvBlock8X8(inputUv, inputY, destination);
-        YuvBlock8X8(inputUv + 4, inputY + 64, destination + 8 * 2);
-        YuvBlock8X8(inputUv + 32, inputY + 128, destination + _yuvXSize * 8 * 2);
-        YuvBlock8X8(inputUv + 36, inputY + 192, destination + _yuvXSize * 8 * 2 + 8 * 2);
+        YuvBlock8X8(inputUv, inputY, destination, widthInPixels);
+        YuvBlock8X8(inputUv + 4, inputY + 64, destination + 8 * 2, widthInPixels);
+        YuvBlock8X8(inputUv + 32, inputY + 128, destination + widthInPixels * 8 * 2, widthInPixels);
+        YuvBlock8X8(inputUv + 36, inputY + 192, destination + widthInPixels * 8 * 2 + 8 * 2, widthInPixels);
     }

     private static void YuvConvertMacroBlock(byte* data)
     {
         TA_YUV_TEX_CNT++;
-        for (uint row = 0; row < 16; row++)
-            PvrTextureCache.PrepareManagedWrite(_yuvDest + row * _yuvXSize * 2, 32);
-        YuvBlock384(data, VramPointer + _yuvDest);
+        uint start = _yuvDest & VramMask;
+        uint pitch = _yuvXSize * 2;
+        uint size = VramSize;
+        byte* vram = VramPointer;
+        if ((ulong)start + 15UL * pitch + 32 <= size)
+        {
+            lock (PvrTextureCache.VramLock)
+            {
+                for (uint row = 0; row < 16; row++)
+                    PvrTextureCache.PrepareManagedWrite(start + row * pitch, 32);
+                YuvBlock384(data, vram + start, _yuvXSize);
+            }
+        }
+        else
+        {
+            byte* tile = stackalloc byte[16 * 32];
+            YuvBlock384(data, tile, 16);
+            for (uint row = 0; row < 16; row++)
+            {
+                uint offset = (start + row * pitch) & VramMask;
+                int first = (int)Math.Min(32u, size - offset);
+                ReadOnlySpan<byte> pixels = new(tile + row * 32, 32);
+                lock (PvrTextureCache.VramLock)
+                {
+                    PvrTextureCache.PrepareManagedWrite(offset, (uint)first);
+                    pixels[..first].CopyTo(new Span<byte>(vram + offset, first));
+                    if (first < 32)
+                    {
+                        PvrTextureCache.PrepareManagedWrite(0, (uint)(32 - first));
+                        pixels[first..].CopyTo(new Span<byte>(vram, 32 - first));
+                    }
+                }
+            }
+        }
         _yuvDest += 32;

         _yuvXCurrent += 16;
```

- [ ] **14.7 — P0 · réalisation de 2.6 · accumulateur SH-4.** Appliquer les deux handlers. Le manuel indique pour MAC.W un bit de dépassement mémorisé dans MACH[0]. Pour MAC.L, sa séquence d’écriture préserve MACH[31:16]. Lire d’abord Rn, puis Rm, y compris si l’accès est une lecture de périphérique ; utiliser l’adresse suivante au second accès en cas d’alias. Le patch conserve la publication des post-incréments après réussite des deux lectures, comme la gestion des fautes du port actuel. Pour le cas exceptionnel de faute au second opérande, enregistrer SPC, TEA, les deux registres et MACH/MACL face à un vecteur matériel avant de changer la politique de reprise. Les deux descripteurs de `Sh4.OpcodeTable.cs` ont un repli natif d’interprétation : garder leurs opcodes et compteurs de cycles et tester aussi ce point d’entrée. Exiger pour MAC.W que MACH initial `0x12340020` devienne `0x12340021` sur débordement et reste identique sur résultat représentable. Pour MAC.L, commencer avec MACH haut `0xabcd` et saturer aux deux extrémités, puis effectuer une multiplication négative sans saturation. [Renesas, MAC.L et ordre des opérandes](https://www.renesas.com/en/document/mas/sh-4-software-manual?language=en#page=345) · [Renesas, MAC.W et MACH](https://www.renesas.com/en/document/mas/sh-4-software-manual?language=en#page=349).

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.IntegerOpcodes.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.IntegerOpcodes.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.IntegerOpcodes.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.IntegerOpcodes.cs
@@ -1096,39 +1096,45 @@
     {
         int n = GetN(opcode);
         int m = GetM(opcode);
-        if (context.StatusRegister.S)
-        {
-            Sh4HostRuntime.Die("mac.w @<REG_M>+,@<REG_N>+ : S=1");
-        }
-        else
-        {
-            int rm,rn;
-
-            rn = (int)(short)context.ReadMemory16(context.GeneralRegister(n));
-            rm = (int)(short)context.ReadMemory16(context.GeneralRegister(m) + (n == m ? 2u : 0u));
-
-            context.GeneralRegister(n) += 2;
-            context.GeneralRegister(m) += 2;
+        int rn = unchecked((short)context.ReadMemory16(context.GeneralRegister(n)));
+        uint secondAddress = unchecked(context.GeneralRegister(m) + (n == m ? 2u : 0u));
+        int rm = unchecked((short)context.ReadMemory16(secondAddress));
+        context.GeneralRegister(n) += 2;
+        context.GeneralRegister(m) += 2;
+        long product = (long)rn * rm;

-            int mul = rm * rn;
-            context.Mac = unchecked(context.Mac + (ulong)((long)mul));
+        if (!context.StatusRegister.S)
+        {
+            context.Mac = unchecked(context.Mac + (ulong)product);
+            return;
         }
+        long sum = unchecked((int)context.Macl) + product;
+        long bounded = Math.Clamp(sum, (long)int.MinValue, (long)int.MaxValue);
+        if (bounded != sum)
+            context.Mach |= 1u;
+        context.Macl = unchecked((uint)bounded);
     }

     internal partial void Execute_i0000_nnnn_mmmm_1111(Sh4Context context, uint opcode)
     {
         int n = GetN(opcode);
         int m = GetM(opcode);
-        int rm, rn;
-
-        Sh4HostRuntime.Verify(!context.StatusRegister.S);
-
-        rm = unchecked((int)context.ReadMemory32(context.GeneralRegister(m)));
-        rn = unchecked((int)context.ReadMemory32(context.GeneralRegister(n) + (n == m ? 4u : 0u)));
-        context.GeneralRegister(m) += 4;
+        int rn = unchecked((int)context.ReadMemory32(context.GeneralRegister(n)));
+        uint secondAddress = unchecked(context.GeneralRegister(m) + (n == m ? 4u : 0u));
+        int rm = unchecked((int)context.ReadMemory32(secondAddress));
         context.GeneralRegister(n) += 4;
+        context.GeneralRegister(m) += 4;
+        long product = (long)rn * rm;

-        context.Mac = unchecked(context.Mac + (ulong)((long)rm * (long)rn));
+        if (!context.StatusRegister.S)
+        {
+            context.Mac = unchecked(context.Mac + (ulong)product);
+            return;
+        }
+        long accumulator = ((long)unchecked((short)context.Mach) << 32) | context.Macl;
+        long saturated = Math.Clamp(accumulator + product, -(1L << 47), (1L << 47) - 1);
+        context.Macl = unchecked((uint)saturated);
+        context.Mach = (context.Mach & 0xffff0000u) | (unchecked((uint)(saturated >> 32)) & 0xffffu);
     }

     internal partial void Execute_i0000_nnnn_mmmm_0111(Sh4Context context, uint opcode)
```

- [ ] **14.8 — P2 · réalisation conditionnelle de 10.7 · réseau commun, modem et BBA.** Dans l’état examiné `EmulationNetworks.Poll` ne fait qu’appeler `DhcpServer.Poll` et `PicoTcpGateway.Poll`. Leurs boucles dépilent chacune leur port. La progression du backend PicoTCP est distincte ; le modem et DCNet ont leurs propres échéances. Il est donc possible de tester la modification exacte ci-dessous **au niveau du port**, sans drapeau qu’un producteur ou une reconfiguration pourrait oublier de publier. Sur une file vide, `TryPeek` évite le verrou du switch pris par `TryReceive`. Sur une file occupée, `TryRead` sous le verrou existant décide de la livraison, même si un autre lecteur ou `Dispose` intervient après le coup d’œil. Un paquet arrivant après le constat de file vide attend le prochain appel, comme dans la version actuelle. La propriété du tableau reçu et la limite de 32 du BBA restent inchangées. Évaluer seulement si les profils montrent du temps propre dans les prises de verrou à vide : le canal borné a aussi un coût de synchronisation et la voie occupée exécute une opération de plus. Tester deux machines, trafic continu, switch isolé, NAT, bail DHCP, déconnexion simultanée et file pleine ; vérifier ordre des trames, IRQ BBA et fermeture du tunnel. Garder les temporisations du modem même si le BBA est inactif. Pour les backends de pont ou de NAT, conserver le contrat de `RetroMediaLab.Network`. [BBA Flycast][bba] · [RTL8139][rtl] · [modem][modem].

```diff
diff --git a/src/RetroMediaLab.Network/EthernetSwitch.cs b/src/RetroMediaLab.Network/EthernetSwitch.cs
--- a/src/RetroMediaLab.Network/EthernetSwitch.cs
+++ b/src/RetroMediaLab.Network/EthernetSwitch.cs
@@ -89,6 +89,11 @@

         public bool TryReceive(out ReadOnlyMemory<byte> frame)
         {
+            if (!_received.Reader.TryPeek(out _))
+            {
+                frame = default;
+                return false;
+            }
             lock (_owner._gate)
             {
                 bool available = _received.Reader.TryRead(out byte[]? bytes);
```

## 15. Durée de vie des caches natifs partagés par les trois recompilateurs

- [ ] **15.1 — P0 · préalable de sûreté à 12.2 et 13.4. Attribuer une section à chaque double mapping.** Implémenté sous Windows et POSIX. Un essai Debug Windows confirme trois sections simultanées et la lecture correcte par les vues RX survivantes après fermeture des autres. Injection des échecs et exécution POSIX à vérifier. Dans `Sh4VirtualMemory`, la surcharge Windows à deux vues garde le handle dans `_windowsJitMemoryHandle`. Une autre compilation peut l’écraser avant la fermeture du premier cache, et l’échec du second mapping laisse le premier ouvert. La surcharge POSIX à deux vues ne libère que RX. Appliquer le diff suivant. Le propriétaire reçoit les deux adresses effectives et les libère à son arrêt après la fin des appels natifs ; une fermeture anticipée du handle de section Windows conserve la validité des vues. Le chemin historique à une vue garde son mode d’allocation. L’adresse POSIX passée avec `MAP_FIXED` doit appartenir à la réservation du demandeur. Tester une allocation de chacun des trois caches, les trois en même temps, un échec injecté à chaque acquisition et deux ordres de fermeture ; les sorties d’échec doivent être nulles, les vues publiées restent utilisables par leur propriétaire, et le nombre de régions et de handles rejoint la référence après arrêt. Bénéfice attendu de fiabilité et de stabilité mémoire sur les sessions successives. [Mémoire des blocs Flycast][bm] · [Durée de vie des vues Windows](https://learn.microsoft.com/en-us/windows/win32/memory/closing-a-file-mapping-object).

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Windows.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Windows.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Windows.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Windows.cs
@@ -54,7 +54,6 @@
     }

     private static nint _windowsMemoryHandle = -1;
-    private static nint _windowsJitMemoryHandle = -1;
     private static nuint _windowsBaseAllocation;
     private static nuint _windowsRamBase;
     private static readonly List<nuint> WindowsUnmappedRegions = [];
@@ -167,7 +166,7 @@
         }
     }

-    private static nuint PrepareWindowsJitBlock(nuint size, delegate* managed<nuint, nuint, nuint> mapper)
+    private static nuint PrepareWindowsJitBlock(nuint size, nint section, delegate* managed<nuint, nuint, nint, nuint> mapper)
     {
         nuint baseAddress = (nuint)(delegate* managed<ref nuint, ref nuint, nuint, bool>)&InitializeWindows
             & ~(nuint)0xfffff;
@@ -178,13 +177,13 @@

             if (above != 0 && above > baseAddress)
             {
-                nuint pointer = mapper(above, size);
+                nuint pointer = mapper(above, size, section);
                 if (pointer != 0)
                     return pointer;
             }
             if (below != 0 && below < baseAddress)
             {
-                nuint pointer = mapper(below, size);
+                nuint pointer = mapper(below, size, section);
                 if (pointer != 0)
                     return pointer;
             }
@@ -193,7 +192,7 @@
         return 0;
     }

-    private static nuint AllocateWindowsJitMemory(nuint address, nuint size)
+    private static nuint AllocateWindowsJitMemory(nuint address, nuint size, nint _)
     {
 #if TARGET_UWP
         return WindowsVirtualAlloc(address, size, WindowsReserve | WindowsCommit, WindowsPageReadWrite);
@@ -204,7 +203,7 @@

     private static bool PrepareJitBlockWindows(nuint address, nuint size, out nuint readWriteExecuteAddress)
     {
-        nuint pointer = PrepareWindowsJitBlock(size, &AllocateWindowsJitMemory);
+        nuint pointer = PrepareWindowsJitBlock(size, 0, &AllocateWindowsJitMemory);
         if (pointer == 0)
         {
             Unsafe.SkipInit(out readWriteExecuteAddress);
@@ -222,7 +221,7 @@
         WindowsVirtualFree(address, 0, WindowsRelease);
     }

-    private static nuint MapWindowsJitFile(nuint address, nuint size)
+    private static nuint MapWindowsJitFile(nuint address, nuint size, nint section)
     {
         nuint pointer = WindowsVirtualAlloc(address, size, WindowsReserve, WindowsPageNoAccess);
         if (pointer == 0)
@@ -232,39 +231,58 @@
             return 0;

 #if TARGET_UWP
-        return WindowsMapViewOfFileFromApp(_windowsJitMemoryHandle, WindowsFileMapRead | WindowsFileMapExecute, 0, size);
+        return WindowsMapViewOfFileFromApp(section, WindowsFileMapRead | WindowsFileMapExecute, 0, size);
 #else
-        return WindowsMapViewOfFileEx(_windowsJitMemoryHandle, WindowsFileMapRead | WindowsFileMapExecute, 0, 0, size, address);
+        return WindowsMapViewOfFileEx(section, WindowsFileMapRead | WindowsFileMapExecute, 0, 0, size, address);
 #endif
     }

     private static bool PrepareJitBlockWindows(nuint address, nuint size, out nuint writableAddress, out nint executableOffset)
     {
-        _windowsJitMemoryHandle = WindowsCreateFileMapping(-1, 0, WindowsPageExecuteReadWrite, 0, (uint)size, 0);
-        nuint executable = PrepareWindowsJitBlock(size, &MapWindowsJitFile);
-        if (executable == 0)
-        {
-            Unsafe.SkipInit(out writableAddress);
-            Unsafe.SkipInit(out executableOffset);
+        writableAddress = 0;
+        executableOffset = 0;
+        ulong length = size;
+        nint section = WindowsCreateFileMapping(-1, 0, WindowsPageExecuteReadWrite,
+            (uint)(length >> 32), unchecked((uint)length), 0);
+        if (section == 0)
             return false;
-        }

+        nuint executable = 0;
+        nuint writable = 0;
+        bool published = false;
+        try
+        {
+            executable = PrepareWindowsJitBlock(size, section, &MapWindowsJitFile);
+            if (executable == 0)
+                return false;
 #if TARGET_UWP
-        nuint writable = WindowsMapViewOfFileFromApp(_windowsJitMemoryHandle, WindowsFileMapRead | WindowsFileMapWrite, 0, size);
+            writable = WindowsMapViewOfFileFromApp(section, WindowsFileMapRead | WindowsFileMapWrite, 0, size);
 #else
-        nuint writable = WindowsMapViewOfFileEx(_windowsJitMemoryHandle, WindowsFileMapRead | WindowsFileMapWrite, 0, 0, size, 0);
+            writable = WindowsMapViewOfFileEx(section, WindowsFileMapRead | WindowsFileMapWrite, 0, 0, size, 0);
 #endif
-        writableAddress = writable;
-        executableOffset = unchecked((nint)(executable - writable));
-        Trace.TraceInformation($"Info: Using NO_RWX mode, rx ptr: 0x{executable:x}, rw ptr: 0x{writable:x}, offset: {unchecked((uint)executableOffset)}");
-        return writable != 0;
+            if (writable == 0)
+                return false;
+            nint offset = unchecked((nint)(executable - writable));
+            Trace.TraceInformation($"JIT RX=0x{executable:x}, RW=0x{writable:x}, offset={offset}");
+            writableAddress = writable;
+            executableOffset = offset;
+            published = true;
+            return true;
+        }
+        finally
+        {
+            if (!published)
+                ReleaseJitBlockWindows(writable, executable, size);
+            WindowsCloseHandle(section);
+        }
     }

     private static void ReleaseJitBlockWindows(nuint writableAddress, nuint executableAddress, nuint size)
     {
-        WindowsUnmapViewOfFile(writableAddress);
-        WindowsUnmapViewOfFile(executableAddress);
-        WindowsCloseHandle(_windowsJitMemoryHandle);
+        if (writableAddress != 0)
+            WindowsUnmapViewOfFile(writableAddress);
+        if (executableAddress != 0 && executableAddress != writableAddress)
+            WindowsUnmapViewOfFile(executableAddress);
     }

     private static void SetJitExecutableWindows(nuint address, nuint size, bool enabled)
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Posix.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Posix.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Posix.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.VirtualMemory.Posix.cs
@@ -286,37 +286,49 @@

     private static bool PrepareJitBlockPosix(nuint address, nuint size, out nuint writableAddress, out nint executableOffset)
     {
-        Unsafe.SkipInit(out writableAddress);
-        Unsafe.SkipInit(out executableOffset);
-        int fd = AllocatePosixSharedFileMemory((uint)size);
+        writableAddress = 0;
+        executableOffset = 0;
+        int fd = AllocatePosixSharedFileMemory(checked((uint)size));
         if (fd < 0)
             return false;
-
-        nuint executable;
-        nuint writable;
+        nuint executable = PosixFailed;
+        nuint writable = PosixFailed;
+        bool published = false;
         try
         {
-            PosixUnmap(address, size);
-            executable = PosixMap(address, size, PosixRead | PosixExec, PosixShared | PosixNoSync | PosixFixed, fd, 0);
-            if (executable != address)
+            int flags = PosixShared | PosixNoSync;
+            if (address != 0)
+            {
+                PosixUnmap(address, size);
+                flags |= PosixFixed;
+            }
+            executable = PosixMap(address, size, PosixRead | PosixExec, flags, fd, 0);
+            if (executable == PosixFailed || (address != 0 && executable != address))
                 return false;
-
             writable = PosixMap(0, size, PosixRead | PosixWrite, PosixShared | PosixNoSync, fd, 0);
+            if (writable == PosixFailed)
+                return false;
+            nint offset = unchecked((nint)(executable - writable));
+            Trace.TraceInformation($"JIT RX=0x{executable:x}, RW=0x{writable:x}, offset={offset}");
             writableAddress = writable;
-            executableOffset = unchecked((nint)(executable - writable));
+            executableOffset = offset;
+            published = true;
+            return true;
         }
         finally
         {
+            if (!published)
+                ReleaseJitBlockPosix(writable, executable, size);
             PosixClose(fd);
         }
-
-        Trace.TraceInformation($"Info: Using NO_RWX mode, rx ptr: 0x{executable:x}, rw ptr: 0x{writable:x}, offset: {executableOffset}");
-        return writable != PosixFailed;
     }

     private static void ReleaseJitBlockPosix(nuint writableAddress, nuint executableAddress, nuint size)
     {
-        PosixUnmap(executableAddress, size);
+        if (writableAddress != 0 && writableAddress != PosixFailed)
+            PosixUnmap(writableAddress, size);
+        if (executableAddress != 0 && executableAddress != PosixFailed && executableAddress != writableAddress)
+            PosixUnmap(executableAddress, size);
     }

     private static void SetJitExecutablePosix(nuint address, nuint size, bool enabled)
```

- [ ] **15.2 — P0 · après 15.1 · relâcher précisément les vues du DSP.** Le DSP x64 libère désormais les adresses RW et RX obtenues, puis remet la base et le décalage à zéro. Deux sessions Debug Windows x64 sous SH4_NO_RWX_PAGES ont exécuté un programme DSP actif avec décalage RX non nul et confirmé la remise à zéro des deux champs du cache à la fermeture. Le comptage des régions Windows et la coexistence des trois caches actifs restent à vérifier. `AicaDsp.TerminateX64` transmet l’adresse déclarée et le tampon écrivable, alors que le mapping choisi par Windows peut se trouver ailleurs. Appliquer le diff en même temps que 13.4. Arrêter le thread propriétaire avant l’unmap, libérer l’unwind qui référence le code avant les vues, conserver la réservation statique lorsque le chemin à vue unique la réemploie. Tester initialisation/fermeture du DSP avec ARM7 et SH-4 encore utilisables, puis second démarrage et profilage des trois plages. [DSP x64 Flycast][dspx].

```diff
diff --git a/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.X64.cs b/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.X64.cs
--- a/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.X64.cs
+++ b/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaDsp.X64.cs
@@ -375,12 +375,14 @@
     {
 #if SH4_NO_RWX_PAGES
         if (_x64CodeBuffer != 0)
-            Sh4VirtualMemory.ReleaseJitBlock(X64DeclaredCodeBuffer.Value, _x64CodeBuffer, X64CodeBufferSize);
+            Sh4VirtualMemory.ReleaseJitBlock(_x64CodeBuffer,
+                unchecked(_x64CodeBuffer + (nuint)_x64ExecutableOffset), X64CodeBufferSize);
 #else
         if (_x64CodeBuffer != 0 && _x64CodeBuffer != X64DeclaredCodeBuffer.Value)
             Sh4VirtualMemory.ReleaseJitBlock(_x64CodeBuffer, X64CodeBufferSize);
 #endif
         _x64CodeBuffer = 0;
+        _x64ExecutableOffset = 0;
     }

     internal static void RunStepX64() => ((delegate* unmanaged<void>)_x64CodeBuffer)();
```

## 16. Génération x64 et code hôte des blocs chauds

- [ ] **16.1 — P1 · réalisation de 11.2 · prochaine utilisation en SSA.** Appliquer le diff à l’allocateur. Construire l’index au premier candidat à l’éviction permet de ne rien allouer pour ce calcul sur un bloc sans pression. Il couvre aussi les paires si `_maxVectorSize==2`. La décision sur une écriture visible, une sortie MMU ou un usage vectoriel reste celle de `NeedsWriteBack`. Garder son parcours d’origine jusqu’à ce qu’un profil démontre des requêtes réellement répétées avec la même définition. Mesurer la compilation froide séparément du régime établi, comparer la suite de registres victimes, les spills, les octets x64 et les allocations avec le même corpus de blocs. [Algorithme Flycast][reg] · [passes SHIL][ssa].

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaRegisterAllocator.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaRegisterAllocator.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaRegisterAllocator.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaRegisterAllocator.cs
@@ -16,6 +16,7 @@
     private readonly List<Sh4Register> _pendingFlushes = [];
     private readonly SortedDictionary<Sh4Register, Allocation> _allocations = [];
     private readonly int _maxVectorSize = allocateVectorPairs ? 2 : 1;
+    private Dictionary<(Sh4Register Register, ushort Version), List<int>>? _scalarUses;
     private int _operationIndex;
     private bool _finalOperationEnded;
     private bool _fastForwarding;
@@ -25,6 +26,7 @@
     {
         _block = block;
         new Sh4SsaOptimizer(block).AddVersionPass();
+        _scalarUses = null;

         Sh4HostRuntime.Verify(_hostGeneralRegisters.Count == 0);
         foreach (int register in generalRegisters)
@@ -171,6 +173,7 @@

     internal void Cleanup()
     {
+        _scalarUses = null;
         Sh4HostRuntime.Verify(_finalOperationEnded || _block.Opcodes.Count == 0);
         _finalOperationEnded = false;
         FlushAllRegisters(hard: true);
@@ -339,6 +342,44 @@
         }
     }

+    private int FindNextScalarUse(Sh4Register register, ushort version, int firstAllowed)
+    {
+        if (_scalarUses is null)
+        {
+            var uses = new Dictionary<(Sh4Register Register, ushort Version), List<int>>();
+            for (int i = 0; i < _block.Opcodes.Count; i++)
+            {
+                var op = _block.Opcodes[i];
+                AddUses(op.Source1, i, uses);
+                AddUses(op.Source2, i, uses);
+                AddUses(op.Source3, i, uses);
+            }
+            _scalarUses = uses;
+        }
+
+        if (!_scalarUses.TryGetValue((register, version), out var indices))
+            return -1;
+        int position = indices.BinarySearch(firstAllowed);
+        if (position < 0)
+            position = ~position;
+        return position < indices.Count ? indices[position] : -1;
+    }
+
+    private void AddUses(Sh4ShilParameter parameter, int index,
+        Dictionary<(Sh4Register Register, ushort Version), List<int>> uses)
+    {
+        if (!parameter.IsRegister || parameter.Count > _maxVectorSize)
+            return;
+        for (int lane = 0; lane < parameter.Count; lane++)
+        {
+            var key = (parameter.Register + lane, parameter.GetVersion(lane));
+            if (!uses.TryGetValue(key, out var indices))
+                uses.Add(key, indices = new List<int>());
+            if (indices.Count == 0 || indices[^1] != index)
+                indices.Add(index);
+        }
+    }
+
     private void SpillRegister(bool floating, bool source)
     {
         var spilled = NoReg;
@@ -349,15 +390,7 @@
                     || DefinesRegister(_block.Opcodes[_operationIndex], register, vector: false))
                 continue;

-            int firstUse = -1;
-            for (int i = _operationIndex + (source ? 0 : 1); i < _block.Opcodes.Count; i++)
-            {
-                if (UsesRegister(_block.Opcodes[i], register, allocation.Version, vector: false))
-                {
-                    firstUse = i;
-                    break;
-                }
-            }
+            int firstUse = FindNextScalarUse(register, allocation.Version, _operationIndex + (source ? 0 : 1));
             if (firstUse == -1)
             {
                 latestUse = -1;
```

- [ ] **16.2 — P0 · réalisation de 7.1 · quatre surcharges Vulkan, normal et OIT.** Appliquer ce patch aux trois fichiers. `Mask` distingue le volume modificateur et les bindings réellement utilisés ; le layout d’image est imposé à `ShaderReadOnlyOptimal` à ces quatre points, `DstArrayElement` vaut zéro et les types sont imposés par leur numéro. Les deux managers conservent leurs pools et leurs invalidations distincts. L’identité couvre le second sampler en OIT et les bornes UBO, y compris si plusieurs polygones partagent `polyNumber`. Garder les ressources référencées vivantes jusqu’à la fence de leur lot. Le remplacement supprime l’identité par adresse managée et peut mutualiser les sets réellement identiques ; le calcul des samplers et de la clé peut coûter davantage en cas de hit. Tester les deux backends Vulkan et les deux catégories de volume, un GC compactant entre les binds, une nouvelle génération de buffer et deux polygones à offsets différents. Consigner les misses, mises à jour Vulkan et image des deux passes. Si le coût du hash domine, conserver la correction d’identité et comparer séparément sa représentation. [Descripteurs Flycast][vkdesc] · [Vulkan][vkspec].

```diff
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs
@@ -12,6 +12,22 @@
     DescriptorSet Set, uint Binding, uint ArrayElement, DescriptorType Type,
     DescriptorImageInfo? Image, DescriptorBufferInfo? Buffer);

+internal readonly record struct PvrVulkanPolySetKey(byte Mask, ulong Sampler0, ulong View0, ulong Sampler1,
+    ulong View1, ulong VertexBuffer, ulong VertexOffset, ulong VertexRange,
+    ulong LightBuffer, ulong LightOffset, ulong LightRange)
+{
+    internal static PvrVulkanPolySetKey Create(bool modifier, DescriptorImageInfo? image0,
+        DescriptorImageInfo? image1, DescriptorBufferInfo? vertex, DescriptorBufferInfo? light)
+    {
+        byte mask = (byte)((modifier ? 16 : 0) | (image0.HasValue ? 1 : 0) | (image1.HasValue ? 2 : 0)
+            | (vertex.HasValue ? 4 : 0) | (light.HasValue ? 8 : 0));
+        return new(mask, image0?.Sampler.Handle ?? 0, image0?.ImageView.Handle ?? 0,
+            image1?.Sampler.Handle ?? 0, image1?.ImageView.Handle ?? 0,
+            vertex?.Buffer.Handle ?? 0, vertex?.Offset ?? 0, vertex?.Range ?? 0,
+            light?.Buffer.Handle ?? 0, light?.Offset ?? 0, light?.Range ?? 0);
+    }
+}
+
 internal sealed unsafe class PvrVulkanDevice(Device handle) : IDisposable
 {
     internal Device Handle { get; private set; } = handle;
@@ -131,6 +147,22 @@
             PvrVk.ResultCheck(Api.FreeDescriptorSets(Handle, pool, 1, &value), "FreeDescriptorSets")));
     }

+    internal void WritePolySet(DescriptorSet set, DescriptorImageInfo? image0, DescriptorImageInfo? image1,
+        DescriptorBufferInfo? vertex, DescriptorBufferInfo? light)
+    {
+        Span<PvrVulkanDescriptorWrite> writes = stackalloc PvrVulkanDescriptorWrite[4];
+        int count = 0;
+        if (image0.HasValue)
+            writes[count++] = new(set, 0, 0, DescriptorType.CombinedImageSampler, image0, null);
+        if (image1.HasValue)
+            writes[count++] = new(set, 1, 0, DescriptorType.CombinedImageSampler, image1, null);
+        if (vertex.HasValue)
+            writes[count++] = new(set, 2, 0, DescriptorType.UniformBuffer, null, vertex);
+        if (light.HasValue)
+            writes[count++] = new(set, 3, 0, DescriptorType.UniformBuffer, null, light);
+        UpdateDescriptorSets(writes[..count]);
+    }
+
     internal void UpdateDescriptorSets(ReadOnlySpan<PvrVulkanDescriptorWrite> updates)
     {
         if (updates.IsEmpty)
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanPipeline.Contracts.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanPipeline.Contracts.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanPipeline.Contracts.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanPipeline.Contracts.cs
@@ -1,7 +1,6 @@
 using VkRenderPass = Silk.NET.Vulkan.RenderPass;
 using System;
 using System.Collections.Generic;
-using System.Runtime.CompilerServices;
 using System.Runtime.InteropServices;
 using Silk.NET.Vulkan;
 using Buffer = Silk.NET.Vulkan.Buffer;
@@ -52,35 +51,24 @@
     internal void BindPerPolyDescriptorSets(CommandBuffer commandBuffer, in PolyParam poly, int polyNumber,
         Buffer buffer, ulong uniformOffset, ulong lightOffset, bool punchThrough)
     {
-        nuint key = (nuint)Unsafe.AsPointer(ref Unsafe.AsRef(in poly));
-        if (!_perPolyDescSets.TryGetValue(key, out DescriptorSet set))
+        DescriptorImageInfo? image0 = null;
+        DescriptorImageInfo? image1 = null;
+        if (poly.Texture != null)
+            image0 = new DescriptorImageInfo(_samplerManager!.GetSampler(poly, punchThrough),
+                ((PvrVulkanTexture)poly.Texture).GetReadOnlyImageView(), ImageLayout.ShaderReadOnlyOptimal);
+        DescriptorBufferInfo? vertex = null;
+        DescriptorBufferInfo? light = null;
+        if (poly.IsNaomi2())
         {
-            set = _perPolyAlloc.Alloc();
-            Span<PvrVulkanDescriptorWrite> writes = stackalloc PvrVulkanDescriptorWrite[3];
-            int writeCount = 0;
-            if (poly.Texture != null)
-            {
-                DescriptorImageInfo image = new(_samplerManager!.GetSampler(poly, punchThrough),
-                    ((PvrVulkanTexture)poly.Texture).GetReadOnlyImageView(), ImageLayout.ShaderReadOnlyOptimal);
-                writes[writeCount++] = new(set, 0, 0, DescriptorType.CombinedImageSampler, image, null);
-            }
-            if (poly.IsNaomi2())
-            {
-                uint alignment = (uint)GetContext().GetUniformBufferAlignment();
-                uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
-                ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
-                writes[writeCount++] = new(set, 2, 0, DescriptorType.UniformBuffer, null,
-                    new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size));
-
-                size = (uint)sizeof(N2LightModel);
-                stride = size + PvrVulkanUtilities.Align(size, alignment);
-                writes[writeCount++] = new(set, 3, 0, DescriptorType.UniformBuffer, null,
-                    new DescriptorBufferInfo(buffer, lightOffset + (ulong)poly.LightModel * stride, size));
-            }
-            GetContext().GetDevice().UpdateDescriptorSets(writes[..writeCount]);
-            _perPolyDescSets[key] = set;
+            uint alignment = (uint)GetContext().GetUniformBufferAlignment();
+            uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
+            ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
+            vertex = new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size);
+            size = (uint)sizeof(N2LightModel);
+            stride = size + PvrVulkanUtilities.Align(size, alignment);
+            light = new DescriptorBufferInfo(buffer, lightOffset + (ulong)poly.LightModel * stride, size);
         }
-        GetContext().Api.CmdBindDescriptorSets(commandBuffer, PipelineBindPoint.Graphics, _pipelineLayout, 1, 1, &set, 0, null);
+        BindPolySet(commandBuffer, false, image0, image1, vertex, light);
     }

     internal void BindPerPolyDescriptorSets(CommandBuffer commandBuffer, in ModifierVolumeParam modifier, int polyNumber,
@@ -88,18 +76,22 @@
     {
         if (!modifier.IsNaomi2())
             return;
+        uint alignment = (uint)GetContext().GetUniformBufferAlignment();
+        uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
+        ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
+        var vertex = new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size);
+        BindPolySet(commandBuffer, true, null, null, vertex, null);
+    }

-        nuint key = (nuint)Unsafe.AsPointer(ref Unsafe.AsRef(in modifier));
+    private void BindPolySet(CommandBuffer commandBuffer, bool modifier, DescriptorImageInfo? image0,
+        DescriptorImageInfo? image1, DescriptorBufferInfo? vertex, DescriptorBufferInfo? light)
+    {
+        var key = PvrVulkanPolySetKey.Create(modifier, image0, image1, vertex, light);
         if (!_perPolyDescSets.TryGetValue(key, out DescriptorSet set))
         {
             set = _perPolyAlloc.Alloc();
-            uint alignment = (uint)GetContext().GetUniformBufferAlignment();
-            uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
-            ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
-            PvrVulkanDescriptorWrite write = new(set, 2, 0, DescriptorType.UniformBuffer, null,
-                new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size));
-            GetContext().GetDevice().UpdateDescriptorSets([write]);
-            _perPolyDescSets[key] = set;
+            GetContext().GetDevice().WritePolySet(set, image0, image1, vertex, light);
+            _perPolyDescSets.Add(key, set);
         }
         GetContext().Api.CmdBindDescriptorSets(commandBuffer, PipelineBindPoint.Graphics, _pipelineLayout, 1, 1, &set, 0, null);
     }
@@ -135,7 +127,7 @@
     private readonly PvrVulkanDescriptorSets _perFrameAlloc = new();
     private readonly PvrVulkanDescriptorSets _perPolyAlloc = new();
     private DescriptorSet _perFrameDescSet;
-    private readonly Dictionary<nuint, DescriptorSet> _perPolyDescSets = [];
+    private readonly Dictionary<PvrVulkanPolySetKey, DescriptorSet> _perPolyDescSets = [];
     private PvrVulkanSamplerManager? _samplerManager;
 }

diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanOitPipeline.Contracts.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanOitPipeline.Contracts.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanOitPipeline.Contracts.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanOitPipeline.Contracts.cs
@@ -1,5 +1,4 @@
 using System.Numerics;
-using System.Runtime.CompilerServices;
 using System.Runtime.InteropServices;
 using Silk.NET.Vulkan;
 using Buffer = Silk.NET.Vulkan.Buffer;
@@ -113,42 +112,27 @@
     internal void BindPerPolyDescriptorSets(CommandBuffer commandBuffer, in PolyParam poly, int polyNumber, Buffer buffer,
         ulong uniformOffset, ulong lightOffset, bool punchThrough)
     {
-        nuint key = (nuint)Unsafe.AsPointer(ref Unsafe.AsRef(in poly));
-        if (!_perPolyDescSets.TryGetValue(key, out DescriptorSet set))
+        DescriptorImageInfo? image0 = null;
+        DescriptorImageInfo? image1 = null;
+        if (poly.Texture != null)
+            image0 = new DescriptorImageInfo(_samplerManager!.GetSampler(poly, punchThrough, false),
+                ((PvrVulkanTexture)poly.Texture).GetReadOnlyImageView(), ImageLayout.ShaderReadOnlyOptimal);
+        if (poly.Texture1 != null)
+            image1 = new DescriptorImageInfo(_samplerManager!.GetSampler(poly, punchThrough, true),
+                ((PvrVulkanTexture)poly.Texture1).GetReadOnlyImageView(), ImageLayout.ShaderReadOnlyOptimal);
+        DescriptorBufferInfo? vertex = null;
+        DescriptorBufferInfo? light = null;
+        if (poly.IsNaomi2())
         {
-            set = _perPolyAlloc.Alloc();
-            Span<PvrVulkanDescriptorWrite> writes = stackalloc PvrVulkanDescriptorWrite[4];
-            int writeCount = 0;
-            if (poly.Texture != null)
-            {
-                DescriptorImageInfo image = new(_samplerManager!.GetSampler(poly, punchThrough, false),
-                    ((PvrVulkanTexture)poly.Texture).GetReadOnlyImageView(), ImageLayout.ShaderReadOnlyOptimal);
-                writes[writeCount++] = new(set, 0, 0, DescriptorType.CombinedImageSampler, image, null);
-            }
-            if (poly.Texture1 != null)
-            {
-                DescriptorImageInfo image = new(_samplerManager!.GetSampler(poly, punchThrough, true),
-                    ((PvrVulkanTexture)poly.Texture1).GetReadOnlyImageView(), ImageLayout.ShaderReadOnlyOptimal);
-                writes[writeCount++] = new(set, 1, 0, DescriptorType.CombinedImageSampler, image, null);
-            }
-            if (poly.IsNaomi2())
-            {
-                uint alignment = (uint)GetContext().GetUniformBufferAlignment();
-                uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
-                ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
-                writes[writeCount++] = new(set, 2, 0, DescriptorType.UniformBuffer, null,
-                    new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size));
-
-                size = (uint)sizeof(N2LightModel);
-                stride = size + PvrVulkanUtilities.Align(size, alignment);
-                writes[writeCount++] = new(set, 3, 0, DescriptorType.UniformBuffer, null,
-                    new DescriptorBufferInfo(buffer, lightOffset + (ulong)poly.LightModel * stride, size));
-            }
-
-            GetContext().GetDevice().UpdateDescriptorSets(writes[..writeCount]);
-            _perPolyDescSets[key] = set;
+            uint alignment = (uint)GetContext().GetUniformBufferAlignment();
+            uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
+            ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
+            vertex = new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size);
+            size = (uint)sizeof(N2LightModel);
+            stride = size + PvrVulkanUtilities.Align(size, alignment);
+            light = new DescriptorBufferInfo(buffer, lightOffset + (ulong)poly.LightModel * stride, size);
         }
-        GetContext().Api.CmdBindDescriptorSets(commandBuffer, PipelineBindPoint.Graphics, _pipelineLayout, 1, 1, &set, 0, null);
+        BindPolySet(commandBuffer, false, image0, image1, vertex, light);
     }

     internal void BindPerPolyDescriptorSets(CommandBuffer commandBuffer, in ModifierVolumeParam volume, int polyNumber,
@@ -156,17 +140,22 @@
     {
         if (!volume.IsNaomi2())
             return;
-        nuint key = (nuint)Unsafe.AsPointer(ref Unsafe.AsRef(in volume));
+        uint alignment = (uint)GetContext().GetUniformBufferAlignment();
+        uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
+        ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
+        var vertex = new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size);
+        BindPolySet(commandBuffer, true, null, null, vertex, null);
+    }
+
+    private void BindPolySet(CommandBuffer commandBuffer, bool modifier, DescriptorImageInfo? image0,
+        DescriptorImageInfo? image1, DescriptorBufferInfo? vertex, DescriptorBufferInfo? light)
+    {
+        var key = PvrVulkanPolySetKey.Create(modifier, image0, image1, vertex, light);
         if (!_perPolyDescSets.TryGetValue(key, out DescriptorSet set))
         {
             set = _perPolyAlloc.Alloc();
-            uint alignment = (uint)GetContext().GetUniformBufferAlignment();
-            uint size = (uint)sizeof(PvrVulkanN2VertexShaderUniforms);
-            ulong stride = size + PvrVulkanUtilities.Align(size, alignment);
-            PvrVulkanDescriptorWrite write = new(set, 2, 0, DescriptorType.UniformBuffer, null,
-                new DescriptorBufferInfo(buffer, uniformOffset + (ulong)polyNumber * stride, size));
-            GetContext().GetDevice().UpdateDescriptorSets([write]);
-            _perPolyDescSets[key] = set;
+            GetContext().GetDevice().WritePolySet(set, image0, image1, vertex, light);
+            _perPolyDescSets.Add(key, set);
         }
         GetContext().Api.CmdBindDescriptorSets(commandBuffer, PipelineBindPoint.Graphics, _pipelineLayout, 1, 1, &set, 0, null);
     }
@@ -209,7 +198,7 @@
     private readonly PvrVulkanDescriptorSets _perPolyAlloc = new();
     private readonly PvrVulkanDescriptorSets _colorInputAlloc = new();
     private DescriptorSet _perFrameDescSet;
-    private readonly Dictionary<nuint, DescriptorSet> _perPolyDescSets = [];
+    private readonly Dictionary<PvrVulkanPolySetKey, DescriptorSet> _perPolyDescSets = [];
     private PvrVulkanSamplerManager? _samplerManager;
 }

```

- [ ] **16.3 — P1 · candidat de 11.4 · lecture RAM variable sur l’hôte de référence.** Le patch ci-dessous spécialise exactement le `shop_readm` 32 bits de Windows x64 lorsqu’il utiliserait déjà le stub natif rapide. `space.RamBase` est la base de l’espace physique mappé et l’aire RAM commence à `0x0c000000`. `R9` est temporaire dans les pools x64 actuels ; le gel de la base dure jusqu’au retrait du bloc. L’adresse initiale reste dans `CallRegisters[0]`. La traduction existante, la mise à jour des compteurs et l’écriture finale de la destination restent à leur emplacement. Le chemin lent garde son call modifiable et la reprise de faute. Une lecture située dans une zone gardée par un futur mécanisme de surveillance RML devra rester sur ce chemin ; invalider les blocs existants à l’armement de ce mécanisme ou à une modification du mapping. Une session de pas à pas doit purger les blocs optimisés avant la reprise. Avant adoption analyser les deux blocs chauds sur Sonic et Taxi 2 : le gain d’un call/ret local peut être inférieur au coût des gardes. Examiner le code émis et appliquer les vecteurs de 11.4. Cette variante ne revendique aucune économie de transition CLR sur le cas où le stub est déjà entièrement natif. [Flycast x64][x64] · [adressage SH-4][memory].

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
@@ -174,7 +174,7 @@
                         }
                         GenerateMmuLookup(block, op, 0);
                         int size = SizeIndex(op.Size);
-                        GenerateCall(Sh4X64Recompiler.MemoryHandlers[(int)(optimize ? Sh4X64Recompiler.MemoryType.Fast : Sh4X64Recompiler.MemoryType.Slow), size, 0], Context.Mmu.Enabled);
+                        EmitVariableRead(size, optimize);
                         if (!AllocateFloatPairs && size == (int)Sh4X64Recompiler.MemorySize.S64)
                         {
                             Address(Rcx, ParameterAddress(op.Destination));
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs
@@ -87,6 +87,46 @@
 #endif
     }

+    private void EmitVariableRead(int size, bool optimize)
+    {
+        var type = optimize ? Sh4X64Recompiler.MemoryType.Fast : Sh4X64Recompiler.MemoryType.Slow;
+        nuint handler = Sh4X64Recompiler.MemoryHandlers[(int)type, size, 0];
+#if !SH4_STRICT_MODE
+        var space = Sh4RecompilerDriver.Current.AddressSpace;
+        if (optimize && size == (int)Sh4X64Recompiler.MemorySize.S32 && OperatingSystem.IsWindows()
+                && space.VirtualMemoryEnabled && !Context.Mmu.Enabled && !System.Diagnostics.Debugger.IsAttached)
+        {
+            // Le premier argument reste intact pour la voie lente.
+            var arg = CallRegisters[0];
+            Address(Rax, Context.Mmu.EnabledAddress);
+            Emitter.BinaryMemoryImmediate(X64Arithmetic.Compare, 0, Rax, 0, Byte);
+            int mmuOn = Emitter.ReserveJump(X64Condition.NotZero);
+            Emitter.TestImmediate(3, arg, Dword);
+            int unaligned = Emitter.ReserveJump(X64Condition.NotZero);
+            Emitter.Move(arg, R9, Dword);
+            Emitter.BinaryImmediate(X64Arithmetic.Subtract, unchecked((int)0x8c000000u), R9, Dword);
+            Emitter.BinaryImmediate(X64Arithmetic.Compare, 0x03fffffc, R9, Dword);
+            int outside = Emitter.ReserveJump(X64Condition.Above);
+            Emitter.BinaryImmediate(X64Arithmetic.And, unchecked((int)space.RamMask), R9, Dword);
+            Emitter.BinaryImmediate(X64Arithmetic.Compare, checked((int)(space.RamSize - 4)), R9, Dword);
+            int wraps = Emitter.ReserveJump(X64Condition.Above);
+            Address(Rax, space.RamBase + 0x0c000000u);
+            Emitter.LoadIndexed(Rax, R9, 0, 0, Rax, Dword);
+            int done = Emitter.ReserveJump();
+
+            int slow = Emitter.Position;
+            Emitter.PatchJump(mmuOn, slow);
+            Emitter.PatchJump(unaligned, slow);
+            Emitter.PatchJump(outside, slow);
+            Emitter.PatchJump(wraps, slow);
+            GenerateCall(handler, Context.Mmu.Enabled);
+            Emitter.PatchJump(done, Emitter.Position);
+            return;
+        }
+#endif
+        GenerateCall(handler, Context.Mmu.Enabled);
+    }
+
     private bool GenerateReadMemoryImmediate(Sh4ShilOpcode op, Sh4RuntimeBlockInfo block)
     {
         if (!op.Source1.IsImmediate)
```

- [ ] **16.4 — P1 · réalisation conservatrice de 11.5 · comparaison finale et branche conditionnelle prise.** Ici la condition doit provenir de la toute dernière opération SHIL sur `reg_sr_T`. Le générateur examiné finit alors par `SETcc` et `MOVZX` ; `WriteBackRegister/WriteBackFloat` et le chargement de l’adresse du PC produisent des déplacements qui préservent EFLAGS. Si ces méthodes commencent à émettre une instruction altérant les flags, désactiver ce raccourci jusqu’à révision de son prédicat. Le bit de T reste matériellement disponible. L’inversion `^ 1` correspond aux paires complémentaires déjà définies dans l’enum `X64Condition`. Les branches dont le slot capture T, les comparaisons flottantes et les appels canoniques restent sur leur émission antérieure. Le seul site relogeable appartient à `Branch`. Quand il est invalidé, `Relink` met le déplacement à zéro et reprend au chargement FPCB déjà présent après le saut. Ni entrée/sortie de cache ni IRQ ne sont déplacées. Tester les six comparaisons en pris/non pris, compte signé/non signé, T capturé avant slot, auto-boucle, DMA sur la cible et expiration du budget sur la branche prise. Comparer les désassemblages et les scènes de 11.5, avec les deux transformations actives ensemble. [Générateur x64 Flycast][x64] · [gestion des liens nullDC][nullbm].

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
@@ -306,6 +306,21 @@
                 break;
             case BET_Cond_0:
             case BET_Cond_1:
+                if (optimize && !block.Temporary && !Context.Mmu.Enabled && !Debugger.IsAttached
+                    && TryGetFinalCondition(block, out var trueCondition))
+                {
+                    bool branchOnTrue = block.BlockType == BET_Cond_1;
+                    X64Condition skip = branchOnTrue ? (X64Condition)((int)trueCondition ^ 1) : trueCondition;
+                    int fallthrough = Emitter.ReserveJump(skip);
+                    Store(Rax, block.BranchAddress);
+                    EmitStaticBlockChain(block);
+                    int exhausted = Emitter.ReserveJump();
+                    Emitter.PatchJump(fallthrough, Emitter.Position);
+                    Address(Rax, Context.NativeAddress + Sh4ContextLayout.Pc);
+                    Store(Rax, block.NextAddress);
+                    Emitter.PatchJump(exhausted, Emitter.Position);
+                    break;
+                }
                 Store(Rax, block.NextAddress);
                 if (block.HasConditionalJump)
                     Address(Rdx, Context.NativeAddress + Sh4ContextLayout.DynamicPc);
@@ -350,6 +365,31 @@
         block.Branch?.AddRef(block);
     }

+    private static bool TryGetFinalCondition(Sh4RuntimeBlockInfo block, out X64Condition whenTrue)
+    {
+        whenTrue = default;
+#if CANONICAL_TEST
+        return false;
+#else
+        if (block.HasConditionalJump || block.Opcodes.Count == 0)
+            return false;
+        var last = block.Opcodes[^1];
+        if (!last.Destination.IsRegister || last.Destination.Register != Sh4Register.reg_sr_T
+            || last.Destination.Count != 1 || !last.Destination2.IsNull || last.DelaySlot)
+            return false;
+        switch (last.Operation)
+        {
+            case shop_test:
+            case shop_seteq: whenTrue = X64Condition.Zero; return true;
+            case shop_setge: whenTrue = X64Condition.GreaterOrEqual; return true;
+            case shop_setgt: whenTrue = X64Condition.Greater; return true;
+            case shop_setae: whenTrue = X64Condition.NoCarry; return true;
+            case shop_setab: whenTrue = X64Condition.Above; return true;
+            default: return false;
+        }
+#endif
+    }
+
     private void EmitStaticBlockChain(Sh4RuntimeBlockInfo block)
     {
         Emitter.BinaryMemoryImmediate(X64Arithmetic.Compare, 0, R15, (int)Sh4ContextLayout.CycleCounter, Dword);
```

- [ ] **16.5 — P1 · réalisation partielle de 11.7 · registres flottants System V.** Implémenté, y compris les épilogues de garde FPU. Huit cas Debug passent sous Windows. Exécution du chemin System V et vérification de son unwind en attente. `Sh4X64Recompiler.XmmSave` est un tableau statique partagé que le code émis vise en RIP-relatif. Une entrée imbriquée ou deux exécutions partageant ce contexte de chargement peuvent écraser les quatre sauvegardes. Une isolation par contexte de chargement peut masquer cette situation. Appliquer ce patch aux blocs System V. Les 16 octets du bloc appelant sont au-dessus de son RSP avant `call` ; l’adresse de retour et la pile du callee sont en dessous. `StackAlignment` demeure utilisé par les stubs temporaires de mémoire. Les deux sorties de bloc, normale et chaînée, libèrent exactement `BlockStackSize`. Les pools actuels SysV n’allouent qu’un scalaire 32 bits par XMM et les registres XMM8–11 ont les mêmes masques de liveness. Windows garde les registres non volatils et son shadow space. Tester nested entry, sauvegarde/restauration de chaque XMM vivant, appel à MMU, branche chaînée et traces d’unwind/SysV ; vérifier un alignement de 16 octets avant chaque call. Le champ global `JumpStack` nécessite sa propre discipline d’exclusion ou une isolation par machine avant d’autoriser une réentrée générale du dynarec. [ABI et compilateur Flycast][x64].

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
@@ -26,7 +26,6 @@
     internal static nuint MemoryHandlerStart;
     internal static nuint MemoryHandlerEnd;
     internal static readonly Sh4UnwindInfo Unwinder = new();
-    internal static readonly float[]? XmmSave = OperatingSystem.IsWindows() ? null : GC.AllocateArray<float>(4, pinned: true);

     [UnmanagedCallersOnly]
     internal static void BlockCheckFailed(uint pc) => Sh4RecompilerDriver.Current.OnBlockCheckFailed(pc);
@@ -63,6 +62,7 @@
         ? [Rcx, Rdx, R8, R9] : [Rdi, Rsi, Rdx, Rcx];
     private static readonly int[] CallFloatRegisters = [0, 1, 2, 3];
     private static readonly int StackAlignment = OperatingSystem.IsWindows() ? 0x28 : 8;
+    private static readonly int BlockStackSize = OperatingSystem.IsWindows() ? 0x28 : 0x18;

     private readonly Sh4X64RegisterAllocator _allocator;
     private int _currentOperation;
@@ -84,7 +84,7 @@
     {
         _currentOperation = -1;
         CheckBlock(forceChecks, block);
-        Emitter.AllocateStack(StackAlignment);
+        Emitter.AllocateStack(BlockStackSize);
         int exitBlock = -1;
         if (Context.Mmu.Enabled && block.HasFpuOperation)
         {
@@ -341,7 +341,7 @@
         }
         if (exitBlock >= 0)
             Emitter.PatchJump(exitBlock, Emitter.Position);
-        Emitter.ReleaseStack(StackAlignment);
+        Emitter.ReleaseStack(BlockStackSize);
         Emitter.Return();
         Ready();
         block.Code = WritableCode;
@@ -360,7 +360,7 @@
         int translate = Emitter.ReserveShortJump(X64Condition.NotZero);

         uint target = block.BranchAddress;
-        Emitter.ReleaseStack(StackAlignment);
+        Emitter.ReleaseStack(BlockStackSize);
         if (!block.Temporary && !Context.Mmu.Enabled)
         {
             Sh4RuntimeBlockInfo? successor = Sh4RecompilerDriver.Current.BlockManager.GetBlock(target);
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Registers.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Registers.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Registers.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Registers.cs
@@ -39,26 +39,18 @@
     {
         if (OperatingSystem.IsWindows() || _currentOperation == -1)
             return;
-        fixed (float* save = Sh4X64Recompiler.XmmSave)
-        {
-            if (_allocator.IsMapped(8, _currentOperation)) Emitter.StoreXmmDwordRipRelative(8, ExecutableStart, (nuint)(save + 0));
-            if (_allocator.IsMapped(9, _currentOperation)) Emitter.StoreXmmDwordRipRelative(9, ExecutableStart, (nuint)(save + 1));
-            if (_allocator.IsMapped(10, _currentOperation)) Emitter.StoreXmmDwordRipRelative(10, ExecutableStart, (nuint)(save + 2));
-            if (_allocator.IsMapped(11, _currentOperation)) Emitter.StoreXmmDwordRipRelative(11, ExecutableStart, (nuint)(save + 3));
-        }
+        for (int xmm = 8; xmm <= 11; xmm++)
+            if (_allocator.IsMapped(xmm, _currentOperation))
+                Emitter.StoreXmmDword(xmm, Rsp, (xmm - 8) * sizeof(float));
     }

     private void RestoreXmmRegisters()
     {
         if (OperatingSystem.IsWindows() || _currentOperation == -1)
             return;
-        fixed (float* save = Sh4X64Recompiler.XmmSave)
-        {
-            if (_allocator.IsMapped(8, _currentOperation)) Emitter.LoadXmmDwordRipRelative(8, ExecutableStart, (nuint)(save + 0));
-            if (_allocator.IsMapped(9, _currentOperation)) Emitter.LoadXmmDwordRipRelative(9, ExecutableStart, (nuint)(save + 1));
-            if (_allocator.IsMapped(10, _currentOperation)) Emitter.LoadXmmDwordRipRelative(10, ExecutableStart, (nuint)(save + 2));
-            if (_allocator.IsMapped(11, _currentOperation)) Emitter.LoadXmmDwordRipRelative(11, ExecutableStart, (nuint)(save + 3));
-        }
+        for (int xmm = 8; xmm <= 11; xmm++)
+            if (_allocator.IsMapped(xmm, _currentOperation))
+                Emitter.LoadXmmDword(xmm, Rsp, (xmm - 8) * sizeof(float));
     }

     private void GenerateCall(nuint function, bool skipFloats = false)
```

## 17. Raccordement SegaEmu et validation du rendu cadencé

- [ ] **17.1 — P1 · réalisation de 8.1 · producteur persistant limité à un VBlank.** Dans `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastEmulator.cs`, ajouter les membres ci-dessous dans `DreamcastEmulator`. Le consommateur PVR garde son propre thread et son propre mécanisme de réveil. `Request` donne un seul crédit ; le producteur en consomme exactement un, puis dort jusqu’au suivant. Les compteurs de génération empêchent un réveil de l’ancienne trame de valider la suivante. L’exception du producteur conserve sa pile d’origine. Ce code appartient au mode `ThreadedRendering && VblankPacing`. [Boucle de rendu et signaux Flycast][render].

```csharp
private VblankProducer? _vblankProducer;

private sealed class VblankProducer
{
    private readonly object _gate = new();
    private readonly Action _run;
    private readonly Thread _thread;
    internal readonly Func<bool> IsFinished;
    private long _requested;
    private long _completed;
    private bool _closing;
    private System.Runtime.ExceptionServices.ExceptionDispatchInfo? _failure;

    internal VblankProducer(Action run)
    {
        _run = run;
        IsFinished = () => Finished;
        _thread = new Thread(Consume) { IsBackground = true, Name = "SegaEmu SH-4" };
        _thread.Start();
    }

    internal bool IsProducerThread => Thread.CurrentThread == _thread;
    internal bool Finished => Volatile.Read(ref _completed) == Volatile.Read(ref _requested);

    internal bool Request()
    {
        lock (_gate)
        {
            if (_closing)
                return false;
            _failure?.Throw();
            if (_requested != _completed)
                throw new InvalidOperationException("RunFrame already in progress");
            Volatile.Write(ref _requested, _requested + 1);
            Monitor.PulseAll(_gate);
            return true;
        }
    }

    internal void WaitForCompletion()
    {
        lock (_gate)
        {
            while (_requested != _completed)
                Monitor.Wait(_gate);
            _failure?.Throw();
        }
    }

    private void Consume()
    {
        for (;;)
        {
            long generation;
            bool cancel;
            lock (_gate)
            {
                while (!_closing && _requested == _completed)
                    Monitor.Wait(_gate);
                if (_requested == _completed)
                    return;
                generation = _requested;
                cancel = _closing;
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                if (!cancel)
                    _run();
            }
            catch (Exception error)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
            }
            finally
            {
                lock (_gate)
                {
                    _failure = failure;
                    Volatile.Write(ref _completed, generation);
                    Monitor.PulseAll(_gate);
                }
                PvrMachineLink.WakeRenderConsumer();
            }
        }
    }

    internal void BeginClose()
    {
        lock (_gate)
        {
            _closing = true;
            Monitor.PulseAll(_gate);
        }
    }

    internal void JoinFromOwner() => _thread.Join();
}
```

  1. Dans `Run`, extraire le `try/catch` courant autour de `RunInternal/Ggpo.NextFrame` dans `private void ExecuteStartedRun()`, sans en modifier le corps. Pour le producteur ajouter `RunGrantedVblank()` ci-après. `GetSh4Executor().Run` restaure déjà le mode FPU sur le thread d’exécution. Le verrou court empêche un `Start` de course après un `Stop` concurrent.
  2. Dans `Start`, sur la branche cadencée, affecter `_vblankProducer = new VblankProducer(RunGrantedVblank)` après passage à `State.Running` et avant l’événement Resume. Le propriétaire doit annuler, joindre et dépublier le producteur si une étape ultérieure de `Start` échoue. La branche continue sans cadence garde son `_threadResult` propriétaire. Remplacer `RenderVblankBudget` en entier par la deuxième méthode ci-dessous ; les entrées de rendu de la même machine restent sérialisées comme l’exige déjà le contexte PVR.
  3. Dans `Stop` et dans le `finally` de `Term`, capturer le worker sous `_mutex`, appeler `BeginClose`, basculer l’état, arrêter l’exécuteur et sortir du verrou ; ensuite `CancelEmulationWait` et `WakeRenderConsumer`, puis `JoinFromOwner` dans `finally`. Retirer le champ seulement si sa valeur est toujours ce worker. Joindre avant `UnloadGame.Reset`, le démontage du GPU et `ReleaseAddressSpace`. Un arrêt demandé **depuis le producteur** ne fait que signaler la fin au propriétaire ; le propriétaire de la session exécute la jointure avant tout démontage. Pour une sauvegarde à chaud, finir et drainer le crédit courant depuis le thread de commande existant avant de sérialiser, puis conserver le worker inactif. Un changement de mode utilise la même séquence de fermeture/réouverture que l’arrêt. Tester fermeture avant premier crédit, entre demande et démarrage, pendant une attente RTT, après exception et avec une interruption de l’hôte.
  4. Une demande de trame ne donne jamais implicitement le crédit de la suivante. La fin de `Run` autorise la lecture de l’état invité et de l’audio du budget écoulé ; la consommation de la dernière image et le signal de réutilisation d’une texture ont leur propre séquence aux lots 8–9. Conserver les deux variantes disponibles dans RML et l’option sauvegardée. Le choix reste désactivé par défaut jusqu’aux contrôles de reprise, d’image et de PCM sur jeux. Les essais précédents d’un worker permanent à eux seuls n’établissent pas de gain de FPS.

```csharp
private void RunGrantedVblank()
{
    lock (_mutex)
    {
        if (_state != State.Running)
            return;
        _startTime = Sh4Machine.GetClockCycles();
        if (!_singleStep && _stepRangeTo == 0)
            GetSh4Executor().Start();
    }
    ExecuteStartedRun();
}

private bool RenderVblankBudget()
{
    VblankProducer? producer;
    lock (_mutex)
        producer = _state == State.Running ? _vblankProducer : null;
    if (producer is null || !producer.Request())
        return false;

    Exception? consumerError = null;
    try
    {
        PvrMachineLink.RenderUntilProducerStops(producer.IsFinished);
    }
    catch (Exception error)
    {
        consumerError = error;
        lock (_mutex)
        {
            _state = State.Error;
            GetSh4Executor().Stop();
        }
        PvrMachineLink.CancelEmulationWait();
        throw;
    }
    finally
    {
        try { producer.WaitForCompletion(); }
        catch (Exception workerError) when (consumerError is not null)
        {
            throw new AggregateException(consumerError, workerError);
        }
    }
    return true;
}
```

- [ ] **17.2 — P2 · après 16.2 · descripteur Vulkan unique.** Modifier `PvrVulkanDevice.UpdateDescriptorSets` avec le patch ci-dessous. Le worktree spécialise déjà une image unique. Étendre cette voie au buffer seul et sortir les trois zones temporaires du corps court. La durée de vie des pointeurs s’étend à l’appel synchrone Vulkan. Les mises à jour multiples gardent leur ordre et leur seuil. Tester les cardinalités 0, 1 image, 1 buffer, 2 types mélangés, 16 et 17 avec les diagnostics Vulkan. Comparer les appels driver et la taille de pile JIT en Debug et DebugOptimized. La réduction des allocations relève surtout de la construction des lots au 16.2. Sur Sonic, la baisse rapportée de 104 Mo d’allocations s’accompagnait de 70,22 puis 67,59 FPS en Debug sans OIT. Répéter en paires et examiner le code machine avant toute attribution. [Contrat Vulkan des mises à jour][vkspec].

```diff
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs
@@ -136,23 +136,39 @@
         if (updates.IsEmpty)
             return;

-        if (updates.Length == 1 && updates[0].Image is { } singleImage)
+        if (updates.Length != 1)
         {
-            ref readonly PvrVulkanDescriptorWrite update = ref updates[0];
-            WriteDescriptorSet write = new()
-            {
-                SType = StructureType.WriteDescriptorSet,
-                DstSet = update.Set,
-                DstBinding = update.Binding,
-                DstArrayElement = update.ArrayElement,
-                DescriptorCount = 1,
-                DescriptorType = update.Type,
-                PImageInfo = &singleImage
-            };
-            Api.UpdateDescriptorSets(Handle, 1, &write, 0, null);
+            UpdateDescriptorSetBatch(updates);
             return;
         }

+        ref readonly PvrVulkanDescriptorWrite update = ref updates[0];
+        DescriptorImageInfo image = default;
+        DescriptorBufferInfo buffer = default;
+        WriteDescriptorSet write = new()
+        {
+            SType = StructureType.WriteDescriptorSet,
+            DstSet = update.Set,
+            DstBinding = update.Binding,
+            DstArrayElement = update.ArrayElement,
+            DescriptorCount = 1,
+            DescriptorType = update.Type
+        };
+        if (update.Image is { } imageInfo)
+        {
+            image = imageInfo;
+            write.PImageInfo = &image;
+        }
+        else if (update.Buffer is { } bufferInfo)
+        {
+            buffer = bufferInfo;
+            write.PBufferInfo = &buffer;
+        }
+        Api.UpdateDescriptorSets(Handle, 1, &write, 0, null);
+    }
+
+    private void UpdateDescriptorSetBatch(ReadOnlySpan<PvrVulkanDescriptorWrite> updates)
+    {
         const int stackLimit = 16;
         bool useStack = updates.Length <= stackLimit;
         Span<WriteDescriptorSet> writes = useStack
@@ -167,7 +183,7 @@
         {
             for (int i = 0; i < updates.Length; i++)
             {
-                PvrVulkanDescriptorWrite update = updates[i];
+                ref readonly PvrVulkanDescriptorWrite update = ref updates[i];
                 WriteDescriptorSet write = new()
                 {
                     SType = StructureType.WriteDescriptorSet,
```

## 18. Registres interblocs, branches indirectes et mémoire des blocs SH-4

Ces changements ciblent le générateur x64 du SH-4. Les registres invités doivent être observables au debugger, à la prise d’exception et dans le scheduler. L’ordre global d’intégration figure à la fin du document.

- [ ] **18.1 — P2 · après 11.1, 16.1, 16.4 et 16.5. Transmettre un registre entre deux blocs statiquement chaînés.** `Sh4X64BlockCompiler.Compile` termine par `_allocator.Cleanup()`. `AllocateSource` dans `Sh4.SsaRegisterAllocator.cs` recharge ensuite le registre invité au premier usage du successeur. La suite suivante donne deux entrées au même corps et conserve un contexte consultable sur toutes les sorties. Le choix du premier registre exploitable est déterministe. C’est une extension de l’allocateur local par bloc de Flycast. [Allocateur Flycast][reg] · [codes de sortie x64][x64] · [liaisons et démantèlement nullDC][nullbm].

  1. Modifier `Sh4.X64Recompiler.cs`, classe `Sh4X64RuntimeBlockInfo`. Ajouter `internal Sh4Register CarryGuest = Sh4Register.NoReg; internal uint CarryEntryOffset; internal Sh4Register ExportGuest = Sh4Register.NoReg;`. Les initialiseurs sont propres à chaque compilation. La FPCB continue de publier uniquement l’entrée canonique. Ces trois champs vivent et disparaissent avec le bloc.
  2. Dans `Sh4X64BlockCompiler.Compile`, choisir l’entrée secondaire uniquement si `optimize && !forceChecks && !Context.Mmu.Enabled && !block.Temporary && block.ReadOnly && !block.HasFpuOperation`. Exiger une première opération `mov32/add/sub/and/or/xor` ayant pour `Source1` un GPR simple R8 à R14. Ces registres échappent au changement de banque R0–R7. Écarter un bloc sans SHIL et le pas à pas. Juste avant `CheckBlock`, émettre à l’entrée canonique `Emitter.Load(R15, (int)Sh4Shil.GetRegisterOffset(guest), R10, Dword);`, puis enregistrer `CarryEntryOffset = (uint)Emitter.Position`. Les deux entrées exécutent le prologue, la soustraction des cycles et le corps une fois. Le registre de transit R10 est hors des deux pools. Dans `PreloadRegister`, **au premier chargement seulement** pour ce GPR, si `_currentOperation == 0` et le préchargement de transit est armé, émettre `Emitter.Move(R10, host, Dword)`, désarmer ce booléen et retourner. Tout autre preload conserve le corps actuel. Avec ce prédicat, le prologue choisi n’émet aucun appel ayant le droit de détruire R10. Une garde ajoutée à ce prologue devra respecter cette propriété.
  3. Ajouter à `Sh4SsaRegisterAllocator` l’accesseur ci-dessous. Juste après le dernier `EndOperation`, avant `Cleanup`, l’allocateur connaît encore l’emplacement final des GPR. Pour une branche statique directe sur un successeur déjà résident, dont `VirtualAddress` est la cible exacte et `CarryGuest` valide, capturer son numéro hôte via cet accesseur. Garder la référence au successeur de cette observation jusqu’à l’émission du lien, puis la libérer dans `finally`. Si le lien est absent ou la capture échoue, émettre le lien canonique actuel. Les writebacks existants restent exécutés.

```csharp
internal bool TryGetExitGeneral(Sh4Register guest, out int host)
{
    if (guest is >= Sh4Register.reg_r8 and <= Sh4Register.reg_r14 &&
        _allocations.TryGetValue(guest, out Allocation? value) &&
        !_pendingFlushes.Contains(guest))
    {
        host = value.HostRegister;
        return true;
    }
    host = -1;
    return false;
}
```

  4. Dans `EmitStaticBlockChain`, sur le seul chemin des gardes réussies, après `Cleanup` et avant le saut, émettre `Emitter.Move((X64Register)host, R10, Dword)`. Ecrire `ExportGuest` dans le prédécesseur. Choisir `target.Code + target.CarryEntryOffset` si les identités de registre correspondent, `target.Code` autrement. Appliquer le **même** choix dans `Relink` pour les recalculs. En double mapping, calculer les adresses de saut entre vues RX et écrire le déplacement dans la vue RW selon 15.1. Une invalidation met le déplacement à zéro et reprend sur la FPCB canonique. Les appels dynamiques, les entrées debugger, le repli et les arêtes conditionnelles de 16.4 prennent d’abord l’entrée canonique. Aucun état de registre n’est consommé sur un saut qui ne le fournit pas.
  5. Garder la matérialisation des valeurs sales. Enlever une écriture du prédécesseur nécessiterait de la restaurer sur **chaque** sortie, y compris en cas de lien invalidé. La variante livrable ici supprime un rechargement sur l’arête et remplace ce rechargement par des transferts registre-registre. Comparer les désassemblages des deux blocs, le coût des entrées génériques, des boucles monomorphes et des appels mêlés. Tester IRQ à la frontière, invalidation de la cible, reprise après savestate, cible atteinte depuis deux prédécesseurs dont un canonique, sortie par le debugger et plusieurs tours de boucle. À chaque sortie, tous les registres et cycles doivent égaler la référence. Si aucun couple éligible ne figure parmi les blocs chauds, ne pas déployer cette spécialisation.

  6. Pour deux valeurs simultanées, dans `Sh4.X64Recompiler.Registers.cs/PreloadRegister` et `Sh4.X64Recompiler.cs/Compile`, étendre les trois champs ci-dessus à deux paires fixes, sans liste par exécution. Prendre `Source1` puis `Source2` de la **première** opération admissible, dédupliquer les GPR R8–R14 et exclure `Source2` si une autre opération précède son premier usage. Affecter R10D au premier, R11D au second. Ces registres ne figurent pas dans `Sh4.X64RegisterAllocator.cs`, pools Windows ou System V. L’entrée canonique charge les deux, l’entrée secondaire saute **les deux** chargements. À la sortie, sélectionner cette entrée seulement si `TryGetExitGeneral` a fourni les deux hôtes dans le bon ordre et si la cible conserve exactement ces deux numéros invités. Sinon garder l’entrée canonique. Émettre les deux transferts de hôtes alloués vers R10D/R11D après les gardes et après tout appel, puis le saut direct. Le successeur les consomme lors des deux `PreloadRegister` de `BeginOperation(0)` avant la traduction de l’instruction. Pour une seule valeur, garder la version à un registre du point 2. Interdire cette entrée lors d’un shim de traduction MMU qui utilise R10/R11. Vérifier en désassemblage les arêtes A→B et C→B si seul A fournit la paire, puis un successeur invalidé et recompilé avec ses opérandes inversés. Le désarmement du transit par opérande doit être visible dans le test. Aucune valeur uniquement en registre ne traverse une exception ou un retour au code géré.

- [ ] **18.2 — P1 · après 16.5. Chaîner JMP, JSR, BRAF, BSRF et RTS via la FPCB existante.** Implémenté pour les blocs optimisés éligibles et sans débogueur attaché à la compilation. Douze cas Debug passent. La couverture ciblée de toutes les cibles et la mesure de profondeur de pile restent ouvertes. Les trois sorties `BET_DynamicJump/Call/Ret` écrivent aujourd’hui le PC puis effectuent un retour suivi d’une nouvelle entrée dans `GenerateMainLoop`. Le patch conserve ce PC déjà capturé avant le slot, le comptage des cycles et le pointeur de bloc manquant de la FPCB. Il n’enregistre aucune cible native périmée. `Rdx` contient encore le PC invité au point d’insertion. Les sorties de RTE et les exceptions suivent le chemin historique. Les blocs dont l’optimiseur a supprimé `shop_jdyn` restent sur la voie existante. Les deux contrôles MMU et fin de tranche s’effectuent à l’exécution. Dans le régime normal, la boucle existante n’observe `CpuRunning` qu’entre tranches. Si le debugger demande l’arrêt immédiat à chaque frontière, désactiver la génération de cette voie pour sa session et purger les anciens blocs. `BlockStackSize` est défini en 16.5. Tester une cible stable, alternée puis à 16 cibles, un RTS dont le slot change PR, changement MMU, cible invalidée par DMA, entrée de compilation manquante et épuisement du budget. Vérifier la profondeur de pile après une longue boucle de sauts. [Dispatch Flycast][x64] · [liens dynamiques nullDC][nullbm].

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
@@ -322,6 +322,11 @@
                 Address(Rdx, Context.NativeAddress + Sh4ContextLayout.DynamicPc);
                 Emitter.Load(Rdx, 0, Rdx, Dword);
                 Emitter.Store(Rdx, Rax, 0, Dword);
+                if (optimize && !block.Temporary && block.Opcodes.Exists(static op =>
+                    op.Operation == shop_jdyn && op.Source1.IsRegister &&
+                    (op.Source1.Register is >= Sh4Register.reg_r0 and <= Sh4Register.reg_r15
+                        or Sh4Register.reg_pr)))
+                    EmitDynamicFpcbTail();
                 break;
             case BET_DynamicIntr:
             case BET_StaticIntr:
@@ -389,6 +394,27 @@
         Emitter.PatchShortJump(translate, Emitter.Position);
     }

+    private void EmitDynamicFpcbTail()
+    {
+        Emitter.BinaryMemoryImmediate(X64Arithmetic.Compare, 0, R15, (int)Sh4ContextLayout.CycleCounter, Dword);
+        int sliceEnded = Emitter.ReserveJump(X64Condition.LessOrEqual);
+        Address(Rax, Context.Mmu.EnabledAddress);
+        Emitter.BinaryMemoryImmediate(X64Arithmetic.Compare, 0, Rax, 0, Byte);
+        int needsTranslation = Emitter.ReserveJump(X64Condition.NotZero);
+        Emitter.TestImmediate(1, Rdx, Dword);
+        int unaligned = Emitter.ReserveJump(X64Condition.NotZero);
+
+        int offset = checked((int)((long)Sh4ContextLayout.Size - (long)Sh4ContextLayout.ControlBlockSize));
+        Emitter.BinaryImmediate(X64Arithmetic.And, Sh4ContextLayout.FpcbMask << 1, Rdx, Dword);
+        Emitter.LoadIndexed(R15, Rdx, 2, offset, Rax, Qword);
+        Emitter.ReleaseStack(BlockStackSize);
+        Emitter.JumpRegister(Rax);
+
+        Emitter.PatchJump(sliceEnded, Emitter.Position);
+        Emitter.PatchJump(needsTranslation, Emitter.Position);
+        Emitter.PatchJump(unaligned, Emitter.Position);
+    }
+
     private readonly List<(Sh4CanonicalParameterType Type, Sh4ShilParameter Parameter)> _canonicalParameters = [];

     internal void CanonicalStart(Sh4ShilOpcode opcode) => _canonicalParameters.Clear();
```

  **Arête dynamique directe, en plus de la sortie FPCB.** `Sh4.SsaOptimizer.cs` convertit déjà `shop_jdyn` en branche statique lorsque ses opérandes sont constants. Conserver cette optimisation. Pour une destination variable qui désigne souvent le même bloc déjà résident, le schéma ci-dessous peut aussi éviter la lecture de la FPCB sur l’arête réussie. Il s’agit d’un candidat distinct dont la fréquence de succès reste à établir. [Propagation des constantes Flycast][ssa] · [gestion des liens nullDC][nullbm]

  1. Dans `Sh4X64BlockCompiler.Compile`, après le passage des versions SSA, sur le `shop_jdyn` des cinq instructions admissibles, accepter comme source un GPR simple ou PR. Pour limiter les mauvaises prédictions, n’essayer que le cas où ce registre est une valeur d’entrée du bloc, sans écriture ni instruction à effets opaques avant la capture de cible. Au moment où l’on compile effectivement `Context.ProgramCounter == block.VirtualAddress`, lire une fois dans son contexte le GPR/PR concerné par `Sh4Shil.GetRegisterOffset` et additionner en `uint` le déplacement immédiat de `Source2`, ou zéro. Exclure bloc temporaire, prédiction impaire, MMU activée et pas à pas. Appeler `BlockManager.GetBlock(guess)`, exiger un bloc vivant, non temporaire, `VirtualAddress == guess`. Si le résultat manque, émettre 18.2 sans arête directe. Cette lecture à la compilation est une **prédiction**, sa valeur ne remplace jamais le PC réellement calculé après le slot.
  2. Dans `Sh4.X64Recompiler.cs`, dans `EmitDynamicFpcbTail`, déplacer l’unique `Emitter.ReleaseStack(BlockStackSize)` du chemin rapide immédiatement après la réussite des trois contrôles et avant le masquage de l’index FPCB. Supprimer son emplacement initial après le chargement FPCB. Les échecs de contrôle rejoignent toujours l’épilogue qui libère sa propre pile. Après cette libération du chemin rapide, émettre exactement `cmp edx, guess; jne lookup; jmp rel32; lookup:`. Ici EDX contient toujours le PC réel guest, y compris pour BRAF/BSRF. Le chemin lent prend `lookup` sans modifier EDX. Stocker l’offset du déplacement du `jmp rel32` dans le `RelinkOffset` existant, le successeur dans `Branch`, et `guess` dans un champ `internal uint PredictedDynamicPc;` de `Sh4X64RuntimeBlockInfo`. Appeler le `AddRef(block)` déjà émis en fin de compilation une seule fois. Relâcher la référence temporaire de `GetBlock` en `finally`. Calculer le déplacement entre adresses RX, écrire par l’alias RW et viser exclusivement l’entrée **canonique** du successeur. Choisir la branche longue `jne` si la distance dépasse la portée courte.
  3. Dans `Sh4X64RuntimeBlockInfo.Relink`, pour une arête de type dynamique et un `RelinkOffset` non nul, écrire le déplacement vers `Branch.Code` seulement si `Branch.VirtualAddress == PredictedDynamicPc` et que le déplacement tient dans `int`. Pour tout autre cas, écrire zéro : le saut retombe exactement sur `lookup`. Garder la longueur du bloc. `DiscardReferences` ôte la liaison via `Predecessors` avant le recyclage de la cible. La politique de repli de 18.2 reste utilisable même après plusieurs destinations successives. Cette variante n’appelle pas `LinkBlockEntry` à chaque changement de cible et n’ajoute aucune table d’adresses. La liaison ne doit être publiée ou modifiée que sous la même exclusion entre génération, invalidation et exécution que les liens statiques. Si des invalidations peuvent venir d’un autre thread, différer la modification du code hôte jusqu’à un point sûr du propriétaire et empêcher entre-temps l’entrée dans le bloc retiré selon 11.6.
  4. Dans le test de liaisons SH‑4 de `DreamcastBootTests.CurrentCore.cs`, exercer A→X répété, A→X/Y alterné, une écriture dans X, un X recompilé au même PC et une cible qui cesse d’être alignée. Lever une IRQ au dernier cycle disponible et faire écrire au slot le registre qui avait fourni la cible. Exiger PC/PR, cycles, exceptions et valeurs invités identiques au chemin générique. Sur un site polymorphe, mesurer le coût de la comparaison manquée ; conserver le chemin FPCB seul si la variante directe y pénalise le débit reproductiblement.

- [ ] **18.3 — P0 puis P1 · après 4.5, 11.6 et 16.3. Écriture RAM native avec invalidation effective.** Le préalable Windows est implémenté et six cas Debug de mémoire/invalidation passent. Le store direct reste à raccorder après le contrôle complet des blocs automodifiables du point 11.6. Dans `Sh4.X64Recompiler.Memory.cs/GenerateMemoryHandlers`, le stub rapide Windows effectue déjà un store x64 pour 1, 2, 4 et 8 octets. L’amélioration à essayer est de supprimer le passage par ce stub pour un `MOV.L` aligné dans la première vue P1 de la RAM. L’adresse écrite reste la vue virtuelle déjà surveillée par les protections. Les callbacks d’invalidation restent nécessaires à la **première** écriture qui rencontre une page protégée. Ne pas écrire via une deuxième vue RW privée. Le patch exclut les miroirs secondaires, les SQ, la VRAM, les registres, le MMIO et le mode strict. [Écriture et fautes du backend Flycast][x64] · [gestion des références de blocs][bm].

  1. Modifier en premier `Sh4.FaultHandler.Windows.cs/TryHandleMemoryFault`. Initialiser `context = default`, vérifier `NumberParameters >= 2` et le code d’exception avant de lire `Information[1]`. Entrer dans `Sh4MemoryWatch.WriteAccess`, `Sh4BlockManager.HandleRamWriteAccess` et `PvrTextureCache.VramLockedWrite` seulement pour `Information[0] == 1`. Garder hors de cette condition `BlockManagerLockedWrite` pour l’allocation à la demande de la FPCB, qui doit aussi traiter ses premières **lectures**, et le mécanisme de réécriture des stubs pour les lectures/écritures éligibles. Pour une faute d’exécution (`8`), retourner `false` après avoir lu le contexte destiné au diagnostic, sans réessayer l’instruction. Dans `Sh4.BlockManager.cs/RamWriteAccess(nuint)`, après validation de `GetRamOffset`, tester `_lockedCodePages[GetRamPage(offset)]` avant d’annoncer un dégagement par le gestionnaire de code. Une page surveillée uniquement pour le rollback relève du premier handler. Ne pas changer `RamWriteAccess(uint)`, également appelé explicitement. Dans le handler global conserver l’adresse du PC pour les erreurs transmises. [Champs d’une exception Windows](https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-exception_record).
  2. Modifier `Sh4X64BlockCompiler.Compile` et `EmitVariableWrite` selon ce patch. Les registres d’arguments gardent l’adresse et la valeur d’origine sur la branche lente. La faute de **protection RAM connue** dans le corps du bloc reprend au même store après traitement. `RewriteMemoryAccess` reste réservé aux appels de stubs qu’il sait relire et patcher. Condition préalable au déploiement sur un hôte donné : l’invalidation, le rollback et les watchpoints doivent tous observer cette vue. Garder l’ancien appel si le mode de debug actif impose une observation logicielle des stores. Le reset et tout remappage doivent retirer les blocs incorporant l’ancienne base.
  3. Valider écriture 32 bits simple puis première écriture dans du code protégé, invalidation d’une cible chaînée, snapshots rollback avant/après, dernière valeur alignée du miroir, adresse non alignée, store dans un slot et alternance RAM/registre Holly au même site. Vérifier contenu, nombre et ordre des transactions de bus, exceptions et PC invité. Après sauvegarde, le debugger doit relire la bonne valeur. Une faute hors de la zone traitable doit être transmise au handler normal sans boucle. Tester ensuite 8/16/64 bits **séparément**, en gardant le chemin actuel tant que leur usage dans le profil ne justifie pas une nouvelle spécialisation.

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs
@@ -212,7 +212,7 @@
                         else
                             ShilParameterToHostRegister(op.Source2, CallRegisters[1], Qword);
                         int size = SizeIndex(op.Size);
-                        GenerateCall(Sh4X64Recompiler.MemoryHandlers[(int)(optimize ? Sh4X64Recompiler.MemoryType.Fast : Sh4X64Recompiler.MemoryType.Slow), size, 1], Context.Mmu.Enabled);
+                        EmitVariableWrite(size, optimize);
                     }
                     break;
                 case shop_jcond:
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs
@@ -286,6 +286,40 @@
     private byte* MemoryPointer(uint address, int size) =>
         Sh4RecompilerDriver.Current.AddressSpace.GetMemoryPointer(address, unchecked((uint)size));

+    private void EmitVariableWrite(int size, bool optimize)
+    {
+        var type = optimize ? Sh4X64Recompiler.MemoryType.Fast : Sh4X64Recompiler.MemoryType.Slow;
+        nuint handler = Sh4X64Recompiler.MemoryHandlers[(int)type, size, 1];
+#if !SH4_STRICT_MODE
+        var space = Sh4RecompilerDriver.Current.AddressSpace;
+        if (optimize && !Context.Mmu.Enabled && OperatingSystem.IsWindows() &&
+            space.VirtualMemoryEnabled && size == (int)Sh4X64Recompiler.MemorySize.S32 &&
+            space.RamSize >= sizeof(uint))
+        {
+            Address(Rax, Context.Mmu.EnabledAddress);
+            Emitter.BinaryMemoryImmediate(X64Arithmetic.Compare, 0, Rax, 0, Byte);
+            int translate = Emitter.ReserveJump(X64Condition.NotZero);
+            Emitter.Move(CallRegisters[0], R9, Dword);
+            Emitter.BinaryImmediate(X64Arithmetic.Subtract, unchecked((int)0x8c000000u), R9, Dword);
+            Emitter.BinaryImmediate(X64Arithmetic.Compare, checked((int)(space.RamSize - sizeof(uint))), R9, Dword);
+            int outside = Emitter.ReserveJump(X64Condition.Above);
+            Emitter.TestImmediate(sizeof(uint) - 1, R9, Dword);
+            int unaligned = Emitter.ReserveJump(X64Condition.NotZero);
+            Address(Rax, space.RamBase + 0x0c000000u);
+            Emitter.StoreIndexed(CallRegisters[1], Rax, R9, 0, 0, Dword);
+            int finished = Emitter.ReserveJump();
+            int slow = Emitter.Position;
+            Emitter.PatchJump(translate, slow);
+            Emitter.PatchJump(outside, slow);
+            Emitter.PatchJump(unaligned, slow);
+            GenerateCall(handler, Context.Mmu.Enabled);
+            Emitter.PatchJump(finished, Emitter.Position);
+            return;
+        }
+#endif
+        GenerateCall(handler, Context.Mmu.Enabled);
+    }
+
     private void GenerateMemoryHandlers()
     {
         Sh4AddressSpace addressSpace = Sh4RecompilerDriver.Current.AddressSpace;
```

- [ ] **18.4 — P2 · après 11.3, 16.3 et 18.3. Spécialiser les sites mémoire d’après une preuve sur les opérandes SSA.** Dans `Sh4X64BlockCompiler.Compile`, utiliser le SHIL après optimisation et la version de `Source1`. Pour un site à adresse entièrement constante, garder `GenerateReadMemoryImmediate/GenerateWriteMemoryImmediate`. Pour une adresse inconnue, garder le stub existant. Pour une séquence de stores partageant une base inchangée, utiliser une garde d’intervalle unique dans le bloc. Cette spécialisation n’ajoute aucune entrée à la FPCB. Flycast sépare déjà immédiats, RAM et handlers ; le regroupement de plusieurs sites est une extension. [SSA][ssa] · [accès x64][x64].

  1. Modifier `Sh4.X64Recompiler.cs`, juste après la création du plan d’allocation. Retenir la première série contiguë d’au moins deux `shop_writem` de taille 4, sans slot, sans destination, avec `Source1` identique (GPR simple et même `GetVersion(0)`), `Source2` immédiat entier ou GPR scalaire et `Source3` nul ou immédiat multiple de quatre. Le bloc doit être protégé, sans MMU à la compilation et en mode de génération rapide. Rejeter toute série dont `maxOffset-minOffset+4 > PageSize` ou dont les additions signées risquent de dépasser 32 bits. Aucun store ni lecture de bus ne peut être déplacé par-dessus un autre opcode. Les blocs purement arithmétiques ne reçoivent ni classification à l’exécution ni préambule.
  2. Pour cette seule série, exécuter `BeginOperation/EndOperation` pour **chaque** opcode comme aujourd’hui. À un site, ne conserver une valeur hôte à travers un appel que selon le contrat ABI de l’allocateur. Réserver un mot dans la pile du bloc en augmentant de 16 octets la taille locale **pour ces blocs seulement**, dans le prologue et toutes ses sorties, y compris les deux chaînages. Le placer à `rsp+BlockStackSize`, hors shadow space et sauvegardes SysV. Lors du premier site et après le calcul de la base, y stocker 0 ou 1. La garde vaut 1 uniquement si MMU inactive, base alignée, et les deux extrémités couvrent entièrement la première vue P1 dans la même page physique. Calculer en entier 64 bits `lo = (long)(uint)base + minOffset` et `hi = (long)(uint)base + maxOffset + 3`, puis imposer `lo >= 0x8c000000L && hi < 0x8c000000L + RamSize && (lo >> pageShift) == (hi >> pageShift)`. Les additions ne doivent pas se reboucler artificiellement. Lire le résultat une fois par site et générer soit un store protégé (`18.3`), soit l’appel ordinaire de **ce site**. Une branche lente qui effectue une écriture MMIO peut modifier la MMU : conserver le flag à zéro pour tout le reste de cette série et le chemin architectural de reconfiguration du cœur. Le chemin vrai touche uniquement de la RAM protégée et ne peut pas écrire le registre de la MMU. Garder les adresses de reprise et l’ordre des stores en cas d’invalidation.
  3. Appliquer ce candidat seulement si l’inventaire SHIL d’une scène révèle ces suites et si les désassemblages montrent moins de gardes sur les chemins chauds. Tester bases aux deux bornes, offsets négatifs, page partagée avec du code et plusieurs changements de destination au même PC. Une série de longueur un, deux versions SSA d’une base, une écriture MMIO et un `PREF` intercalé doivent conserver les stubs normaux. Le gain de CPU suit la fréquence réelle des groupes ; davantage de branchements et d’octets hôtes peuvent l’annuler.

## 19. Inventaire des replis et appels des trois recompilateurs

- [ ] **19.1 — P1 · après 2.4–2.8 et 11.1. Rendre la couverture SH-4 vérifiable et supprimer le repli de CLRMAC.** Traduction native de CLRMAC en deux écritures SHIL implémentée. Deux tests Debug vérifient MACH, MACL et SR.T dans les deux moteurs. Le recensement dynamique complet reste ouvert. Le comptage statique du worktree porte sur les 213 entrées de `Sh4OpcodeTable.Definitions`. Treize définissent simultanément un décodeur spécifique nul et une description générique nulle. `DecodeBlock` les convertit en `shop_ifb`. Deux autres décodeurs l’émettent explicitement. Les modes FPSCR produisent en plus des replis conditionnels. Cette taxonomie concerne la compilation. La fréquence dynamique des chemins n’est pas déductible de ce décompte. [Table et décodeur Flycast][ops] · [SHIL][shil] · [jeu d’instructions Renesas][shman].

  | Chemin actuel | Ensemble identifié | Action exacte |
  |---|---|---|
  | `RecompilerOpcode == null && Decode == 0` | `reios_trap, clrmac, ldtlb, mac.l, subv, addv, mac.w, tst.b, and.b, xor.b, or.b, fcnvds, fcnvsd` | Conserver les effets externes du BIOS et de LDTLB, le repli des MAC jusqu’à 14.7, l’ordre lecture/écriture des opérations GBR et les règles FPSCR des conversions. Donner à CLRMAC un décodeur de deux `shop_mov32` à zéro. |
  | Appel explicite à `DecodeFallback` | `TRAPA` et `SLEEP` | Conserver la reconstruction du PC, le changement de cible et l’état d’endormissement. Comptabiliser l’opcode invité une seule fois, même si d’autres SHIL sont émis. |
  | `DecodeGeneric`, instruction FPU et PR=1 | Prédicat exact : `((opcode & 15) < 6 || (opcode & 15) > 12) && (opcode & 0xef) != 0x0d && (opcode & 0xff) != 0x4d` | Ajouter au test de couverture le produit des modes PR/SZ, puis séparer FR, FD, slot et changements de mode au milieu d’un bloc. L’illégal et le FD n’équivalent pas à un repli FPU ordinaire. Le `default` fatal de `DM_MUL` indique un descripteur incohérent et doit échouer en test. |
  | `Sh4ShilCanonical.Compile` dans le build x64 usuel | Sur 69 identifiants SHIL hors sentinelle, dix n’ont de `case` ni dans `Sh4X64BlockCompiler.Compile` ni dans `GenerateBaseOpcode` : `sbc, div32u, div32s, div32p2, div1, debug_3, debug_1, fipr, ftrv, illegal` | Ce sont des opérations canoniques ou de diagnostic. Maintenir la distinction avec `shop_ifb`. En mode `CANONICAL_TEST` les routes diffèrent intentionnellement. Les callbacks SR/FPSCR, mémoire et SQ possèdent leur propre colonne. |
  | Codage absent du tableau | `MissingOpcode → Decode_illegalOp → shop_illegal` | Attendre le traitement d’exception, conserver PC de faute et contexte. Ne pas compter les 65 536 mots comme autant d’instructions matérielles distinctes. |

  Dans `Sh4.OpcodeTable.cs` changer seulement le premier argument du descripteur `0x0028` en `static (decoder, opcode) => decoder.DecodeClrmac(opcode)`. Dans `Sh4.Decoder.cs` ajouter ce corps. Le descripteur garde ses coûts, son unité et son handler interprété.

```csharp
internal void DecodeClrmac(uint opcode)
{
    Emit(shop_mov32, Reg(reg_mach), Imm(0));
    Emit(shop_mov32, Reg(reg_macl), Imm(0));
}
```

  Pour établir la couverture de manière reproductible, ajouter dans `DreamcastBootTests.CurrentCore.cs` une vérification qui parcourt les 65 536 mots à partir d’un bloc d’une instruction en RAM connue, avec un slot NOP disponible et des octets de suite qui ne déclenchent pas la fusion DIV. Réinitialiser le contexte entre cas. Enregistrer pour chaque mode le descripteur, les SHIL, les `shop_ifb.Source3`, les opérations canoniques et les issues invitées. Limiter cette énumération au test dédié et laisser le chemin de production sans sonde. CLRMAC doit mettre les deux mots à zéro pour toute valeur initiale, préserver SR et débiter les cycles du descripteur. Après modification, la catégorie de treize passe à douze. Les identifiants SHIL ajoutés doivent faire échouer le contrôle tant qu’ils n’ont pas de catégorie.

- [ ] **19.2 — P0 pour la fidélité, P1 pour la couverture · après 3.3, 12.6 et 12.7. Replis ARM7DI et cas faussement classés natifs.** La réécriture LDM/STM à un GPR distinct de la base conserve désormais P, U et W dans le transfert scalaire équivalent. Cinq tests Debug de reprise PCM et DMA AICA passent. Deux essais Debug valident les 16 combinaisons P/U/W et LDM/STM sur R0 avec base R1 : la valeur est transférée à la bonne adresse et le résultat suivant utilise la base finale attendue. Les autres registres, les conditions, les cycles et le recensement des replis restent ouverts. Dans `Arm7Di.Recompiler.cs/DecodeArmOp`, le tableau donne toutes les affectations à `OpType.FALLBACK` de cette révision. `Arm7Di.X64Recompiler.cs/EmitFallback` appelle `Arm7Di.InterpretEntry`. `BlockSsaPass` invalide les versions de tous les registres, et `Compile` prépare RN_PC pour l’interpréteur. Les cycles nuls du descripteur de repli évitent d’ajouter une seconde fois les cycles comptés par l’interpréteur. [Décodeur ARM7 Flycast][armrec] · [backend x64][armx] · [interpréteur ARM7][armop].

  | Groupe | Prédicat et cas |
  |---|---|
  | Avant décodage | Champ condition `UC = 15`. Le traitement de la condition appartient à l’interpréteur. |
  | 0, motif spécial | `(bits.Operation & 4) == 0 && !bits.ImmediateOperation && bits.ShiftByRegister && bits.Zero`. Inclut des codages spéciaux : classer par mot brut, y compris les encodages réservés au modèle. |
  | 0, destination PC | Arithmétique/logique vers R15 conditionnelle ou avec S, sauf MOV PC simple transformé en branche. Préserver SPSR/CPSR, banques et remplissage du pipeline. |
  | 1, lecture ou écriture | LDR conditionnel vers PC, base PC avec writeback effectif, ou offset registre PC dans le chemin indexé. |
  | 2, transfert multiple | Tous les LDM/STM qui ne satisfont pas la réécriture « un seul registre, S=0 », et tout cas qui retombe dans un repli en redécodant ce transfert unique. Couvrir listes vides, R15 et `^`. B et BL sont traités directement. |
  | 3 | Coprocesseur, interruption logicielle ou espace réservé selon le mot. Le bit `OP_SETS_PC` et la fin de bloc suivent le décodage réel. |

  **Écart concret hors comptage.** Pour un STM à un registre, `newBits.WriteBack = bits.PreIndex` perd le W d’origine. Un post-index scalaire modifie implicitement la base, même pour certains LDM/STM originaux à W=0. Flycast possède la même transformation. Dans le `case 2`, conserver le décodage natif des transferts simples prouvés équivalents et le repli existant pour liste vide, plusieurs registres, bit S, base incluse, R15 ou transfert bancarisé. Pour un seul GPR distinct de Rn, la table ci-dessous définit le mot LDR/STR à réinjecter dans `DecodeArmOp`. Conserver condition, U, L, les cycles et le contrôle de fin de bloc. Lorsqu’un résultat architectural est imprévisible, conserver le comportement de la référence choisie et marquer le vecteur comme tel. La forme `op.Type = MOV; Rd = r0; Arg[0] = r0` pour les motifs PSR non reconnus et les mots `0/0x41474553` ignorés dans `Compile` doivent avoir des catégories séparées du repli. Conserver les cycles associés et vérifier que toute instruction invitée effectivement légale reste exécutée. Le code brut `0x41474553` satisfait le codage conditionnel ARM de traitement des données : un marqueur ASCII en mémoire ne constitue pas à lui seul une autorisation de l’ignorer lorsqu’il est réellement fetché. Tester condition vraie et fausse avant d’enlever cette exception. Inclure la FIQ entre blocs, `PC + 8/12`, les cycles et le PCM de Space Channel 5.

  | P | W | Adresse du transfert | Forme LDR/STR réémise | Rn final |
  |---:|---:|---|---|---|
  | 0 | 0 | Rn | Préindex, immédiat 0, W=0 | Rn |
  | 0 | 1 | Rn | Postindex, immédiat 4, U initial | Rn ± 4 |
  | 1 | 0 | Rn ± 4 | Préindex, immédiat 4, W=0 | Rn |
  | 1 | 1 | Rn ± 4 | Préindex, immédiat 4, W=1 | Rn ± 4 |

  Dans `Arm7Di.Recompiler.cs`, appliquer le patch au sous-bloc qui reconstruit les transferts. Étendre le test de 3.3 aux quatre lignes, à LDM et STM, aux deux directions, à la condition vraie/fausse et aux positions R0 à R14. Vérifier la valeur réellement lue/écrite, l’adresse, Rn, les registres hors liste et les cycles du bloc. Pour les repliés, comparer registres, banques et PC à l’interpréteur actuel sur les cas définis du modèle. La trace reste activable selon 12.5.

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/Arm7Di.Recompiler.cs b/src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/Arm7Di.Recompiler.cs
--- a/src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/Arm7Di.Recompiler.cs
+++ b/src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/Arm7Di.Recompiler.cs
@@ -318,40 +318,27 @@
                 else
                 {
                     uint registerList = opcode & 0xffff;
-                    if ((opcode & (1u << 22)) == 0
-                        && Arm7Di.CpuBitsSet[registerList & 255] + Arm7Di.CpuBitsSet[(registerList >> 8) & 255] == 1)
+                    if ((opcode & (1u << 22)) == 0 && registerList != 0
+                        && (registerList & (registerList - 1)) == 0)
                     {
-                        if ((opcode & (1u << 20)) != 0)
-                        {
-                            var newBits = new ArmOpBits(0x04000000 | (opcode & 0xf0000000))
-                            {
-                                PreIndex = bits.PreIndex,
-                                Up = bits.Up,
-                                WriteBack = bits.WriteBack & bits.PreIndex,
-                                Load = true,
-                                Rn = bits.Rn,
-                                Rd = FindFirstSet(registerList) - 1
-                            };
-                            newBits.Full |= 4;
-                            Debug.WriteLine($"ARM: MEM TFX R {opcode:X8} -> {newBits.Full:X8}");
-                            op = DecodeArmOp(newBits.Full, armPc);
-                            op.Cycles += 4;
-                            return op;
-                        }
-                        else
+                        uint rd = FindFirstSet(registerList) - 1;
+                        if (rd < 15 && bits.Rn < 15 && rd != bits.Rn)
                         {
-                            var newBits = new ArmOpBits(0x04000000 | (opcode & 0xf0000000))
+                            var transfer = new ArmOpBits(0x04000000u | (opcode & 0xf0000000u))
                             {
-                                PreIndex = bits.PreIndex,
+                                PreIndex = bits.PreIndex || !bits.WriteBack,
                                 Up = bits.Up,
-                                WriteBack = bits.PreIndex,
-                                Load = false,
+                                WriteBack = bits.PreIndex && bits.WriteBack,
+                                Load = bits.Load,
                                 Rn = bits.Rn,
-                                Rd = FindFirstSet(registerList) - 1
+                                Rd = rd
                             };
-                            newBits.Full |= 4;
-                            Debug.WriteLine($"ARM: MEM TFX W {opcode:X8} -> {newBits.Full:X8}");
-                            op = DecodeArmOp(newBits.Full, armPc);
+                            if (bits.PreIndex || bits.WriteBack)
+                                transfer.Full |= 4u;
+#if ARM7_DYNAREC_TRACE
+                            Debug.WriteLine($"ARM: MEM TFX {(bits.Load ? "R" : "W")} {opcode:X8} -> {transfer.Full:X8}");
+#endif
+                            op = DecodeArmOp(transfer.Full, armPc);
                             op.Cycles += 4;
                             return op;
                         }
```

- [ ] **19.3 — P1 · après 13.1–13.6 et 15.2. Couverture DSP sur le programme entier.** `AicaDsp.Step` choisit le moteur pour **128 pas**. Il n’existe pas de repli par instruction vers l’interpréteur dans `X64DspAssembler`. Ses deux appels de conversion `PackEntry/UnpackEntry` pendant les pas mémoire impairs sont des fonctions auxiliaires. Les builds x86 et x64 ont des générateurs différents. [DSP interprété Flycast][dspi] · [générateur x64][dspx] · [moteur audio de redream][redaudio].

  | État du moteur ou de MPRO | Route et condition de validation |
  |---|---|
  | DSP désactivé dans SegaEmu | Le mixeur respecte le réglage. Vérifier la contribution directe déjà définie quand le DSP est coupé. |
  | `Dirty`, 512 mots nuls | Le scan de programme laisse `Stopped` vrai. Aucun code natif ni pas interprété n’est nécessaire. |
  | Programme non nul, interpréteur demandé ou build `AICA_DSP_DYNAREC_NONE` | `RunInterpreterStep`. Un hôte dépourvu de backend compatible doit annoncer ce mode effectif (13.1). |
  | Programme non nul, backend natif supporté | `RecompileX64/X86` après modification, puis `RunStepX64/X86`. Un échec de compilation ne doit publier ni un ancien programme ni une réussite de banc. Appliquer le cycle de publication du 13.4. |
  | `MRD/MWT` pairs et impairs, `TABLE/ADREB/NXADR/NOFL` | Tester les deux parités, quatre combinaisons lecture/écriture, lecture avant écriture du même mot, temporisation `MEMVAL[(step+2)&3]`, RBL/RBP, table et RAM circulaire. `NOFL` est décodé mais ignoré : déclarer ce désaccord séparément selon 13.6. |
  | Calcul et stockage sans accès RAM | Croiser les quatre niveaux de SHIFT et de YSEL avec `XSEL, BSEL, NEGB, ZERO, TWT, IWT, EWT, YRL, FRCL, ADRL`. Vérifier les bornes TRA/TWA, IRA, IWA/EWA/MASA, saturations, TEMP, MEMS, EFREG et MDEC_CT sur deux échantillons successifs. |

**Reprise DSP native corrigée dans le format V61.** Six tests Debug de reprise passent. Un essai Debug confirme la lecture au pas 127 puis IWT au pas 1 : la reprise V61 reproduit le mot 0x0800 de la lecture continue. Un flux V60 reconstitué par retrait des 16 octets MEMVAL se charge et produit 0x6000 avec le pipeline remis à zéro. Le flux rollback AICA V61 restaure aussi les quatre mots signés de MEMVAL et conserve la RAM audio courante, avec lecture complète du flux. La reprise V61 dans une nouvelle session du même processus restaure les quatre mots signés de MEMVAL après vérification de leur remise à zéro au démarrage. Le flux rollback de la machine V61 a restauré simultanément les quatre mots MEMVAL et le registre R0 du SH-4, via DreamcastEmulator.LoadState. Dans l’interpréteur Flycast, MEMVAL est local et remis à zéro par échantillon. Le backend x64 Flycast utilise les quatre mots du contexte dès IWT et ne les efface pas dans son prologue. RML conserve la même différence. Comparer les moteurs homologues et garder leur comportement de lecture. Dans `AicaDsp.Contracts.cs`, les quatre mots de MEMVAL sont absents de `DspState.Serialize/Deserialize`. Une sauvegarde native doit les restaurer pour les IWT du début de l’échantillon suivant. Ajouter les quatre entiers signés de 32 bits après MDEC_CT sous une nouvelle version du format RML. Pour les formats précédents, initialiser les quatre mots à zéro pour éviter les valeurs de la session qui charge la sauvegarde. Tester une lecture au pas 127, son usage au pas 1 suivant et la comparaison de la RAM, des EFREG et du PCM en lecture continue, reprise à chaud, reprise après redémarrage et rollback. Valider aussi les anciens états. [Interpréteur Flycast][dspi] · [DSP natif Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/aica/dsp_x64.cpp#L69-L107).

  Ajouter ces tables de cas au test AICA en mémoire. Pour chaque famille, initialiser tous les emplacements auxiliaires à des valeurs distinctes et comparer les sorties après 1 puis 2 échantillons et après modification de MPRO en cours de session. Dans un build sans compilateur, couvrir la sélection réelle ; sur l’hôte pris en charge, exiger la production d’un bloc et son exécution. Garder les compteurs d’émission dans le banc de diagnostic et la sérialisation des données DSP indépendante du cache machine.

## 20. AICA — travail par voix et par échantillon

- [ ] **20.1 — P1 · après 6.1, 13.1 et 14.1. PCM8/16 et ADPCM dans les 64 voix.** `AicaSoundGenerator.Channel.cs/StreamStep` parcourt chaque pas de lecture, même si `StepDecodeSample` retourne immédiatement pour les pas PCM intermédiaires. Le patch saute les itérations dont il peut prouver l’absence de transition, puis effectue exactement le décodage final. La voie ADPCM conserve la récurrence par demi-octet. Elle lit le nibble d’anticipation seulement quand il sera utilisé et réemploie le même octet lorsque les deux nibbles y résident. `ReadAicaRam` est un accès à la RAM audio ordinaire dans cette révision. La publication d’une écriture de l’ARM ou du DMA conserve sa position par rapport au mixeur. L’unité de synchronisation reste l’échantillon : un changement de fréquence ou de registre effectué entre deux échantillons prend effet au même instant. [Étapes de flux, ADPCM et mixeur Flycast][sound] · [audio WashingtonDC][washaudio].

  | Voie | Invariants à comparer, avec 1, 32 et 64 voix |
  |---|---|
  | PCM16 signé et PCM8 signé ×256 | CA, fraction 10 bits, signe sur `0x80/0x8000`, dernière paire, extrémité de RAM et interpolation. Tester `steps` 0, 1, 2 et grand, arrivée juste avant, sur et après LEA. |
  | ADPCM normal | Chaque nibble courant modifie `LastQuant`. La prélecture de S1 utilise une copie de q. Vérifier alternance haut/bas, saturation de l’échantillon et bornes de q (127 et 24 576), `LSA` impaire, sauvegarde/restauration du prédicteur et de q au point de boucle. |
  | ADPCM streaming | Conserver `AlignedLea = (Lea + 3) & ~3u` et la continuité du prédicteur en boucle. Tester le même flux normal/stream avec marqueurs distincts en fin de boucle. |
  | Bruit, KEYONEX, LPSLNK | Garder les deux avances du générateur de bruit au décodage final, le déclenchement simultané des voix dans l’ordre actuel, le passage attaque→decay au point de boucle et le cas `LSA > LEA`. Tester voix muette à enveloppe active, `LPCTL=0` et réécriture de registre en cours de son. |

  Comparer état des 64 canaux, entrées DSP, PCM échantillon par échantillon et reprise sur savestate. Les six modes ARM7/DSP restent des sélections indépendantes du SH-4. Le coût évité dépend du pitch et de la proportion d’ADPCM de la scène. Ne pas déduire un gain global d’un microprogramme à 64 voix.

```diff
diff --git a/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs b/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs
--- a/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs
+++ b/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs
@@ -768,14 +768,8 @@
                 case PcmType.Adpcm:
                 case PcmType.AdpcmStream:
                 {
-                    byte ad1 = ReadAicaRam<byte>(Sa + (address >> 1));
-                    byte ad2 = ReadAicaRam<byte>(Sa + (nextAddress >> 1));
-
-                    ad1 >>= (int)((address & 1) * 4);
-                    ad2 >>= (int)((nextAddress & 1) * 4);
-
-                    ad1 &= 0xf;
-                    ad2 &= 0xf;
+                    byte packed = ReadAicaRam<byte>(Sa + (address >> 1));
+                    uint ad1 = (uint)(packed >> (int)((address & 1) * 4)) & 15u;

                     int q = Adpcm.LastQuant;
                     if (address == Loop.Lsa)
@@ -802,6 +796,9 @@
                             q = Adpcm.LoopStartQuant;
                             previous = Adpcm.LoopStartPreviousSample;
                         }
+                        byte nextPacked = (nextAddress >> 1) == (address >> 1)
+                            ? packed : ReadAicaRam<byte>(Sa + (nextAddress >> 1));
+                        uint ad2 = (uint)(nextPacked >> (int)((nextAddress & 1) * 4)) & 15u;
                         next = DecodeAdpcm(ad2, previous, ref q);
                     }
                     else
@@ -821,6 +818,15 @@
             Fp22_10 position = StepPosition;
             StepPosition.Ip = 0;

+            uint steps = position.Ip;
+            if (steps > 1 && (format is PcmType.Pcm8 or PcmType.Pcm16) && !loopLink &&
+                Ca < Loop.Lea && steps < Loop.Lea - Ca)
+            {
+                Ca += steps;
+                StepDecodeSample(format, true, Ca);
+                return;
+            }
+
             while (position.Ip > 0)
             {
                 position.Ip--;
```

- [ ] **20.2 — P1 · après 20.1. Enveloppes d’amplitude et de filtre.** Dans `AicaSoundGenerator.Envelope.cs/AegStep` garder la division entière de l’attaque, le `+1`, le seuil `DL`, les taux nuls et le passage release→Disable. `FegStep` atteint d’abord la cible par déplacement borné, puis change d’état lors de l’appel où le test la trouve **déjà** atteinte. Une fusion qui avance l’état au moment où la cible est atteinte déplace les échantillons. Dans `Channel.LowPassFilter` seuls les coefficients dépendent entièrement de `Feg.GetValue()` et `Feg.Q`. Appliquer le patch ci-dessous pour les réutiliser par voix lorsque ces deux entrées restent identiques. La fraction d’erreur et les deux échantillons de retour restent recalculés à chaque pas. Le paramètre Q conserve sa division signée tronquée vers zéro. Les champs proposés sont dérivés et ne figurent pas dans la sauvegarde. Tester grille de FLV0–4, phases ascendante/descendante, attaque et taux nuls, Q signés, changement de signe du sample, saturation, désactivation/réactivation du filtre et reprise de savestate dans une pente. Exiger PCM identique et égalité de `Previous1, Previous2, Fraction`. La dépense des champs supplémentaires et de la branche doit être comparée sur des filtres stables **et** modulés. [Filtre et enveloppes Flycast][sound].

```diff
diff --git a/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs b/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs
--- a/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs
+++ b/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs
@@ -352,6 +352,11 @@
             return sample;
         }

+        private bool _filterCoefficientsValid;
+        private uint _filterInput;
+        private int _filterQ;
+        private long _filterA0, _filterB1, _filterB2;
+
         private int LowPassFilter(int sample)
         {
             if (!Feg.Active)
@@ -359,19 +364,25 @@

             const int coefficientBits = 30;
             uint value = Feg.GetValue();
-            int exponent = (int)(value >> 9);
-            uint mantissa = (value & 0x1ff) | 0x200;
-            ulong a0 = ((ulong)mantissa << 30) >> ((15 - exponent) * 2);
-            a0 *= (mantissa - 1) / 8;
-            a0 >>= 47 - coefficientBits;
-            long f = ((long)mantissa << exponent) << (coefficientBits - 25);
-            f += Feg.Q * f / 4096;
-            long b1 = 128L * 1024 * (1 << (coefficientBits - 16)) - (f + (long)a0);
-            long b2 = 64L * 1024 * (1 << (coefficientBits - 16)) - f;
-            if (exponent == 0)
+            if (!_filterCoefficientsValid || _filterInput != value || _filterQ != Feg.Q)
+            {
+                int exponent = (int)(value >> 9);
+                uint mantissa = (value & 0x1ff) | 0x200;
+                ulong a0 = ((ulong)mantissa << 30) >> ((15 - exponent) * 2);
+                a0 *= (mantissa - 1) / 8;
+                _filterA0 = (long)(a0 >> (47 - coefficientBits));
+                long f = ((long)mantissa << exponent) << (coefficientBits - 25);
+                f += Feg.Q * f / 4096;
+                _filterB1 = 128L * 1024 * (1 << (coefficientBits - 16)) - (f + _filterA0);
+                _filterB2 = 64L * 1024 * (1 << (coefficientBits - 16)) - f;
+                _filterInput = value;
+                _filterQ = Feg.Q;
+                _filterCoefficientsValid = true;
+            }
+            if ((value >> 9) == 0)
                 Feg.Fraction = 0;

-            long mac = -(long)a0 * sample + b1 * Feg.Previous1 - b2 * Feg.Previous2 - Feg.Fraction;
+            long mac = -_filterA0 * sample + _filterB1 * Feg.Previous1 - _filterB2 * Feg.Previous2 - Feg.Fraction;
             sample = (int)(mac >> coefficientBits);
             Feg.Fraction = (int)(((long)sample << coefficientBits) - mac);
             Feg.Previous2 = Feg.Previous1;
```

- [ ] **20.3 — P2 · après 20.2. ALFO et PLFO.** Dans `AicaSoundGenerator.Lfo.cs/Lfo.Step` la branche « Counter non expiré » recalcule les formes Random. Dans cette révision `Random` dépend uniquement de `State` et de deux constantes : elle ne tire pas de nouveau nombre. `UpdateLfo(false)` recalcule déjà les deux sorties après un changement de registre et `UpdateLfo(true)` le fait après rechargement. Remplacer `Step` par la méthode ci-dessous. Conserver intégralement `Reset` et les setters de paramètres. Si une future version reproduit un générateur de bruit doté d’un état propre avançant entre deux expirations, cette transformation devra être réévaluée. Tester les 16 paires de formes, les huit profondeurs, les fréquences extrêmes, l’expiration, le retour de phase de 255 à 0, LFORE, et le cas Random/Random où le compteur est forcé à 1. Comparer les tables et les valeurs ALFO/PLFO après chaque échantillon avant puis après réécriture du registre. Garder l’ordre du `Lfo.Step` après le flux dans 14.1. [Calcul de la modulation Flycast][sound].

```csharp
internal void Step()
{
    Counter--;
    if (Counter != 0)
        return;

    State++;
    Counter = StartValue;
    AlfoCalc(this);
    PlfoCalc(this);
}
```

## 21. Textures PowerVR2 et opérations vectorielles

- [ ] **21.1 Petits mipmaps, VQ et adressage Morton. P0 pour les bornes, P2 pour l’adressage. Après les bornes VRAM de 14.6.** Modifier `PvrBaseTextureCacheData.Update`, `PvrPixelBuffer<T>.SetMipmap` et `PvrTextureConversion.TextureTwiddle/TextureVq` avec le patch ci-dessous. Le défaut d’écriture dans une tuile partielle est visible dans le code. `TwiddlePal4.Convert` écrit seize pixels et `TwiddlePal8.Convert` huit. Au niveau VQ zéro, `Update` fournit une allocation de quatre pixels. De plus, la surcharge `Init(2, 2, false)` fixe le pas à un pixel, contre deux pour la surcharge `Init(2, 2)`. Les écritures dans les petits niveaux de la chaîne ordinaire peuvent aussi toucher le niveau suivant, même si sa conversion ultérieure masque l’erreur à l’écran. Cette analyse établit les accès, pas leur responsabilité dans un plantage de jeu particulier. [Table de formats et niveaux de Flycast][tex] · [Convertisseurs de tuiles de Flycast](https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/texconv.cpp)

  - [ ] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs`. Les dimensions de base calculées par le constructeur de `PvrBaseTextureCacheData` sont des puissances de deux entre 8 et 1024. Les niveaux de mipmaps sont carrés. Sur une tuile partielle, convertir dans un tampon de la taille de **la tuile** puis copier exactement les pixels du niveau. Pour le VQ, décoder l’entrée de huit octets du dictionnaire. Pour un petit niveau brut, lire uniquement les octets appartenant au niveau. Dans le chemin plein, mettre les tables X et Y à plat, calculer une contribution Y par rangée de tuiles, ainsi que le décalage par conversion. Le masque et la génération Morton restent ceux de `TwiddleSlow`. Conserver la conversion scalaire comme oracle. Le coût des tables et les FPS restent à mesurer.
  - [ ] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs` et `PvrTextureConversion.Contracts.cs` dans le même lot. Garder les tables `VqMipPoint` et `OtherMipPoint`, la sélection YUV du niveau 1 pour le pixel VQ, la lecture du pixel (1,1) et le décodage RGB565 du mip YUV brut de taille 1. La somme géométrique de `SetMipmap` porte sur les pixels **de destination**. Les adresses de lecture VRAM ont leurs propres tables.
  - [ ] Ajouter à `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` des cas pour les formats PAL4 et PAL8, avec et sans VQ, en 1², 2², 4², 8², puis les rectangles 8×1024 et 1024×8. Écrire des marqueurs distincts pour les deux nibbles, les quatre coins de la tuile et les entrées 0 et 255 du dictionnaire. Contrôler chaque pixel, les niveaux voisins et les sentinelles avant/après destination. Sur une entrée brute de 1 ou 2 octets, placer la fin de la source juste avant une page inaccessible. Vérifier séparément les valeurs et adresses des onze niveaux de `SetMipmap`. Sur les formats pleins, exiger l’égalité avec `TwiddleSlow` pour chaque coordonnée et le même ordre de lecture des indices.

```diff
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
@@ -13,7 +13,10 @@
     internal static readonly uint[] PaletteHash256 = new uint[4];
     internal static readonly uint[] PaletteHash16 = new uint[64];

-    private static readonly uint[,,] Detwiddle = new uint[2, 11, 1024];
+    private const int CoordinateBits = 10;
+    private const int CoordinateCount = 1 << CoordinateBits;
+    private static readonly uint[] DetwiddleX = new uint[(CoordinateBits + 1) * CoordinateCount];
+    private static readonly uint[] DetwiddleY = new uint[(CoordinateBits + 1) * CoordinateCount];

     static PvrTextureConversion()
     {
@@ -23,8 +26,9 @@
             uint ySize = 1u << s;
             for (uint i = 0; i < xSize; i++)
             {
-                Detwiddle[0, s, i] = TwiddleSlow(i, 0, xSize, ySize);
-                Detwiddle[1, s, i] = TwiddleSlow(0, i, ySize, xSize);
+                int index = (s << CoordinateBits) + (int)i;
+                DetwiddleX[index] = TwiddleSlow(i, 0, xSize, ySize);
+                DetwiddleY[index] = TwiddleSlow(0, i, ySize, xSize);
             }
         }
     }
@@ -143,8 +147,6 @@
         return TPacker.Pack(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255), 0xFF);
     }

-    private static uint Twop(uint x, uint y, int bcx, int bcy) => Detwiddle[0, bcy, x] + Detwiddle[1, bcx, y];
-
     private interface IConvert<T> where T : unmanaged
     {
         static abstract uint Xpp { get; }
@@ -321,18 +323,52 @@
         }
     }

+    private static void DecodeSmallMip<T, TConverter>(PvrPixelBuffer<T> destination,
+        byte* input, uint size, bool vectorQuantized)
+        where T : unmanaged where TConverter : IConvert<T>
+    {
+        byte* raw = stackalloc byte[8];
+        if (vectorQuantized)
+        {
+            raw = VqCodebook + *input * 8;
+        }
+        else
+        {
+            int bitsPerPixel = 64 / (int)(TConverter.Xpp * TConverter.Ypp);
+            int bytes = checked(((int)(size * size) * bitsPerPixel + 7) / 8);
+            new Span<byte>(raw, 8).Clear();
+            new ReadOnlySpan<byte>(input, bytes).CopyTo(new Span<byte>(raw, bytes));
+        }
+
+        using var tile = new PvrPixelBuffer<T>();
+        tile.Init(TConverter.Xpp, TConverter.Ypp);
+        TConverter.Convert(tile, raw);
+        for (uint row = 0; row < size; row++)
+            new ReadOnlySpan<T>(tile.Data(0, row), (int)size)
+                .CopyTo(new Span<T>(destination.Data(0, row), (int)size));
+    }
+
     private static void TextureTwiddle<T, TConverter>(PvrPixelBuffer<T> buffer, byte* input, uint width, uint height)
         where T : unmanaged where TConverter : IConvert<T>
     {
+        if (width == height && width <= TConverter.Xpp && height <= TConverter.Ypp
+            && (width < TConverter.Xpp || height < TConverter.Ypp))
+        {
+            DecodeSmallMip<T, TConverter>(buffer, input, width, vectorQuantized: false);
+            return;
+        }
+
         buffer.Amove(0, 0);
-        uint divider = TConverter.Xpp * TConverter.Ypp;
-        int bcx = BitOperations.Log2(width);
-        int bcy = BitOperations.Log2(height);
+        int tileShift = BitOperations.TrailingZeroCount(TConverter.Xpp * TConverter.Ypp);
+        int xBase = BitOperations.Log2(height) << CoordinateBits;
+        int yBase = BitOperations.Log2(width) << CoordinateBits;
         for (uint y = 0; y < height; y += TConverter.Ypp)
         {
+            uint rowBits = DetwiddleY[yBase + (int)y];
             for (uint x = 0; x < width; x += TConverter.Xpp)
             {
-                byte* source = &input[(Twop(x, y, bcx, bcy) / divider) << 3];
+                uint tileIndex = (DetwiddleX[xBase + (int)x] + rowBits) >> tileShift;
+                byte* source = input + (tileIndex << 3);
                 TConverter.Convert(buffer, source);
                 buffer.RmoveX(TConverter.Xpp);
             }
@@ -343,15 +379,24 @@
     private static void TextureVq<T, TConverter>(PvrPixelBuffer<T> buffer, byte* input, uint width, uint height)
         where T : unmanaged where TConverter : IConvert<T>
     {
+        if (width == height && width <= TConverter.Xpp && height <= TConverter.Ypp
+            && (width < TConverter.Xpp || height < TConverter.Ypp))
+        {
+            DecodeSmallMip<T, TConverter>(buffer, input, width, vectorQuantized: true);
+            return;
+        }
+
         buffer.Amove(0, 0);
-        uint divider = TConverter.Xpp * TConverter.Ypp;
-        int bcx = BitOperations.Log2(width);
-        int bcy = BitOperations.Log2(height);
+        int tileShift = BitOperations.TrailingZeroCount(TConverter.Xpp * TConverter.Ypp);
+        int xBase = BitOperations.Log2(height) << CoordinateBits;
+        int yBase = BitOperations.Log2(width) << CoordinateBits;
         for (uint y = 0; y < height; y += TConverter.Ypp)
         {
+            uint rowBits = DetwiddleY[yBase + (int)y];
             for (uint x = 0; x < width; x += TConverter.Xpp)
             {
-                byte code = input[Twop(x, y, bcx, bcy) / divider];
+                uint tileIndex = (DetwiddleX[xBase + (int)x] + rowBits) >> tileShift;
+                byte code = input[tileIndex];
                 TConverter.Convert(buffer, &VqCodebook[code * 8]);
                 buffer.RmoveX(TConverter.Xpp);
             }
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs
@@ -76,9 +76,9 @@

     internal void SetMipmap(int level)
     {
-        uint offset = 0;
-        for (int i = 0; i < level; i++)
-            offset += 1u << (2 * i);
+        if ((uint)level > 10)
+            throw new ArgumentOutOfRangeException(nameof(level));
+        uint offset = (uint)(((1UL << (2 * level)) - 1) / 3);
         _currentMipmap = _currentLine = _currentPixel = _bufferStart + offset;
         _pixelsPerLine = 1u << level;
     }
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
@@ -500,7 +500,7 @@
                         if (i == 0)
                         {
                             using var levelZero = new PvrPixelBuffer<uint>();
-                            levelZero.Init(2, 2, false);
+                            levelZero.Init(2, 2);
                             if (Tcw.PixelFmt == (uint)PixelFormat.PixelYUV)
                                 address = StartAddress + PvrTextureCache.VqMipPoint[1];
                             convert32(levelZero, vram + address, 2, 2);
@@ -573,7 +573,7 @@
                         if (i == 0)
                         {
                             using var levelZero = new PvrPixelBuffer<ushort>();
-                            levelZero.Init(2, 2, false);
+                            levelZero.Init(2, 2);
                             convert16(levelZero, vram + address, 2, 2);
                             *pixels16.Data() = *levelZero.Data(1, 1);
                             continue;
```

- [ ] **21.2 — P0 · après 7.4 et 21.1. Limiter les écritures planaires à la largeur allouée.** Dans `PvrBaseTextureCacheData.Update`, `stride` peut atteindre 992 pixels même pour une texture de largeur 8. `TexturePlanar` et `TexturePlanarVq` traitent actuellement toutes les tuiles de ce pas en écriture dans une destination de `Width * Height` pixels. Le code de troncature de fin de VRAM compte aussi des pixels bruts dans le cas où une tuile VQ ne consomme qu’un index d’un octet. La lecture du registre `TEXT_CONTROL` et les conversions de couleur gardent leur sens. [Chemin planaire Flycast][tex]

  - [ ] Appliquer les changements ci-dessous à `PvrTextureConversion.cs`, `PvrTextureConversion.Contracts.cs` et `PvrTextureCache.cs` dans le dossier PowerVR2. Le pas source sert à passer à la rangée suivante. La largeur visible et le pas destination servent à écrire la rangée. Calculer le coût d’une rangée **après** lecture du pas courant. Utiliser la taille valide pour le hash courant et la protection, conformément à 7.4. Pour le hash historique VQ dans `ComputeHash`, borner indépendamment `oldSize` à la longueur physique restante depuis `MipmapStartAddress - VqCodebookSize` avant de construire le `ReadOnlySpan`. Sur une entrée historiquement valide, graine et longueur restent identiques. Une source invalide suit le rejet de `Update`. Affecter `Dirty` lors d’un changement effectif du pas d’une texture à `StrideSel` au prochain `NeedsUpdate`, en mémorisant le pas du dernier upload réussi dans cette entrée. Lors du changement de pas, ôter l’ancien bloc de pages avant de le remplacer par celui calculé en 7.4. Si `UploadToGpu` échoue, remettre l’entrée à l’état sale, restaurer `Size` en `finally` et laisser le prochain essai recalculer la plage.
  - [ ] Ajouter à `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` des lignes sources aux couleurs distinctes, en brut et en VQ, pour `Width=8, stride=32`, `Width=64, stride=32` et `Width=stride`. Terminer la VRAM exactement après une rangée, puis un octet avant. Exiger une image correcte, des zones non écrites noires, aucune écriture dans les sentinelles, et la même invalidation après une écriture dans une rangée visible ou une modification de pas. En VQ tester l’index 255 sur la dernière rangée. Le bénéfice premier est la sûreté de la conversion.

```diff
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
@@ -287,9 +287,10 @@
     private static void TexturePlanar<T, TConverter>(PvrPixelBuffer<T> buffer, byte* input, uint width, uint height)
         where T : unmanaged where TConverter : IConvert<T>
     {
         buffer.Amove(0, 0);
         height /= TConverter.Ypp;
-        width /= TConverter.Xpp;
+        uint sourceTiles = width / TConverter.Xpp;
+        width = Math.Min(width, buffer.PixelsPerLine) / TConverter.Xpp;
         for (uint y = 0; y < height; y++)
         {
             for (uint x = 0; x < width; x++)
@@ -299,6 +300,7 @@
                 input += 8;
                 buffer.RmoveX(TConverter.Xpp);
             }
+            input += (sourceTiles - width) * 8u;
             buffer.RmoveY(TConverter.Ypp);
         }
     }
@@ -306,9 +308,10 @@
     private static void TexturePlanarVq<T, TConverter>(PvrPixelBuffer<T> buffer, byte* input, uint width, uint height)
         where T : unmanaged where TConverter : IConvert<T>
     {
         buffer.Amove(0, 0);
         height /= TConverter.Ypp;
-        width /= TConverter.Xpp;
+        uint sourceTiles = width / TConverter.Xpp;
+        width = Math.Min(width, buffer.PixelsPerLine) / TConverter.Xpp;
         for (uint y = 0; y < height; y++)
         {
             for (uint x = 0; x < width; x++)
@@ -316,7 +319,8 @@
                 byte code = *input++;
                 TConverter.Convert(buffer, &VqCodebook[code * 8]);
                 buffer.RmoveX(TConverter.Xpp);
             }
+            input += (sourceTiles - width) * 1u;
             buffer.RmoveY(TConverter.Ypp);
         }
     }
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.Contracts.cs
@@ -10,6 +10,7 @@
     private T* _currentLine;
     private T* _currentPixel;
     private uint _pixelsPerLine;
+    internal uint PixelsPerLine => _pixelsPerLine;

     ~PvrPixelBuffer() => Deinit();

diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
@@ -423,14 +423,17 @@

         uint heightLimit = Height;
         uint originalSize = Size;
-        if (StartAddress > PvrMemory.VramSize || MipmapStartAddress + Size > PvrMemory.VramSize)
+        bool planar = Tcw.ScanOrder != 0 && _format.Pl32 is not null;
+        uint rowBytes = planar ? (Tcw.VQ_Comp != 0 ? stride / 4u : stride * (uint)_format.BitsPerPixel / 8u) : 0u;
+        if (planar)
+            Size = checked(rowBytes * Height);
+        if (StartAddress >= PvrMemory.VramSize || (ulong)MipmapStartAddress + Size > PvrMemory.VramSize)
         {
             heightLimit = 0;
-            if (MipmapStartAddress < PvrMemory.VramSize && MipmapStartAddress + Size > PvrMemory.VramSize
-                && Tcw.ScanOrder != 0)
+            if (rowBytes != 0 && MipmapStartAddress < PvrMemory.VramSize)
             {
-                heightLimit = (PvrMemory.VramSize - MipmapStartAddress) * 8 / stride / (uint)_format.BitsPerPixel;
-                Size = stride * heightLimit * (uint)_format.BitsPerPixel / 8;
+                heightLimit = Math.Min((uint)Height, (PvrMemory.VramSize - MipmapStartAddress) / rowBytes);
+                Size = rowBytes * heightLimit;
             }
             if (heightLimit == 0)
             {
```

- [ ] **21.3 — P2 · après 21.2. Conversion SIMD RGB565 planaire vers RGBA et BGRA.** Dans `PvrTextureConversion.OpenGl/DirectX.tex565_PL32`, huit texels contigus peuvent être élargis en deux vecteurs de quatre mots et stockés directement dans le niveau courant. `PvrUnpacker565To32.Unpack` réplique les bits de poids fort dans les bits de poids faible. Une multiplication approximative par 255 changerait des couleurs. Le traitement scalaire du dernier groupe utilise le même unpacker. Le partage porte sur les trois backends lorsqu’ils sélectionnent cette entrée du tableau des formats. Le mipmap, le RTT et les textures déjà conservées en 16 bits suivent leurs conversions dédiées. [Flycast][tex] · [Intrinsèques Vector128 de .NET](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.intrinsics.vector128)

  - [ ] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs` avec le patch ci-dessous. `buffer.PixelsPerLine` vient de 21.2. Le test d’accélération précède les rangées. Sur une architecture non accélérée, le packer scalaire reçoit les paramètres d’origine.
  - [ ] Ajouter à `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` la comparaison des 65 536 valeurs RGB565, dans les deux ordres de couleur. Contrôler une source décalée, des couleurs pures, une largeur comprenant une queue de quatre texels, un pas plus large et plus étroit, et des sentinelles de part et d’autre. Exiger les mêmes octets en mode matériel et scalaire. Sur les relevés existants distinguer les défauts de cache texture qui appellent la conversion et les images qui ne la sollicitent jamais.

```diff
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
@@ -1,5 +1,7 @@
 using System.IO.Hashing;
 using System.Numerics;
+using System.Runtime.CompilerServices;
+using System.Runtime.Intrinsics;
 using static RetroMediaLab.Chips.Video.NEC.PowerVr2.PvrRegisters;

 namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;
@@ -372,10 +374,54 @@
     internal static readonly PvrTextureConverter<uint> texPAL4_VQ32 = TextureVq<uint, TwiddlePal4<uint, PaletteUnpacker<uint>>>;
     internal static readonly PvrTextureConverter<uint> texPAL8_VQ32 = TextureVq<uint, TwiddlePal8<uint, PaletteUnpacker<uint>>>;

+    private static void Texture565Planar32<TPacker>(PvrPixelBuffer<uint> buffer, byte* input,
+        uint width, uint height) where TPacker : IPvrColorPacker
+    {
+        if (!Vector128.IsHardwareAccelerated
+            || (typeof(TPacker) != typeof(PvrRgbaPacker) && typeof(TPacker) != typeof(PvrBgraPacker)))
+        {
+            TexturePlanar<uint, Planar<uint, PvrUnpacker565To32<TPacker>>>(buffer, input, width, height);
+            return;
+        }
+
+        uint sourceWidth = width & ~3u;
+        uint visibleWidth = Math.Min(width, buffer.PixelsPerLine) & ~3u;
+        ushort* source = (ushort*)input;
+        for (uint y = 0; y < height; y++, source += sourceWidth)
+        {
+            uint* destination = buffer.Data(0, y);
+            uint x = 0;
+            for (; x + 8 <= visibleWidth; x += 8)
+            {
+                var (lower, upper) = Vector128.Widen(Unsafe.ReadUnaligned<Vector128<ushort>>(source + x));
+                Unsafe.WriteUnaligned(destination + x, Expand565<TPacker>(lower));
+                Unsafe.WriteUnaligned(destination + x + 4, Expand565<TPacker>(upper));
+            }
+            for (; x < visibleWidth; x++)
+                destination[ ] = PvrUnpacker565To32<TPacker>.Unpack(source[ ]);
+        }
+    }
+
+    private static Vector128<uint> Expand565<TPacker>(Vector128<uint> word)
+        where TPacker : IPvrColorPacker
+    {
+        var mask5 = Vector128.Create(31u);
+        var red = (word >> 11) & mask5;
+        var green = (word >> 5) & Vector128.Create(63u);
+        var blue = word & mask5;
+        red = (red << 3) | (red >> 2);
+        green = (green << 2) | (green >> 4);
+        blue = (blue << 3) | (blue >> 2);
+        var opaque = Vector128.Create(0xff000000u);
+        return typeof(TPacker) == typeof(PvrBgraPacker)
+            ? opaque | (red << 16) | (green << 8) | blue
+            : opaque | (blue << 16) | (green << 8) | red;
+    }
+
     internal static class OpenGl
     {
         internal static readonly PvrTextureConverter<uint> texYUV422_PL = TexturePlanar<uint, PlanarYuv<PvrRgbaPacker>>;
-        internal static readonly PvrTextureConverter<uint> tex565_PL32 = TexturePlanar<uint, Planar<uint, PvrUnpacker565To32<PvrRgbaPacker>>>;
+        internal static readonly PvrTextureConverter<uint> tex565_PL32 = Texture565Planar32<PvrRgbaPacker>;
         internal static readonly PvrTextureConverter<uint> tex1555_PL32 = TexturePlanar<uint, Planar<uint, PvrUnpacker1555To32<PvrRgbaPacker>>>;
         internal static readonly PvrTextureConverter<uint> tex4444_PL32 = TexturePlanar<uint, Planar<uint, PvrUnpacker4444To32<PvrRgbaPacker>>>;
         internal static readonly PvrTextureConverter<uint> texYUV422_PLVQ = TexturePlanarVq<uint, PlanarYuv<PvrRgbaPacker>>;
@@ -413,7 +459,7 @@
     internal static class DirectX
     {
         internal static readonly PvrTextureConverter<uint> texYUV422_PL = TexturePlanar<uint, PlanarYuv<PvrBgraPacker>>;
-        internal static readonly PvrTextureConverter<uint> tex565_PL32 = TexturePlanar<uint, Planar<uint, PvrUnpacker565To32<PvrBgraPacker>>>;
+        internal static readonly PvrTextureConverter<uint> tex565_PL32 = Texture565Planar32<PvrBgraPacker>;
         internal static readonly PvrTextureConverter<uint> tex1555_PL32 = TexturePlanar<uint, Planar<uint, PvrUnpacker1555To32<PvrBgraPacker>>>;
         internal static readonly PvrTextureConverter<uint> tex4444_PL32 = TexturePlanar<uint, Planar<uint, PvrUnpacker4444To32<PvrBgraPacker>>>;
         internal static readonly PvrTextureConverter<uint> texYUV422_PLVQ = TexturePlanarVq<uint, PlanarYuv<PvrBgraPacker>>;
```

- [ ] **21.4 — P1 · après 7.4 et 21.1. Palettes PAL4/PAL8 mises à jour par banque.** `PvrRegisters.Write` marque toute la palette au changement d’un mot. `UpdatePalette` convertit ensuite les 1 024 entrées, calcule 64 empreintes de 16 entrées et quatre empreintes de 256. Le chemin proposé met à jour les groupes touchés en mode synchrone. Un changement de format, d’ordre des couleurs, une restauration et un reset matériel exigent une reconstruction complète. Le mode threadé garde sa publication complète jusqu’à ce que la durée de vie de la palette d’une trame soit garantie. [Cache et palettes Flycast][tex] · [Envoi du rendu Flycast][render]

  - [ ] Appliquer les changements ci-dessous à `PvrRegisters.cs`, `PvrCore.cs`, `PvrTextureCache.cs` et `PvrTextureConversion.cs`. Les bits représentent **64 groupes de 16 entrées**. Une écriture à cheval sur deux groupes marque les deux. L’empreinte de 256 couvre toujours ses 1 024 octets avec la graine 7. Le tableau GPU reçoit toujours une palette complète. Les textures palettisées côté GPU conservent leurs indices et leur bank select dans le shader. Les formats 1555, 565, 4444 et 8888 reprennent les huit conversions existantes.
  - [ ] Dans `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs`, comparer les deux tables de couleurs et les 68 empreintes au recalcul complet après une écriture isolée, plusieurs écritures dans un groupe, aux frontières 15/16 et 255/256, une répétition identique, un changement de format, un changement d’ordre RGBA/BGRA et un savestate. Comparer les modes avec les mêmes commandes TA. Le bitmap est un état dérivé, reconstruit après chargement.
  - [ ] Dans `PowerVr2Ta.Context.Contracts.cs` (`RenderContext`), `PvrRenderer.cs` (`StartRender` et consommation après `DequeueRender`) et les consommateurs `PvrDx11Renderer`, `PvrGles` et `PvrVulkanRenderer`, si 7.5 introduit **deux contextes de palettes simultanément en vol**, attacher la même référence de version immuable aux contextes qui partagent une palette. Au changement et avant publication dans la file, construire une version avec les arrays 16/32, leurs 64+4 empreintes et le format. La capturer avant de rendre le contexte visible au consommateur. Les shaders, le cache et le décodeur CPU doivent lire la version attachée au contexte rendu. Le dernier rendu qui utilise une version en possède la référence jusqu’à `FinishRender`. Ne garder un snapshot GPU que jusqu’au signal d’achèvement correspondant. Ce prolongement est conditionnel à l’architecture à deux contextes. Critère discriminant : deux trames en vol, même index et couleurs opposées, dans les deux ordres d’achèvement. Une permutation de leurs couleurs invalide l’implémentation.

```diff
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRegisters.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRegisters.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRegisters.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRegisters.cs
@@ -5,7 +5,13 @@

 internal static unsafe partial class PvrRegisters
 {
-    internal static bool PalNeedsUpdate = true;
+    private static long _dirtyPaletteGroups = -1;
+
+    internal static void InvalidatePalette() =>
+        System.Threading.Interlocked.Exchange(ref _dirtyPaletteGroups, -1L);
+
+    internal static ulong TakeDirtyPaletteGroups() =>
+        unchecked((ulong)System.Threading.Interlocked.Exchange(ref _dirtyPaletteGroups, 0L));
     internal static readonly byte[] RegisterBytes = GC.AllocateArray<byte>(RegisterSize, pinned: true);

     private static readonly SortedDictionary<uint, string> RegisterNames = new()
@@ -206,13 +212,25 @@
                 return;

             case PAL_RAM_CTRL_addr:
-                PalNeedsUpdate = PalNeedsUpdate || ((data ^ PAL_RAM_CTRL) & 3) != 0;
-                break;
+                bool formatChanged = ((data ^ PAL_RAM_CTRL) & 3) != 0;
+                PvrReg<uint>(address) = data;
+                if (formatChanged)
+                    InvalidatePalette();
+                return;

             default:
-                if (address >= PALETTE_RAM_START_addr && PvrReg<uint>(address) != data)
-                    PalNeedsUpdate = true;
-                else if (address >= FOG_TABLE_START_addr && address <= FOG_TABLE_END_addr && PvrReg<uint>(address) != data)
+                if (address >= PALETTE_RAM_START_addr && address <= PALETTE_RAM_END_addr)
+                {
+                    if (PvrReg<uint>(address) != data)
+                    {
+                        PvrReg<uint>(address) = data;
+                        uint offset = address - PALETTE_RAM_START_addr;
+                        ulong bits = (1UL << (int)(offset >> 6)) | (1UL << (int)((offset + 3) >> 6));
+                        System.Threading.Interlocked.Or(ref _dirtyPaletteGroups, unchecked((long)bits));
+                    }
+                    return;
+                }
+                if (address >= FOG_TABLE_START_addr && address <= FOG_TABLE_END_addr && PvrReg<uint>(address) != data)
                     PvrRenderer.UpdateFogTable();
                 break;
         }
@@ -223,7 +241,10 @@
     internal static void Reset(bool hard)
     {
         if (hard)
+        {
             Array.Clear(RegisterBytes);
+            InvalidatePalette();
+        }
         ID_Reg = 0x17FD11DB;
         REVISION = 0x00000011;
         SOFTRESET = 0x00000007;
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrCore.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrCore.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrCore.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrCore.cs
@@ -77,6 +77,6 @@
         if (!rollback)
             PvrMemory.Vram.Deserialize(reader);
         PvrElan.ForPlatform?.Deserialize(reader, version, rollback);
-        PvrRegisters.PalNeedsUpdate = true;
+        PvrRegisters.InvalidatePalette();
     }
 }
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs
@@ -634,7 +634,7 @@
     internal static partial void SetDirectXColorOrder(bool enabled)
     {
         PvrTextureConversion.Formats = enabled ? PvrTextureConversion.DirectX.Formats : PvrTextureConversion.OpenGl.Formats;
-        PalNeedsUpdate = true;
+        InvalidatePalette();
     }

     internal partial void Invalidate()
diff --git a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
--- a/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
+++ b/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureConversion.cs
@@ -59,38 +59,67 @@

     internal static void UpdatePalette()
     {
-        if (!PalNeedsUpdate)
+        ulong changed = TakeDirtyPaletteGroups();
+        if (changed == 0)
             return;
-        PalNeedsUpdate = false;
-        PvrRenderer.UpdatePalette();
+        try
+        {
+            if (PvrConfiguration.ThreadedRendering)
+                changed = ulong.MaxValue;
+            if (changed == ulong.MaxValue)
+                ConvertPaletteRange(0, 1024);

+            int banks = 0;
+            for (ulong remaining = changed; remaining != 0; remaining &= remaining - 1)
+            {
+                int group = BitOperations.TrailingZeroCount(remaining);
+                int start = group << 4;
+                if (changed != ulong.MaxValue)
+                    ConvertPaletteRange(start, start + 16);
+                PaletteHash16[group] = XxHash32.HashToUInt32(new ReadOnlySpan<byte>(PALETTE_RAM + start, 64), 7);
+                banks |= 1 << (group >> 4);
+            }
+            for (int bank = 0; bank < 4; bank++)
+                if ((banks & (1 << bank)) != 0)
+                    PaletteHash256[bank] = XxHash32.HashToUInt32(new ReadOnlySpan<byte>(PALETTE_RAM + bank * 256, 1024), 7);
+            PvrRenderer.UpdatePalette();
+        }
+        catch
+        {
+            InvalidatePalette();
+            throw;
+        }
+    }
+
+    private static void ConvertPaletteRange(int first, int end)
+    {
         if (!PvrRuntime.IsDirectX(PvrConfiguration.RendererType))
         {
             switch (PAL_RAM_CTRL & 3)
             {
                 case 0:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                     {
                         Palette16Ram[i] = PvrUnpacker1555.Unpack(PALETTE_RAM[i]);
                         Palette32Ram[i] = PvrUnpacker1555To32<PvrRgbaPacker>.Unpack(PALETTE_RAM[i]);
                     }
                     break;
                 case 1:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                     {
                         Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(PALETTE_RAM[i]);
                         Palette32Ram[i] = PvrUnpacker565To32<PvrRgbaPacker>.Unpack(PALETTE_RAM[i]);
                     }
                     break;
                 case 2:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                     {
                         Palette16Ram[i] = PvrUnpacker4444.Unpack(PALETTE_RAM[i]);
                         Palette32Ram[i] = PvrUnpacker4444To32<PvrRgbaPacker>.Unpack(PALETTE_RAM[i]);
                     }
                     break;
                 case 3:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                         Palette32Ram[i] = PvrUnpacker8888<PvrRgbaPacker>.Unpack(PALETTE_RAM[i]);
                     break;
             }
@@ -100,37 +129,32 @@
             switch (PAL_RAM_CTRL & 3)
             {
                 case 0:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                     {
                         Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(PALETTE_RAM[i]);
                         Palette32Ram[i] = PvrUnpacker1555To32<PvrBgraPacker>.Unpack(PALETTE_RAM[i]);
                     }
                     break;
                 case 1:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                     {
                         Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(PALETTE_RAM[i]);
                         Palette32Ram[i] = PvrUnpacker565To32<PvrBgraPacker>.Unpack(PALETTE_RAM[i]);
                     }
                     break;
                 case 2:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                     {
                         Palette16Ram[i] = PvrNopUnpacker<ushort>.Unpack(PALETTE_RAM[i]);
                         Palette32Ram[i] = PvrUnpacker4444To32<PvrBgraPacker>.Unpack(PALETTE_RAM[i]);
                     }
                     break;
                 case 3:
-                    for (int i = 0; i < 1024; i++)
+                    for (int i = first; i < end; i++)
                         Palette32Ram[i] = PvrNopUnpacker<uint>.Unpack(PALETTE_RAM[i]);
                     break;
             }
         }
-
-        for (int i = 0; i < PaletteHash16.Length; i++)
-            PaletteHash16[i] = XxHash32.HashToUInt32(new ReadOnlySpan<byte>(PALETTE_RAM + (i << 4), 16 * 4), 7);
-        for (int i = 0; i < PaletteHash256.Length; i++)
-            PaletteHash256[i] = XxHash32.HashToUInt32(new ReadOnlySpan<byte>(PALETTE_RAM + (i << 8), 256 * 4), 7);
     }

     private static uint Yuv422<TPacker>(int y, int u, int v) where TPacker : IPvrColorPacker
```

- [ ] **21.5 — P2 · après 2.7, 11.7 et 19.1. Vectoriser FIPR et FTRV en conservant l’ordre des opérations.** Candidat AVX implémenté sous SH4_VECTOR_GEOMETRY, désactivé par défaut. Deux cas Debug existants sur les banques flottantes passent avec et sans le symbole. Les vecteurs complets et les mesures séparées restent ouverts. Les deux implémentations locales multiplient quatre paires de valeurs étendues en `double`. `FTRV` calcule quatre composantes indépendantes. Paralléliser ces quatre résultats permet de conserver l’ordre d’addition de chaque produit scalaire. `FIPR` peut vectoriser les quatre multiplications, suivies des trois additions scalaires dans l’ordre original. Les opérations vectorielles AVX distinctes dans ce patch empêchent la contraction en FMA. Le résultat reste converti vers binary32 au même endroit et `FixNaN` reste appliqué. Un NaN ou un infini dans les entrées reprend l’ancien ordre des opérandes propre à chaque moteur. [FPU et précision SH‑4][shman] · [FPU Flycast][fpu] · [Opérations SHIL][shil] · [Signatures AVX de .NET](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.intrinsics.x86.avx)

  - [ ] Appliquer les changements arithmétiques dans `Sh4.Core.Contracts.cs` (`Sh4FloatingPoint`), `Sh4.Interpreter.Fpu.cs` et `Sh4.ShilCanonical.cs`. Le point d’appel conserve les contrôles PR/FD, les banques et les effets FPSCR de 2.7. Si la réalisation de 2.7 a modifié ces lignes, remplacer seulement l’expression du produit scalaire ou des quatre sommes à l’intérieur de sa phase de calcul. Garder sa phase de décision des exceptions **avant** l’écriture de FR. Aucun test CPU supplémentaire par produit lorsqu’AVX est matériellement absent après spécialisation du JIT. Le chemin non AVX et les cas exceptionnels reprennent les formules existantes.
  - [ ] Étendre le test FPU SH-4 de 2.8 aux deux banques physiques alternées par FR/XF, aux quatre positions de FV et à tous les couples source/destination de FIPR, à une matrice asymétrique, des annulations, des résultats exactement à mi-chemin, ±0, NaN invités, infinis et subnormaux. Pour chaque mode RM/DN permis comparer les bits des quatre destinations, les registres non écrits, T, FPSCR et les exceptions. Faire une exécution avec destination=source. Vérifier les conditions correspondantes de l’architecture pour PR et FD séparément. La fidélité des flags et des arrondis doit tenir aussi en mode strict. Le désassemblage doit contenir l’extension float→double, les produits et les additions séparés. Chronométrer séparément FIPR et FTRV dans les profils existants avant d’activer l’un ou l’autre par défaut.

```diff
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Core.Contracts.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Core.Contracts.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Core.Contracts.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Core.Contracts.cs
@@ -1,3 +1,7 @@
+using System.Runtime.InteropServices;
+using System.Runtime.Intrinsics;
+using System.Runtime.Intrinsics.X86;
+
 namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

 internal sealed class Sh4InstructionException(uint programCounter, Sh4ExceptionEvent exceptionEvent) : Exception
@@ -19,6 +23,49 @@

 internal static class Sh4FloatingPoint
 {
+    private static Vector128<float> Four(ReadOnlySpan<float> values) =>
+        Vector128.LoadUnsafe(ref MemoryMarshal.GetReference(values));
+
+    private static bool HasNonFinite(Vector128<float> values)
+    {
+        var exponent = Vector128.Create(0x7f800000u);
+        return Vector128.EqualsAny(values.AsUInt32() & exponent, exponent);
+    }
+
+    internal static bool TryDot(ReadOnlySpan<float> left, ReadOnlySpan<float> right, out double result)
+    {
+        result = 0;
+        if (!Avx.IsSupported || left.Length < 4 || right.Length < 4)
+            return false;
+        Vector128<float> l = Four(left), r = Four(right);
+        if (HasNonFinite(l) || HasNonFinite(r))
+            return false;
+        var p = Avx.Multiply(Avx.ConvertToVector256Double(l), Avx.ConvertToVector256Double(r));
+        result = ((p.GetElement(0) + p.GetElement(1)) + p.GetElement(2)) + p.GetElement(3);
+        return true;
+    }
+
+    internal static bool TryTransform(ReadOnlySpan<float> vector, ReadOnlySpan<float> matrix,
+        out Vector256<double> result)
+    {
+        result = default;
+        if (!Avx.IsSupported || vector.Length < 4 || matrix.Length < 16)
+            return false;
+
+        var v = Four(vector);
+        Vector128<float> m0 = Four(matrix), m1 = Four(matrix.Slice(4));
+        Vector128<float> m2 = Four(matrix.Slice(8)), m3 = Four(matrix.Slice(12));
+        if (HasNonFinite(v) || HasNonFinite(m0) || HasNonFinite(m1) || HasNonFinite(m2) || HasNonFinite(m3))
+            return false;
+
+        var p0 = Avx.Multiply(Avx.ConvertToVector256Double(m0), Vector256.Create((double)v.GetElement(0)));
+        var p1 = Avx.Multiply(Avx.ConvertToVector256Double(m1), Vector256.Create((double)v.GetElement(1)));
+        var p2 = Avx.Multiply(Avx.ConvertToVector256Double(m2), Vector256.Create((double)v.GetElement(2)));
+        var p3 = Avx.Multiply(Avx.ConvertToVector256Double(m3), Vector256.Create((double)v.GetElement(3)));
+        result = Avx.Add(Avx.Add(Avx.Add(p0, p1), p2), p3);
+        return true;
+    }
+
     internal static float FixNaN(float value)
     {
 #if SH4_STRICT_MODE
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Fpu.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Fpu.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Fpu.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Fpu.cs
@@ -378,10 +378,14 @@
         int m = (GetN(opcode) & 0x3) << 2;
         if (!context.Fpscr.Pr)
         {
-            double idp = (double)context.FloatingRegisters[n + 0] * context.FloatingRegisters[m + 0];
-            idp += (double)context.FloatingRegisters[n + 1] * context.FloatingRegisters[m + 1];
-            idp += (double)context.FloatingRegisters[n + 2] * context.FloatingRegisters[m + 2];
-            idp += (double)context.FloatingRegisters[n + 3] * context.FloatingRegisters[m + 3];
+            if (!Sh4FloatingPoint.TryDot(context.FloatingRegisters.Slice(n, 4),
+                context.FloatingRegisters.Slice(m, 4), out double idp))
+            {
+                idp = (double)context.FloatingRegisters[n + 0] * context.FloatingRegisters[m + 0];
+                idp += (double)context.FloatingRegisters[n + 1] * context.FloatingRegisters[m + 1];
+                idp += (double)context.FloatingRegisters[n + 2] * context.FloatingRegisters[m + 2];
+                idp += (double)context.FloatingRegisters[n + 3] * context.FloatingRegisters[m + 3];
+            }

             context.FloatingRegisters[n + 3] = Sh4FloatingPoint.FixNaN((float)idp);
         }
@@ -529,25 +533,37 @@

         if (!context.Fpscr.Pr)
         {
-            double v1 = (double)context.ExtendedFloatingRegisters[0]  * context.FloatingRegisters[n + 0] +
-                        (double)context.ExtendedFloatingRegisters[4]  * context.FloatingRegisters[n + 1] +
-                        (double)context.ExtendedFloatingRegisters[8]  * context.FloatingRegisters[n + 2] +
-                        (double)context.ExtendedFloatingRegisters[12] * context.FloatingRegisters[n + 3];
+            double v1, v2, v3, v4;
+            if (Sh4FloatingPoint.TryTransform(context.FloatingRegisters.Slice(n, 4),
+                context.ExtendedFloatingRegisters, out var result))
+            {
+                v1 = result.GetElement(0);
+                v2 = result.GetElement(1);
+                v3 = result.GetElement(2);
+                v4 = result.GetElement(3);
+            }
+            else
+            {
+                v1 = (double)context.ExtendedFloatingRegisters[0]  * context.FloatingRegisters[n + 0] +
+                            (double)context.ExtendedFloatingRegisters[4]  * context.FloatingRegisters[n + 1] +
+                            (double)context.ExtendedFloatingRegisters[8]  * context.FloatingRegisters[n + 2] +
+                            (double)context.ExtendedFloatingRegisters[12] * context.FloatingRegisters[n + 3];

-            double v2 = (double)context.ExtendedFloatingRegisters[1]  * context.FloatingRegisters[n + 0] +
-                        (double)context.ExtendedFloatingRegisters[5]  * context.FloatingRegisters[n + 1] +
-                        (double)context.ExtendedFloatingRegisters[9]  * context.FloatingRegisters[n + 2] +
-                        (double)context.ExtendedFloatingRegisters[13] * context.FloatingRegisters[n + 3];
+                v2 = (double)context.ExtendedFloatingRegisters[1]  * context.FloatingRegisters[n + 0] +
+                            (double)context.ExtendedFloatingRegisters[5]  * context.FloatingRegisters[n + 1] +
+                            (double)context.ExtendedFloatingRegisters[9]  * context.FloatingRegisters[n + 2] +
+                            (double)context.ExtendedFloatingRegisters[13] * context.FloatingRegisters[n + 3];

-            double v3 = (double)context.ExtendedFloatingRegisters[2]  * context.FloatingRegisters[n + 0] +
-                        (double)context.ExtendedFloatingRegisters[6]  * context.FloatingRegisters[n + 1] +
-                        (double)context.ExtendedFloatingRegisters[10] * context.FloatingRegisters[n + 2] +
-                        (double)context.ExtendedFloatingRegisters[14] * context.FloatingRegisters[n + 3];
+                v3 = (double)context.ExtendedFloatingRegisters[2]  * context.FloatingRegisters[n + 0] +
+                            (double)context.ExtendedFloatingRegisters[6]  * context.FloatingRegisters[n + 1] +
+                            (double)context.ExtendedFloatingRegisters[10] * context.FloatingRegisters[n + 2] +
+                            (double)context.ExtendedFloatingRegisters[14] * context.FloatingRegisters[n + 3];

-            double v4 = (double)context.ExtendedFloatingRegisters[3]  * context.FloatingRegisters[n + 0] +
-                        (double)context.ExtendedFloatingRegisters[7]  * context.FloatingRegisters[n + 1] +
-                        (double)context.ExtendedFloatingRegisters[11] * context.FloatingRegisters[n + 2] +
-                        (double)context.ExtendedFloatingRegisters[15] * context.FloatingRegisters[n + 3];
+                v4 = (double)context.ExtendedFloatingRegisters[3]  * context.FloatingRegisters[n + 0] +
+                            (double)context.ExtendedFloatingRegisters[7]  * context.FloatingRegisters[n + 1] +
+                            (double)context.ExtendedFloatingRegisters[11] * context.FloatingRegisters[n + 2] +
+                            (double)context.ExtendedFloatingRegisters[15] * context.FloatingRegisters[n + 3];
+            }

             context.FloatingRegisters[n + 0] = Sh4FloatingPoint.FixNaN((float)v1);
             context.FloatingRegisters[n + 1] = Sh4FloatingPoint.FixNaN((float)v2);
diff --git a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.ShilCanonical.cs b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.ShilCanonical.cs
--- a/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.ShilCanonical.cs
+++ b/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.ShilCanonical.cs
@@ -1388,16 +1388,28 @@
     [UnmanagedCallersOnly]
     private static float Execute_fipr(float* left, float* right)
     {
-        return InnerProduct(left, right, 1);
+        return Sh4FloatingPoint.TryDot(new ReadOnlySpan<float>(left, 4), new ReadOnlySpan<float>(right, 4), out double result)
+            ? FixNaN((float)result) : InnerProduct(left, right, 1);
     }

     [UnmanagedCallersOnly]
     private static void Execute_ftrv(float* destination, float* vector, float* matrix)
     {
-        float first = InnerProduct(vector, matrix, 4);
-        float second = InnerProduct(vector, matrix + 1, 4);
-        float third = InnerProduct(vector, matrix + 2, 4);
-        float fourth = InnerProduct(vector, matrix + 3, 4);
+        float first, second, third, fourth;
+        if (Sh4FloatingPoint.TryTransform(new ReadOnlySpan<float>(vector, 4), new ReadOnlySpan<float>(matrix, 16), out var result))
+        {
+            first = FixNaN((float)result.GetElement(0));
+            second = FixNaN((float)result.GetElement(1));
+            third = FixNaN((float)result.GetElement(2));
+            fourth = FixNaN((float)result.GetElement(3));
+        }
+        else
+        {
+            first = InnerProduct(vector, matrix, 4);
+            second = InnerProduct(vector, matrix + 1, 4);
+            third = InnerProduct(vector, matrix + 2, 4);
+            fourth = InnerProduct(vector, matrix + 3, 4);
+        }
         destination[0] = first;
         destination[1] = second;
         destination[2] = third;
```

## 22. Périphériques internes qui partagent le scheduler du SH‑4

- [ ] **22.1 — P1 de validation · après 4.7, 5.1 et 5.5. Protéger les lectures à effet de bord et les échéances des modules.** Ces chemins déterminent si les améliorations de dispatch et de mémoire permettent encore au BIOS et aux jeux d’observer les bons registres. Leur lecture statique ne justifie pas un nouveau thread ou une accélération dédiée.

  - [ ] Étendre `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` avec les transactions suivantes dans un contexte SH‑4 isolé. Dans `Sh4.TimerRegisters.cs`, poser `TCOR` et `TCNT` sur deux canaux, démarrer par `TSTR`, lire `TCNT` juste avant, à et après le sous-débordement, acquitter `UNF` puis arrêter un seul canal. Vérifier la valeur rechargée, sa prochaine échéance et l’état IRQ avec lecture intermédiaire ou sans lecture. `ReadCounterRegister` peut appeler `ReloadCounter` à la lecture. Le chemin P4 garde cet effet. Dans `Sh4.SerialRegisters.cs`, connecter le pipe de test, alimenter le FIFO de deux octets distincts, modifier sa cadence et vérifier l’ordre et la date relative des callbacks de `Sh4SerialFifoPort.ScheduledCallback`. Tester le mode inactif sans pipe et l’interruption de fin de transmission. Conserver le calcul `frameSize * cyclesPerBit`.
  - [ ] Dans le même fichier de test, vérifier `Sh4RealTimeClockRegisters.Initialize/Reset` pour RCR2 à 9 et les masques de registres. Le RTC interne du SH‑4 dans cette révision est une banque de registres, tandis que le RTC AICA a son mécanisme de temps et de sauvegarde. Dans `Sh4.BusStateController.cs`, `WritePortA/ReadPortA`, programmer les combinaisons PCTRA/PDTRA 8, B et C et les deux états des bits de données du test. Contrôler les bits de câble transmis par la plateforme et conserver séparément l’accès à l’identifiant de carte arcade. Critère commun : les mêmes valeurs, dates et interruptions en interpréteur et sur le chemin lent du dynarec sous les mêmes accès MMIO. [TMU Flycast](https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/modules/tmu.cpp) · [SCIF Flycast](https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/modules/serial.cpp) · [RTC interne Flycast](https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/modules/rtc.cpp) · [BSC Flycast](https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/modules/bsc.cpp).

<a id="ordre-execution"></a>

## Ordre global d’application

Appliquer les groupes dans l’ordre du tableau, puis les actions de chaque ligne de gauche à droite. Les identifiants sont stables pour retrouver le fichier, le code et son test dans les chapitres. Le signe « + » réunit une prescription et sa réalisation détaillée dans **une seule modification**. Cocher les deux références ensemble après la validation de cette modification. Les candidats conditionnels portent leur condition dans le chapitre concerné.

| Ordre | Composant | Actions dans l’ordre | Condition de passage |
|---:|---|---|---|
| 01 | Référence historique du banc et du numérateur | 1.1 → 1.2 → 1.3 | Même exécutable identifié, scène PAL, backend et présentation effectifs. Les anciennes mesures incompatibles gardent leur provenance. |
| 02 | Interpréteur SH‑4 et registres visibles | 2.1 → 2.2 → 2.3 → 2.4 → 2.5 → 2.6 + 14.7 → 2.7 → 2.8 | Achever SR, slots, MAC et FPSCR avant de réutiliser leurs résultats dans un bloc natif. |
| 03 | Interpréteur ARM7 et frontière audio | 3.1 → 3.2 → 3.3 | Référence d’opcodes, PC, cycles, FIQ et écritures audio pour ce moteur. |
| 04 | Adresses, pages et maîtres de bus | 4.1 → 4.2 → 4.3 → 4.4 → 4.5 → 4.6 → 4.7 → 5.1 → 5.2 → 5.3 → 5.4 → 5.5 → 22.1 | Les masters DMA, les accès CPU et le débogueur gardent une traduction et une invalidation cohérentes. |
| 05 | AICA commun et techniques de mixage | 6.1 + 14.1 → 6.2 → 6.3 + 13.1 → 6.4 → 20.1 → 20.2 → 20.3 | Vérifier la reprise au milieu du tampon, l’ordre des voix et la réponse aux registres avant les modifications du recompilateur DSP. |
| 06 | Données PVR, RTT et durée de vie des ressources | 7.1 + 16.2 → 7.2 → 7.3 → 14.6 → 7.4 → 21.1 → 21.2 → 21.3 → 21.4 → 7.5 → 7.6 | Bornes et identité des ressources précèdent toute lecture différée ou conversion SIMD. La capture immuable de palette décrite en 21.4 entre en service avec 7.5 si deux contextes se chevauchent. |
| 07 | Production, présentation et OIT | 8.1 + 17.1 → 8.2 → 8.3 → 8.4 → 9.1 → 9.2 → 9.3 → 9.4 → 9.5 → 9.6 → 9.7 → 9.8 + 17.2 | Conserver le crédit VBlank, la propriété de chaque surface et le signal de réutilisation de chaque emplacement GPU. WPF consomme l’image résolue par le backend choisi. |
| 08 | Périphériques et raccordements de machine | 10.1 + 14.2 → 10.2 + 14.3 → 10.3 → 10.4 + 14.4 → 10.5 → 10.6 + 14.5 → 10.7 + 14.8 | Le lecteur, Maple, la flash et le réseau utilisent les frontières et la durée de vie déjà établies. La commande de lecture LCD incertaine reste conditionnée à une réponse matérielle de référence. |
| 09 | Fondations du code natif | 15.1 → 11.6 → 12.1 → 12.2 → 13.4 + 15.2 | Établir la propriété des vues et des fonctions d’unwind avant de publier une adresse RX ou d’invalider une cible. 13.4 emploie la gestion de vues de 15.1 et le choix de moteur de 13.1 déjà réalisé en 05. |
| 10 | Compilation des blocs SH‑4 | 11.1 → 11.2 + 16.1 → 11.3 → 11.4 + 16.3 → 11.5 + 16.4 → 11.7 + 16.5 → 19.1 | Achever la matérialisation des valeurs et les conventions d’appel. Préserver la correction FMOV 64 bits, le dispatch FPCB et le mode FPU du thread. |
| 11 | Stores natifs, spécialisation et liaisons | 18.3 → 18.4 → 18.2 → 18.1 → 21.5 | Le store de référence et son traitement des fautes existent avant la garde commune. Les cibles dynamiques continuent de recevoir l’entrée canonique. Tester séparément l’entrée de transit et les calculs FPU partagés. |
| 12 | ARM7 natif et traducteur DSP | 12.3 → 12.4 → 12.5 → 12.6 → 12.7 → 19.2 → 13.2 → 13.3 → 13.5 → 13.6 → 19.3 | Confronter chaque moteur à son homologue. Une instruction interprétée, un appel natif auxiliaire et un programme DSP vide ont des effets différents sur le profil. |

**Validation groupée Debug.** Le banc BootTests du cœur Dreamcast passe ses 313 cas en 2 min 52 s sous Windows avec la compilation standard. Ce relevé couvre le cœur embarqué seulement. Les comparatifs de cadence, le candidat AVX et les validations propres aux autres plateformes restent ouverts.

- [ ] Valider la reprise vidéo sur Taxi 2 PAL en Debug.
  - [ ] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour journaliser les offres vidéo, les cycles et les VBlank avant de rejeter une présentation native invalide.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats des deux moteurs SH‑4 et l’absence de contexte traité par le PowerVR2.
  - [ ] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour relever le PC, le statut Holly et le compteur PowerVR2 des deux binaires sur les premiers VBlank.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le premier VBlank divergent et le résultat sous Vulkan.
  - [ ] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour recueillir les diagnostics existants de `PvrRenderer.StartRender` et déterminer si les commandes de rendu atteignent le PowerVR2 sans contexte Tile Accelerator.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec la première écriture de registre manquante et les exceptions MMU précédant la perte de rendu.
  - [ ] Modifier `artifacts/dreamcast-memory-validation/Program.cs` avec une option de diagnostic qui vide uniquement le cache Fast MMU après restauration pour isoler l’effet du repeuplement introduit par `Sh4Mmu.Deserialize`.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le résultat de cette comparaison.
  - [ ] Retirer l’option temporaire de vidage du cache Fast MMU de `artifacts/dreamcast-memory-validation/Program.cs`.
  - [ ] Construire la variante de diagnostic sous `artifacts/dreamcast-video-paths/mmu-protection-control` en utilisant temporairement les gardes de protection Fast MMU de la référence et comparer les commandes de rendu sur quatre VBlank.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le résultat de cette variante et vérifier la restauration des sources de production.
  - [ ] Construire sous `artifacts/dreamcast-video-paths/mmu-cache-control` une variante avec le cache de traductions de `HEAD` et les contrôles d’accès actuels, puis comparer les commandes PowerVR2 à partir du même état PAL.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le résultat du cache historique et l’exception rencontrée dans la surface native.
  - [ ] Construire sous `artifacts/dreamcast-video-paths/mmu-wince-control` une variante qui conserve la représentation des 64 entrées matérielles et retient les traductions Windows CE évincées par le remplacement de leur emplacement. Comparer les commandes PowerVR2 sur l’état PAL.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs` pour retrouver une traduction Windows CE déjà synthétisée après la recherche UTLB, avec la base de tables courante et l’ASID, sans modifier la taille de l’UTLB ni ajouter la traduction retrouvée à la table native.
  - [ ] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` pour vérifier la réutilisation des traductions Windows CE qui partagent le même emplacement matériel et l’invalidation au flush.
  - [ ] Créer une surcharge MSBuild temporaire sous `artifacts/dreamcast-video-paths` pour compiler le fichier de tests Dreamcast seul si les tests UPD780C1 empêchent la compilation, puis supprimer cette surcharge après exécution. Treize tests Fast MMU passent.
  - [ ] Construire le banc corrigé sous `artifacts/dreamcast-video-paths/mmu-wince-fixed`, reproduire la disposition des dépendances Veldrid du lanceur et produire les captures et mesures Taxi 2 PAL.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats du correctif sur les deux moteurs, en WPF puis en natif avec les dépendances privées du lanceur.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-wince-fixed` des mesures alternées avec et sans surface native à partir du même état PAL. Capture seule, surface native, capture seule donnent 3,44 / 3,46 / 3,46 FPS et le même PCM et décompte de cycles.
  - [ ] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour relever hors mesure l’état du contrôle des multiples correspondances et le nombre de pages effectivement présentes dans la table native Fast MMU.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs` pour remplacer le parcours intégral des 64 slots en cas de chevauchement par la recherche dans les quatre buckets de tailles de page. Garder la priorité des entrées matérielles, le résultat de double correspondance et le contrôle d’ASID.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les contrôles Fast MMU et le comparatif de cadence sur le même état PAL après ce changement.
  - [ ] Créer dans `artifacts/dreamcast-video-paths/mmu-buckets-after` un profil par échantillonnage .NET sur Taxi 2 en dynarec Debug, avec les rapports de temps inclusif et exclusif.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le premier coût structurant identifié dans le profil avant de choisir la prochaine modification.
  - [ ] Créer sous `artifacts/dreamcast-video-paths/mmu-buckets-after` le profil .NET de l’interpréteur sur le même état PAL pour attribuer le ralentissement visible dans les deux moteurs.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le coût des lectures d’instructions et des traductions observé en interpréteur.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs` pour réutiliser la dernière traduction Windows CE issue de la recherche de secours sur une tranche de 1 Kio, avec gardes de base de tables, d’ASID et de mode de comparaison. L’invalider sur publication d’une entrée UTLB, remplacement et flush. Garder la priorité de l’UTLB et limiter ce chemin récent à la recherche managée.
  - [ ] Construire le banc sous `artifacts/dreamcast-video-paths/mmu-wince-recent` et compléter `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les tests Fast MMU et la comparaison de cadence du dernier accès Windows CE.
  - [ ] Supprimer de Sh4.FastMmu.cs le second cache récent propre aux traductions Windows CE, ajouté pendant le diagnostic hors du point 4.3. Vérifier les tests Fast TLB.
  - [ ] Créer sous `artifacts/dreamcast-video-paths` un profil natif avec plages d’adresses de code généré et relever les fonctions x64 et managées qui concentrent le temps du dynarec Debug sur Taxi 2.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le résultat AMD uProf et la différence de chemin mémoire par rapport à `HEAD`.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs` pour faire passer les adresses de données P1/P2 par la voie directe uniquement lorsque SR.MD est actif. Envoyer toutes les autres adresses hautes vers la traduction actuelle.
  - [ ] Créer une surcharge MSBuild temporaire dans `artifacts/dreamcast-video-paths` pour compiler le fichier `DreamcastBootTests.CurrentCore.cs` sur le cœur actuel, puis supprimer la surcharge après exécution. Les 15 tests MMU du cœur actuel passent. Le fichier BootTests historique référence encore les types retirés `ISh4Bus` et `Sh4DirectRam`.
  - [ ] Construire le banc sous `artifacts/dreamcast-video-paths/mmu-p1p2` et compléter `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats des tests MMU du cœur actuel et de la comparaison A/B/B/A Taxi 2.
  - [ ] Construire sous `artifacts/dreamcast-video-paths` un binaire de diagnostic qui relève les accès de données par région, taille de page, droits PR/D et provenance de la traduction. Plus de 6,78 millions d’accès P0 concernent des traductions Windows CE retenues à pages de 4 Kio, PR=3, D=1. Les compteurs ont été retirés.
    - [ ] Supprimer le dossier de compilation incomplète `artifacts/dreamcast-video-paths/mmu-access-distribution` créé par l’échec faute d’espace.
    - [ ] Remplacer temporairement les deux DLL nécessaires dans `artifacts/dreamcast-video-paths/mmu-p1p2` pour relever l’histogramme, puis restaurer les DLL et le code du banc.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CacheAndTlbController.cs` pour vider la table native de données lors d’une écriture qui change TTB.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs` et `Sh4.Mmu.Contracts.cs` pour réutiliser la table native existante pour une traduction Windows CE retenue qui couvre toute la page native, avec droits PR=3, D=1 et aucune entrée UTLB ou traduction retenue de 1 Kio concurrente dans cette page. Limiter le calcul d’éligibilité au dynarec.
  - [ ] Construire la DLL Chips et la substituer durant le comparatif A/B/B/A Taxi 2 sous `artifacts/dreamcast-video-paths/mmu-p1p2`, puis restaurer la DLL de référence dans le banc.
  - [ ] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` avec un cas de remplissage d’une page Windows CE retenue, de priorité d’un mapping UTLB de 1 Kio dans la même page et d’invalidation lors du changement de TTB.
  - [ ] Créer sous `artifacts/dreamcast-video-paths` une surcharge temporaire pour compiler le fichier de tests mémoire Dreamcast et la supprimer après test. Les 14 tests Fast MMU ciblés passent.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le diagnostic, les tests et la comparaison Taxi 2 PAL.
  - [ ] Créer sous `artifacts/dreamcast-video-paths/mmu-p1p2` un profil AMD uProf avec la nouvelle DLL Chips pour déterminer le poids résiduel du dispatch des instructions et des accès de données managés avant la prochaine modification.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le nouveau profil AMD uProf.
  - [ ] Modifier `Sh4.FastMmu.cs`, `Sh4.Mmu.Contracts.cs`, `Sh4.BlockManager.cs` et `Sh4.CacheAndTlbController.cs` pour publier une traduction d’instruction WinCE de 4 Kio non concurrencée dans le pointeur récent déjà lu par le x64. La restreindre à l’ASID courant et invalider au remplacement UTLB, au flush ou au changement de TTB.
  - [ ] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` pour vérifier la publication de la traduction d’instruction récente et son invalidation lorsque la page reçoit une entrée de 1 Kio ou lorsque TTB change.
  - [ ] Construire la DLL Chips et alterner les passages Taxi 2 sous `artifacts/dreamcast-video-paths/mmu-p1p2` pour vérifier le débit, les cycles et le PCM. 14 tests Fast MMU et quatre passages valides.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le nouveau profil AMD uProf, qui mesure le coût de la vérification d’éligibilité des pages et des opérations FPU.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs` pour vérifier les conflits d’une page de 4 Kio via les buckets des quatre tailles de page et les quatre tranches de 1 Kio. Examiner les entrées de tous les ASID pour préserver les changements de privilège.
  - [ ] Produire les quatre relevés sous `artifacts/dreamcast-video-paths/mmu-p1p2` et supprimer la surcharge MSBuild temporaire utilisée pour les tests mémoire ciblés.
  - [ ] Compléter `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les 14 tests Fast MMU et le comparatif de cadence Taxi 2 après la réduction de ce parcours.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Fpu.cs` pour lire les bits de chaque opérande simple précision une seule fois dans FADD, FSUB, FMUL et FDIV, réutiliser la référence de destination et conserver l’ordre de validation FPSCR puis écriture de destination.
  - [ ] Créer sous `artifacts/dreamcast-video-paths/mmu-p1p2` les relevés FPU du cœur actuel et de Taxi 2, puis supprimer la surcharge MSBuild des tests ciblés.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats de cette comparaison FPU.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interface.cs` pour accéder aux bits des registres FR et XF via le même contexte natif borné que les accès flottants et généraux. Préserver la disposition et l’ordre des mots des paires.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-p1p2` le relevé des tests flottants et de cadence Taxi 2 après l’accès direct aux registres FR et XF. 94 tests et quatre passages valides.
  - [ ] Modifier `Sh4.Interpreter.Fpu.cs` pour calculer exactement les causes de FMUL/FDIV simple précision avec des significandes 24 bits et des produits sur 64 bits, et conserver le calcul large pour les significandes double précision.
  - [ ] Créer sous `artifacts/dreamcast-video-paths/mmu-p1p2` un test temporaire de comparaison UInt64/UInt128 sur les limites d’exposant et les résultats subnormaux, puis supprimer le code et la surcharge de compilation après exécution.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-p1p2` le relevé A/B/B/A du calcul FPSCR spécialisé et compléter `docs/emulation/dreamcast-fps-apres-corrections-memoire.md`.
  - [ ] Modifier `Sh4.X64Recompiler.cs` et `Sh4.Interpreter.Fpu.cs` pour évaluer un seul appel pour une suite de deux à quatre opérations `shop_fpu_status` à PC consécutifs dans un même bloc hors slots de délai. Conserver la validation FPSCR opération par opération, le premier trap et son SPC, la sortie de bloc et le budget de cycles.
  - [ ] Restaurer un appel par instruction à statut dans Sh4.X64Recompiler.cs et supprimer le relais par groupe dans Sh4.Interpreter.Fpu.cs. Le candidat ajouté au journal ne figure pas dans les prescriptions numérotées. Vérifier le trap sur la deuxième instruction avec le test existant.
  - [ ] Modifier `DreamcastBootTests.CurrentCore.cs` pour vérifier la fin de la séquence à la deuxième instruction flottante, son SPC, le résultat de la première instruction et l’absence d’écriture ultérieure.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-p1p2` le relevé des tests et de cadence Taxi 2, puis le consigner dans `docs/emulation/dreamcast-fps-apres-corrections-memoire.md`.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-wince-fixed` un nouveau relevé Direct3D 11 natif Debug avec la DLL Chips cumulant les correctifs, sur la fenêtre historique de 120 images après 90 appels de chauffe, et enregistrer les captures par moteur.
  - [ ] Modifier `Sh4.MmuCore.cs` et `Sh4.FastMmu.cs` pour réutiliser la traduction d’instruction Windows CE admissible d’une page de 4 Kio dans le chemin interpréteur. La limiter à l’ASID, au privilège et à la base de tables observés, préserver la priorité UTLB et vérifier les invalidations.
  - [ ] Modifier `DreamcastMemoryTests.cs` pour vérifier une lecture d’opcode issue de la page retenue, puis la lecture de la nouvelle entrée UTLB de 1 Kio. Les 14 tests ciblés passent.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-p1p2` le comparatif de l’interpréteur sur la scène PAL et consigner le résultat dans `docs/emulation/dreamcast-fps-apres-corrections-memoire.md`.
  - [ ] Supprimer les copies inutilisées de `libSkiaSharp.pdb` dans les répertoires de diagnostic terminés `artifacts/dreamcast-video-paths/mmu-protection-control`, `mmu-cache-control`, `mmu-wince-control`, `mmu-buckets-before` et `mmu-buckets-after`. 15 copies et 1,28 Go libérés. Relevés, captures et binaires conservés.
  - [ ] Modifier `Sh4.MmuCore.cs` et `Sh4.Mmu.Contracts.cs` pour faire servir la table existante des pages P0 intégralement lisibles et inscriptibles aux accès interprétés. Réutiliser la vérification d’éligibilité et les invalidations du dynarec. Conserver les tests d’alignement et le chemin d’exception.
  - [ ] Modifier `DreamcastMemoryTests.cs` pour vérifier que la lecture et l’écriture interprétées alimentent ou utilisent la table et respectent un mapping matériel introduit dans la même page.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-p1p2` le comparatif de l’interpréteur après réutilisation des pages de données et consigner le résultat dans `docs/emulation/dreamcast-fps-apres-corrections-memoire.md`.
  - [ ] Produire sous `artifacts/dreamcast-video-paths/mmu-wince-fixed` le relevé natif des deux moteurs avec la table commune, la fenêtre historique de 120 images et les captures finales. Résultats consignés.
  - [ ] Construire sous `artifacts/dreamcast-video-paths` un binaire de diagnostic qui mesure, sur Taxi 2, la part des instructions FPU à statut et des retours managés, afin de choisir un chemin x64 natif pour les cas dominants tout en conservant les causes et traps FPSCR.
    - [ ] Modifier temporairement `Sh4.Interpreter.Fpu.cs` et la DLL Chips du banc de Taxi 2 pour compter les opcodes, la taille des groupes et les exceptions. Restaurer les sources et la DLL après la capture du relevé.
    - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le décompte et la catégorie d’opération à traiter.
  - [ ] Évaluer la réduction des transitions FPU sur les FMUL isolées. Variante retirée après comparaison.
    - [ ] Modifier `Sh4.X64Recompiler.cs` et `Sh4.X64Recompiler.FloatingPoint.cs` pour émettre FMUL simple natif avec gardes de précision, exceptions et exposants, et exactitude détectée avec le produit double.
    - [ ] Construire la DLL témoin à partir des mêmes sources, avec uniquement le chemin FMUL natif désactivé. Restaurer les sources après compilation et la DLL de référence du banc après les passages A/B/B/A.
    - [ ] Modifier le relevé de cadence avec les contrôles ciblés du résultat, de FPSCR et de la reprise Taxi 2.
    - [ ] Retirer le chemin expérimental FMUL isolé de Sh4.X64Recompiler.cs et de Sh4.X64Recompiler.FloatingPoint.cs. Supprimer les deux répertoires de compilation temporaires sous rtifacts/dreamcast-video-paths/mmu-wince-fixed après restauration de la DLL du banc.
  - [ ] Retirer la publication supplémentaire du fetch Windows CE dans le pointeur natif récent de Sh4.FastMmu.cs et ses appels dans Sh4.BlockManager.cs, Sh4.CacheAndTlbController.cs, Sh4.Mmu.Contracts.cs et Sh4.MmuCore.cs. Retirer les attentes propres au raccourci dans DreamcastMemoryTests.cs. Conserver les assertions fonctionnelles de traduction et de priorité.
  - [ ] Rétablir les écritures PowerVR2 par le chemin Windows CE partagé dans Sh4.FastMmu.cs. Conserver les traductions après réutilisation de leur emplacement UTLB. Les reprises Taxi 2 en WPF et en présentation native ont publié toutes les images mesurées pour chaque moteur.

**Intersections à respecter.** En 11.5/16.4, la comparaison finale doit laisser SR.T architecturalement lisible. En 18.1, réserver l’entrée secondaire aux arêtes qui garantissent le registre de transit. Une liaison calculée selon 18.2, une entrée FPCB, une reprise d’exception ou une inspection du débogueur prennent l’entrée canonique. En 16.3/18.3, partager les gardes de traduction avec 4.1–4.7. En 21.3, la largeur visible vient de la destination installée en 21.2. Les étapes 14 et 16 sont des plans de remplacement rattachés à des actions antérieures, avec leurs propres critères de validation.

**Résultat à établir lors de la mise en œuvre.** Conserver ensemble la boucle continue SH‑4, les accès directs aux registres généraux et FPU, la lecture 16 bits, les corrections de cycles et les protections DMA/RTT validées. Pour chaque changement structurel, comparer les scènes de référence déjà conservées en Debug et DebugOptimized, d’abord en interpréteur puis en dynarec, avec relevé de l’état invité. Utiliser les cas de code, d’audio et de rendu indiqués pour le composant touché. Vérifier en Release le lot retenu. Un débit de 200 FPS demande au plus 5 ms par image sur la fenêtre définie en 1.2. La cible utilisateur s’applique au dynarec Debug ou DebugOptimized, avec un débit supérieur recherché en Release. Les preuves statiques ci-dessus ne prédisent ni cet écart ni une accélération donnée. La preuve finale est la paire de mesures sur la même scène jouable, avec les mêmes entrées, la même cadence émulée, un backend effectif identique, l’image et le PCM attendus.

**Contrôle statique du plan.** Chacune des 108 actions figure une fois dans les 12 étapes ci-dessus. Les 25 patchs passent individuellement `git apply --check` sur le worktree examiné. Leurs 94 fragments de diff, répartis sur 30 fichiers, se combinent aussi en mémoire dans cet ordre. Ce contrôle porte sur les patchs imprimés. La compilation, la fidélité des résultats et les effets sur les FPS restent à vérifier selon les critères propres à chaque action.

## Sources techniques

[rei]: https://github.com/reicast/reicast-emulator/blob/2e32999c422f997a791c64cbe3720c8e9333bec0/libswirl/hw/sh4/interpr/sh4_interpreter.cpp
[redjit]: https://github.com/inolen/redream/blob/ffb7302245ff40515cb9f0f0b0e233a4b39342d3/src/jit/frontend/sh4/sh4_translate.c
[redaudio]: https://github.com/inolen/redream/blob/ffb7302245ff40515cb9f0f0b0e233a4b39342d3/src/guest/aica/aica.c
[washaudio]: https://github.com/washingtondc-emu/washingtondc/blob/3ec558bef53215c4bf346fff4b564b7f75e0618e/src/libwashdc/hw/aica/aica.c
[washcpu]: https://github.com/washingtondc-emu/washingtondc/blob/3ec558bef53215c4bf346fff4b564b7f75e0618e/src/libwashdc/hw/sh4/sh4_inst.c
[nullbm]: https://github.com/Arc0re/nulldc/blob/b5342b2583c7d171fc264f59d985b2a5f9fa0f16/nulldc/nullDC/dc/sh4/rec_v1/blockmanager.cpp
[shman]: https://www.renesas.com/en/document/mas/sh-4-software-manual
[vkspec]: https://docs.vulkan.org/spec/latest/chapters/synchronization.html
[int]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/interpr/sh4_interpreter.cpp
[ops]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/sh4_opcode_list.cpp
[cycles]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/sh4_cycles.cpp
[decoder]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/dyna/decoder.cpp
[fpu]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/interpr/sh4_fpu.cpp
[armop]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/arm7/arm-new.h
[arm]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/arm7/arm7.cpp
[armrec]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/arm7/arm7_rec.cpp
[armx]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/arm7/arm7_rec_x64.cpp
[fastmmu]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/modules/fastmmu.cpp
[memory]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/sh4_mem.cpp
[sq]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/storeq.cpp
[bm]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/dyna/blockmanager.cpp
[cache]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/sh4_cache.h
[sched]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/sh4_sched.cpp
[dmac]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/modules/dmac.cpp
[ta]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/pvr/ta.cpp
[gd]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/gdrom/gdromv3.cpp
[maple]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/maple/maple_if.cpp
[aicaif]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/aica/aica_if.cpp
[holly]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/holly/sb.cpp
[intc]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/holly/holly_intc.cpp
[sound]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/aica/sgc_if.cpp
[aica]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/aica/aica.cpp
[dspi]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/aica/dsp_interp.cpp
[dspx]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/aica/dsp_x64.cpp
[vkdesc]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/vulkan/pipeline.h
[tavtx]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/pvr/ta_vtx.cpp
[tex]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/TexCache.cpp
[tactx]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/pvr/ta_ctx.cpp
[spg]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/pvr/spg.cpp
[render]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/pvr/Renderer_if.cpp
[dx]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/dx11/dx11_renderer.cpp
[gl]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/gles/gles.cpp
[gl4]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/gl4/gldraw.cpp
[vk]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/vulkan/vulkan_context.cpp
[dxoit]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/dx11/oit/dx11_oitrenderer.cpp
[vkoit]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rend/vulkan/oit/oit_drawer.cpp
[reg]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/dyna/ssa_regalloc.h
[ssa]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/dyna/ssa.cpp
[x64]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/rec-x64/rec_x64.cpp
[shil]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/sh4/dyna/shil_canonical.h
[reios]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/reios/reios.cpp
[flash]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/flashrom/nvmem.cpp
[vmud]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/maple/maple_devs.cpp
[bba]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/bba/bba.cpp
[rtl]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/bba/rtl8139c.cpp
[modem]: https://github.com/flyinghead/flycast/blob/12a7f18b81c0c7dc2e52c29b6615c7fe0d496ee5/core/hw/modem/modem.cpp

## Extraction de la présentation vidéo demandée le 2 décembre

- [ ] Séparer les responsabilités de présentation vidéo.
  - [ ] Déplacer Rendering/Emulation et les contrats, constantes, fonctions et fabriques Rendering/Emulation de src/RetroMediaLab.App vers src/RetroMediaLab.VideoPresentation/Windows. Modifier leurs espaces de noms, les références des appelants et RetroMediaLab.VideoPresentation.csproj. Conserver le répertoire du cache et la disposition des dépendances du lanceur.
  - [ ] Modifier MachineVideoPresenter.cs pour séparer les opérations vidéo du raccordement de la vue, en réutilisant les contrats de VideoPresentation.
  - [ ] Vérifier la compilation Debug des deux projets. Les 19 tests ciblés de rendu masqué, de changement de vue Windows 3.1 et de réutilisation des composants couleur passent.
