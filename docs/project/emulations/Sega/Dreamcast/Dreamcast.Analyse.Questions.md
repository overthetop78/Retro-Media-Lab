# Dreamcast — recherche des surcoûts

## 1. La board oblige-t-elle le SH‑4 à attendre tout le travail AICA alors qu’une partie pourrait avancer en parallèle ?

**Coût rencontré sur le circuit utilisé :** le scheduler du SH‑4 appelle directement `DreamcastAudioClock.AicaUpdate()`, puis `AdvanceTo()` → API AICA `AdvanceArm7(samples)` → exécution ARM7 et génération audio. Le SH‑4 ne reprend qu’après le retour de tout ce travail. Regrouper seize échantillons réduit les appels de commande, mais laisse les deux travaux en série.

Le relevé historique interpréteur consigné dans `Dreamcast.Surcouts.md` attribue 47,12 % des échantillons inclusifs du thread au parcours audio/ARM7. Il concerne un ancien build : il établit que ce poste travaillait réellement dans le test, pas son pourcentage actuel. Les résultats dynarec existants signalent également l’activité native ARM7. La route synchrone est toujours présente dans le code actuel.

### 1.1. Cette attente est-elle exigée à chaque lot, ou seulement lorsqu’un résultat ou un effet AICA devient observable ?

**Le SH‑4 ne consomme pas le PCM à chaque lot.** Le callback produit néanmoins des effets AICA visibles : compteurs de canaux, RAM modifiée par les unités intégrées et interruptions. La route actuelle termine ce travail sur le thread appelant. La sortie PCM ne bloque pas en attendant sa consommation ; déplacer le même travail dans une file sur ce thread ne supprime pas son coût.

### 1.1.1. Laisser AICA travailler en avance ou en retard déplacerait-il des effets visibles ?

**Oui si les frontières existantes sont simplement supprimées.** La RAM et les registres peuvent changer entre deux calculs, et les interruptions sont observables avant la consommation du PCM. Le rendu différé étudié exigeait donc de nouveaux contrôles et stockages, sans réduire le nombre de pas de synthèse du chemin actuel. Cette proposition n’est pas retenue comme correction de coût ; le regroupement des appels et les contrôles ARM7 restent traités séparément.

**Contraintes à satisfaire pour changer l'organisation :** `Aica.TimeStep()` avance les trois timers et peut modifier l’interruption destinée au SH‑4 à chaque échantillon. L’ARM7 peut aussi modifier les registres et la RAM audio au cours du lot. Ces effets sont actuellement produits pendant le callback synchrone. Cela n'impose pas de conserver cette fonction monolithique : une organisation différée doit fournir les mêmes résultats lorsqu'ils sont observés et tenir compte des modifications intermédiaires.

### 1.1.1.1. Peut-on délimiter le travail parallèle par les échanges et les échéances, plutôt que d’attendre tout indistinctement ?

Le travail parallèle nécessite une coordination des accès SH‑4/DMA et des interruptions sur les propriétaires respectifs. Le chemin étudié est synchrone et n'ajoute pas un `Wait` séparé après un envoi de travail : le thread réalise le calcul AICA lui-même. Il n'y a donc pas ici une attente de worker à supprimer. Ajouter un `Task.Run` suivi d'un `Wait` conserverait la série avec davantage de gestion. Aucun nouveau worker n'est ajouté dans les remplacements documentés ; le coût propre du parcours ARM7/DSP est traité dans ses méthodes.

**Point acquis :** réduire les appels à `AdvanceArm7` n’a pas supprimé le travail audio ni permis son chevauchement avec le SH‑4. Aucune correction de l’ordonnancement n’est encore justifiée par ce seul constat.

### 1.2. L’exécution en série est-elle apparue avec la régression ?

**Non.** Au commit `ae54dc7f9c`, `Sh4DreamcastAudioClock.AicaUpdate()` appelait déjà `Arm7Di.Run(1)` directement. La référence Flycast locale (`core/hw/aica/aica.cpp`, `AicaUpdate`) fait de même. Le nouveau circuit groupe seize échantillons, mais l’ancien circuit rapide était lui aussi séquentiel. La série seule ne démontre donc pas la cause de la régression.

