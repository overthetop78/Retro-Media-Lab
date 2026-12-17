# **Audit des 40 derniers commits de RML C#**

**Date :** 3 décembre 2026\
**Branche :** [`osd-support`](https://github.com/overthetop78/Retro-Media-Lab/tree/osd-support?utm_source=chatgpt.com)

Périmètre exact : du commit `79238f5` du 2 décembre à 22 h 07 au commit `85f6671` du 3 décembre à 18 h 12.

Je classe les modifications selon quatre états :

- 🔴 **À corriger** : erreur identifiée dans le code.
- 🟠 **À approfondir** : risque technique ou validation insuffisante.
- 🟢 **Bon** : modification cohérente, aucune erreur relevée dans le diff examiné.
- ⚪ **Validation** : principalement des tests ou de la documentation.

Je ne considère pas une tâche cochée ou un test réussi comme une preuve suffisante de fidélité à la Dreamcast.

## **I. SH-4, MMU, mémoire et DMA**

### **1.&#x20;**[`79238f5`](https://github.com/overthetop78/Retro-Media-Lab/commit/79238f5?utm_source=chatgpt.com)**&#x20;— 🟠 MMU rapide (4.1)**

Fichiers : `Sh4.FastMmu.cs`, `Sh4.MmuCore.cs`, `Sh4.X64Recompiler.MainLoop.cs`.

- Bonne correction de la vérification du bit `Valid`.
- Bonne invalidation des anciennes et nouvelles traductions.
- La réutilisation des entrées libérées évite de saturer inutilement la table.
- Il faut cependant vérifier les entrées UTLB identiques ou superposées : supprimer une traduction par identité ne suffit pas à reproduire les erreurs matérielles de correspondances multiples.

Ce dernier problème fait l'objet de modifications supplémentaires dans le commit nº 3. Ne pas réintroduire l'ancienne architecture.

### **2.&#x20;**[`c8c483a`](https://github.com/overthetop78/Retro-Media-Lab/commit/c8c483a?utm_source=chatgpt.com)**&#x20;— 🟢 ASID et pages partagées (4.2)**

Bonne correction.

L'ancien hachage incluait l'ASID, ce qui pouvait empêcher de retrouver une page partagée appartenant à un autre ASID.

La séparation du hachage et de la vérification des permissions est cohérente. La prise en compte du mode superviseur et de `MMUCR.SV` est également pertinente.

### **3.&#x20;**[`e966940`](https://github.com/overthetop78/Retro-Media-Lab/commit/e966940?utm_source=chatgpt.com)**&#x20;— 🟠 Corrections de l'audit précédent**

Ce commit est particulièrement volumineux : **37 fichiers modifiés**, avec plusieurs composants indépendants.

**3.1 — ARM7**

La correction du carry pour un décalage par registre de zéro bit est bonne. Le carry précédent doit être conservé.

**3.2 — Exceptions du compilateur ARM7**

La récupération des exceptions avant de quitter le callback natif est une bonne correction. Une exception .NET ne doit pas traverser arbitrairement une frontière native.

Il faut néanmoins vérifier qu'une compilation interrompue ne laisse pas de bloc partiellement publié ni d'état incohérent dans le cache de code.

**3.3 — FPU SH-4**

Les nouvelles voies rapides arithmétiques sont à contrôler contre :

- Les quatre combinaisons de signes des zéros.
- Les NaN et infinis.
- Les dénormalisés.
- Les modes d'arrondi.
- Les exceptions et flags FPSCR.
- Les différences entre opérations fusionnées et non fusionnées.

Une comparaison entre interpréteur et dynarec ne suffit pas si les deux partagent la même approximation.

**3.4 — DMA SH-4**

La documentation reconnaît désormais que les 640 Mo/s représentent un débit maximal sans contention, et non une simulation exacte du bus.

C'est une clarification utile, mais pas une correction des arbitrages et des attentes FIFO.

**3.5 — MMU**

Le retour à une distinction entre les véritables emplacements UTLB et le cache logiciel Windows CE va dans le bon sens.

Ce commit nécessite toutefois une revue complémentaire de ses nombreux changements : je ne peux pas le déclarer intégralement correct sur les extraits récupérés.

### **4.&#x20;**[`b895c91`](https://github.com/overthetop78/Retro-Media-Lab/commit/b895c91?utm_source=chatgpt.com)**&#x20;— 🟢 UTLB Windows CE (4.3)**

Bonne correction du compteur URC, précédemment contourné par le chemin rapide.

La mutualisation des contrôles de protection des Store Queues avec `CheckDataProtection` évite également deux implémentations divergentes.

### **5.&#x20;**[`a9887bd`](https://github.com/overthetop78/Retro-Media-Lab/commit/a9887bd?utm_source=chatgpt.com)**&#x20;— 🟠 Frontières mémoire SH-4 (4.4)**

Le découpage des accès traversant une frontière mémoire corrige un véritable risque de dépassement.

**Point à vérifier :** `ReadAcrossMemoryBoundary` et `WriteAcrossMemoryBoundary` peuvent découper un accès en plusieurs transactions vers des handlers matériels.

Sur des registres MMIO, plusieurs petites transactions ne sont pas nécessairement équivalentes à une transaction unique.

Il faut préserver la largeur d'accès prévue par le matériel, notamment pour les registres ayant des effets de bord.

### **6.&#x20;**[`19eee7c`](https://github.com/overthetop78/Retro-Media-Lab/commit/19eee7c?utm_source=chatgpt.com)**&#x20;— 🟠 DMA et QACR (4.5)**

**6.1 — Store Queues : bon.**

La sélection de QACR0 ou QACR1 selon la Store Queue concernée corrige une erreur réelle.

**6.2 — Copie DMA : à vérifier.**

Dans `CopyBlockWithoutMmu`, le traitement d'un reliquat de deux octets emploie `Read16`, alors que les autres chemins utilisent explicitement des lectures `WithoutMmu`.

Il faut confirmer que cette méthode utilise bien une adresse physique sans traduction supplémentaire. Sinon, employer la variante physique correspondante.

Vérifier également la sémantique des transferts lorsque les zones source et destination se chevauchent.

### **7.&#x20;**[`f96e209`](https://github.com/overthetop78/Retro-Media-Lab/commit/f96e209?utm_source=chatgpt.com)**&#x20;— 🟢 Protection RAM au reset (4.6)**

Bonne optimisation.

Déprotéger uniquement les suites de pages effectivement verrouillées évite une opération globale sur la RAM.

À conserver, sous réserve que `_lockedCodePages` reste toujours synchronisé avec les protections mémoire natives. Aucun nouveau test permanent n'est ajouté dans ce commit.

### **8.&#x20;**[`6ef2494`](https://github.com/overthetop78/Retro-Media-Lab/commit/6ef2494?utm_source=chatgpt.com)**&#x20;— 🟢 Cache strict et RAM interne (4.7)**

Bonne correction.

La fenêtre Operand RAM est désormais distinguée du cache de données externe avant le calcul des attributs de cache.

Cela évite de traiter la RAM interne comme une ligne de cache ordinaire.

### **9.&#x20;**[`5c27081`](https://github.com/overthetop78/Retro-Media-Lab/commit/5c27081?utm_source=chatgpt.com)**&#x20;— ⚪ Scheduler (5.1)**

Aucun fichier de production modifié.

Les nouveaux tests concernent la réentrance et le rebouclage temporel du scheduler. Le commit est un ajout de validation, pas une optimisation ou une correction du scheduler lui-même.

### **10.&#x20;**[`e78a6d4`](https://github.com/overthetop78/Retro-Media-Lab/commit/e78a6d4?utm_source=chatgpt.com)**&#x20;— 🔴 Sort DMA (5.2)**

Fichier : `PvrSystemBusRegisters.cs`.

**10.1 — Bonne correction des frontières RAM.**

Les lectures et paquets traversant la fin de RAM sont correctement découpés.

**10.2 — Protection insuffisante contre les tailles aberrantes.**

`burstCount` est lu directement depuis la RAM invitée et transmis à `SubmitSortBursts`.

Cette méthode boucle jusqu'à épuisement du compteur, sans budget temporel explicite. Une valeur aberrante peut entraîner un traitement gigantesque sur le thread d'émulation.

**À corriger :** modéliser la progression du transfert et les limites matérielles, plutôt que traiter un nombre arbitraire de paquets en une seule opération synchrone.

**10.3 — Détection des cycles.**

Un nouveau `HashSet<(uint Packet, uint Table)>` est créé à chaque Sort DMA.

La détection est utile, mais elle ne garantit pas une consommation raisonnable de mémoire et de CPU. Le retour anticipé laisse également `SB_SDST` actif.

Il faut définir précisément le comportement du DMA bloqué, son annulation et sa reprise, sans générer une fausse interruption de fin.

## **II. Holly, Maple, AICA et DSP**

### **11.&#x20;**[`52eaa65`](https://github.com/overthetop78/Retro-Media-Lab/commit/52eaa65?utm_source=chatgpt.com)**&#x20;— 🟢 Frontières Maple (5.3)**

Bonne correction du traitement des paquets non contigus.

Le passage par une lecture physique lorsque le pointeur direct n'est pas disponible permet de gérer les frontières RAM sans imposer systématiquement une copie intermédiaire.

Le chemin direct reste disponible pour les cas ordinaires.

### **12.&#x20;**[`0137e3f`](https://github.com/overthetop78/Retro-Media-Lab/commit/0137e3f?utm_source=chatgpt.com)**&#x20;— ⚪ DMA AICA (5.4)**

Aucun changement de production. Ajout de validation concernant les phases du DMA et le polling.

Rien à corriger identifié dans le moteur pour ce commit précis.

### **13.&#x20;**[`978556f`](https://github.com/overthetop78/Retro-Media-Lab/commit/978556f?utm_source=chatgpt.com)**&#x20;— ⚪ Interruptions Holly/INTC (5.5)**

Aucun changement de production.

La validation des priorités et des acquittements est utile, mais elle ne valide pas à elle seule les délais de déclenchement de chaque périphérique.

### **14.&#x20;**[`5fd5e0ec`](https://github.com/overthetop78/Retro-Media-Lab/commit/5fd5e0ec?utm_source=chatgpt.com)**&#x20;— 🟢 Fusion des voix AICA (6.1)**

La fusion de `Step(out...)` et `Step(ref...)` préserve l'ordre des calculs et du mixage.

Pas d'erreur fonctionnelle identifiée.

En revanche, le gain de performances reste non démontré. Il ne faut pas présenter cette modification comme une accélération significative du moteur audio.

### **15.&#x20;**[`3199b84`](https://github.com/overthetop78/Retro-Media-Lab/commit/3199b84?utm_source=chatgpt.com)**&#x20;— 🟠 DMA interne AICA (6.2)**

Bonne correction de la confusion entre octets et mots de 32 bits.

**À approfondir :**

- Le transfert est tronqué à la fin de la RAM. Vérifier si le matériel tronque réellement ou reboucle.
- Vérifier le franchissement des limites de la zone de registres AICA.
- Vérifier que les compteurs et l'interruption de fin correspondent au nombre de mots réellement transférés.

La sécurité mémoire est améliorée, mais la fidélité matérielle reste à établir.

### **16.&#x20;**[`ca93595`](https://github.com/overthetop78/Retro-Media-Lab/commit/ca93595?utm_source=chatgpt.com)**&#x20;— 🟠 Dynarec DSP (6.3)**

**16.1 — Transition interpréteur/dynarec : bonne correction.**

Le programme DSP est marqué comme devant être recompilé lorsque le mode natif est activé.

**16.2 — Appels mémoire natifs : correction pertinente.**

Les temporaires sont désormais sauvegardés dans des emplacements fixes de pile plutôt que par des `Push/Pop` intermédiaires.

Il reste à contrôler l'intégralité des registres volatils autour des appels `PackEntry` et `UnpackEntry`, ainsi que la réservation effective de pile sous Windows et Linux.

### **17.&#x20;**[`32dbd05`](https://github.com/overthetop78/Retro-Media-Lab/commit/32dbd05?utm_source=chatgpt.com)**&#x20;— ⚪ Audio et CDDA (6.4)**

Validation uniquement.

Aucun changement de production. Pas de nouvelle régression identifiée dans le moteur.

## **III. PowerVR2 et textures**

### **18.&#x20;**[`a5210fb`](https://github.com/overthetop78/Retro-Media-Lab/commit/a5210fb?utm_source=chatgpt.com)**&#x20;— 🟢 Descripteurs Vulkan/OIT (7.1)**

Bonne correction de l'utilisation d'adresses d'objets managés comme clés de cache.

Les nouvelles clés représentent les ressources Vulkan et leurs offsets.

À contrôler lors d'une destruction ou recréation de ressources : les handles Vulkan peuvent être réutilisés. Le cache ne doit jamais conserver un descripteur référençant une ressource détruite.

### **19.&#x20;**[`0939d65`](https://github.com/overthetop78/Retro-Media-Lab/commit/0939d65?utm_source=chatgpt.com)**&#x20;— 🟠 Synchronisation VRAM (7.2)**

**19.1 — Verrous imbriqués.**

Plusieurs chemins acquièrent `VramLock` avant d'appeler `PrepareManagedWrite`, qui acquiert à son tour ce même verrou.

Ce n'est pas un deadlock en soi, puisque `Monitor` est réentrant, mais c'est du travail supplémentaire dans un chemin critique.

**Correction proposée :** distinguer clairement `PrepareManagedWriteLocked` d'une méthode acquérant elle-même le verrou.

**19.2 — Cohérence du dynarec.**

Les écritures natives doivent participer au même contrat de protection et d'invalidation que les écritures managées.

**19.3 — Portabilité.**

`PrepareManagedWrite` ignore les plateformes autres que Windows. Il faut vérifier que Linux dispose bien d'une autre stratégie équivalente d'invalidation des textures.

### **20.&#x20;**[`dc8c1f6`](https://github.com/overthetop78/Retro-Media-Lab/commit/dc8c1f6?utm_source=chatgpt.com)**&#x20;— 🟢 Conversion RTT 16 bits (7.3)**

La spécialisation des convertisseurs via des structures génériques est pertinente. Elle permet notamment au JIT d'éviter certaines indirections d'interface.

Pas de défaut évident dans les conversions examinées.

Vérifier néanmoins le code natif généré en Release : remplacer une classe par une structure ne garantit pas automatiquement l'absence de boxing, notamment lorsqu'une méthode devient la cible d'un delegate.

### **21.&#x20;**[`8aefe2c`](https://github.com/overthetop78/Retro-Media-Lab/commit/8aefe2c?utm_source=chatgpt.com)**&#x20;— 🟢 Frontières YUV (14.6)**

Bonne correction.

La conversion directe est conservée lorsque la destination est contiguë. Le tampon temporaire de 512 octets n'est utilisé qu'au franchissement de la frontière VRAM.

Le format d'entrée YUV 512 octets reste non pris en charge, mais ce n'est pas une nouvelle régression.

### **22.&#x20;**[`94f4372`](https://github.com/overthetop78/Retro-Media-Lab/commit/94f4372?utm_source=chatgpt.com)**&#x20;— 🟠 Textures planaires VQ**

Bonne amélioration des calculs de taille et de la protection VRAM.

Le calcul `rowBytes = stride / 4` pour le VQ doit cependant être confronté à la granularité réelle des blocs compressés.

Il faut notamment vérifier les hauteurs impaires obtenues par la limitation de la texture à la frontière VRAM, afin qu'un décodeur travaillant par blocs ne lise pas une rangée supplémentaire.

### **23.&#x20;**[`3ed6d59`](https://github.com/overthetop78/Retro-Media-Lab/commit/3ed6d59?utm_source=chatgpt.com)**&#x20;— 🟢 Mipmaps VQ et Morton (21.1)**

Les modifications examinées sont cohérentes :

- Aplatissement des tables multidimensionnelles Morton.
- Calcul direct des offsets de mipmaps.
- Limitation explicite des niveaux aux dimensions prises en charge.

Il faut conserver les tests sur les textures rectangulaires et les petits mipmaps VQ. Ce sont des cas particulièrement sensibles aux erreurs d'indexation.

### **24.&#x20;**[`7f430bb`](https://github.com/overthetop78/Retro-Media-Lab/commit/7f430bb?utm_source=chatgpt.com)**&#x20;— 🟠 Isolation du décodage TA (7.5)**

**24.1 — Architecture : bonne orientation.**

Isoler les couleurs, listes et paramètres de décodage dans `TaDecodeState` réduit le partage d'état global.

**24.2 — Isolation potentiellement incomplète.**

La sélection de l'état dépend encore de `_vertexContext`, et Naomi 2 utilise toujours un état statique distinct.

Il faut vérifier que deux traitements concurrents ne peuvent pas modifier cette sélection pendant un décodage.

**24.3 — Synchronisation.**

Le remplacement d'une attente conditionnelle par une boucle `while` autour de `Monitor.Wait` est correct.

Il reste à vérifier que tous les chemins d'arrêt, de reset et d'annulation réveillent effectivement le producteur.

### **25.&#x20;**[`997029f`](https://github.com/overthetop78/Retro-Media-Lab/commit/997029f?utm_source=chatgpt.com)**&#x20;— ⚪ SPG et reprise temporelle (7.6)**

Ajout de tests uniquement. Aucun fichier de production modifié.

Les échéances vidéo et leur restauration sont des validations utiles, mais ce commit ne constitue pas une optimisation du SPG.

## **IV. Architecture multithread et présentation vidéo**

### **26.&#x20;**[`1e2612b`](https://github.com/overthetop78/Retro-Media-Lab/commit/1e2612b?utm_source=chatgpt.com)**&#x20;— 🟠 Producteur SH-4 persistant (8.1)**

Fichiers : `Dreamcast.Emulator.cs`, `Dreamcast.Vblank.Producer.cs`.

**26.1 — Bonne optimisation structurelle.**

Remplacer la création répétée d'une `Task` par un thread SH-4 persistant est pertinent.

**26.2 — Risque de blocage.**

`Drain()` attend la fin de la génération en cours. Si le producteur attend lui-même le consommateur graphique, une attente circulaire est possible selon le contexte d'appel.

Il faut examiner les chemins `Reset`, `LoadState` et `Stop` pour garantir que le consommateur reste disponible ou que l'attente du producteur est correctement annulée.

**26.3 — Cycle de vie du producteur.**

`StopVblankProducer()` utilise `Interlocked.Exchange`, tandis que sa création se fait sous `_mutex`.

Il faut garantir que l'arrêt et la création ne peuvent pas se chevaucher et laisser deux producteurs accéder au même état SH-4.

Ne pas corriger cela par des timeouts arbitraires : il faut une gestion cohérente de la propriété du thread.

### **27.&#x20;**[`0eee3d6`](https://github.com/overthetop78/Retro-Media-Lab/commit/0eee3d6?utm_source=chatgpt.com)**&#x20;— 🟠 Annulation des actions anciennes (8.2)**

Fichier : `Dreamcast.Thread.Runner.cs`.

Le fichier modifié est identifié, mais son diff n'est pas exploitable dans les résultats GitHub récupérés.

Points à vérifier avant validation :

- Annulation des actions appartenant à une ancienne génération.
- Absence d'exécution après un changement de machine.
- Réveil des threads attendant une action annulée.
- Propagation correcte des exceptions.

Je ne peux pas déclarer ce commit bon sans examiner son implémentation.

**Complément au nº 27 :** le diff a finalement été récupéré.

Il existe une fenêtre de concurrence entre la vérification de `_generation` et l'appel `action()`, effectué après la libération du verrou. `Term()` peut donc théoriquement intervenir entre les deux.

À corriger si ces appels peuvent effectivement être concurrents : sérialiser la terminaison avec l'exécution des actions, sans maintenir un verrou autour d'un callback susceptible de bloquer.

### **28.&#x20;**[`78fbfba`](https://github.com/overthetop78/Retro-Media-Lab/commit/78fbfba?utm_source=chatgpt.com)**&#x20;— 🟠 Présentation CPU empruntée (8.3)**

**28.1 — Réutilisation des tableaux : bonne.**

Le tableau de pixels est réutilisé plutôt que réalloué à chaque image. Une copie indépendante est effectuée lorsque le consommateur refuse les données empruntées.

C'est une optimisation intéressante pour réduire la pression sur le GC.

**28.2 — Callback exécuté sous verrou.**

`PresentBorrowedFrame` appelle le présentateur tout en conservant `_videoGate`.

Cela couple le moteur d'émulation au consommateur graphique. Il faut contrôler les interactions avec le Dispatcher WPF, les changements de surface et la désinscription des événements.

**28.3 — Métadonnées sans pixels.**

Le présentateur construit un `VideoFrame` contenant une mémoire vide pour transmettre les métadonnées.

Il faut garantir que les callbacks de notification ne considèrent jamais cet objet comme une image complète. Idéalement, distinguer explicitement les métadonnées d'une véritable trame vidéo.

### **29.&#x20;**[`165c7c8`](https://github.com/overthetop78/Retro-Media-Lab/commit/165c7c8?utm_source=chatgpt.com)**&#x20;— 🟠 Contrat des publications GPU (8.4)**

Concerne `EmulationVideoPixelFunctions`, `MachineVideoPresenter` et `VeldridVideoSurface`.

La gestion des générations doit empêcher qu'une image d'une ancienne machine ou d'un ancien backend soit publiée après un changement de configuration.

Je n'ai pas pu examiner suffisamment l'ensemble de ce diff pour conclure à sa validité.

## **V. Direct3D 11, OpenGL et Vulkan**

### **30.&#x20;**[`cc820b6`](https://github.com/overthetop78/Retro-Media-Lab/commit/cc820b6?utm_source=chatgpt.com)**&#x20;— 🔴 Lecture D3D11 différée (9.1)**

**30.1 — Perte silencieuse de demandes de capture.**

Dans `PvrFrameOutput.TryReadQueuedVideoFrame` :

```
pixels = renderer.ReadQueuedVideoFrame(...);
renderer.EnqueueFrameReadback(requestedSequence, requestedTimestamp);
return true;
```

Le résultat de `EnqueueFrameReadback` est ignoré.

Or, cette méthode retourne `false` lorsque les deux emplacements sont occupés ou lorsqu'une texture de capture ne peut pas être préparée.

Une demande de capture peut donc disparaître sans que le niveau supérieur en soit informé.

**À remplacer :** un contrat explicite distinguant une capture en attente, une image récupérée, une demande refusée et une erreur. La politique de saut d'images doit être volontaire et mesurable.

**30.2 — Flush GPU systématique.**

`DeviceContext.Flush()` est appelé à chaque mise en file. Il faut mesurer son coût et déterminer s'il est réellement nécessaire à cette fréquence.

**30.3 — Métadonnées temporelles.**

La conservation de la séquence et de l'horodatage de l'image différée est correcte. Il ne faut surtout pas leur substituer ceux de l'image actuellement émulée.

### **31.&#x20;**[`c92f243`](https://github.com/overthetop78/Retro-Media-Lab/commit/c92f243?utm_source=chatgpt.com)**&#x20;— 🟠 Deux textures D3D11 partagées (9.2)**

**31.1 — Bonne amélioration.**

Deux textures partagées et une génération par ressource permettent d'éviter certaines collisions entre le producteur et le consommateur.

**31.2 — Attentes potentiellement infinies.**

Plusieurs acquisitions du mutex partagé utilisent `uint.MaxValue` comme délai.

C'est particulièrement problématique pendant la libération des ressources si le consommateur a cessé de fonctionner ou si le périphérique graphique a été perdu.

Il faut définir un véritable protocole de restitution des ressources et de gestion de la perte du périphérique.

**31.3 — Attentes GPU globales.**

Les appels `WaitForIdle()` lors des changements de texture sont acceptables pour des changements occasionnels de résolution. Il faut vérifier qu'ils ne surviennent pas pendant la présentation ordinaire.

### **32.&#x20;**[`0002cf7`](https://github.com/overthetop78/Retro-Media-Lab/commit/0002cf7?utm_source=chatgpt.com)**&#x20;— 🔴 OpenGL XRGB et PBO (9.3)**

**32.1 — Conversion XRGB : bonne.**

Éliminer le passage intermédiaire RGB est pertinent.

**32.2 — Mauvaise gestion de la saturation des PBO.**

Lorsqu'il n'y a plus de PBO disponible, le code bascule vers une lecture CPU synchrone et place les résultats dans `_packOverflow`.

Cela réintroduit précisément les opérations bloquantes et les allocations que les PBO étaient censés éliminer.

En outre, une file de débordement doit avoir une capacité maximale explicite.

**À remplacer :**

- Une file circulaire bornée.
- Une politique explicite lorsque tous les emplacements sont occupés.
- Des compteurs d'images en attente, refusées et présentées.
- Un retour au chemin synchrone uniquement lorsqu'il est réellement préférable.

**32.3 — Fences.**

La récupération non bloquante est correcte dans son principe. Il ne faut pas imposer artificiellement un retard fixe d'une image.

**32.4 — Correction WPF.**

Le correctif de famine du worker mérite un test de concurrence prolongé, notamment lorsque les images arrivent plus vite que le worker ne les traite.

### **33.&#x20;**[`dca830b`](https://github.com/overthetop78/Retro-Media-Lab/commit/dca830b?utm_source=chatgpt.com)**&#x20;— 🟠 Textures OpenGL partagées (9.4)**

Le mécanisme de fence de retour est une bonne évolution.

**Points à approfondir :**

- `WaitReturnedCapture` doit toujours être associé à la bonne génération de texture.
- Le retour d'une fence doit être impossible après destruction de son emplacement.
- Les appels à `FinishCapture` peuvent bloquer le pipeline GPU.
- Vérifier le traitement d'un changement de contexte OpenGL pendant une présentation.

Il faut privilégier la synchronisation ciblée par fence plutôt que l'attente de l'ensemble du GPU.

### **34.&#x20;**[`166e215`](https://github.com/overthetop78/Retro-Media-Lab/commit/166e215?utm_source=chatgpt.com)**&#x20;— 🔴 Lecture Vulkan différée (9.5)**

**34.1 — Mémoire non cohérente : bonne correction.**

L'invalidation de la mémoire hôte avant lecture lorsqu'elle n'est pas `HostCoherent` est nécessaire.

**34.2 — Même défaut de conception que pour OpenGL.**

Lorsque les emplacements de capture sont saturés, le code effectue une capture synchrone et la place dans `_captureOverflow`.

Cette stratégie risque de provoquer des blocages, des allocations supplémentaires et une augmentation de la latence.

**À corriger conjointement avec le nº 32**, avec un contrat de file bornée commun aux trois backends, tout en conservant leurs mécanismes de synchronisation spécifiques.

**34.3 — Libération des ressources.**

`WaitForFences` utilise un délai maximal lors de la destruction des captures. Vérifier la gestion de `DeviceLost` et les chemins d'erreur, notamment lorsque plusieurs ressources doivent être détruites successivement.

### **35.&#x20;**[`772b601`](https://github.com/overthetop78/Retro-Media-Lab/commit/772b601?utm_source=chatgpt.com)**&#x20;— 🟠 Vulkan partagé, deux emplacements (9.6)**

**35.1 — Bonne amélioration.**

Les générations des ressources partagées sont désormais contrôlées côté consommateur.

**35.2 — Particularité NVIDIA à justifier.**

La présence d'une barrière mémoire spécifique à NVIDIA, conditionnée par `_vendorId`, mérite une vérification.

Si une dépendance mémoire est imposée par les spécifications Vulkan, elle doit normalement être respectée sur tous les GPU concernés. Si c'est un véritable contournement de pilote, il faut le documenter comme tel.

**35.3 — Rendu hors swapchain.**

Vérifier le refus d'une image par le consommateur après activation du rendu hors swapchain. Le chemin de secours doit rester fonctionnel sans conserver une ancienne image ni perdre définitivement la présentation.

### **36.&#x20;**[`9141cc8`](https://github.com/overthetop78/Retro-Media-Lab/commit/9141cc8?utm_source=chatgpt.com)**&#x20;— 🟠 Diagnostics OIT différés (9.7)**

**36.1 — Bonne idée générale.**

La lecture asynchrone des compteurs OIT évite d'attendre systématiquement le GPU pour obtenir une information de diagnostic.

**36.2 — D3D11.**

La libération des compteurs contient une boucle de polling `GetData`.

Il faut éviter une boucle d'attente active sans limite ni stratégie de sortie appropriée.

**36.3 — OpenGL.**

L'absence de capacité de lecture différée des compteurs entraîne une `PvrRendererException`.

Un diagnostic facultatif ne devrait pas rendre le moteur OIT inutilisable. Il faut distinguer les fonctionnalités nécessaires au rendu des fonctionnalités de diagnostic.

**36.4 — Vulkan.**

Le pool des compteurs utilise une liste et une pile d'objets réutilisables. Il faut vérifier que leur nombre maximal est borné par les commandes effectivement en vol.

**36.5 — Validation insuffisamment pérenne.**

Aucun nouveau fichier de test permanent dans ce commit, malgré des modifications concernant les trois moteurs OIT.

### **37.&#x20;**[`39f219f`](https://github.com/overthetop78/Retro-Media-Lab/commit/39f219f?utm_source=chatgpt.com)**&#x20;— 🟢 Descripteurs Vulkan unitaires (9.8)**

Bonne optimisation du chemin ne contenant qu'une seule écriture de descripteur.

Elle évite la préparation inutile des structures utilisées pour les écritures multiples.

Pas de défaut évident relevé dans ce changement.

### **38.&#x20;**[`174fe41`](https://github.com/overthetop78/Retro-Media-Lab/commit/174fe41?utm_source=chatgpt.com)**&#x20;— 🟢 Unification des descripteurs Vulkan (17.2)**

Bonne simplification du traitement unitaire introduit au commit précédent.

Le chemin commun réduit la duplication entre les descripteurs d'image et de buffer.

Il faut toutefois conserver une validation des deux types de descripteurs ainsi que des écritures multiples.

## **VI. GD-ROM et Maple**

### **39.&#x20;**[`25921e5`](https://github.com/overthetop78/Retro-Media-Lab/commit/25921e5?utm_source=chatgpt.com)**&#x20;— 🟢 Lecture directe GD-ROM (10.1 et 14.2)**

L'utilisation directe de `Memory<byte>` pour remplir le cache GD-ROM évite une copie intermédiaire inutile.

Les contrôles de taille utilisent une multiplication élargie à 64 bits, ce qui est approprié.

Les chemins nécessitant une conversion de format conservent leur tampon temporaire.

**À conserver**, en vérifiant particulièrement les secteurs audio, les secteurs de 2340/2352 octets, les erreurs de lecture et les sous-canaux.

### **40.&#x20;**[`85f6671`](https://github.com/overthetop78/Retro-Media-Lab/commit/85f6671?utm_source=chatgpt.com)**&#x20;— 🔴 Réutilisation des réponses Maple (10.2 et 14.3)**

Fichiers : `MapleInterface.cs`, `MapleConfiguration.cs`.

**40.1 — Bonne optimisation des allocations.**

Remplacer un tableau alloué pour chaque réponse Maple par un tampon réutilisable est pertinent.

Les réponses sont référencées par leur offset et leur longueur. Un redimensionnement du tableau ne rend donc pas leurs références numériques invalides.

**40.2 — Croissance insuffisamment bornée.**

`ReserveDmaReply` limite la taille individuelle d'une réponse, mais pas la taille totale des réponses accumulées.

Le tableau peut grossir fortement, notamment lors de la désérialisation d'un état invalide.

**À corriger :** imposer une limite totale cohérente avec les contraintes du contrôleur DMA Maple, et valider le nombre de réponses avant leur désérialisation.

**40.3 — Changement de comportement.**

Le traitement des réponses vides est modifié dans `Schedule`. Il faut vérifier si leur absence d'écriture doit également supprimer les vérifications d'adresse et les interruptions associées.

**40.4 — Tests manquants.**

Aucun test permanent ajouté pour cette modification. Il faut tester le redimensionnement, l'annulation DMA, la restauration d'un état contenant des réponses en attente et les états invalides.

## **Compléments après récupération des derniers diffs**

**Commit nº 29 —&#x20;**`165c7c8`**&#x20;: 🔴 correction supplémentaire nécessaire.**

Dans `VeldridVideoSurface.cs`, certaines exceptions de restitution du mutex D3D11 et de présentation de la swapchain sont désormais simplement journalisées.

Il faut distinguer :

- Une image effectivement présentée.
- Une image soumise au GPU mais non présentée.
- Une ressource partagée dont la restitution a échoué.

Journaliser une exception puis continuer comme si la présentation avait réussi peut masquer un dysfonctionnement réel.

**Commit nº 38 —&#x20;**`174fe41`**&#x20;: 🟠 contrôle supplémentaire.**

Le chemin unitaire peut appeler `UpdateDescriptorSets` sans `PImageInfo` ni `PBufferInfo` si aucune des deux informations n'est fournie. Il faut garantir cet invariant ou rejeter explicitement un descripteur invalide.

## **Synthèse des corrections prioritaires**

| Priorité | Commit    | Correction                                               |
| -------- | --------- | -------------------------------------------------------- |
| P0       | `e78a6d4` | Borner réellement le Sort DMA                            |
| P0       | `1e2612b` | Sécuriser le cycle de vie du producteur SH-4             |
| P0       | `0eee3d6` | Vérifier la concurrence lors de l'annulation des actions |
| P0       | `165c7c8` | Ne pas masquer les erreurs de présentation GPU           |
| P0       | `c92f243` | Sécuriser la restitution des mutex D3D11                 |
| P0       | `85f6671` | Borner les réponses DMA Maple                            |
| P1       | `cc820b6` | Traiter les refus de capture D3D11                       |
| P1       | `0002cf7` | Corriger la saturation des PBO OpenGL                    |
| P1       | `166e215` | Corriger la saturation des captures Vulkan               |
| P1       | `0939d65` | Éliminer les acquisitions redondantes de verrous VRAM    |
| P1       | `3199b84` | Vérifier la fidélité matérielle du DMA AICA              |
| P1       | `772b601` | Justifier la barrière spécifique NVIDIA                  |
| P1       | `9141cc8` | Sécuriser les diagnostics OIT différés                   |

**Mon constat :** les modifications les plus préoccupantes concernent désormais la synchronisation entre l'émulateur et les moteurs graphiques, particulièrement les files de capture, les ressources partagées et les changements de génération.

Les corrections MMU, mémoire et textures semblent globalement mieux orientées.

**Limites de cet audit :** les 40 commits ont été recensés et examinés, mais certains diffs volumineux n'ont été récupérés que partiellement. Je n'ai pas effectué une comparaison exhaustive avec les sources originales de Flycast ni exécuté les tests moi-même. Les points signalés comme risques nécessitent donc une confirmation avant modification. Aucun fichier du dépôt n'a été changé.
---

## Exécution des corrections — suivi dans ce même fichier

Le texte reçu ci-dessus est conservé intégralement. Les points sont traités dans leur ordre numérique, sans faire primer la synthèse de priorités. Un risque est vérifié dans le code avant modification ; une coche indique que les actions du point sont réalisées, avec preuves ci-dessous. Le plan d’optimisation original n’est pas modifié pendant cet audit.

- [x] Point 1 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 1 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 2 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 2 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 3 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 3 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 4 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 4 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 5 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 5 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 6 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 6 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 7 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 7 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 8 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 8 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 9 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 9 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 10 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 10 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 11 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 11 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 12 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 12 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 13 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 13 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 14 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 14 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 15 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 15 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 16 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 16 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 17 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 17 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 18 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 18 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 19 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 19 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 20 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 20 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 21 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 21 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 22 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 22 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 23 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 23 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 24 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 24 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 25 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 25 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 26 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 26 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 27 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 27 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 28 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 28 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 29 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 29 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 30 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 30 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 31 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 31 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 32 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 32 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 33 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 33 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 34 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 34 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 35 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 35 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 36 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 36 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 37 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 37 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 38 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 38 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 39 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 39 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

- [x] Point 40 — traiter le constat correspondant ci-dessus.
  - [x] Modifier ce document avec les fichiers/méthodes vérifiés, le résultat et les corrections exactes nécessaires au point 40 ; modifier uniquement les sources concernées si le défaut est confirmé, puis consigner la validation ciblée.

### Point 1 — réalisé, aucune régression supplémentaire confirmée

Sh4.FastMmu.RebuildFastCache et SynchronizeUnifiedFastCore conservent les emplacements matériels et activent le contrôle de chevauchement. LookupFast compte les correspondances matérielles avant le cache récent et renvoie TlbMultiHit dès la seconde. Les entrées invalides et le cache logiciel Windows CE sont exclus de ce comptage. Les corrections ultérieures du commit 3 sont déjà présentes ; aucune ancienne architecture réintroduite. Tests existants de doublons et de chevauchement fetch/lecture/écriture réussis en Debug.

### Point 2 — réalisé, correction existante conservée

La page partagée est retrouvée indépendamment de l’ASID ; les contrôles de contexte et de permission restent séparés du hachage. Le test FastTlbSharedEntryRemainsVisibleUnderAnotherAsid passe avec les deux contrôles du point 1 : trois succès, journal artifacts/emulation-cadence/audit40-points-1-2-tests.log. Aucun changement de production nécessaire pour ces deux points.

### Point 3 — actions concrètes en cours

- [x] Sécuriser l’interruption de compilation ARM7 du 3.2.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.Recompiler.cs, Compile : publier EntryPoints uniquement après CompileX64Backend réussi, avec le PC initial conservé séparément du PC de décodage.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.X64Recompiler.cs, CompileX64Backend et FlushX64Backend : restaurer la permission exécutable en finally ; remettre IcPtr à sa position initiale si la compilation échoue avant publication.
  - [x] Modifier ce document avec la validation ciblée de l’échec ARM7 et des cas carry/FPU/MMU déjà disponibles, sans déclarer la totalité du point 3 validée avant examen de ses autres sous-points.

#### 3.2 — corrigé : publication ARM7 et permissions du cache

Fichiers modifiés : Arm7Di.Recompiler.cs (Compile) et Arm7Di.X64Recompiler.cs (CompileX64Backend, FlushX64Backend). EntryPoints est désormais publié seulement après génération réussie ; le PC initial est conservé dans entryIndex. La permission exécutable est rétablie dans finally et IcPtr revient au début de la compilation en cas d’exception. Le callback conserve sa remontée d’erreur vers .NET : aucune exception ne traverse la frontière native.

Test préexistant Arm7CompilationFailureReturnsToManagedCodeAndCanRetry renforcé sur place : après l’exception injectée dans l’émetteur, l’entrée reste le stub de compilation, SpaceLeft est inchangé ; la reprise compile puis exécute MOV/STR et écrit 42 en RAM. Résultat : un succès Debug, journal artifacts/emulation-cadence/audit40-point3-compile-failure-tests.log. Construction SegaEmu Debug sans erreur. Aucune campagne FPS lancée et aucune accélération revendiquée.

Contrôles existants complémentaires : 18 succès sur les décalages ARM7 par registre, les arithmétiques FPU simple/double contre leur référence exacte et MMUCR.SV/MD (audit40-point3-existing-tests.log). Ces tests ne suffisent pas à déclarer tous les sous-points du commit de 37 fichiers corrects. Les vérifications restantes du point 3 restent ouvertes.

#### 3.3 — contrôle concret des voies rapides FPU

- [x] Compléter la validation des voies rapides sans remplacer les opérations natives.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec un contrôle autonome de la matrice des quatre zéros signés en simple/double et du refus sans effet de bord pour NaN, infinis, dénormalisés et RM non nul. Utiliser des résultats attendus fixes pour les zéros ; préserver les tests exacts et les tests architecturaux existants.
  - [x] Modifier ce document avec le résultat de ce contrôle et des tests architecturaux existants d’addition/soustraction, multiplication, division, conversion et FMAC ; ne pas assimiler un test interpréteur/dynarec à une preuve matérielle indépendante.

Résultats 3.3 : le contrôle autonome des quatre combinaisons de signes des zéros passe pour FADD/FSUB/FMUL en simple et double, avec résultats binaires attendus fixes et FPSCR inchangé hors publication normale. Les NaN quiet/signaling positifs/négatifs, infinis et dénormalisés aux deux positions sont refusés par la voie rapide sans modifier FPSCR. RM=1/2/3 refuse aussi cette voie sans effet partiel. Journal : artifacts/emulation-cadence/audit40-point3-fpu-special-tests.log (un succès, tableaux de vecteurs internes).

Les 24 cas architecturaux existants passent dans le cœur SegaEmu : addition/soustraction, multiplication, division par zéro avec/sans trap et slot, conversion RM=0/1 avec activation d’Inexact, FSQRT et FMAC. Les assertions portent sur des valeurs binaires et des FPSCR attendus, pas seulement sur une égalité entre moteurs. Journal : artifacts/emulation-cadence/audit40-point3-fpu-architectural-tests.log. Aucun remplacement d’instructions natives par un repli systématique ajouté.

Référence indépendante consultée : [Renesas SH-4 Software Manual, révision 6, section 9.36, pages imprimées 277–280](https://www.renesas.com/en/document/mas/sh-4-software-manual#page=298). La définition normal_fmac conserve un produit exact avant l’addition et l’arrondi final ; le contrôle FMAC existant attend 0xA8800000 pour le vecteur d’annulation, ce qui distingue ce calcul d’un produit arrondi prématurément. Les entrées spéciales sont traitées avant le calcul normal. Ces contrôles étayent les chemins testés sans constituer un relevé exhaustif sur silicium.

3.4 : Sh4.DmaRegisters indique déjà explicitement que BurstWriteCycles représente le minimum sans contention ; RunChannel2 ne simule ni FIFO ni arbitrage C2DPRYC/C2DMAXL. Aucun nouveau débit ou timing inventé pour faire disparaître cette limite. Ce constat matériel reste distinct du correctif ARM7 effectif.

3.5 : les entrées matérielles _unifiedTlb et les traductions logicielles _fullTable restent séparées, avec provenance _windowsCeUnified sérialisée depuis la version 857. LookupFast exclut les entrées logicielles du comptage multi-hit et donne priorité aux entrées matérielles. Les tests de chevauchement, de page partagée et SV/MD déjà exécutés étayent ces chemins ; aucune fusion des deux catégories réintroduite.

Le point 3 principal reste ouvert pour la revue complémentaire des autres modifications du commit volumineux ; les validations ci-dessus ne sont pas présentées comme la preuve de validité de ses 37 fichiers.

#### Point 3 — revue complémentaire terminée, correctif effectif au 3.2

Les 29 fichiers de production du commit ont été relus par famille (les huit autres sont des tests/documents) :

| Famille | Fichiers et contrôles du diff |
| --- | --- |
| ARM7 | Arm7Di.Interpreter (carry conservé à décalage nul), Recompiler et X64Recompiler (exception confinée au callback, entrée publiée après succès, reprise du cache validée). |
| FPU et SHIL | Sh4.Interpreter.Fpu, Decoder, OpcodeTable, Shil.Contracts, ShilCanonical, SsaOptimizer, SsaRegisterAllocator, X64Recompiler, XbyakBaseCompiler, X86Compiler.Opcodes : effets FPSCR conservés par SSA, opérandes doubles dans l’ordre haut/bas, garde des cas spéciaux avant publication, recharge des allocations après appel protégé, sortie immédiate après exception. Les contrôles x64 exécutés sont ceux consignés ci-dessus ; aucune exécution x86/Linux prétendue. |
| Exceptions et mémoire | Interpreter.Execution (validation du slot et exception invitée), X64Recompiler.Exceptions/Memory/MainLoop (retour de statut SQ, permissions des traductions récentes, exclusion des régions hautes), FastMmu/MmuCore/Mmu.Contracts/WindowsCe (provenance, invalidation, lecture RAM de frontière), VirtualMemory.Windows (libération des vues avant allocation et handle). |
| DMA/scheduler | DmaRegisters : modes réservés ne lancent pas le transfert, source RAM bornée ; Scheduler : pas de ref dans la List au travers du callback, génération contrôlée, réutilisation différée des slots et nettoyage en finally. La limite de fidélité bus du 3.4 reste explicitement documentée et non présentée comme corrigée. |
| Audio/lecteur/état | AicaSoundGenerator.Mixer, GdRomInterface et Registers : pause CDDA sans consommation, invalidation sur changement, PIO borné et format historique ; DreamcastStateSerializer.Contracts : version 857 pour la provenance MMU, avec lecteurs des versions antérieures conservés. |
| RTT | PvrTextureCache : préparation des plages avant stores, voie contiguë et pixel de frontière séparés, source selon stride et clipping, conversions conservées. Les raffinements ultérieurs du point 20 restent à examiner à leur tour. |

Quatorze contrôles complémentaires existants passent : restauration/provenance Windows CE, priorité aux entrées matérielles, réentrance et croissance du scheduler, anciennes versions PIO, clipping/stride et sentinelles RTT, rebouclage VRAM (audit40-point3-complementary-tests.log). Aucun défaut supplémentaire établi dans ces diffs au-delà du correctif 3.2. Traiter ce constat comme une revue ciblée du commit, pas comme une garantie de fidélité matérielle totale ni une simulation d’arbitrage DMA. Le point 3 est traité ; les risques spécifiques des commits suivants restent dans leurs propres points.

### Point 4 — vérification de la correction existante

- [x] Confirmer URC et la protection SQ sans réintroduire deux implémentations.
  - [x] Modifier ce document avec le contrôle de Sh4Mmu.LookupFull (URC avant branche FastMmu, rebouclage à URB) et TranslateStoreQueue (CheckDataProtection commun), puis le résultat des tests existants ciblés. Aucune modification du modèle de temporisation ou de la MMU hors du constat.

Point 4 terminé : LookupFull incrémente URC et applique URB avant le branchement FastMmu ; TranslateStoreQueue emploie CheckDataProtection comme les accès données. Dix-sept cas existants passent (hit/miss, limites URC/URB, droits SQ, SQMD et alignement), journal artifacts/emulation-cadence/audit40-point4-tests.log. Le test ne prétend pas simuler toutes les temporisations d’une MMU matérielle. Aucun changement de production nécessaire.

### Point 5 — largeur des transactions MMIO

- [x] Vérifier le risque de fragmentation sans modifier les transactions matérielles sur hypothèse.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec un handler à effets de bord comptés : accès 16/32 bits démarrant dans MMIO à une frontière de mapping, vérification d’un seul callback de même largeur ; conserver les cas existants de rebouclage RAM.
  - [x] Modifier ce document avec le chemin réellement emprunté et le résultat ciblé ; corriger Sh4AddressSpace seulement si un accès MMIO légal est effectivement fragmenté.

Point 5 terminé : Sh4AddressSpace.Read<T>/Write<T> ne passent dans ReadAcrossMemoryBoundary/WriteAcrossMemoryBoundary que si le mapping initial est un pointeur mémoire. Pour MMIO, ils appellent directement le handler de la largeur demandée. Le contrôle à effets de bord passe : lectures/écritures 16 et 32 bits en fin de mapping, y compris l’API physique non alignée, chacune avec exactement un callback de sa largeur et aucun callback de la page voisine. L’alignement du CPU invité est contrôlé en amont et n’est pas changé ici. Journal : artifacts/emulation-cadence/audit40-point5-mmio-tests.log. Aucun correctif de production nécessaire ; conserver le découpage des plages RAM.

### Point 6 — lecture physique et recouvrement

- [x] Vérifier le reliquat de deux octets et les copies recouvrantes.
  - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs avec un handler physique 16 bits compté et des copies contiguës recouvrantes/mirroirs sur une mémoire de test bornée ; libérer cette mémoire en finally.
  - [x] Modifier ce document avec la résolution exacte de Read16 dans CopyBlockWithoutMmu et les résultats des copies, sans inventer une politique matérielle d’arbitrage ou changer l’ordre DMA.

Point 6 terminé : le Read16 du reliquat appartient à Sh4AddressSpace, pas à Sh4Context/Mmu. Sh4.Memory.Contracts.ReadMemory16WithoutMmu délègue lui-même à ce Read16 ; aucune traduction supplémentaire n’est donc effectuée et un renommage cosmétique n’est pas nécessaire. Le test physique passe : exactement une lecture de handler 16 bits pour deux octets, copies recouvrantes contiguës dans les deux sens (dont alias RAM), et copie fractionnée à la frontière du miroir. Journal : artifacts/emulation-cadence/audit40-point6-tests.log. Ces observations décrivent le helper ; elles ne sont pas une preuve d’arbitrage d’un canal DMA matériel. La sélection QACR0/QACR1 reste inchangée.

### Point 7 — défaut confirmé dans le suivi des protections RAM

- [x] Synchroniser toutes les acquisitions/libérations RAM avec le suivi du reset.
  - [x] Modifier src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.BlockManager.cs : après SetRamProtection réussi dans LockPage/UnlockPage, mettre à jour toutes les cases couvertes de _lockedCodePages. Les appels provenant de HollyMemoryWatch.RamWatcher doivent être suivis comme ceux de la compilation. Conserver le regroupement des plages du Reset.
  - [x] Modifier temporairement Dreamcast.Boot.Tests.Current.Core.cs avec un contrôle machine des appels LockPage/UnlockPage externes, de deux pages adjacentes et du Reset ; vérifier les marqueurs puis écrire sur les pages libérées. Restaurer le fichier et reconstruire les tests ordinaires après exécution, car ce nouveau contrôle utilise le BIOS temporaire externe de WithSyntheticBoot.
  - [x] Modifier ce document avec les preuves ciblées et supprimer les sondes/scripts temporaires après usage.

Point 7 corrigé : les appels LockPage/UnlockPage externes de HollyMemoryWatch.RamWatcher ne mettaient pas à jour _lockedCodePages ; Reset, qui ne parcourt que ce tableau depuis f96e209, pouvait donc oublier des pages effectivement protégées. Sh4BlockManager appelle désormais TrackRamProtection après la protection native, pour toutes les pages couvertes. Le regroupement des plages du Reset reste en place ; aucun retour au déverrouillage global.

Contrôle machine réussi : verrouillage externe de deux pages adjacentes, libération d’une seule page (marqueurs false/true), Reset (false/false), écritures et relectures via les quatre miroirs RAM. Le test préexistant d’invalidation de code par un autre miroir passe aussi. La première sonde avait une sélection réfléchie ambiguë entre LockPage(uint) et LockPage(uint,uint) : l’invocation du test a été corrigée en sélectionnant les deux paramètres uint, puis seul ce cas a été relancé. Journaux audit40-points-7-8-tests.log et audit40-point7-recheck.log dans artifacts/emulation-cadence. Sonde et script retirés, CurrentCore.cs restauré, projet ordinaire reconstruit en Debug sans erreur (audit40-point7-final-build.log).

Point 8 vérifié : Sh4OperandCache.ResolveAddress initialise cached/copyBack à false et retourne pour 7C000000/FC000000 avant le calcul des attributs de cache ; la fenêtre Operand RAM conserve donc son handler ORA/OIX. Le test existant CacheControlSelectsOperandRamBankIndexAndDecodesAliases passe (audit40-points-7-8-tests.log). Aucun défaut supplémentaire confirmé, correction conservée.

### Point 9 — validation du scheduler

- [x] Consigner le statut exact de ce commit de validation.
  - [x] Modifier ce document avec la revue du diff 5c27081 et les résultats des contrôles existants de réentrance et de rebouclage ; ne pas présenter ce commit sans production comme un gain de performances.

Point 9 terminé : le diff 5c27081 ne contient que tests et documentation, aucun fichier de production. Le contrôle existant SchedulerPreservesWrappedDeadlineAndPerSlotStateFormat passe (audit40-point9-tests.log) ; les deux contrôles de réentrance et de croissance ont déjà passé dans audit40-point3-complementary-tests.log et ne sont pas relancés. Aucun gain du scheduler revendiqué pour ce commit de validation.

### Point 10 — progression et arrêt du Sort DMA

Instruction complémentaire reçue : conserver provisoirement la temporisation synchrone, sans adopter les 640 Mo/s ; corriger les parcours et l'annulation, documenter l'imprécision puis poursuivre l'audit. Cette instruction remplace la décision en attente ci-dessous.

- [x] Terminer les protections sans nouveau modèle temporel.
  - [x] Modifier PvrSystemBusRegisters.cs : remplacer le HashSet par le détecteur de cycle de Brent sur le couple adresse physique du paquet/position physique de table ; inclure les marqueurs 1 dans le parcours, conserver 2 comme unique fin normale. Vérifier SB_SDST avant chaque paquet et avant l'IRQ finale. Une écriture zéro annule le statut bloqué, sans IRQ ; un démarrage actif ne relance pas le parcours. Aucune file différée ni débit ajouté.
  - [x] Modifier le test existant HollySortDmaInterruptCanBeAcknowledgedThroughSegaEmu dans Dreamcast.Boot.Tests.Current.Core.cs : vérifier annulation d'une liste cyclique, absence d'IRQ, redémarrage avec entrée initiale 1 puis 2, refus d'un compteur réservé et nouvel arrêt. Réutiliser la fixture machine préexistante.
  - [x] Modifier ce document avec la comparaison NullDC/WashingtonDC/redream, les résultats des contrôles Sort DMA et la limite temporelle conservée ; ne pas valider une précision matérielle non établie.

Résultat final du point 10, selon l'instruction complémentaire : neuf cas Sort DMA réussis en Debug (`audit40-point10-final-tests.log`), dont frontières RAM 16/32 bits, chaîne normale, cycle simple, queue puis cycle de deux paquets, annulation sans IRQ, redémarrage, marqueur initial 1 et compteurs réservés. Aucun état asynchrone ni ressource persistante ajouté ; l'état bloqué reste dans SB_SDST, déjà sérialisé par Holly. Le détecteur utilise quatre scalaires et un booléen au lieu d'un HashSet croissant. Le traitement reste synchrone et n'est pas une simulation de contention du bus ou d'un arrêt en milieu de rafale. Les anciennes actions ci-dessous qui exigeaient un transfert différé sont remplacées par cette instruction, et ne sont pas déclarées réalisées.

Comparaison des sources demandées : [NullDC pvr_sb_regs.cpp](https://github.com/skmp/nulldc/blob/master/nulldc/nullDC/dc/pvr/pvr_sb_regs.cpp) traite la chaîne synchroniquement ; ses marqueurs diffèrent du manuel Sega et ne sont pas repris. [WashingtonDC sys_block.c](https://github.com/washingtondc-emu/washingtondc/blob/master/src/libwashdc/hw/sys/sys_block.c), `sdst_reg_write_handler`/`sort_dma_process_link`, distingue les marqueurs avant les paquets et décode zéro en 8192 octets ; son `SORT_DMA_COMPLETE_INT_DELAY` vaut zéro, accompagné d'un TODO indiquant qu'une durée réaliste reste à définir. Il refuse certaines variantes et l'écriture pendant transfert. [redream holly.c](https://github.com/inolen/redream/blob/master/src/guest/holly/holly.c), callback SB_SDST, déclare le Sort DMA non pris en charge. Ces sources ne fournissent donc pas de durée fiable à importer. Aucune valeur 640 Mo/s ajoutée ; fidélité temporelle reportée explicitement, conformément à la demande.

Décision nécessaire avant la progression différée : `Sh4.DmaRegisters.RunChannel2` utilise déjà `CyclesForTransfer(32, 640_000_000)`, fondé sur le débit maximal TA de la page 22. Cette valeur n’est pas une durée Sort DMA matériellement établie. La recherche dans le manuel local et le contrôleur Flycast ne fournit pas de modèle temporel Sort DMA. Ne pas recopier cette approximation silencieusement : demander si elle est autorisée pour ce canal avant d’ajouter des événements, des changements de savestate et de nouveaux timings. Aucun autre point de l’audit n’est anticipé pendant cette décision.

Validation intermédiaire : les neuf cas existants sélectionnés par `FullyQualifiedName~HollySortDma` passent en Debug après le premier correctif de taille (zéro échec, journal `artifacts/emulation-cadence/audit40-point10-tests.log`). Ils couvrent les listes et frontières déjà présentes ; ils ne valident pas encore la progression différée ni les compteurs réservés. Aucun gain FPS revendiqué, aucun commit créé.

Contraintes vérifiées dans la source primaire locale `artifacts/emulation-cadence/references/DreamcastDevBoxSystemArchitecture.txt`, révision Sega du 03/09/1999, pages imprimées 61 et 64–68, puis 289 :

- `Current Data Size` accepte les valeurs 4 à 255 ; **zéro signifie 8192 octets, donc 256 blocs de 32 octets**. Les valeurs 1 à 3 et celles supérieures à 255 ne sont pas des tailles autorisées. Ne pas transformer une valeur arbitraire en taille valide par un simple masque de huit bits. La figure de la page 66 seule ne suffit pas : la définition explicite de la page 68 inclut zéro.
- Les liens 1 et 2 sont des marqueurs, à interpréter avant le décalage d’adresse : 1 demande la prochaine entrée de table, 2 termine le DMA. Cela concerne aussi la première entrée de table.
- L’écriture de zéro dans `SB_SDST` interrompt le transfert. Le transfert interrompu ne reprend pas au point d’arrêt : un nouveau démarrage recommence après configuration des registres. L’arrêt ne constitue pas une fin normale et ne doit pas produire l’IRQ de fin.
- Le contrôleur actuel lit le compteur comme un uint sans validation dans `DoSortDma`, et `SubmitSortBursts` le consomme entièrement. Il ignore l’écriture d’arrêt ; son HashSet croît avec les couples paquet/table. Le code Flycast local `core/hw/pvr/pvr_sb_regs.cpp` utilise aussi une boucle synchrone et n’est donc pas une solution de progression bornée à recopier.
- Le scheduler SH-4 fournit Register/Unregister/Request. Aucun débit précis du Sort DMA n’a été établi par ces passages du manuel : ne pas inventer une échéance à partir du débit maximal d’un autre canal. L’intégration d’un état différé devra aussi couvrir reset, terminaison et savestate avant d’être considérée terminée.

État : constats confirmés, correction du point 10 non terminée. Les tests existants `HollySortDmaFollowsLinkedPacketsBeforeCompleting` et `HollySortDmaInterruptCanBeAcknowledgedThroughSegaEmu` supposent actuellement une exécution synchrone ; ils ne prouvent ni l’arrêt pendant transfert ni la progression bornée. Premier changement appliqué dans PvrSystemBusRegisters : zéro est décodé en 256 blocs, les compteurs réservés sont refusés avant soumission sans IRQ de fin, L'effacement immédiat de SB_SDST a été retiré : la page 69 impose de conserver le statut actif jusqu'à l'arrêt effectif. Compilation Debug Chips réussie (zéro erreur). La progression différée, le marqueur initial 1 et les contrôles d’arrêt en cours restent à terminer ; aucune case globale n’est validée pour ce changement partiel.

- [ ] Corriger le traitement non borné du Sort DMA sans fausse IRQ de fin.
  - [ ] Modifier ce document avec les contraintes vérifiées du paquet Sort DMA, les méthodes DoSortDma/SubmitSortBursts/WriteSbSortDmaStart de PvrSystemBusRegisters.cs et les échéances/lifecycle existants ; déterminer la progression bornée et l’état nécessaire avant de modifier le contrôleur. Vérifier les sources d’origine au lieu d’inventer un débit ou une limite matérielle.
  - [ ] Modifier PvrSystemBusRegisters.cs : décoder la taille documentée (0 = 256 blocs, 4..255 = taille directe), refuser les autres compteurs avant SubmitSortBursts sans IRQ de fin inventée ; interpréter le marqueur de table 1 avant conversion d’adresse ; accepter l’écriture d’arrêt de SB_SDST. Ce premier correctif ne suffit pas à valider la progression différée ni le point 10 complet.
  - [ ] Modifier les seuls fichiers du contrôleur et de son état explicitement nécessaires à cette progression, puis consigner les tests ciblés de liste normale, compteur aberrant, cycle, arrêt/reprise et reset dans ce document. Détailler les actions de fichiers avant chaque modification.
- Point 11 terminé : revue de MapleInterface.DoDma/Schedule et du diff 52eaa65. Les paquets contigus conservent le pointeur direct ; ceux qui franchissent la RAM passent par Read32WithoutMmu et le tampon existant. Les réponses passent par WriteBlockWithoutMmu après validation de la fenêtre physique. Les cinq cas MapleDmaReadsControllerAndReportsDisconnectedPort passent : déclenchement manuel/VBlank, frontière en entrée/sortie, port débranché, annulation et destination physique invalide (`audit40-point11-tests.log`). Aucun changement de production nécessaire pour ce point ; les limites de volume des réponses restent réservées au point 40.
- Point 12 terminé : le diff 0137e3f ne modifie aucun moteur de production. Les deux variantes SH-4 de AicaLongG2DmaDefersCompletionUntilScheduledDeadline passent (`audit40-point12-tests.log`). Elles constatent la copie immédiate, les registres et la suspension avant échéance, puis la fin différée et le latch de polling. Aucun transfert progressif matériel revendiqué, aucun gain FPS attribué à ce commit de validation.
- Point 13 terminé : 978556f ne modifie aucun fichier de production. Douze cas existants réussissent (`audit40-point13-tests.log`) : réveil SH-4 par les trois niveaux Holly en interpréteur/dynarec, maintien de la source AICA externe jusqu'à son acquittement et séparation des statuts normal/externe/erreur. Ce résultat valide les priorités et les acquittements testés, pas la temporisation de tous les périphériques.
- Point 14 terminé : revue du diff 5fd5e0ec et de Channel.Step(ref int, ref int). L'interpolation, le filtre, les atténuations, les arrondis fixes et l'ordre enveloppe/flux/LFO précèdent toujours l'accumulation DSP puis stéréo. Les six cas existants PCM/panoramique, boucles ADPCM, enveloppe/release et LFO passent (`audit40-point14-tests.log`). Aucun défaut confirmé dans cette fusion, aucun gain de FPS démontré ou revendiqué.
- Point 15 — référence matérielle trouvée : manuel Sega, page imprimée 383 (`DreamcastDevBoxSystemArchitecture.txt`, section DMEA/DRGA/DLG). Les adresses croissent ; le logiciel ne doit dépasser ni la mémoire ni l'aire des registres, et ne doit modifier aucun registre DMA pendant le transfert. L'aire documentée des registres se termine à 0x45C7 ; les registres RTC ne sont pas accessibles au DMA. DMEA, DRGA et DLG sont des paramètres en écriture, pas des compteurs de progression lisibles. Un rebouclage n'est donc pas à inventer pour des paramètres illégaux. AicaInternalDma borne déjà la RAM en mots mais pas la zone de registres ; la lecture de CommonData->DLG à chaque itération permet aussi une modification des paramètres par le transfert lui-même. Aucune modification du point 15 encore appliquée.

- [x] Point 15 — sécuriser les paramètres internes AICA sans inventer de rebouclage.
  - [x] Modifier Aica.cs, AicaInternalDma : figer les paramètres à l'entrée, borner la plage des registres au dernier mot documenté (0x45C4), conserver la borne RAM en mots et l'unique notification de fin ; empêcher une réentrée provoquée par l'écriture des registres de contrôle DMA et libérer la garde dans finally. Documenter les paramètres hors spécification comme tels, sans prétendre que le matériel tronque.
  - [x] Modifier Dreamcast.Memory.Tests.cs avec des contrôles autonomes mémoire des deux frontières et des paramètres DMA susceptibles d'être recouverts par le transfert ; vérifier les sentinelles et les notifications sans jeux ni fichiers externes.
  - [x] Modifier ce document avec la correction exacte et les résultats ciblés avant de passer au point 16.

Point 15 corrigé : paramètres figés au départ, borne des registres 0x45C8 exclusive et borne RAM en mots, garde de réentrée libérée en finally. Les transferts légaux et les notifications DMA_END ARM/SH-4 restent inchangés. Le test autonome AicaInternalDmaBoundsBothAreasAndDoesNotReenterThroughItsRegisters passe (audit40-point15-tests.log) : copies dans les deux sens à la limite RAM, zéro-clear RAM, copie/zéro-clear à la limite des registres et auto-écriture DEXE/DLG sans récursion ni extension du transfert. Les sentinelles hors plage restent intactes. Le manuel interdit les dépassements : leur troncature protectrice reste une politique de sécurité hôte, pas une fidélité matérielle revendiquée. Aucun nouveau compteur visible ni rebouclage ajouté.

- [x] Point 18 — vider les références aux descripteurs libérés.
  - [x] Modifier PvrVulkanPipeline.Contracts.cs et PvrVulkanOitPipeline.Contracts.cs, méthodes Term des gestionnaires de descripteurs : vider immédiatement le dictionnaire, remettre à zéro les sets de trame/entrée et les références sampler/layout ; libérer tous les allocateurs dans des finally imbriqués. Le cache reste limité à la trame par NextFrame et UpdateUniforms ; ne pas ajouter de numéro de génération global sans nécessité démontrée.
  - [x] Modifier Dreamcast.Memory.Tests.cs avec un contrôle autonome de Term répété des deux gestionnaires, utilisant des identités factices uniquement dans leurs dictionnaires et aucun objet Vulkan possédé ; vérifier que plus aucun handle mis en cache ne subsiste. Réutiliser le test existant des clés de ressources.
  - [x] Modifier ce document avec les chemins de destruction/recréation réellement contrôlés et les résultats ciblés ; distinguer vérification statique des ressources en vol et exécution réelle sur GPU.

Point 16 terminé : revue complète des valeurs vivantes autour de PackEntry/UnpackEntry dans X64DspAssembler. RBX/RBP/R12..R15 sont sauvegardés ; R8 (inputs) et RDX (shifted) sont stockés/rechargés lorsque les opérations suivantes les consomment ; R9/R10/R11 ne portent aucune valeur nécessaire au travers de ces appels. Après six Push, AllocateStack(40) sous Windows assure alignement 16 octets, shadow space 32 octets et deux slots de 4 octets aux offsets 32/36. Sous SysV, AllocateStack(8) aligne les appels et réserve les deux slots 0/4. Quatre contrôles existants passent sous Windows x64 (audit40-point16-tests.log) : MRD/MWT avec ADRL/SHIFT 0 et 3, recompilation après changement de programme interprété, activation native depuis le mode désactivé. Aucun défaut confirmé, aucun changement DSP nécessaire. La branche SysV est vérifiée statiquement ; aucune exécution Linux prétendue.

Point 17 terminé : 32dbd05 ne change aucun fichier de production. Les huit contrôles existants de reprise exacte du tampon PCM et de non-consommation CDDA arrêté/en pause passent (audit40-point17-tests.log). Aucun gain FPS ni nouvelle correction audio revendiqué.

- [x] Point 19 — préparer la VRAM une seule fois sous le verrou déjà acquis.
  - [x] Modifier PvrTextureCache.cs : conserver PrepareManagedWrite comme entrée acquérant VramLock une seule fois, extraire PrepareManagedWriteLocked sans acquisition supplémentaire et conserver les bornes, le rebouclage et les invalidations existantes.
  - [x] Modifier PvrMemory.cs, les convertisseurs RTT de PvrTextureCache.cs et WriteManagedValue/CopyManagedMemory de Sh4AddressSpace.cs : employer uniquement la variante Locked lorsque le verrou est déjà détenu ; laisser les appelants sans verrou utiliser la méthode publique existante.
  - [x] Modifier ce document avec la revue du contrat des écritures natives (handler Windows et Sh4PosixHostRuntime.FaultHandler), les contrôles VRAM/RTT existants ciblés et les limites de validation Linux ; ne pas prétendre avoir exécuté Linux sur cet hôte Windows.

Point 18 corrigé : les deux Term des gestionnaires de descripteurs conservaient leurs dictionnaires et handles de trame après libération des allocateurs. Ils les vident maintenant avant toute destruction, et le chemin OIT tente les trois libérations par finally imbriqués. Le cache normal reste effacé dans NextFrame et UpdateUniforms, le cache OIT dans NextFrame et UpdateUniforms ; les textures remplacées sont différées par DeferDeleteResource/ResourceDeleter via les gestionnaires de ressources en vol. Aucun cache intertrame persistant introduit. Deux tests autonomes réussissent (audit40-point18-tests.log) : identité complète des ressources et Term répété des deux gestionnaires, avec dictionnaires et handles effectivement vidés. Le contrôle de ressources en vol est statique, sans test de destruction/recréation GPU réel revendiqué.

Point 19 corrigé : PrepareManagedWrite acquiert désormais VramLock une seule fois puis appelle PrepareManagedWriteLocked. Les chemins PvrMemory, RTT et les écritures/copies VRAM de Sh4AddressSpace utilisent la variante Locked sous leur verrou existant, conservé jusqu'au store. Les plages et le rebouclage ne changent pas. ProtectVram protège le mapping direct et son miroir ; TryHandleMemoryFault Windows et Sh4PosixHostRuntime.FaultHandler appellent tous deux VramLockedWrite, qui invalide puis déprotège sous le verrou commun. La garde Windows de la préparation managée reste conservée ; POSIX utilise son handler de faute existant. Vingt-cinq cas VRAM/RTT/YUV/VQ passent en Debug (audit40-point19-tests.log). Aucun test Linux ni gain FPS revendiqué.

- [x] Point 20 — contrôler le code JIT des convertisseurs RTT existants.
  - [x] Créer artifacts/emulation-cadence/audit40-point20-jit.log par désassemblage JIT des WriteRtt* dans les tests existants Release, avec compilation optimisée dès la première invocation ; restaurer les variables du processus de commande dans finally. Conserver les mêmes assertions RTT, sans benchmark FPS supplémentaire.
  - [x] Créer artifacts/emulation-cadence/audit40-point20-writers-jit.log avec le corps des LineWriter<TWriter>.Write effectivement appelés par les wrappers : vérifier également la boucle par pixel, qui n'est pas intégrée dans les wrappers. Réutiliser le binaire Release déjà construit, sans nouvelle compilation.
  - [x] Modifier ce document avec les méthodes réellement désassemblées, les appels/allocation/boxing observés et le résultat des tests. Corriger la production uniquement si le boxing ou une régression est effectivement démontré.

Point 20 terminé sans modification de production : les cinq WriteRtt* en Release FullOpts utilisent une structure locale sur pile et des appels spécialisés vers LineWriter<TexurePixelWriter>.Write, pas un delegate sur une instance boxée. Les quatre boucles 16 bits désassemblées ne contiennent aucun call, helper de boxing ou allocation ; le store 16 bits est direct. Preuves : audit40-point20-jit.log (wrappers), audit40-point20-writers-jit.log (boucles). Quatorze assertions RTT réussissent dans chaque collecte ciblée ; la deuxième collecte était nécessaire car les boucles ne sont pas inlinées dans les wrappers. Variables JIT restaurées dans finally, aucun benchmark FPS ajouté.

Point 21 terminé : YuvConvertMacroBlock conserve la conversion directe si les seize lignes sont contiguës, sinon convertit dans un tile de 512 octets sur pile puis copie chaque ligne avec rebouclage. Les notifications YuvDma restent après le nombre complet de blocs. Les contrôles YuvMacroblocksPreserveVramBoundsAndCompletion déjà exécutés au point 19 couvrent les destinations de frontière, les voies SQ/DMA et le format non pris en charge ; ils ne sont pas relancés. Aucun changement de production supplémentaire. Le format source 512 octets reste une limitation préexistante, pas un format nouvellement implémenté.

Point 22 vérifié sans correction : les convertisseurs planaires VQ n'utilisent pas des blocs de deux lignes. Planar et PlanarYuv ont Xpp=4, Ypp=1, comme ConvertPlanar/ConvertPlanarYUV et texture_PLVQ dans Flycast texconv.cpp. Chaque indice représente quatre pixels d'une seule ligne ; stride/4 est donc le nombre exact d'indices par ligne, et une hauteur impaire ne décode pas de ligne supplémentaire. Le test existant PlanarVqProtectsOnlyCompleteDecodedRowsAndRejectsTwiddledWrap, passé au point 19, utilise 24 octets disponibles et un stride de 64 pixels : une seule ligne complète (16 indices), huit octets de reliquat non lus et non protégés. Ses pixels restants restent nuls. Aucun arrondissement arbitraire à une hauteur paire ajouté, aucun test redondant relancé.

Point 23 terminé : revue de DecodeSmallMip, TextureTwiddle, TextureVq, DetwiddleX/Y et des offsets de mipmaps. Les vingt-cinq cas existants passent (audit40-point23-tests.log) : palettes 4/8 bits, VQ ou non, niveaux 1/2/4/8 et textures rectangulaires 8x1024/1024x8 avec oracle Morton et sentinelles, plus offsets des onze niveaux. Le contrôle de la première mip VQ sur une autre page a déjà passé au point 19. Aucun défaut confirmé et aucune modification de production nécessaire.

Point 24 vérifié : ThreadData32/VertexData du producteur Dreamcast copient les paquets et font progresser le FSM d'entrée sans sélectionner _vertexContext. ParseDreamcast est appelé par Backend.Process sur le consommateur de messages de rendu ; il sélectionne le contexte et le restaure en finally. ParseNaomi2 résout les ressources des listes déjà décodées et ne sélectionne pas cet état. Aucun second décodeur concurrent établi dans le raccordement actuel : pas de ThreadStatic ou verrou global ajouté sur hypothèse. CancelVblankExecution et les erreurs de RenderVblankBudget appellent CancelEmulationWait, qui appelle FinishRender(null), PulseAll et réveille la file ; Term appelle cette même annulation, Reset draine le producteur avant de réinitialiser les contextes. Les trois contrôles existants de requêtes TA/état hérité et de producteur réveillé par recyclage ou annulation passent (audit40-point24-tests.log). Limite : ce contrôle ne prétend pas ajouter le support de deux consommateurs simultanés ni valider une machine Naomi 2 entière. Le risque Drain est traité séparément au point 26.

Point 25 terminé : le diff 997029f contient uniquement tests et documentation. Trois cas RenderDoneUsesSh4SchedulerDeadlineAndJitter passent (audit40-point25-deadline-tests.log), ainsi que six cas machine VBlank/horloge/entrelacement avec interpréteur/dynarec et rendu synchrone/multithread (audit40-point25-machine-tests.log). Le projet machine a été reconstruit avec les modifications actuelles. Aucun gain du SPG ni changement de temporisation attribué à ce commit.

- [x] Point 26 — annuler une attente graphique avant drainage et conserver la propriété du thread jusqu'à sa sortie.
  - [x] Modifier Dreamcast.Vblank.Producer.cs, Drain : sur le thread appelant externe, capturer la génération demandée ; si elle reste en vol, appeler le callback d'annulation avant Complete. Attendre la sortie effective du travail dans finally, y compris si l'annulation échoue. Ne pas s'attendre soi-même depuis le producteur.
  - [x] Modifier Dreamcast.Emulator.cs : StopVblankProducer lit la référence sous _mutex, conserve cette référence pendant Dispose/Join hors verrou, puis la retire sous _mutex seulement si c'est toujours le même producteur et que son thread est terminé. RenderVblankBudget nettoie une référence terminée avant de créer le remplaçant ; aucune attente Join d'un thread vivant sous _mutex.
  - [x] Modifier le test machine existant DreamcastFramesFollowTheScanGeneratorAndDrainAica dans Dreamcast.Boot.Tests.Current.Core.cs : ajouter à sa branche de fautes un producteur qui attend explicitement son callback d'annulation, puis appeler Drain et vérifier la génération complétée et la libération du thread. Conserver les vérifications existantes de réutilisation, arrêt/redémarrage et propagation des erreurs.
  - [x] Modifier ce document avec les résultats ciblés et les chemins Reset/LoadState/Stop vérifiés ; ne pas revendiquer de gain FPS.

Point 26 corrigé : Drain annule la génération encore en vol avant de l'attendre, et Complete reste dans finally. Reset et l'entrée de restauration qui appellent DrainVblankProducer libèrent ainsi les attentes graphiques via CancelVblankExecution. StopVblankProducer conserve la référence pendant Dispose/Join hors _mutex ; elle n'est retirée qu'après la sortie du thread. Une référence terminée laissée par un arrêt depuis le producteur est nettoyée avant remplacement dans RenderVblankBudget. Aucun timeout de production ajouté. Trois scénarios machine passent (audit40-point26-tests.log) : réutilisation du thread, VBlank/audio, arrêt/redémarrage, erreur producteur, erreur d'annulation et nouveau drainage bloqué jusqu'au callback d'annulation. Le nouveau travail de test et ses événements sont libérés en finally/using. Aucun gain FPS revendiqué.

Point 27 vérifié sur les appelants réels : DreamcastThreadRunner.ExecuteTasks est appelé dans VBlank sur le thread SH-4. Les deux appels Term sont le catch de RunInternal sur ce même thread et le finally de Term, après StopVblankProducer et après UnloadGame/Stop. Aucune terminaison externe concurrente avec un callback encore actif établie dans ce cycle de vie ; pas de verrou autour des callbacks ajouté sur la seule fenêtre théorique. Les quatre tests existants passent (audit40-point27-tests.log) : réentrée depuis un autre thread sans verrou détenu autour du callback, annulation avant réinitialisation, annulation du reste d'une liste extraite et zéro allocation sur file vide. Les actions sont synchrones/fire-and-forget : aucun objet d'attente de tâche annulée à réveiller ; les exceptions action() remontent directement et ne sont pas interceptées ici. L'appel direct lorsque le runner n'est pas initialisé est un comportement existant conservé, pas une autorisation d'utiliser une machine détruite.

- [x] Point 28 — ne pas appeler le consommateur sous le verrou des abonnements.
  - [x] Modifier Common/Services/Machine.cs : vérifier l'éligibilité et capturer BorrowedVideoFramePresenter sous _videoGate, puis appeler le snapshot hors verrou ; extraire le prédicat Locked pour éviter l'acquisition imbriquée. Appeler allowDeferred hors verrou après contrôle d'éligibilité. Préserver le refus du prêt dès qu'un second abonné est présent et le repli copié existant.
  - [x] Modifier le test existant PowerVrInterlacedScanoutPublishesBothFields dans Dreamcast.Boot.Tests.Current.Core.cs : pendant le premier callback emprunté, demander depuis un Task une inscription/désinscription et vérifier qu'elle peut se terminer avant le retour du callback. Attendre le Task dans le finally extérieur après la présentation, y compris si le contrôle échoue ; ne pas créer un Join circulaire à l'intérieur du callback.
  - [x] Modifier ce document avec les usages des métadonnées et le résultat ciblé : FramePresented ne doit pas être présenté comme un transport de pixels ; ne pas ajouter un nouveau contrat public alors que son unique consommateur actuel ne lit que le statut.

Point 28 corrigé : Machine.PresentBorrowedFrame capture son callback sous _videoGate puis l'invoque hors verrou. La disponibilité conserve le contrôle de l'unique abonné ; allowDeferred est également invoqué hors verrou. La durée du Span reste limitée à l'appel synchrone et WpfVideoSurface.TryPresentBorrowed soumet les données au worker sans Dispatcher.Invoke synchrone. Le test machine existant passe avec inscription/désinscription concurrente pendant le premier callback et repli copié en présence d'un autre abonné (audit40-point28-tests.log). Le Task de contrôle est attendu dans un finally extérieur, puis les callbacks sont détachés dans des finally imbriqués. FramePresented a un unique consommateur actuel, MachineController.FramePresented : statut/cadence/voyants uniquement, aucune lecture de Pixels. Les frames vides de NotifyFrameCompleted restent des notifications internes de métadonnées, pas des publications FrameReady de pixels ; aucun nouveau contrat public ajouté.

Point 29, constats avant modification : VideoFrameReady vérifie la machine avant de lire la génération, mais pas de nouveau sous _fieldGate ; un changement entre ces deux opérations peut associer une ancienne frame à la nouvelle génération. VeldridVideoSurface.TryPresentD3D11 n'a pas le rejet des générations anciennes par slot déjà présent en Vulkan. Les deux chemins partagés masquent certaines erreurs de présentation puis renvoient true. Pour Vulkan, remplacer simplement true par false serait incorrect : PvrVulkanContext.TryPresentSharedFrame utilise ce booléen pour choisir la prochaine attente Ready ou Released, alors que CopyTo peut déjà avoir consommé Ready et soumis Released avant une erreur de SwapBuffers. Il faut distinguer la consommation du transfert de la réussite de présentation, sans ajouter d'attente GPU.

- [x] Point 29 — générations et succès de publication GPU.
  - [x] Modifier MachineVideoPresenter.cs : revalider l'identité de la machine sous _fieldGate avant de recevoir une frame CPU ; déplacer le relevé de cadence après cette validation. Modifier VeldridVideoSurface.cs : refuser une offre D3D11 de génération plus ancienne que l'import du même slot avant toute opération GPU.
  - [x] Modifier les contrats PvrVulkanFrameOffer/VulkanVideoFrame et leur adaptateur DreamcastVideoOutput avec un callback facultatif de consommation, conservant la compatibilité des constructeurs. Dans PvrVulkanContext, fournir un callback réutilisable par slot qui sélectionne Released dès que le consommateur a soumis sa copie. Dans VeldridVideoSurface, le notifier immédiatement après CopyTo réussi, puis signaler false si la présentation échoue. Le booléen reste le succès de présentation, pas l'état de possession du sémaphore.
  - [x] Modifier VeldridVideoSurface.cs : ne plus annoncer une frame D3D11 présentée après échec de ReleaseSync ou SwapBuffers ; conserver la libération en finally et la notification Acquired existante. Ne pas supprimer la journalisation.
  - [x] Modifier les seuls tests ciblés utiles des générations/publications et de l'adaptation des contrats ; exécuter les contrôles existants de changement de machine et de trames empruntées, puis consigner les résultats et les limites GPU dans ce document. Prévoir la suppression de toute nouvelle sonde qui ouvrirait une fenêtre ou utiliserait un binaire externe ; réutiliser de préférence les tests existants.

Point 29 corrigé : revalidation de la machine sous _fieldGate avant réception et cadence ; rejet D3D11 des générations anciennes par slot, sauf génération zéro du contrat historique non numéroté. Les erreurs ReleaseSync/SwapBuffers D3D11 et Submit/SwapBuffers Vulkan ne produisent plus un succès de présentation. Le callback facultatif Consumed de l'offre Vulkan est transmis par DreamcastVideoOutput et appelé juste après CopyTo soumis ; il sélectionne Released dans le producteur même si la présentation retourne ensuite false. Son delegate est créé une seule fois par ressource partagée, pas par frame. Les anciens constructeurs restent inchangés. Trois tests existants de remplacement de machine, masquage pendant publication GPU simulée et prêt des pixels passent (audit40-point29-presentation-tests.log), ainsi que le contrôle machine du scanout emprunté (audit40-point29-sega-recheck.log). Aucun nouveau test redondant ni fenêtre de test supplémentaire ajouté. L'injection d'une perte réelle de périphérique Vulkan/D3D11 n'a pas été exécutée : les chemins d'erreur GPU sont vérifiés dans le code, et non présentés comme une validation sur pilote. La première compilation Sega a échoué par verrouillage de ressources App dû à deux builds simultanés ; relance séquentielle réussie. Aucun commit créé.

- [x] Point 30 — résultat explicite des demandes de lecture différée.
  - [x] Créer PvrFrameReadbackStatus.cs avec des indicateurs indépendants Unsupported, RequestAccepted, FrameReady, RequestRejected et Backpressured ; les erreurs GPU restent des exceptions propagées, pas des succès convertis silencieusement.
  - [x] Modifier PvrFrameOutput.cs : ajouter ReadQueuedVideoFrame retournant ce statut, conserver TryReadQueuedVideoFrame comme adaptateur historique et exposer les compteurs de refus/contre-pression. Pour D3D11 uniquement, si aucune image n'est prête et la file de deux slots est pleine, lire la plus ancienne avec wait=true avant d'accepter la nouvelle demande. Préserver les métadonnées de l'image récupérée. Ne pas ajouter de stockage CPU débordant.
  - [x] Modifier PvrDx11Renderer.cs avec la propriété de saturation de sa file ; modifier uniquement le retour des EnqueueFrameReadback OpenGL/Vulkan en bool pour rapporter leur acceptation réelle au contrat commun, sans anticiper la réécriture de leurs files prévue aux points 32/34.
  - [x] Modifier Dreamcast.Video.Output.cs pour consulter le statut explicite, conserver une image ancienne déjà récupérée même si la nouvelle demande est refusée, et utiliser le repli synchrone lorsqu'aucune demande n'a pu être acceptée ni aucune image récupérée.
  - [x] Modifier le test existant PowerVrInterlacedScanoutPublishesBothFields : remplir les slots, vérifier l'ordre des trois séquences après contre-pression et les statuts accepté/non pris en charge avant/après destruction ; vérifier également le statut refusé et son compteur lorsque FrameRenderedOnce est temporairement faux, puis restaurer ce champ dans finally. Exécuter ce seul contrôle machine, sans créer de nouvelle fenêtre ni projet temporaire.
  - [x] Modifier temporairement le seul appel Flush de EnqueueFrameReadback dans PvrDx11Renderer.cs pour mesurer sa durée CPU par Stopwatch ; écrire les observations du même test dans artifacts/emulation-cadence/audit40-point30-flush-probe.log. Restaurer les octets du fichier dans finally, puis reconstruire le projet de tests ordinaire pour retirer aussi la sonde de ses DLL. Ne pas traiter cette mesure courte comme un benchmark FPS ni comme la durée de travail du GPU.
  - [x] Modifier ce document avec les résultats et le statut du Flush : ne le retirer ni revendiquer un gain sans preuve de soumission et mesure pertinente.

Point 30 corrigé : le statut indépendant RequestAccepted/FrameReady/RequestRejected/Backpressured remplace le succès ambigu dans le consommateur SegaEmu ; les exceptions GPU restent propagées. L'adaptateur booléen historique garde sa signification de support du chemin. Les refus et contre-pressions sont comptés dans PvrFrameOutput. La file D3D11 reste limitée à deux slots : seule la saturation sans image prête impose une lecture de la plus ancienne avant d'accepter la suivante ; aucune file CPU supplémentaire. Les retours bool OpenGL/Vulkan indiquent désormais leur acceptation réelle, sans encore changer leur politique de débordement (points 32/34). Une image ancienne déjà récupérée conserve ses métadonnées ; un repli synchrone reprend explicitement la séquence et la date de la demande courante. Le test machine passe pour 9004/9005/9006 dans l'ordre, refus compté sans image et statut Unsupported après destruction (audit40-point30-tests.log et audit40-point30-flush-probe.log). Le test ne force pas une latence de pilote : l'exécution effective du wait dépend de l'état de la fence.

Flush conservé : dix observations CPU dans le même scénario Debug, 44,1 / 107,1 / 390,8 microsecondes minimum/moyenne/maximum. Ce n'est ni un relevé FPS ni la durée GPU. Les requêtes utilisent GetData(DoNotFlush), et une sortie WPF n'impose pas de SwapBuffers régulier pour soumettre le travail ; supprimer toute soumission explicite n'est donc pas justifié. La mesure a été faite par une sonde temporaire autour du seul Flush de EnqueueFrameReadback ; le fichier a été restauré octet pour octet dans finally, puis les DLL ordinaires ont été reconstruites avec zéro erreur (audit40-point30-clean-build.log). Aucun marqueur AUDIT_FLUSH ne reste dans les sources, aucun nouveau script ou projet de test laissé sur disque.

Référence de soumission : [Microsoft — ID3D11DeviceContext::Flush](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11devicecontext-flush). Flush soumet les commandes mais n'attend pas leur achèvement ; le coût observé ci-dessus ne mesure donc pas leur fin GPU.

- [x] Point 31 — restituer ou retirer les textures D3D11 sans attente infinie.
  - [x] Modifier PvrDx11Renderer.cs : toutes les acquisitions partagées testent immédiatement la clé (délai zéro). Distinguer WAIT_TIMEOUT, WAIT_ABANDONED et erreurs HRESULT ; retirer la ressource abandonnée pour permettre une nouvelle génération. Après refus sans Acquired, tenter de récupérer la clé 1 immédiatement ; si elle reste indisponible, conserver un marqueur ReclaimPending dans ce slot et réessayer aux appels suivants sans bloquer ni le réutiliser prématurément. Un simple WAIT_TIMEOUT ne doit pas provoquer une recréation de texture. À Term, libérer les références COM du producteur sans acquérir le mutex du consommateur.
  - [x] Modifier VeldridVideoSurface.cs : traiter WAIT_ABANDONED en libérant l'import, traiter WAIT_TIMEOUT comme indisponibilité et propager les erreurs HRESULT vers le traitement existant de présentation. Conserver les attentes GPU uniquement aux changements effectifs de ressources et à la fermeture.
  - [x] Modifier le test existant PowerVrInterlacedScanoutPublishesBothFields avec plusieurs offres partagées refusées sans Acquired, vérifier que les générations sont réutilisées après achèvement du travail GPU par une lecture synchrone existante, puis poursuivre le contrôle de lecture et la destruction normale de la machine ; réutiliser sa fenêtre et son périphérique existants.
  - [x] Modifier ce document avec les preuves de bornage, la référence DXGI et les résultats ; distinguer la gestion statique des HRESULT d'une perte réelle de périphérique non injectée.

Point 31 corrigé : aucun AcquireSync de ce protocole n'utilise plus INFINITE. Après refus sans Acquired, ReclaimPending conserve la demande de récupération de la clé 1 ; une simple indisponibilité ne détruit pas la texture et ne crée pas une génération par frame. La récupération est retentée immédiatement lors des appels suivants. WAIT_ABANDONED retire le slot/import, WAIT_TIMEOUT retourne une indisponibilité, les autres erreurs HRESULT sont propagées. À la terminaison, le producteur libère ses propres références COM sans acquisition ; l'import détient ses propres références. Un échec de ReleaseSync côté consommateur retire également l'import. Le contrôle machine passe avec offres refusées, réutilisation des générations après achèvement GPU, poursuite du readback et destruction (audit40-point31-recheck.log). Le premier passage audit40-point31-tests.log avait validé l'arrêt mais pas encore la réutilisation des générations ; la politique a été corrigée avant conservation. WaitForIdle côté Veldrid intervient sur changement de dimensions/format ou d'import, sur capture explicite Vulkan et à Dispose, pas sur une présentation ordinaire aux mêmes ressources. Aucune perte réelle de périphérique ni mort forcée du consommateur injectée ; les branches HRESULT sont revues statiquement. Aucun gain FPS revendiqué.

Référence : [Microsoft — IDXGIKeyedMutex::AcquireSync](https://learn.microsoft.com/en-us/windows/win32/api/dxgi/nf-dxgi-idxgikeyedmutex-acquiresync), distinction explicite de WAIT_ABANDONED et WAIT_TIMEOUT et nécessité de recréer une surface abandonnée.

Point 32 en cours : suppression de CpuReadback/_packOverflow et du basculement synchrone permanent. Deux PBO au maximum ; une demande directe sur file pleine retourne false. Le raccordement commun tente d’abord une récupération non bloquante ; uniquement en saturation, il mappe le plus ancien PBO en GL_MAP_READ_BIT (synchronisation du buffer concerné), puis accepte la nouvelle capture. Ordre et métadonnées conservés. PendingOpenGlReadbackFrames expose l’occupation ; RecoveredReadbackFrames compte les récupérations, pas des présentations à l’écran ; refus et contre-pressions restent distincts. Aucune attente globale glFinish ajoutée. La conversion XRGB reste inchangée.
Le test existant SoftwareWorkerPublishesCompletedFrameWhileNewerFrameWaits passe en Debug : deux publications initiales puis 64 séries avec remplacement d’une demande en attente et publication des deux résultats traités, soit 130 publications vérifiées, sans famine. Compilation du projet App de tests et de ses dépendances réussie ; git diff --check sans erreur. Pas de nouveau test externe ni d’artefact temporaire créé. Le chemin PBO réel saturé et le comptage des présentations restent à valider avant de cocher le point 32 ; ce test WPF ne constitue pas cette validation GPU.

Point 32 terminé : le contrôle OpenGL réel passe (Audit32OpenGlBoundedReadback, Debug) après correction du paramètre de test OpenGL en OpenGl, valeur exacte du cœur. Le contrôle initial de type a rejeté le backend D3D11 de repli ; ces essais incorrectement paramétrés ne valident pas OpenGL. Deux captures 101/102 acceptées, troisième capture directe refusée avec occupation restant à deux ; le raccordement récupère 101 et accepte 103 ; récupération de 102 puis 103 dans l’ordre, pixels XRGB identiques à la lecture synchrone et horodatages conservés, occupation finale nulle. Ce pilote n’impose pas nécessairement l’attente de saturation à chaque essai ; le chemin de mapping synchronisé reste réservé à cette saturation. Aucun gain FPS revendiqué.
Le test temporaire a été retiré par restauration des octets originaux dans finally et les DLL ordinaires reconstruites avec zéro erreur. Le test WPF existant ReplacingMachineDropsTheQueuedWpfFrameAndItsNotification passe avec les nouvelles assertions PresentedFrameCount=1 après duplication et masquage. Ce compteur mesure les notifications de présentation acceptées après filtrage de génération/séquence, pas le balayage physique de l’écran. RecoveredReadbackFrames mesure séparément les récupérations GPU. Aucun commit créé.

Point 33 terminé : ReturnGate rend atomiques le contrôle de fenêtre/génération et le dépôt de la fence. La terminaison ferme les deux fenêtres avant leur récupération ; un retour concurrent accepté avant fermeture sera récupéré, un retour postérieur est refusé et reste sous la responsabilité du consommateur. Aucun appel GL sous ce verrou. Le test autonome OpenGlReturnedFenceCannotOutliveItsWindowOrGeneration passe : génération périmée, double retour, zéro, fenêtre fermée et 128 courses fermeture/retour. Il n’alloue aucune ressource graphique et ne simule pas une fence GL réelle.
Revue du consommateur : TryPresentSharedOpenGl vérifie le contexte producteur courant et le format de pixels avant toute copie ; recrée le contexte partagé lors d’un changement de producteur ; restaure le contexte producteur en finally avec erreur explicite si restauration impossible. La copie soumet sa fence de retour avant cette restauration ; un retour refusé impose GlFinish côté consommateur avant suppression de sa fence. Côté producteur, WaitReturnedCapture utilise glWaitSync ciblé et supprime la fence en finally. FinishCapture reste limité au changement de dimensions d’une capture déjà allouée et à sa destruction, jamais à chaque présentation ordinaire. Ces garanties de fermeture ne sont pas supprimées sans remplacement. Aucun gain FPS revendiqué ; aucune modification supplémentaire du consommateur nécessaire.

Point 34 terminé : _captureOverflow/CpuCapture et le repli synchrone permanent sont supprimés. Même capacité de deux et mêmes statuts que D3D11/OpenGL, avec PendingReadbackFrames commun. Le chemin normal interroge la fence sans attendre ; uniquement en saturation, le raccordement attend la plus ancienne avant d’accepter la nouvelle capture. BeginMemoryRead/EndMemoryRead et leur invalidation non cohérente restent inchangés.
Audit34VulkanBoundedReadback passe en Debug avec le backend réel PvrVulkanStandardRenderer : deux demandes acceptées, troisième directe refusée, puis séquences 101/102/103, pixels et horodatages exacts, occupation finale nulle. Le premier essai avait une attente de nom de classe incorrecte (classe de base au lieu de sa dérivée standard), corrigée uniquement dans le test. Fichier temporairement modifié restauré octet pour octet dans finally ; DLL ordinaires reconstruites avec zéro erreur. Aucun test externe nouveau conservé.
VulkanCaptureDisposalContinuesAfterFailures passe : deux destructions factices en erreur n’empêchent pas la troisième, et les deux erreurs sont agrégées. CaptureResources.Dispose dispose ses six ressources dans finally même si Wait échoue ; ReleaseCaptureReadbacks retire d’abord les références, tente tous les slots puis les pipelines dans finally. DeviceLost provenant de GetFenceStatus/WaitForFences reste propagé par ResultCheck, jamais transformé en succès. Le délai maximal d’attente reste celui de l’API ; aucune perte de périphérique réelle injectée et aucune promesse de durée bornée en cas de pilote bloqué. Aucun gain FPS revendiqué.

Point 35, référence de synchronisation : [Flycast VulkanContext::PresentFrame](https://github.com/flyinghead/flycast/blob/master/core/rend/vulkan/vulkan_context.cpp#L1090-L1119), source consultée le 3 décembre, contient la même barrière conditionnelle NVIDIA ColorAttachmentWrite → ShaderRead avec layout inchangé. Le motif exact de pilote n’est pas décrit dans ce code ; ne pas le présenter comme un défaut matériel démontré. Les dépendances normales des render passes de PvrVulkanDrawer, PvrVulkanPipeline et PvrVulkanOitRenderPasses couvrent ColorAttachmentOutput → FragmentShader avec les masques correspondants ; les uploads framebuffer de PvrVulkanTexture ont leur barrière TransferWrite → ShaderRead. La condition NVIDIA est donc conservée comme précaution supplémentaire héritée, pas comme unique synchronisation. [Khronos, exemples de synchronisation](https://docs.vulkan.org/guide/latest/synchronization_examples.html) : les lectures après écritures couleur demandent une dépendance mémoire, fournie ici par les sous-passes ou les barrières d’upload sur tous les constructeurs. Le contrôle du refus hors swapchain reste en cours.

Point 35 terminé : Audit35VulkanRefusalUsesCurrentFrame passe sur Vulkan réel en Debug. Après activation hors swapchain, les offres refusées sans Consumed laissent Pending=Ready et le secours CPU restitue successivement les couleurs 0x112233 et 0x445566 avec des séquences nouvelles ; après retrait du consommateur, _lastFrameOffscreen redevient faux et 0x778899 est publiée. Aucun blocage à la destruction. Les premiers essais n’avaient pas provoqué le rafraîchissement du champ surveillé (écriture à l’offset 0 plutôt que 4 dans ce framebuffer entrelacé) ; le test a été corrigé suivant le fixture existant, sans changer l’émulation ni forcer _lastFrameOffscreen. Le code de secours existant est conservé. Test temporaire retiré, octets restaurés en finally et DLL ordinaires reconstruites avec zéro erreur. Aucun gain FPS revendiqué.

Point 36 réalisé : PvrDx11OitBuffers.ReleaseCounterReadbacks n’utilise plus de requête Event ni de boucle GetData/Thread.Yield. Les deux références de staging sont libérées avec finally successifs ; si une copie était en attente, Flush soumet les commandes restantes sans attendre leur achèvement. Le runtime conserve la durée de vie nécessaire aux commandes GPU et diffère la destruction, conformément à [Microsoft, Flush et destruction différée](https://learn.microsoft.com/en-us/windows/win32/api/d3d11/nf-d3d11-id3d11devicecontext-flush). Aucune garantie de fin GPU n’est remplacée par une prétendue lecture réussie : ces échantillons de diagnostic ne sont plus lus à la fermeture.
PvrGl4.CheckOverflowAndReset mémorise séparément la disponibilité de lecture facultative. Une capacité manquante produit un avertissement initial, pas une exception du moteur OIT ; BufferSubData remet toujours à zéro le compteur nécessaire au rendu. Les erreurs effectives de fence/mapping sur une capacité annoncée restent propagées. Test permanent autonome OpenGlOitWithoutDiagnosticFunctionsStillResetsItsRenderCounter réussi en Debug : résolveur sans fonctions diagnostiques, deux remises à zéro vérifiées, aucun pilote ni fichier externe ; état statique restauré dans finally.
Vulkan, vérification sans changement : PvrVulkanOitDrawer.Draw appelle CopyPixelCounter au plus une fois par passe triée non vide. Chaque location est Pending et ajoutée à PvrVulkanCommandPool.AddToFlight ; BeginFrame ne la recycle qu’après la fence du slot, et Dispose remet la location dans la pile libre. Le nombre d’objets suit le maximum historique des copies simultanément retenues par les pools en vol, pas seulement leur nombre actuel : plusieurs passes peuvent enregistrer des copies dans un même command buffer. Le pool garde ce pic jusqu’à ReleaseCounterReadbacks. Aucune borne constante de deux n’est justifiée par cet algorithme ; l’ajout arbitraire et son test ont été retirés. Ce contrôle ne prétend pas établir une limite de mémoire indépendante du nombre de passes invitées. Aucun gain FPS revendiqué, aucun commit créé.
Les cases documentaires restantes de 32 à 35 sont cochées après rapprochement avec leurs résultats déjà consignés et les sources correspondantes ; aucun résultat nouveau inventé ni validation GPU rejouée pour cette correction de suivi.

Point 37 vérifié, aucune correction requise : PvrVulkanDevice.UpdateDescriptorSets conserve le retour immédiat pour un span vide, le traitement unitaire sans tableaux pour une écriture et la délégation à UpdateDescriptorSetBatch pour plusieurs écritures. Les informations image/buffer sont des variables locales vivantes jusqu’à l’appel Vulkan ; les structures sont initialisées avec SType/DescriptorCount et le pointeur du type présent. L’optimisation du commit 39f219f est conservée ; aucune nouvelle modification de production ni mesure FPS.

Point 38 corrigé selon le complément explicite du commit 174fe41 : UpdateDescriptorSets et UpdateDescriptorSetBatch rejettent par ArgumentException une écriture dépourvue d’informations image ET buffer, avant tout appel Vulkan. Le chemin unitaire reste natif, et les tableaux multiples restent épinglés jusqu’à l’appel. Les appelants standard/OIT utilisent CombinedImageSampler/InputAttachment avec Image, et UniformBuffer/StorageBuffer avec Buffer. Aucun nouveau type de descripteur ni architecture ajouté. Trois cas autonomes VulkanDescriptorWritesRejectMissingPayloadBeforeCallingTheDriver passent en Debug (1, 2 et 17 écritures, dernier élément invalide ; span vide accepté sans pilote), couvrant le chemin unitaire, la pile et le tableau géré. Les deux tests existants d’identité des ressources et de nettoyage des caches passent également. Ces tests vérifient l’invariant avant pilote et les clés, pas une capture de toutes les structures par un pilote réel. Aucun gain FPS revendiqué.

Point 39 vérifié, optimisation conservée : DmaBuffer.Fill remplit directement _cache.AsMemory. GdRomMedia.ReadSector(Memory<byte>) valide la taille par multiplication ulong avant le découpage ; ReadSectors utilise directement la mémoire pour 2048/2352, conserve le tampon loué pour la conversion 2340 et le rend dans finally. Échec de lecture : sortie et sous-canal effacés ; notification de sous-canal après remplissage du secteur. Les six contrôles existants GdRomMediaTests et GdRomDirectSectorsCompleteBeforeSubchannelNotificationAcrossTrackBoundary passent en Debug : données/audio, 2340 avec décalage 12, 2352, changement de piste, échecs et remplissage de secours, sous-canaux et tailles invalides. Aucun nouveau test redondant ni changement de production.

Point 40 en cours, non coché : MapleConfiguration.DeserializeDevices vérifie maintenant, pour les flux seekables, que le nombre annoncé de réponses tient au minimum dans les octets restants de métadonnées et que chaque charge annoncée est présente avant ReserveDmaReply. Un échec pendant la liste nettoie les réponses partielles puis propage l’erreur. Cela corrige les réservations sur états tronqués, mais ne remplace PAS la limite totale demandée au 40.2, qui reste à établir. Aucune borne constante choisie arbitrairement.
Les trois cas permanents autonomes MapleReplyStateValidatesCountsAndPayloadBeforeGrowingItsBuffer passent : restauration de deux réponses provoquant un agrandissement (256 puis un mot), nombre UINT_MAX incohérent et charge tronquée rejetés sans agrandissement. État statique restauré en finally, aucun fichier externe. La première version du fixture utilisait zéro comme périphérique absent ; elle a été corrigée pour écrire MapleDeviceType.None (10), sans changer la production pour satisfaire cette erreur de test.
40.3, revue : Schedule contrôle address==0 avant count==0 et conserve MapleOverrun ; DoDma invalide déjà une destination non mappée en la remplaçant par zéro avant d’enregistrer la réponse, comme Flycast maple_DoDma. Une réponse vide issue de DoDma ne supprime donc pas cette erreur ni l’interruption finale MapleDma. Le contrôle de plage complémentaire nécessaire à une écriture non vide reste distinct. Référence : [Flycast maple_if.cpp](https://github.com/flyinghead/flycast/blob/master/core/hw/maple/maple_if.cpp), maple_DoDma et maple_schd. La validation machine annulation/restauration et la borne totale restent ouvertes ; aucun achèvement du point 40 annoncé.

40.2, borne mise en place : MaximumDmaReplyCount = 2^26 / (3 × sizeof(uint)) et MaximumDmaReplyWords = MaximumDmaReplyCount × DmaOutputWordCount. Il s’agit d’une borne supérieure de sécurité déduite du format déjà exécuté, pas d’un nombre arbitraire de périphériques ou d’une limite de débit inventée : Schedule identifie la fenêtre RAM DMA par address>>26 == 3 ; chaque START consomme deux mots de contrôle et au minimum un mot de requête (payloadLength = (header1 & 0xff)+1), et produit au maximum une réponse. Les miroirs RAM restent permis. ReserveDmaReply contrôle le nombre de réponses et le total avant addition/réservation ; la croissance géométrique est plafonnée au même maximum. DeserializeDevices rejette aussi un nombre au-delà de cette borne avant la boucle. Cette borne conservatrice autorise un maximum théorique important ; elle n’est pas présentée comme une limite de mémoire faible, ni comme un registre matériel de nombre de paquets. Les contrôles de présence des octets empêchent une sauvegarde courte malformée de provoquer ces réservations massives.
Les quatre cas du test de désérialisation passent, dont dépassement du total simulé sans allouer un grand tampon. La validation machine MapleDmaReadsControllerAndReportsDisconnectedPort est étendue dans son cas normal pour sauvegarder le DMA en attente, terminer, restaurer, puis retrouver les mêmes réponses et l’interruption. Les cas existants d’annulation et de rebouclage sont conservés. Résultat machine en attente, point 40 toujours non coché.

Point 40 terminé : les cinq cas machine MapleDmaReadsControllerAndReportsDisconnectedPort passent en Debug avec le cœur SegaEmu actuel. Le cas normal sérialise/restaure les périphériques et les réponses Maple en attente avant l’échéance existante ; il retrouve les réponses manette/port déconnecté et MapleDma. Les cas d’annulation conservent les destinations et l’absence d’interruption de fin ; les rebouclages entrée/sortie et l’adresse de sortie invalide restent vérifiés. Ce contrôle porte sur l’état du composant dans la machine, pas sur l’API publique de savestate globale : core.SaveState n’est pas disponible pour ce fixture sans contenu. Le premier essai inadapté a été remplacé par SerializeDevices/DeserializeDevices, sans changer CanSave ni les options de la machine.
40.1 conservé (tampon réutilisable et offsets), 40.2 corrigé (borne totale déduite de l’espace DMA et du format des descripteurs, nombre/charge avant désérialisation), 40.3 vérifié (zéro invalide contrôlé avant réponse vide, interruption finale conservée), 40.4 validé par les tests permanents ciblés décrits ci-dessus. Aucun nouveau projet, fichier temporaire ou benchmark ajouté pour ce point. Aucun commit créé.
