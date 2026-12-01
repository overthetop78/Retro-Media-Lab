# Audit et corrections Dreamcast

- [ ] Stabilité et fidélité
  - [x] Modifier Sh4.StoreQueueWriteback.cs pour preparer les ecritures RAM et appliquer le masque de la machine.
  - [x] Modifier PvrTextureCache.cs pour corriger les offsets de ligne et appliquer le masque VRAM au chemin RTT commun.
  - [ ] Modifier ce document avec les résultats de validation des savestates et du chargement D3D11 hors RML, puis corriger les fichiers responsables si un défaut est reproduit.

## Audit transmis
J'ai récupéré la dernière version de la branche [osd-support — commit e5f7604](https://github.com/overthetop78/Retro-Media-Lab/commit/e5f7604d41ead4fd780ffa224567049ff2f0c9f5?utm_source=chatgpt.com), du 1er décembre à 15 h 24.

Il y a plusieurs problèmes structurels à traiter, au-delà des petites optimisations déjà tentées sur le SH-4.

## **1. Corrections prioritaires : stabilité et fidélité**

| Priorité | Composant          | Correction                                                                                                                |
| -------- | ------------------ | ------------------------------------------------------------------------------------------------------------------------- |
| P0       | SH-4 / Store Queue | Résoudre l'Access Violation rencontrée dans Sonic Adventure. Vérifier le chemin d'écriture natif et les mappings mémoire. |
| P0       | PowerVR2 / RTT     | Corriger l'Access Violation de Skies of Arcadia sous D3D11 et Vulkan.                                                     |
| P0       | PowerVR2 / VRAM    | Contrôler les adresses, dimensions, strides, clipping et franchissements de la limite VRAM lors des écritures RTT.        |
| P1       | Savestates         | Vérifier la restauration complète des états matériels, des caches et des interruptions après chargement.                  |
| P1       | D3D11              | Résoudre définitivement les conflits de versions Vortice/Veldrid, y compris hors du lanceur RML.                          |

### **Défaut concret dans PowerVR2**