### 1.2.1. La partie AICA qui reste gérée peut-elle représenter le coût important ?

**Travail concret identifié :** à chaque échantillon, `TimeStep()` avance trois timers, génère le son et actualise les interruptions. `Sample()` parcourt les canaux, mélange leurs contributions et l’audio externe, puis applique la sortie. `Channel.StepAll()` examine 64 canaux ; seuls les canaux activés exécutent interpolation, filtre éventuel, enveloppes, progression du flux et LFO. Ce parcours demeure géré même lorsque l’ARM7 et le DSP sont en dynarec.

**Contrôles déjà utiles dans le code :** les canaux désactivés ne sont pas synthétisés ; un filtre inactif retourne immédiatement ; les coefficients de filtre sont mémorisés tant que leurs paramètres ne changent pas. Le DSP arrêté retourne sans exécuter son programme. Sa configuration activée conserve néanmoins le mélange des seize sorties EFREG dans `Sample()`.

**À résoudre pour conclure sur ce coût :** déterminer quels canaux et filtres travaillent dans le test et confronter leur traitement à la version rapide. Le profil ancien qui montre un coût ARM7 important ne mesure pas séparément le coût actuel de cette synthèse gérée. Le simple fait qu’elle ne soit pas en dynarec ne démontre pas qu’elle constitue le gros problème.

### 1.3. Les 4 535 cycles imposent-ils inutilement de terminer tout AICA avant un accès SH‑4 ?

**Le choix logiciel reste à examiner, même si la fréquence de 44,1 kHz est correcte.** La constante ne provoque pas de sommeil hôte ; cela ne valide pas pour autant l'organisation du travail qu'elle déclenche. L'ancien code utilisait cette valeur, ce qui exclut sa nouveauté comme explication, mais pas une meilleure organisation du circuit.

#### 1.3.1. Un accès répète-t-il le travail déjà effectué ?

**Non pour l'avancement audio.** Les lectures et écritures Area0 des registres AICA et de sa RAM appellent la synchronisation de la board. `AdvanceTo()` compare l'échantillon demandé à `_deliveredSample` et retourne sans appeler AICA lorsque les deux sont égaux. Il n'y a donc pas une nouvelle synthèse complète à chaque accès lorsque l'audio est déjà à jour.

#### 1.3.2. Quand AICA est en retard, la synchronisation attend-elle davantage que le résultat demandé ?

**Elle attend tout le travail correspondant au retard.** `AdvanceTo()` appelle `AdvanceArm7(samples)` ; pour chaque échantillon, le parcours avance l'ARM7 puis `TimeStep()`, qui inclut timers, synthèse et interruptions. Cette même mise à jour complète précède aussi bien une lecture qu'une écriture de RAM audio. Le code ne sépare donc pas ici les effets nécessaires à l'accès du calcul destiné à la sortie sonore.

**Réponse :** produire le son plus tard depuis le seul état final perdrait les paramètres et données antérieurs. La proposition de contributions et barrières RAM pouvait conserver ces effets, mais ajoutait du travail sans supprimer les pas de synthèse : elle est retirée. Le code de remplacement conserve les accès RAM directs et le tampon PCM existant.

#### 1.3.3. Un tampon permettrait-il au SH‑4 de continuer sans attendre, sur le même thread ?

**Un tampon de PCM déjà produit ne fournit pas l'état courant d'AICA.** Le SH‑4 peut observer la RAM, les registres et les interruptions ; certaines lectures de registres actualisent également une valeur avant de la renvoyer (`ReadRegisterInternal()` appelle `ReadCommonReg()` pour la plage concernée). Sur un seul thread, déplacer le calcul change son emplacement, pas son coût total. Le gain éventuel doit venir du regroupement ou d'un travail réellement supprimé, sans rejouer des opérations ni déplacer leurs effets observables. Le circuit regroupe déjà les demandes ordinaires par seize échantillons ; cela ne prouve pas que toutes les synchronisations restantes soient indispensables.

#### 1.3.2.1. La synthèse ne produit-elle que du PCM que l'on pourrait calculer plus tard ?

**Non dans le code actuel : elle fait aussi progresser un état lisible par les CPU.** `ReadCommonReg()` publie l'état de boucle et d'enveloppe du canal sélectionné aux registres `0x2810/0x2811`, et sa position aux registres `0x2814/0x2815`. Lire le statut de boucle peut aussi l'effacer. Reporter indistinctement toute la progression des canaux rendrait ces valeurs anciennes ; un tampon de PCM ne résout pas cette dépendance.

Cela ne démontre pas qu'il faille terminer chaque calcul de mélange avant chaque accès. Une séparation éventuelle doit distinguer la progression observable des canaux du calcul de sortie, puis établir si elle supprime réellement du travail plutôt que d'ajouter captures d'état et relectures de RAM. Cette correction reste à établir ; aucun gain n'est conclu de la seule exécution sur un thread.

#### 1.3.2.2. Reporter seulement le mélange supprimerait-il le calcul qui fait attendre le SH‑4 ?

**Pas par ce seul déplacement.** Dans `Channel.Step()`, l'interpolation, le filtre et les atténuations utilisent les valeurs de l'échantillon courant ; le même passage avance ensuite enveloppes, flux et LFO. `StreamStep()` décode les données de RAM et remplace les échantillons conservés pour la suite. Exécuter le mélange plus tard exige donc soit de conserver ses entrées ou contributions par échantillon, soit de reconstituer cet état. Les multiplications et additions de mélange resteraient à faire sur le même thread. Ce découpage ne fournit pas, à lui seul, une suppression de travail justifiant une correction.

**Comparaison ciblée avec `ae54dc7f9c` :** le diff du mélangeur conserve les mêmes opérations, le même parcours des canaux et le même ordre de progression. Les différences portent sur la propriété des instances et leurs accès ; le filtre ne présente qu'un changement de classe statique vers une instance. Aucun second parcours de synthèse ajouté n'apparaît dans ces deux fichiers. Cela ne prouve pas leur neutralité en coût, mais écarte ici une duplication algorithmique comme explication de la régression.

**Conclusion de cette branche :** conserver la fréquence ne condamne pas à conserver l'organisation actuelle. Toutefois, ni augmenter la constante, ni déplacer seul le mélange, ni ajouter un tampon de PCM ne constitue à ce stade une correction établie. La recherche doit maintenant vérifier le travail ARM7 et les transitions imposées à son exécution à l'intérieur du lot : réduire les demandes de la board n'a d'intérêt que si le parcours interne profite effectivement de ce regroupement.

#### 1.3.4. L'échéance audio impose-t-elle une sortie complète puis une réouverture du dynarec SH‑4 ?

**Pas systématiquement dans le code actuel.** À la fin d'un bloc, `FinishGuestDestination()` avance le compteur en natif tant qu'aucun événement ni interruption ne demande la synchronisation. À l'échéance, le helper `SynchronizeTime` appelle `UpdateSystemInterrupts()` → `Scheduler.Tick()` → callback de la board `AicaUpdate()` → `AdvanceTo()` → API AICA `AdvanceArm7(samples)`. Le SH‑4 attend bien le retour de ce calcul sur le même thread. Le code reprend ensuite par `FinishNativeDestination()`, sans sortie `Stop` inconditionnelle liée à l'audio. Les contrôles Common peuvent rendre la main en cas de faute, de raison de sortie ou de signal pending ; le callback audio seul n'impose pas ces conditions.

La demande périodique courante porte sur `16 × 4 535 = 72 560` cycles SH‑4 ; les accès partagés peuvent avancer AICA avant cette échéance. Le scheduler réarme l'événement en compensant le retard (`next - jitter`), plutôt que de rejouer volontairement toutes les échéances intermédiaires comme autant de callbacks audio.

#### 1.3.5. Le SH‑4 attend-il que le son produit soit consommé ?

**Aucune attente de consommation dans le trajet de sortie vérifié.** `DreamcastAudioOutput` conserve déjà 512 paires stéréo, soit 1 024 valeurs `short`. Au remplissage, son callback `CollectDreamcastAudio()` copie les données dans le tampon de `ManagedCore` et retourne ; ce code n'attend pas l'horloge audio hôte. Ce tampon contient le PCM déjà calculé et n'est pas consommé par le SH‑4 toutes les 4 535 cycles.