Dans [`PvrTextureCache.cs`, lignes 799–805](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs?utm_source=chatgpt.com#L799-L805) :

```
public void Write<T>(T pixel) where T : unmanaged
    => *_destination++ = *(ushort*)&pixel;
```

L'écriture utilise directement un pointeur natif sans contrôle local des limites. Le calcul du pointeur et des strides effectué aux lignes 991–1007 doit être vérifié avec les deux renderers concernés.

C'est précisément le chemin signalé dans le plantage de Skies of Arcadia. Le défaut d'adresse exact reste à identifier.

## **2. SH-4 : interpréteur et dynarec**

C'est la priorité pour les performances CPU. Le DebugOptimized est en moyenne environ 2,4 fois plus rapide que le Debug en dynarec.

| Fichier ou composant                | Amélioration à réaliser                                                                      |
| ----------------------------------- | -------------------------------------------------------------------------------------------- |
| `Sh4.Interpreter.Execution.cs`      | Réduire le coût du dispatch des instructions et des appels indirects.                        |
| `Sh4.Cycles.cs`                     | Optimiser le calcul des cycles par instruction sans modifier les timings matériels.          |
| `Sh4.Memory.cs`                     | Réduire les appels indirects des accès mémoire et les vérifications redondantes.             |
| `Sh4AddressSpace.cs`                | Optimiser les chemins RAM, VRAM, MMIO et Store Queue.                                        |
| `Sh4.X64Recompiler.cs`              | Revoir le chaînage des blocs conditionnels et dynamiques.                                    |
| `Sh4.X64Recompiler.MainLoop.cs`     | Réduire les retours au dispatcher natif.                                                     |
| `Sh4.X64Recompiler.Memory.cs`       | Étendre les accès mémoire natifs spécialisés lorsque leur sécurité est garantie.             |
| `Sh4.X64RegisterAllocator.cs`       | Améliorer la conservation des registres entre blocs et appels auxiliaires.                   |
| `Sh4.SsaOptimizer.cs`               | Rechercher les opérations SHIL redondantes et les possibilités de propagation de constantes. |
| `Sh4.BlockManager.cs`               | Optimiser la recherche, l'invalidation et la recompilation des blocs.                        |
| `Sh4.MmuCore.cs` / `Sh4.FastMmu.cs` | Optimiser les traductions d'adresses et les caches MMU.                                      |
| Scheduler / IRQ / DMA               | Réduire le coût des synchronisations tout en conservant les échéances matérielles.           |

### **Deux constats vérifiés dans le code**

- [`Sh4.Interpreter.Execution.cs`, lignes 7–14](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs?utm_source=chatgpt.com#L7-L14) : chaque instruction passe par un descripteur, un délégué d'exécution puis le calcul des cycles.
- [`Sh4.X64Recompiler.cs`, lignes 300–325](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs?utm_source=chatgpt.com#L300-L325) : les sauts statiques sont chaînés, mais les sauts conditionnels et dynamiques repassent par le dispatcher.

Il faut comparer ces mécanismes aux sources de Flycast, plutôt que multiplier les modifications expérimentales isolées.

## **3. Multithreading : revoir son architecture**

Le gain moyen mesuré est faible au regard du potentiel de séparation CPU/GPU.

J'ai notamment retrouvé ceci dans [`DreamcastEmulator.cs`, lignes 1030–1051](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/DreamcastEmulator.cs?utm_source=chatgpt.com#L1030-L1051) :

```
Task execution = Task.Run(() =>
{
    try
    {
        Run();
    }
    finally
    {
        Volatile.Write(ref producerStopped, true);
        PvrMachineLink.WakeRenderConsumer();
    }
});
```

Une tâche est soumise au ThreadPool à chaque exécution de `RenderVblankBudget()`.

Dans [`PvrRenderer.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRenderer.cs?utm_source=chatgpt.com#L46-L90), la file de rendu utilise également des verrous, des parcours de liste chaînée et des événements d'attente.

À améliorer :

- Architecture des producteurs et consommateurs SH-4/PVR2.
- Réutilisation des tâches et structures de synchronisation.
- File circulaire bornée plutôt qu'une liste chaînée, si les règles de publication sont préservées.
- Réduction des réveils et attentes entre threads.
- Analyse des barrières `RenderEnd.Wait()`.
- Parallélisation des traitements indépendants ARM7/AICA, textures et géométrie lorsque les dépendances matérielles le permettent.

Il ne faut pas simplement réintroduire le thread SH-4 permanent déjà essayé sans bénéfice, mais revoir l'ensemble du pipeline.

## **4. PowerVR2 : optimisation des trois backends**

| Composant   | Travail à réaliser                                                                         |
| ----------- | ------------------------------------------------------------------------------------------ |
| Commun      | Optimiser le décodage TA, la géométrie, le tri des polygones et les volumes modificateurs. |
| Commun      | Réduire les allocations et conversions de textures.                                        |
| Commun      | Optimiser le cache des textures et l'invalidation des pages VRAM.                          |
| Commun      | Optimiser les écritures RTT et framebuffer.                                                |
| Direct3D 11 | Réduire les changements d'état graphique, les copies et les attentes GPU.                  |
| OpenGL      | Réduire les synchronisations, les changements de contexte et les lectures GPU vers CPU.    |
| OpenGL      | Examiner séparément le renderer classique et le renderer OpenGL 4 OIT.                     |
| Vulkan      | Améliorer la réutilisation des command buffers, descripteurs et pipelines.                 |
| Vulkan      | Réduire la portée des barrières de synchronisation.                                        |
| OIT         | Optimiser les buffers de fragments, leur allocation, leur nettoyage et leur résolution.    |

### **Problèmes concrets retrouvés**

**Vulkan —&#x20;**[`VulkanSharedVideoFrame.cs`**, lignes 144–161**](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.App/Rendering/Emulation/Surfaces/VulkanSharedVideoFrame.cs?utm_source=chatgpt.com#L144-L161)

- Attente de la fence précédente.
- Réinitialisation du command pool.
- Copie de l'image vers la texture de destination.
- Un seul command buffer de copie.

Il faudrait étudier plusieurs buffers réutilisables permettant de maintenir davantage de travail en vol, sans écraser une image encore utilisée.

Les lignes 178–202 utilisent également `AllCommandsBit` pour plusieurs synchronisations. Certaines barrières pourraient être spécialisées.

**OpenGL —&#x20;**[`PvrGlesDraw.cs`**, lignes 460–466**](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrGlesDraw.cs?utm_source=chatgpt.com#L460-L466)

Un tampon est créé pour récupérer le framebuffer avec `ReadPixels`, puis convertir son contenu vers la VRAM émulée. Cette opération peut bloquer le pipeline GPU.

Il faut examiner la réutilisation des tampons et les transferts asynchrones, lorsque les timings d'accès à la VRAM le permettent.

**Cache des textures —&#x20;**[`PvrTextureCache.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs?utm_source=chatgpt.com)

- Verrou global `VramLock`.
- Listes de textures associées aux pages VRAM.
- Allocations de structures de protection.
- Conversions de pixels avec appels indirects.

C'est un candidat intéressant pour des optimisations communes aux trois renderers.

## **5. WPF et intégration RML**

| Amélioration                           | Objectif                                                          |
| -------------------------------------- | ----------------------------------------------------------------- |
| Réutiliser les buffers vidéo           | Éviter les allocations par image.                                 |
| Réduire les conversions RGB/RGBA/BGRA  | Éviter les traitements CPU inutiles.                              |
| Réduire les copies mémoire successives | Accélérer la présentation WPF.                                    |
| Optimiser le Dispatcher WPF            | Réduire les attentes du thread graphique.                         |
| Vérifier le partage GPU natif          | Éviter les retours inutiles vers la présentation CPU.             |
| Optimiser les écrans VMU               | Ne pas reconstruire les objets graphiques à chaque actualisation. |

Dans [`PeripheralScreenOverlay.cs`, lignes 49–67](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.App/Presenters/Emulation/Machine/PeripheralScreenOverlay.cs?utm_source=chatgpt.com#L49-L67), le code efface le Canvas, recrée les bitmaps et les objets `Image`.

Il faudrait conserver un `WriteableBitmap` par VMU et actualiser uniquement les pixels modifiés.

## **6. AICA, ARM7 et DSP**

Il ne faut surtout pas limiter les optimisations au SH-4.

| Composant         | Amélioration                                                               |
| ----------------- | -------------------------------------------------------------------------- |
| ARM7 interpréteur | Dispatch, accès mémoire, calcul des cycles.                                |
| ARM7 dynarec      | Couverture des instructions, chaînage des blocs, allocation des registres. |
| DSP interpréteur  | Optimisation des opérations et accès mémoire.                              |
| DSP dynarec       | Revoir la qualité du code natif généré.                                    |
| AICA              | Optimiser le traitement des 64 canaux.                                     |
| AICA              | Vectorisation SIMD du mixage lorsque les résultats restent identiques.     |
| AICA              | Optimiser PCM, ADPCM, enveloppes, LFO et filtres.                          |
| CD-DA             | Optimiser la lecture et le mixage des secteurs audio.                      |
| Sortie audio      | Réduire les copies et allocations de buffers PCM.                          |
| Synchronisation   | Préserver les relations temporelles SH-4/ARM7/AICA.                        |

Dans [`AicaSoundGenerator.Mixer.cs`, lignes 33–66](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Mixer.cs?utm_source=chatgpt.com#L33-L66), le traitement des canaux et du DSP est effectué pour chaque échantillon.

Les optimisations doivent conserver exactement le comportement audio. Inutile de refaire les expériences de masque de canaux et de spécialisation déjà rejetées sans nouvelle approche.

## **7. Autres composants matériels**

| Composant   | Points à examiner                                                     |
| ----------- | --------------------------------------------------------------------- |
| Holly       | Dispatch des registres, interruptions, DMA.                           |
| Maple       | Allocations des paquets et copies des réponses.                       |
| GD-ROM      | Cache des secteurs, transferts DMA/PIO, lecture des CHD.              |
| Timers SH-4 | Coût des événements et mises à jour.                                  |
| Store Queue | Écritures groupées et chemins natifs.                                 |
| Flash       | Accès mémoire et persistance.                                         |
| VMU         | Publication LCD uniquement lors de changements.                       |
| Modem/BBA   | Allocations, polling et synchronisations lorsque le réseau est actif. |

**Correction déjà effectuée dans le dernier commit :** les dépassements potentiels des réponses GD-ROM SPI ont été bornés. Inutile de refaire ce travail.

## **8. Configuration Debug et compilation .NET**

Le fichier [`Directory.Build.props`](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/Directory.Build.props?utm_source=chatgpt.com) confirme que DebugOptimized conserve les symboles et la constante `DEBUG`, mais active les optimisations du compilateur.

Cela mérite une étude spécifique :

- Identifier les méthodes dont le code JIT non optimisé est particulièrement mauvais.
- Examiner les appels de méthodes, propriétés, délégués et interfaces dans les boucles critiques.
- Rechercher les allocations, boxing et vérifications redondantes.
- Désactiver les diagnostics coûteux lorsqu'ils ne sont pas explicitement demandés.
- Comparer le code machine généré par .NET 10 dans les trois configurations.

Il ne faut pas simplement transformer Debug en Release pour masquer le problème.

## **9. Ordre de travail recommandé**

1\.

Corriger les plantages et accès mémoire invalides

P0

2\.

Optimiser l'interpréteur SH-4 en Debug

P1

3\.

Optimiser le dynarec SH-4

P1

4\.

Optimiser ARM7, AICA et DSP

P1

5\.

Optimiser Holly, MMU, DMA et scheduler

P1

6\.

Optimiser le pipeline PowerVR2 commun

P1

7\.

Optimiser D3D11, Vulkan et OpenGL

P2

8\.

Revoir l'architecture multithread

P2

9\.

Optimiser WPF et l'intégration RML

P2

10\.

Nettoyer les allocations et traitements redondants

P2

## **10. Objectifs de performances**

| Mode                        | Référence actuelle | Objectif          |
| --------------------------- | ------------------ | ----------------- |
| Debug interpréteur          | ≈ 6 FPS            | 50–60 FPS minimum |
| Debug dynarec               | ≈ 62 FPS           | 200 FPS minimum   |
| DebugOptimized interpréteur | ≈ 71 FPS           | 100 FPS et plus   |
| DebugOptimized dynarec      | ≈ 149 FPS          | 200 FPS minimum   |
| Release interpréteur        | ≈ 71 FPS           | 120 FPS et plus   |
| Release dynarec             | ≈ 154 FPS          | 300 FPS et plus   |

Ce sont des objectifs de travail, pas des performances garanties.

**Mon avis :** il faut maintenant privilégier les optimisations structurelles de l'ensemble des composants, en confrontant leur implémentation C# aux sources originales de Flycast, plutôt que continuer à gratter quelques FPS avec des micro-optimisations isolées.

Cette revue est statique et partielle : j'ai consulté la branche actuelle et plusieurs chemins critiques, mais pas encore chaque fichier de chaque composant Dreamcast. Les problèmes de performances restent à confirmer par profilage. Aucun fichier du dépôt n'a été modifié.
## Corrections en cours

- Store Queue RAM. Le chemin géré prépare désormais les écritures RAM avec le mécanisme existant d’invalidation. Le chemin mappé utilise le masque de RAM de la machine.
- RTT. La source RGBA8 et la destination 16 bits calculent leurs débuts de ligne avec leurs strides respectifs. Le chemin commun prépare chaque plage écrite et applique le masque VRAM.
- La reproduction des deux incidents et les mesures de performance restent à effectuer.

### Validation de la compilation

`scripts/local-building.cmd --building=debug --modules=A` a terminé avec le code 0. Le lanceur Debug et le module Sega sont présents dans le dossier publié. Les tests existants de Dreamcast sont lancés séparément pour vérifier le comportement du code.

### Validation comportementale

- La suite `DreamcastBootTests` ne compile pas dans le checkout courant. Elle dépend du namespace Holly et des contrats `ISh4Bus` et `Sh4DirectRam`, absents des sources de production à la révision auditée. Aucun test de cette suite ne s’est exécuté. Le build publié de RML avec le module Sega a réussi.
- Le lanceur RML isole Veldrid 4.9 et ses DLL Vortice 2.3 dans un contexte de chargement dédié. PowerVR2 utilise Vortice 3.8.3. Un hôte de test qui charge les deux piles dans le contexte par défaut peut lier Veldrid à la DLL de PowerVR2. Le conflit reste à traiter dans les points d’entrée concernés.
- [ ] Créer sous `artifacts/dreamcast-memory-validation/` un banc temporaire avec les API SegaEmu actuelles pour rejouer Sonic Adventure et Skies of Arcadia en dynarec sous Direct3D 11 et Vulkan. Supprimer le banc et ses binaires après les essais.

- [ ] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour rejouer jusqu’aux scènes de jeu avec les séquences d’entrées du banc précédent et enregistrer les états nécessaires à la reprise.

### Premier passage en jeu

Sonic Adventure et Skies of Arcadia ont chacun terminé 10 800 appels en dynarec Release sous Vulkan et Direct3D 11. Les quatre processus ont renvoyé le code 0. Le passage est parti du BIOS avec des entrées génériques. La capture Vulkan de Sonic Adventure montre la démo et celle de Skies of Arcadia montre le titre. Ces passages vérifient la stabilité au démarrage. La reprise sur les scènes des incidents est encore ouverte.

## Conservation des références et remise en service des tests

- [ ] Références de reproduction
  - [ ] Créer sous `artifacts/dreamcast-catalogue/references/` des sauvegardes de scènes vérifiées et leurs séquences d’entrées. Conserver ces fichiers lors des nettoyages du banc.
  - [ ] Modifier `docs/emulation/dreamcast-audit-e5f7604.md` pour identifier, par jeu, la scène et la configuration de reprise.
- [ ] Tests automatisés
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour remplacer les dépendances à `ISh4Bus` et `Sh4DirectRam` par les API actuelles et préserver les scénarios couverts.
  - [ ] Modifier `docs/emulation/dreamcast-audit-e5f7604.md` avec le résultat de compilation et d’exécution des tests ciblés. Réserver la campagne complète aux ensembles significatifs de corrections et optimisations.

Les quatre états de démarrage (10 800 appels, dynarec Release, rendu synchrone) sont archivés sous `artifacts/dreamcast-catalogue/references/`, avec les séquences de reprise et une vérification SHA-256 des copies. Ces états permettent de reprendre la navigation vers les scènes de reproduction. Les états aux scènes restent à établir.

Le projet Sega exclut explicitement l’ancienne implémentation `DreamcastMachine.cs` de la compilation. Les tests qui la construisent doivent être portés sur le cœur actuel. Un simple changement de namespace ne suffit pas.

Sonic Adventure sous Vulkan a également terminé 9 000 appels après rechargement. Le débit du banc est de 69,11 / 114,53 / 157,52 FPS. La capture finale montre le HUD et une scène enneigée avec l’invite Press Start. La séquence n’établit pas le contrôle du joueur ni le passage dans l’arène de Chaos 0.

Reprise de 9 000 appels, dynarec Release, rendu synchrone et présentation WPF

| Jeu | Backend | FPS min. / moy. / max. | Sortie |
| --- | --- | --- | --- |
| Sonic Adventure | Direct3D 11 | 85,67 / 138,46 / 191,86 | 0 |
| Skies of Arcadia | Vulkan | 86,93 / 110,30 / 170,59 | 0 |

La capture finale Vulkan de Skies of Arcadia montre une scène sur le pont du navire. Le test doit encore atteindre et rejouer le premier combat.

## Tests des limites mémoire

- [x] Créer `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs` avec des tests autonomes du transfert Store Queue en fin de RAM et du rendu RTT qui franchit la fin de la VRAM.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/RetroMediaLab.Chips.Tests.csproj` pour permettre les assertions sur les buffers mémoire natifs.
  - [x] Créer les cas de clipping, de stride et de bouclage dans `tests/RetroMediaLab.Chips.Tests/SegaEmu/DreamcastMemoryTests.cs`.

- [x] Créer `artifacts/dreamcast-component-validation/MemoryTests.csproj` pour exécuter les deux tests ciblés malgré l’erreur préexistante de compilation UPD780C1 du projet Chips.Tests, puis supprimer le projet temporaire.

Résultat Release des tests mémoire isolés. Deux réussites en 454 ms. Le test Store Queue appelle le pointeur natif x64 et vérifie le dernier transfert RAM via un miroir. Le test RTT vérifie le clipping sur X et Y, le stride et le franchissement de la limite VRAM. Le projet de test temporaire a été supprimé.

- [x] Corriger la fermeture Vulkan après un rendu RTT
  - [x] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDrawer.Contracts.cs` et `PvrVulkanDrawer.cs` pour libérer uniquement les framebuffers RTT effectivement créés.
  - [x] Modifier ce document avec le résultat de la reprise du même état et de la fermeture.

### Premier combat de Skies of Arcadia

La reprise depuis `pre-battle.state` utilise 60 impulsions sur le bouton de confirmation, de huit appels toutes les 150 trames. Le menu d’attaque du premier combat est visible en fin de passage sur les deux backends.

| Backend | Appels | FPS min. / moy. / max. | Sortie |
| --- | ---: | --- | ---: |
| Direct3D 11 | 9 000 | 93,55 / 116,23 / 192,01 | 0 |
| Vulkan après correction de la fermeture | 9 000 | 77,35 / 116,87 / 153,55 | 0 |

Avant correction, la séquence Vulkan rendait la scène, puis la fermeture échouait dans `PvrVulkanTextureDrawer.Term()` en tentant de libérer un emplacement de framebuffer RTT non initialisé. Les chemins de fermeture et de réinitialisation ignorent désormais ces emplacements. Les deux états de combat et leurs captures sont conservés sous `artifacts/dreamcast-catalogue/references/skies-of-arcadia/`.

- [ ] Porter le scénario de rotation SH-4
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` et créer `DreamcastBootTests.CurrentCore.cs` dans le même dossier avec le programme SH-4 synthétique, exécuté par ManagedCore avec les deux moteurs.

  - [ ] Créer `artifacts/dreamcast-core-test-validation/BootTests.csproj` pour valider les scénarios portés pendant la migration, puis supprimer ce projet temporaire.

Le scénario de rotation SH-4 a été porté sur ManagedCore. Le firmware synthétique capture les résultats et le bit T entre les instructions. Le test isolé réussit en Release avec l’interpréteur et le dynarec. Les scénarios de l’ancien fichier qui n’ont pas encore été portés restent à migrer.

- [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour partager le démarrage synthétique et ajouter un aller-retour de sauvegarde sur les registres SH-4, le PC et la RAM avec les deux moteurs.

L’aller-retour de l’état matériel du SH-4 réussit en Release avec les deux moteurs. Le test démarre la machine par ManagedCore avec un BIOS synthétique sans disque. Le chemin public refuse les sauvegardes sans média monté. Le test utilise donc les fonctions Capture et Restore du sérialiseur Dreamcast actuel pour vérifier le registre R0, le PC et un mot de RAM après mutation et restauration. Les quatre cas isolés, rotation et restauration pour chaque moteur, réussissent.

- [x] Déplacer le scénario HollyBusControlMasksWritesAndReportsIdleStatus de `DreamcastBootTests.cs` vers `DreamcastBootTests.CurrentCore.cs` et vérifier les valeurs en passant par les lectures et écritures du cœur actuel.

- [x] Porter le contrôle des registres Holly vers `DreamcastBootTests.CurrentCore.cs`. Le test réussit sur les huit adresses.
- [x] Porter les contrôles des fenêtres VRAM Holly et des registres PVR vers `DreamcastBootTests.CurrentCore.cs`.

Les tests des fenêtres Holly et des registres PowerVR2 passent sur ManagedCore. Le cœur actuel accepte l’écriture à l’adresse PVR + 0x400. Le scénario vérifie que cette valeur et l’entrée de brouillard voisine à + 0x3FC restent indépendantes. Les sept cas isolés réussissent en Release.
- [x] Modifier DreamcastBootTests.CurrentCore.cs et DreamcastBootTests.cs pour porter les six cas FLOAT/FTRC et leurs assertions sur le cœur actuel.

Les six cas FLOAT/FTRC réussissent en dynarec Release. Les valeurs d’arrondi et de saturation de l’ancien test sont conservées. Les opérations canoniques Flycast de la révision 12a7f18 reçoivent uniquement la valeur à convertir et ne modifient pas le FPSCR. Le test vérifie donc sa préservation après FLOAT et après FTRC, sans changer le cœur. Le lot isolé passe à 13 cas réussis.
- [x] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour tester la détection des trois câbles dans le cœur actuel.

Les trois variantes de détection vidéo passent sur SegaEmu. Le test vérifie les bits de câble à froid, sous les combinaisons PCTRA/PDTRA utilisées dans Flycast et après redémarrage logiciel. Les comparaisons utilisent 0xFF80002C, l’adresse de contrôle du registre sur le SH-4. Le lot isolé compte 16 cas réussis.
- [x] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour porter le scénario STS.L et LDS.L.
- [x] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour porter SHAD, SHLD, ADDC, SUBC, NEGC, ADDV, SUBV et CLRMAC.

Les douze cas de décalages signés, de retenue, d’emprunt, de débordement signé et de remise à zéro de MACH/MACL ont réussi en Release sur le cœur actuel. Le scénario STS.L/LDS.L a également réussi en dynarec avec vérification des mots sur la pile et des registres restaurés.
- [x] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour porter les branchements différés et appel indirect.

Le portage des trois scénarios de branchement donne quatre réussites sur cinq. Le dynarec rejette le deuxième branchement lors du décodage du slot, même lorsque BT/S n’est pas pris. L’interpréteur passe le même scénario. Le cas reste dans la suite avec ses assertions, en attente de vérification du comportement de référence.

- [x] Modifier DreamcastBootTests.CurrentCore.cs pour distinguer la reprise en interpréteur et le rejet pendant le décodage dynarec, comme dans Flycast.

Le décodeur Flycast rejette lui aussi un opcode qui modifie le PC dans le slot, dès la compilation et sans évaluer la condition du branchement. Le cœur SegaEmu reste inchangé. Le test vérifie séparément le chemin interprété et le rejet attendu dans le dynarec. Les 34 cas portés ou ajoutés passent en Release dans le projet isolé.

[Décodeur Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/dyna/decoder.cpp#L919-L949)
- [x] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour porter les transferts de registres flottants entre banques.
- [x] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour vérifier EXPEVT et SPC à la sortie du gestionnaire synthétique.

Le transfert entre banques flottantes passe dans les deux moteurs. Le test d’opcode illégal donne trois réussites sur quatre après initialisation du SR avec BL effacé. En dynarec, l’opcode 0xFFFF dans le slot est classé comme modifiant le PC et le décodeur s’arrête avant l’exception invitée. Le scénario reste actif. Comparer ce descripteur précis à Flycast avant de modifier le cœur.
- [x] Modifier DreamcastBootTests.CurrentCore.cs pour vérifier séparément le rejet dans le dynarec des opcodes inconnus dans un slot, selon le descripteur Flycast.

Flycast classe les opcodes inconnus comme lisant et modifiant le PC. Son décodeur rejette cette classe dans un slot de délai avant le traitement de l’opcode. Le test SegaEmu vérifie ce rejet en dynarec et garde les assertions EXPEVT/SPC pour les trois variantes qui atteignent le gestionnaire invité. Les 40 cas isolés passent en Release.

[Table des opcodes Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/sh4_opcode_list.cpp#L77)
- [x] Modifier DreamcastBootTests.CurrentCore.cs pour vérifier la valeur chargée et la cible du branchement PC-relatif dans les deux moteurs.

Les deux variantes du chargement relatif au PC dans un slot de délai passent en Release. Les deux moteurs lisent le littéral à +8, préservent la distinction avec le leurre à +20 et atteignent le PC +16. L’ancien scénario reste dans le fichier de migration tant que son assertion sur le nombre de lectures de bus n’a pas d’équivalent vérifié sur le cœur actuel.
- [ ] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour porter les quatre cas MAC.W et MAC.L avec saturation et registres aliasés.

Le candidat de portage MAC.W/MAC.L fait quitter le processus de test avant les assertions, y compris avec le filtre interpréteur et après une initialisation par le tampon RAM. La cause reste à isoler. Le candidat est préservé dans `artifacts/dreamcast-core-test-validation/mac-migration.txt`. Les anciens cas restent dans `DreamcastBootTests.cs`.
- [ ] Modifier DreamcastBootTests.CurrentCore.cs et DreamcastBootTests.cs pour vérifier MAC.W et MAC.L avec S=0 et conserver la saturation S=1 comme limite documentée du port Flycast.

Le plantage MAC vient du bit S activé par le firmware de test. L’interpréteur actuel déclenche volontairement un arrêt fatal pour MAC.W avec S=1 et vérifie S=0 pour MAC.L. Flycast comporte les mêmes gardes. Les quatre nouveaux cas S=0 ont réussi en Release, en vérifiant les deux lectures par le même registre, son incrément et le report entre MACL et MACH. Le scénario historique de saturation S=1 reste conservé pour le suivi de cette limitation matérielle.

[Instructions MAC de Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_opcodes.cpp#L1319-L1356)
- [ ] Modifier DreamcastBootTests.cs et DreamcastBootTests.CurrentCore.cs pour vérifier LDTLB et l’invalidation à travers les registres CCN.

Les deux variantes LDTLB passent en Release. Les adresses CCN du cœur actuel sont dans la zone P4. Le test vérifie les valeurs chargées et la remise à zéro de TI. Le chemin Fast MMU conserve le bit V de l’entrée UTLB et vide ses caches de traduction, comme Flycast. L’attente historique de remise à zéro de V correspond au chemin MMU strict et ne s’applique pas à ce build.

[Fast MMU Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/modules/fastmmu.cpp#L311-L316)
- [x] Modifier DreamcastBootTests.CurrentCore.cs et DreamcastBootTests.cs pour porter le défaut de traduction d’instruction et vérifier le vecteur de recharge.

Le test de défaut de traduction d’instruction réussit avec les deux moteurs en Release. Le BIOS de test écrit la signature WinCE reconnue par le cœur avant de demander l’activation de la MMU. Après le défaut, le test vérifie EXPEVT, TEA, la cible de recharge et l’exécution du gestionnaire.
- [ ] Modifier DreamcastBootTests.CurrentCore.cs et DreamcastBootTests.cs pour vérifier la lecture traduite, le refus d’écriture et la préservation de la page physique.

Les deux moteurs passent le scénario de traduction d’instructions et de données en Release. Le scénario vérifie aussi que l’écriture virtuelle atteint la page physique attendue. Fast MMU accepte cette écriture dans la configuration testée. Le scénario historique de protection reste à migrer vers le chemin MMU strict.
- [x] Porter les accès indexés et relatifs à GBR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour exécuter le programme historique dans SegaEmu et vérifier RAM, registres signés et SR.T.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation des deux moteurs.

Le lot isolé de 52 cas passe en Release. Les deux variantes du scénario GBR ajouté ensuite passent également. Le programme invité lit SR avec STC pour vérifier le bit T.
- [x] Porter le chargement de SR avec changement de banque.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la valeur de SR et le post-incrément de R0 dans la banque sortante sur les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.

Les deux variantes passent en Release. Le programme invité relit SR et vérifie que le post-incrément est visible dans la banque sortante.
- [x] Porter le contrôle du démarrage par la ROM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier l’état de reset, la ROM en lecture seule et les miroirs RAM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.

Les deux variantes passent en Release. Le scénario vérifie le PC au démarrage puis à la boucle finale. La valeur produite par le slot de délai est retrouvée via les trois adresses RAM historiques.
- [x] Porter les accès AICA depuis le bus SH-4.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier l’ordre des octets, les miroirs de la RAM audio et le contrôle ARM via SegaEmu.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.

Le scénario AICA passe en Release avec les assertions historiques sur les accès 8, 16 et 32 bits.
- [ ] Porter la minuterie AICA divisée.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour relever les registres de minuterie et les interruptions autour du débordement via le scheduler de SegaEmu.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario historique une fois sa couverture reprise.

Le scénario passe en Release. Les relevés ont lieu entre les échantillons, avant et après le débordement. Ils vérifient que l’acquittement côté Holly laisse le signal actif et que l’acquittement à la source l’efface sans effacer le drapeau ARM. L’ancien test garde les assertions sur le niveau IRQ vu par le SH-4 et la frontière exacte de cycle.
- [x] Vérifier la réception CPU de l’interruption AICA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour faire exécuter au SH-4 un gestionnaire invité et vérifier INTEVT, SPC et l’exécution du vecteur.

Le scénario passe en Release. Le BIOS de test démasque les interruptions avec LDC SR. Le SH-4 reçoit INTEVT 0x320, sauvegarde le PC de la boucle dans SPC et exécute le gestionnaire à VBR + 0x600. La frontière exacte de cycle reste à porter.
- [ ] Porter le DMA de palette PowerVR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour ouvrir un transfert manuel via les registres de SegaEmu et vérifier la palette ainsi que le signal de fin.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` après examen des attentes historiques sur VBlank et la progression par rafales.

Le transfert manuel passe en Release avec DMAOR à 0x8201. Il vérifie les deux extrémités de la copie de 64 octets, la remise à zéro du registre de départ, le drapeau de fin et son acquittement. Le cœur actuel effectue la copie manuelle dans l’écriture du registre de départ. Le scénario historique garde pour l’instant les attentes sur les rafales et le déclenchement VBlank.
- [ ] Porter les interruptions du balayage PowerVR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier que les deux interruptions de balayage sont mémorisées et acquittables séparément sur une trame SegaEmu.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la position de balayage et la réception CPU aux événements programmés.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario historique lorsque ses assertions restantes sont couvertes.

Les variantes interpréteur et dynarec passent en Release. Les deux drapeaux sont absents avant la trame, présents après la trame et acquittables séparément.

Les deux moteurs reçoivent INTEVT 0x320. Le gestionnaire invité lit SPG_STATUS à la ligne 1 et le SH-4 conserve le PC interrompu dans SPC. Le changement de cadence et la frontière de cycle du test historique restent à porter.
- [x] Vérifier le recalcul de cadence PowerVR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour contrôler la cadence publiée par SegaEmu après changement de l’horloge pixel et passage en entrelacé.

Le test Release confirme 400 cycles par ligne à 13,5 MHz, 200 à 27 MHz et 100 après activation de l’entrelacement, d’après la cadence publiée pour quatre lignes. La vérification de la transition au cycle exact reste ouverte.
- [x] Modifier `docs/emulation/dreamcast-audit-e5f7604.md` pour relever la limite de mesure du scheduler dans le test de balayage.

Le scheduler SH-4 courant examine les événements par tranches de 448 cycles. Dans le test historique, le bus permettait d’avancer directement de 199 cycles puis d’un cycle. Le point d’entrée public de SegaEmu avance une trame et ne permet pas de reproduire cette observation. Le test courant lit le numéro de ligne depuis le gestionnaire invité et vérifie séparément le calcul de la cadence. Le scénario historique reste disponible pour la comparaison.
- [x] Porter le contrôle RTC de l’AICA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier le verrou d’écriture et le report de seconde via le scheduler.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` après validation et comparaison des assertions historiques.

Le scénario passe en Release avec les contrôles historiques du verrou. Deux relevés programmés à 10 000 cycles de part et d’autre de la seconde émulée vérifient le passage de 0x1234FFFF à 0x12350000. Cette fenêtre tient compte du traitement par tranches du scheduler actuel.
- [x] Porter le reset PowerVR et l’initialisation des listes de tuiles.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la conservation du scanout et de la VRAM ainsi que le chargement des pointeurs TA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la valeur initiale de SOFTRESET et la réécriture directe de TA_ITP_CURRENT selon Flycast.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé.

Le scénario passe en Release. Les écritures dans SOFTRESET laissent la valeur lue à 7 et préservent le balayage, la bordure et la VRAM. Le bit 31 de TA_LIST_INIT charge les deux pointeurs TA. Une écriture directe dans TA_ITP_CURRENT est conservée. [Registres PowerVR dans Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/pvr/pvr_regs.cpp)

- [x] Porter les fenêtres VRAM et le scanout entrelacé.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la correspondance des banques entre les fenêtres VRAM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier les pixels des deux champs et la couleur de bordure.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.

Le test Release du scanout vérifie la présence des deux champs dans l’image publiée par SegaEmu. Les champs rouges et verts occupent des lignes contiguës, conformément à la condition de fusion du lecteur de framebuffer actuel. Après l’activation du blanking, le test vérifie la couleur programmée au centre d’une nouvelle image. L’ancien test vérifiait les huit pixels bruts d’un framebuffer avant mise à l’échelle et utilisait deux champs non contigus.
- [x] Porter les deux Store Queues depuis le BIOS synthétique.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier l’ordre et le contenu des rafales PREF vers la RAM avec les deux moteurs, en commençant par QACR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour couvrir la traduction MMU et l’invalidation.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.

Les deux moteurs passent en Release via QACR. Une lecture invitée confirme que la seconde destination est encore vide après le premier PREF. Les deux moteurs placent 0x3F800000 avant zéro dans la seconde rafale FMOV, dans l’ordre inverse de l’ancien test.

Le premier montage MMU utilisait deux pages de 1 Kio. Fast MMU exclut cette taille de sa table de recherche et seul le dernier UTLB synchronisé reste dans le cache de traduction récente. Avec deux pages de 4 Kio, les deux moteurs écrivent aux offsets traduits 0x1100 et 0x1420. Les quatre variantes QACR et MMU passent en Release. Un cinquième test confirme que le dynarec exécute les nouvelles instructions après écrasement du bloc par PREF via un miroir RAM. Ce contrôle remplace la comparaison du compteur interne de versions de page.
- [ ] Porter les contrôles d’invalidation lors des écritures ordinaires en RAM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier qu’une écriture de données conserve le résultat et qu’une réécriture du code via un miroir change le résultat du bloc.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` quand les vérifications restantes sur la recompilation ont un équivalent dans le cœur actuel.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé qui exigeait la conservation du bloc lors de la première écriture dans une page protégée.

Le scénario passe en Release avec le bloc à 0x8C002000. Une écriture dans les données de la même page laisse R0 à 3. La modification de l’opcode via 0xAD002000 fait passer R0 à 11. Flycast et SegaEmu invalident tous les blocs suivis de la page lors de sa première écriture protégée, même pour des données hors des instructions. L’ancien test exigeait l’inverse. Le scénario distinct qui compare la première écriture et les suivantes reste à porter. [Gestionnaire de blocs Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/dyna/blockmanager.cpp)
- [x] Porter le retour de trap SH-4.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` en vérifiant les registres sauvegardés, la pile et le slot de délai de RTE.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé une fois validé.

Les deux variantes passent en Release. En interpréteur, la permutation des banques suit le slot de délai, qui incrémente le R0 de la banque sortante. Le décodeur dynarec synchronise SR avant le slot, qui incrémente le R0 de la banque restaurée. L’ancien test attendait le résultat du dynarec pour les deux moteurs. [Interpréteur Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_interpreter.cpp) [Décodeur Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/dyna/decoder.cpp)
- [x] Porter le contrôle CMP/STR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour reprendre chaque paire d’opérandes et vérifier le bit T sur les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario historique après validation.

Les dix variantes passent en Release. Les opérandes d’origine restent dans R1 et R2 et MOVT relève le résultat de la comparaison dans R3. Le cas sans octet correspondant vérifie l’effacement d’un bit T initialement positionné.
- [x] Porter les opérations entières étendues.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la division, les produits longs et les bits Q, M et T.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.

Les trois cas de division et de multiplication longue passent en Release. Les assertions historiques sur le quotient, MACH, MACL et les bits Q, M et T sont reprises.
- [x] Porter les transferts flottants et la banque secondaire.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier FMOV, FSCHG, FRCHG, les mots en RAM et le post-incrément.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.

Les deux moteurs passent en Release. FMOV préserve les deux mots en RAM. Après FRCHG, FR2 contient le premier mot, 0x12345678, dans les deux moteurs, en accord avec l’accès brut à la paire XF de Flycast. L’ancien test attendait le second mot. [Contexte SH-4 Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/sh4_if.h)
- [x] Porter les calculs flottants simple et double précision.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la chaîne d’arithmétique et FPSCR dans les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` après validation des assertions.

Les quatre variantes passent en Release. Les bits de 1/3 arrondi vers zéro correspondent aux valeurs historiques en simple et double précision. Le test vérifie que FPSCR conserve sa valeur initiale. L’ancienne assertion exigeait les indicateurs d’inexactitude, que le chemin d’arithmétique Flycast de référence ne renseigne pas. [Opérations flottantes Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_fpu.cpp)
- [x] Porter les transformations flottantes FTRV et FIPR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier la matrice en banque opposée, les quatre composantes et le produit scalaire.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` après validation des deux moteurs.

Les deux moteurs obtiennent le vecteur (6, 8, 12, 1) et le produit scalaire 245 en Release. FPSCR conserve 0x00040001. L’ancien test attendait des indicateurs supplémentaires que FIPR ne renseigne pas dans la source de référence. [FPU Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_fpu.cpp)
- [x] Porter FSCA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour vérifier l’index FPUL, le sinus, le cosinus et FPSCR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` après validation des deux moteurs.

Les deux moteurs passent en Release. Avec FPUL à 0xABCDC000, le sinus vaut -1 et le cosinus +0 bit pour bit. FPSCR conserve sa valeur initiale, comme attendu pour le chemin de lecture de table du cœur actuel.
 - [ ] Porter FSRRA.
   - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour reprendre les entrées ordinaires et limites du scénario historique avec le cœur SegaEmu.
   - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` après validation et comparaison des résultats.
 - [ ] Porter FSQRT et FMAC.
   - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.CurrentCore.cs` pour contrôler les résultats et FPSCR avec les deux moteurs.
   - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/DreamcastBootTests.cs` pour retirer le scénario remplacé après validation.