**Distinction pour la correction recherchée :** le coût restant est celui du calcul AICA et des transitions nécessaires pour l'exécuter, pas une attente démontrée de vidage de cette sortie. Le tampon proposé existe donc déjà pour le PCM ; il ne remplace pas l'avancement des états AICA observables par le SH‑4.

#### 1.3.6. Le rendu différé supprime-t-il des synthèses répétées ?

**Non dans le chemin existant étudié.** `Sample()` appelle `Channel.StepAll()` une fois ; chaque canal actif reçoit un `Step()` par échantillon. `ReadCommonReg()` lit ses valeurs, sans relancer ce calcul. Pour N échantillons et K canaux actifs constants, le rendu immédiat comme le rendu différé exécutent N × K pas de synthèse.

La proposition de contributions conservées ajoutait des écritures, relectures et effacements de tableaux, puis une copie de seize entrées DSP par échantillon. Les masques de sources et les frontières RAM étaient nécessaires à cette proposition pour protéger les anciennes données, mais ils n'en supprimaient aucun calcul de synthèse. Aucun gain structurel n'est établi pour cette refonte : ses remplacements sont retirés du document.

**Correction conservée :** parcourir les bits des canaux actifs. Avec un masque nul, les 64 vérifications du `foreach` sont supprimées à chaque échantillon. Avec K canaux actifs, seuls K canaux sont visités. Cela n'ajoute ni suivi des sources RAM ni nouvelle API de rendu. Le tampon stéréo de 512 trames existe déjà dans `Dreamcast.Audio.Output.cs`.
### 1.4. Le parcours ARM7 ajoute-t-il une gestion répétée à chaque instruction, même lorsque la synthèse des canaux ne travaille pas ?

**Oui, différence concrète entre les deux compilateurs.** `Arm7Di.Compilation.Compiler.cs` émet pour chaque instruction une relecture d'opcode par `LoadMemory`, une comparaison à l'opcode traduit et une sortie d'invalidation en cas de différence. Il publie également le point d'exécution et le prochain PC, puis teste le compteur de cycles et l'interruption après chaque instruction. À l'intérieur d'une région de plusieurs instructions, il teste encore la destination séquentielle. Ce sont des opérations du chemin exécuté, pas seulement du compilateur.

À `ae54dc7f9c`, `Arm7Di.X64Recompiler.cs`, méthode `Compile()`, débite les cycles une fois pour le bloc, émet les opérations puis rejoint `_armDispatch`. Le contrôle du compteur et de `INTR_PEND` se trouve dans ce dispatch. La boucle de compilation ne réémet pas une relecture de l'opcode avant chacune des opérations compilées. Le code ARM7 sauvegardé autour de `0x4B14` contient précisément les opérations simples qui supportent maintenant ces contrôles supplémentaires : soustraction du compteur, rotation, AND et branches.

**Ce qui est démontré :** du travail de contrôle a été ajouté à une granularité plus fine que l'ancien bloc. Le regroupement des appels AICA par seize échantillons ne supprime pas ces contrôles internes. **Ce qui ne l'est pas :** leur part dans les FPS globaux ; les IR émises ne sont pas un comptage exact des instructions x64 conservées après optimisation.

#### 1.4.1. Peut-on simplement supprimer les relectures d'opcodes ?

**Il faut remplacer leur garantie, pas conserver obligatoirement leur coût.** Le frontend actuel emprunte la RAM et la board peut l'écrire directement ; `AicaArmMemory.WriteMemory()` fait de même. Les relectures détectent donc une modification qui n'aurait pas été signalée au cache. Une validation seulement à l'entrée ne suffit pas si une instruction peut ensuite modifier une autre instruction de la même région. Deux organisations peuvent assurer cette garantie : suivre les écritures, ou terminer la région après toute instruction susceptible d'écrire. La seconde évite un nouveau suivi et est retenue ci-dessous.

**Correction à définir sur ce parcours :** utiliser cette cohérence sur les écritures pour éviter de recharger chaque opcode inchangé ; regrouper les contrôles de progression jusqu'au prochain point nécessaire, en conservant les points de reprise des instructions qui ont des effets matériels. Les coûts conditionnels, interruptions et échéances empêchent de recopier aveuglément le débit anticipé de l'ancien bloc entier. Aucune modification du Common n'est justifiée par cette seule comparaison : la première responsabilité à raccorder est la cohérence mémoire du frontend AICA.

#### 1.4.2. Quel raccordement remplace les contrôles d'opcodes sans perdre une écriture de code ?

**Première conception examinée, remplacée par la solution plus simple de 1.4.4 :**

1. Le frontend conserve un suivi compact des mots de RAM contenant des instructions traduites, indexé par adresse physique normalisée. Les écritures ordinaires testent cette information directement ; pas de recherche dans toutes les régions ni dans tous les domaines pour décider si une écriture peut toucher du code. Un suivi conservateur peut garder un mot marqué après l'éviction d'une région : cela ajoute éventuellement une vérification inutile, sans autoriser l'exécution d'un code périmé.
2. Les écritures RAM via l'API AICA, l'ARM7 et le DSP signalent leurs plages physiques modifiées à ce propriétaire. La board passe par cette API pour ses écritures et celles des DMA ; elle n'accède pas au module ARM7. Les alias et l'alignement sont normalisés selon la même adresse de RAM que la traduction.
3. Hors exécution ARM7, les plages en attente sont appliquées avec l'API d'invalidation du runtime avant la prochaine entrée native. Pendant une instruction active, elles sont seulement enregistrées et un indicateur interne signale que le code a changé. Aucun `Pending.Invalidated` ne doit être posé à un endroit qui ferait sortir Common avant la fin de l'instruction.
4. Après les effets de l'instruction capable d'écrire, l'émetteur consulte cet indicateur et sort vers un état de reprise **après** l'instruction, si nécessaire. Pour `STR` post-indexé, cela inclut l'écriture du registre de base ; pour `SWP`, celle du registre résultat ; pour un transfert multiple, tous ses effets prévus. La sortie ne doit ni rejouer l'écriture ni sauter les effets restants. Une modification provenant du DSP pendant `AdvanceSample` est traitée au point sûr correspondant, avant le prochain bloc ARM7.
5. Une fois revenu de `NativeRuntime.Run`, `ExecuteBody()` vide la file et invalide les plages signalées, puis reprend à ce PC. Son traitement actuel de `Invalidated`, qui retire seulement l'opcode au `FetchWord`, ne suffit pas pour ce nouveau mécanisme et doit être remplacé pour cette cause. Les invalidations restent ciblées ; une écriture sur des données voisines du code n'annonce pas une modification de tous les octets de la page.
6. Après raccordement de tous ces producteurs d'écritures, retirer du chemin ordinaire les `LoadMemory` de relecture d'opcode et leurs comparaisons systématiques. Les validations de dépendances lors de l'installation ou de l'acquisition restent distinctes de ce contrôle par instruction.

**Pourquoi ne pas ajouter aveuglément `GuestMemory.NotifyWrite()` à chaque écriture RAM ?** Sa version actuelle parcourt les backings observés puis leurs pages alias. Cette propagation générique peut être nécessaire dans certains raccordements, mais la déclencher sur toutes les écritures ajouterait ici un parcours global à un chemin critique. Le test des mots de code doit précéder les opérations d'invalidation ; les pages de données sans code conservent leur chemin natif. Le traitement des écritures de code peut rester dans les services déjà prévus pour les pages observées, avec les garanties de sortie ci-dessus.

**État :** mécanisme décrit, pas encore appliqué ni mesuré. Les résultats disponibles ne permettent pas d'annoncer le gain. Sa validité devra notamment couvrir une écriture qui remplace l'instruction suivante, une écriture ne touchant que des données de la même page et un accès par un alias de RAM.

#### 1.4.3. Ce raccordement couvrirait-il toutes les écritures avec les seuls CPU et DSP ?

**Non : le DMA interne doit aussi être raccordé.** `Aica.InternalDma.cs` possède deux producteurs directs supplémentaires : effacement par `NativeMemory.Clear()` et transfert registres → RAM par pointeur. Le premier peut notifier une plage entière ; le second doit respecter l'ordre des lectures de registres qui peuvent avoir des effets, tout en regroupant la notification des octets écrits lorsque c'est possible. Un DMA déclenché depuis un helper ARM7 doit utiliser la même sortie après instruction que les autres écritures de code.

Les réinitialisations et restaurations remplacent également la RAM : `RamRegion.Zero()` et `RamRegion.Deserialize()` ne passent pas par les écritures unitaires. Elles demandent une remise à zéro ou une invalidation complète du cache sur le propriétaire, hors exécution active, plutôt qu'une notification par octet. La modification d'adresse du backing exige de reconstruire les vues empruntées avant la prochaine exécution.

**Accès externes vérifiés dans la board :** l'écriture RAM Area0 utilise directement `_aica.Ram` ; elle doit annoncer la modification via l'API AICA. Les appels qui allouent, remplacent ou libèrent `RamRegion` appartiennent au cycle de vie et doivent être traités comme tels. Le `AicaRamWatcher` observé sert à protéger/sauvegarder des pages ; son code ne notifie pas à lui seul le frontend ARM7 des modifications. Il ne faut donc pas le considérer comme un raccordement de cohérence déjà complet.

#### 1.4.4. Peut-on faire plus simple sans nouvelle file ni callback à chaque écriture ?

**Oui : validation aux entrées et coupure après les écritures.** Le code de remplacement est écrit dans `Dreamcast.Remplacements.md`. Il compare les opcodes par paires au moyen de la vue RAM contiguë déjà présente, une fois à chaque entrée de région. Les entrées internes valident également le code ; le chemin séquentiel interne ne refait pas cette validation. La capture termine après un transfert susceptible d'écrire en RAM ou un `SWP`. Une instruction ayant modifié le code suivant ne peut donc pas l'exécuter dans la même région sans repasser par une entrée contrôlée.

Le travail DSP du callback audio est lui aussi suivi d'un chaînage vers une entrée. Les accès SH‑4 et DMA extérieurs restent soumis à la propriété et à la coordination de la machine ; une écriture concurrente non coordonnée ne devient pas licite. Les dépendances et l'invalidation de la région sont normalisées par adresse physique pour couvrir les alias. Cette solution retire le besoin de nouveaux hooks sur chaque écriture pour la cohérence ARM7 décrite en 1.4.2/1.4.3. Les écritures restent à traiter séparément si le rendu audio est différé et dépend d'anciennes données : cette autre responsabilité ne disparaît pas avec la validation du code.

Le remplacement écrit supprime la relecture d'opcode dans les corps et ne revalide que le suffixe atteint par une entrée interne. Les contrôles cycles/interruption/prochain-PC ne sont plus émis entre les instructions arithmétiques droites ; ils restent aux frontières matérielles et en fin de bloc. Le retard temporel borné introduit par ce regroupement est explicité dans le code proposé. Le callback de fin d'échantillon reste en place.

### 1.5. Le regroupement des contrôles ARM7 impose-t-il de refaire la synthèse ?

**Non.** La synthèse reste celle de `Sample()` et utilise la RAM directe existante. Le défaut distinct à corriger est la duplication des contrôles de cycles, d'interruption et de prochain PC après chacune des instructions d'un bloc droit. Le frontend connaît les instructions capturées ; il peut garder ces contrôles aux frontières où l'instruction peut changer le contrôle ou provoquer un effet matériel, et conserver une sortie à l'échéance audio. La précision des échéances reste distincte de la longueur maximale compilée.

Les méthodes arithmétiques de timers non raccordées ont été retirées. Le parcours courant appelle StepOneSample(), pas la méthode StepTimer() en boucle ; modifier cette dernière ne supprime aucun coût de ce parcours.
## 2. Les unités programmables Dreamcast utilisent-elles déjà des tables et des valeurs précalculées ?

| Unité ou traitement | Vérification du code actuel | Conséquence pour la correction |
|---|---|---|
| SH‑4 : descripteurs d'opcodes | `Sh4.Opcode.Table.cs` initialise 65 536 entrées à partir des définitions, avec un descripteur par défaut pour les encodages non reconnus. Le décodeur et l'interpréteur consultent cette table. | Réutiliser cette table ; son existence ne prouve pas que toutes les instructions disposent d'une traduction native. La sélection des émetteurs IR se fait à la compilation, pas à chaque réexécution native. |
| SH‑4 : sinus/cosinus FSCA | `Sh4FscaTable.GetPair()` est déjà utilisé par le helper dynarec `SineCosine()`. | Une nouvelle table ne supprime pas le callback existant. L'accès natif à la table existante est une question différente, à raccorder sans ajouter une table concurrente. |
| ARM7 : conditions | `ConditionMasks` fournit le résultat des conditions selon les drapeaux dans l'interpréteur. | Ne pas recopier une seconde table de conditions identique. |
| ARM7 : classification des instructions | L'interpréteur calcule une clé de 12 bits puis utilise des switches par groupes ; le frontend dynarec essaie successivement ses familles `TryEmit...` à la compilation. | Une table compacte de classification de 4 096 entrées pourrait mutualiser les familles et propriétés statiques ; elle accélérerait le décodage, pas les relectures d'opcodes ni les contrôles exécutés dans le code natif. Elle doit conserver les tests supplémentaires nécessaires aux encodages ambigus ou illégaux. |
| DSP AICA : programme | `DecodedProgram[128]` est calculé par `DecodeProgram()` quand le programme est sale, puis utilisé par l'interpréteur et la traduction native. | Le décodage des champs n'est déjà plus refait à chaque échantillon. AICA est la puce propriétaire de ce DSP et de l'ARM7, pas une quatrième unité programmable distincte. |
| Synthèse : volumes, enveloppes, LFO | Les tables `VolumeLut`, `TlLut`, `AegAttackSamples`, `AegDsrSamples`, `FegSamples`, `PlfoScales` et les tables de sélection des pas existent déjà. | Conserver ces précalculs ; les puissances sont notamment calculées à l'initialisation, pas par canal à chaque échantillon. |
| Synthèse : filtre | Les coefficients sont conservés dans le canal et recalculés seulement si la valeur de filtre ou Q change. | Une table de coefficients serait un remplacement du recalcul lors des changements, pas la suppression d'un recalcul déjà systématique. Son domaine et sa taille doivent être bornés avant de la proposer. |

### 2.1. Quel précalcul supplémentaire a un domaine clairement borné ?

**DSP `Unpack(ushort)` :** les 65 536 entrées possibles peuvent être transformées exactement en une table de 65 536 entiers, soit 256 Kio de données. Le code actuel refait les masques, la sélection d'exposant et l'extension de signe à l'exécution ; le chemin natif `UnpackSample()` émet lui aussi ces opérations. Un remplacement doit partager la table entre interpréteur et dynarec et donner au natif une vue directe, sans helper C# supplémentaire pour le lookup. Le gain net d'un accès mémoire par rapport aux opérations natives n'est pas mesuré ; ce traitement ne coûte rien quand le DSP est arrêté.

**DSP `Pack` :** une table exhaustive sur les 24 bits d'entrée demanderait 32 Mio pour des résultats de 16 bits. Le chemin natif actuel développe en outre `CountLeadingZeros()` en cinq étapes de comparaison/sélection. Une table compacte de normalisation peut être étudiée, mais n'est pas équivalente à une table exhaustive et ne doit pas introduire d'approximation. Une instruction native de comptage disponible est également à comparer aux accès mémoire ; une table n'est pas automatiquement la meilleure émission.

**Priorité sur le problème identifié :** les tables de classification ne corrigent pas, à elles seules, les contrôles ARM7 par instruction ni les rendez-vous audio systématiques. Les améliorations de tables sont conservées comme partie distincte du remplacement, sans présenter leur inventaire comme une correction de la chute globale. Ce relevé porte sur les trois unités programmables Dreamcast ; il n'est pas un audit de tous les autres frontends du dépôt.

## 3. Comparaison avec les sept propositions fondées sur le commit 7192486ef

La comparaison ci-dessous conserve les constats avant application de ce lot. Les remplacements retenus sont maintenant appliqués aux sources ; leurs résultats de compilation, de comportement et de performances restent à valider.

| Proposition | Vérification du worktree | Rapport avec les remplacements en cours |
|---|---|---|
| 1. RAM ARM7 sans mapping direct | Ce constat est dépassé dans le worktree : `Arm7Di.Dynarec.Frontend.cs` mappe déjà la RAM, avec une vue de lecture contiguë et des vues d'écriture. `ReadData/WriteData` émettent des accès mémoire natifs ; les registres et cas particuliers conservent leurs services. | Le raccordement direct est déjà dans les sources. Il ne faut pas le refaire ni attribuer ses anciens callbacks au parcours normal actuel. La suppression des relectures d'opcodes reste un autre travail. |
| 2. Effets de services ARM7 excessivement larges | Les services matériels utilisent encore `FieldSet.Every` en lecture et écriture. `FetchOpcode` a déjà des effets précis, avec champs vides et lecture mémoire seule. | Le remplacement de la factory est écrit dans `Dreamcast.Remplacements.md` : effets séparés pour lectures, écritures pouvant déclencher le reset, changements de mode, exceptions et échantillons. Il est maintenant appliqué aux sources. |
| 3. Entrée DSP par échantillon et validations répétées | Confirmé dans `PortableFrontend.Execute()` : comparaison des vues, trois recherches dans `_views`, puis `NativeRuntime.Run`. Ce dernier reprend les handles et entre dans une session d'exécution. | Le document fournit la préparation des vues par lot et une liaison facultative des handles au runtime générique existant. Les sessions actives restent bornées aux appels natifs ; le code ne prétend pas les supprimer. Le DSP est arrêté dans les derniers relevés MK Gold : ce point ne démontre pas sa responsabilité dans leur chute. |
| 4. Recalculs répétés du scheduler | Confirmé comme possibilité actuelle : `HandleCallback()` réarme par `Request()`, qui peut appeler `RecomputeNext()`, puis `Tick()` le rappelle dans son `finally`. `Request()` possède déjà un chemin d'évitement, donc il ne faut pas dire que chaque réarmement effectue toujours les deux parcours. | Le remplacement écrit réutilise le résultat de `RecomputeNext()` si les événements et l'horloge 64 bits n'ont pas changé. Les modifications d'événements et restaurations rendent ce résultat caduc. Les callbacks ne sont pas différés. |
| 5. AdvanceArm7(1) à chaque événement | Dépassé pour le fonctionnement courant : la board utilise déjà un lot paramétré, par défaut de seize échantillons, et appelle `AdvanceArm7(samples)`. | Cela correspond au regroupement déjà fait. La refonte en cours va au-delà : supprimer les rendez-vous internes inutiles et séparer les résultats effectivement nécessaires, pas renommer un appel qui est déjà groupé. |
| 6. Tableaux DSP via mémoire générique | Confirmé : `StateArray/DataArray` utilisent `LoadMemory/StoreMemory`. Certaines adresses sont fixes ; d'autres, notamment les accès indexés aux temporaires, dépendent de l'état courant. | Le code écrit utilise les champs directs pour `MEMS/MIXS/MEMVAL` à indices constants et une vue contiguë pour les données du DSP. Les accès dynamiques `TEMP` sont conservés ; les valeurs de coefficients ne sont pas figées. |
| 7. Parcours des 64 canaux | Confirmé dans `Channel.StepAll()`. | Le code du masque est écrit : identifiant fixé au constructeur, propriété `Enabled` qui maintient le masque, parcours des bits actifs dans l'ordre et réutilisation de la restauration existante. Il ne modifie pas les échéances audio. |

**Bilan des remplacements :** les points 1 et 5 sont déjà dans le worktree. Les points 2, 3, 4, 6 et 7 ont leur code dans `Dreamcast.Remplacements.md`, avec les raccordements et les coûts ajoutés ou retirés explicités. Le regroupement des contrôles ARM7 est écrit pour les suites arithmétiques droites, avec ses frontières et son approximation temporelle explicites. Le rendu différé non justifié est retiré ; la synthèse et la RAM directe actuelles sont conservées. Le rangement du pilotage dans `Scheduling` est inclus comme organisation demandée, distincte des corrections de coût. Ce lot est maintenant appliqué aux sources sur demande utilisateur. Les contrôles statiques et le diff ne valent ni validation d'exécution ni résolution mesurée des FPS Dreamcast.
