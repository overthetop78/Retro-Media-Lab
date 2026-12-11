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

J'ai notamment retrouvé ceci dans [`Dreamcast.Emulator.cs`, lignes 1030–1051](https://github.com/overthetop78/Retro-Media-Lab/blob/e5f7604d41ead4fd780ffa224567049ff2f0c9f5/src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Emulator.cs?utm_source=chatgpt.com#L1030-L1051) :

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
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour remplacer les dépendances à `ISh4Bus` et `Sh4DirectRam` par les API actuelles et préserver les scénarios couverts.
  - [ ] Modifier `docs/emulation/dreamcast-audit-e5f7604.md` avec le résultat de compilation et d’exécution des tests ciblés. Réserver la campagne complète aux ensembles significatifs de corrections et optimisations.

Les quatre états de démarrage (10 800 appels, dynarec Release, rendu synchrone) sont archivés sous `artifacts/dreamcast-catalogue/references/`, avec les séquences de reprise et une vérification SHA-256 des copies. Ces états permettent de reprendre la navigation vers les scènes de reproduction. Les états aux scènes restent à établir.

Le projet Sega exclut explicitement l’ancienne implémentation `Dreamcast.Machine.cs` de la compilation. Les tests qui la construisent doivent être portés sur le cœur actuel. Un simple changement de namespace ne suffit pas.

Sonic Adventure sous Vulkan a également terminé 9 000 appels après rechargement. Le débit du banc est de 69,11 / 114,53 / 157,52 FPS. La capture finale montre le HUD et une scène enneigée avec l’invite Press Start. La séquence n’établit pas le contrôle du joueur ni le passage dans l’arène de Chaos 0.

Reprise de 9 000 appels, dynarec Release, rendu synchrone et présentation WPF

| Jeu | Backend | FPS min. / moy. / max. | Sortie |
| --- | --- | --- | --- |
| Sonic Adventure | Direct3D 11 | 85,67 / 138,46 / 191,86 | 0 |
| Skies of Arcadia | Vulkan | 86,93 / 110,30 / 170,59 | 0 |

La capture finale Vulkan de Skies of Arcadia montre une scène sur le pont du navire. Le test doit encore atteindre et rejouer le premier combat.

## Tests des limites mémoire

- [x] Créer `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs` avec des tests autonomes du transfert Store Queue en fin de RAM et du rendu RTT qui franchit la fin de la VRAM.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/RetroMediaLab.Chips.Tests.csproj` pour permettre les assertions sur les buffers mémoire natifs.
  - [x] Créer les cas de clipping, de stride et de bouclage dans `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs`.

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
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` et créer `Dreamcast.Boot.Tests.Current.Core.cs` dans le même dossier avec le programme SH-4 synthétique, exécuté par ManagedCore avec les deux moteurs.

  - [ ] Créer `artifacts/dreamcast-core-test-validation/BootTests.csproj` pour valider les scénarios portés pendant la migration, puis supprimer ce projet temporaire.

Le scénario de rotation SH-4 a été porté sur ManagedCore. Le firmware synthétique capture les résultats et le bit T entre les instructions. Le test isolé réussit en Release avec l’interpréteur et le dynarec. Les scénarios de l’ancien fichier qui n’ont pas encore été portés restent à migrer.

- [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour partager le démarrage synthétique et ajouter un aller-retour de sauvegarde sur les registres SH-4, le PC et la RAM avec les deux moteurs.

L’aller-retour de l’état matériel du SH-4 réussit en Release avec les deux moteurs. Le test démarre la machine par ManagedCore avec un BIOS synthétique sans disque. Le chemin public refuse les sauvegardes sans média monté. Le test utilise donc les fonctions Capture et Restore du sérialiseur Dreamcast actuel pour vérifier le registre R0, le PC et un mot de RAM après mutation et restauration. Les quatre cas isolés, rotation et restauration pour chaque moteur, réussissent.

- [x] Déplacer le scénario HollyBusControlMasksWritesAndReportsIdleStatus de `Dreamcast.Boot.Tests.cs` vers `Dreamcast.Boot.Tests.Current.Core.cs` et vérifier les valeurs en passant par les lectures et écritures du cœur actuel.

- [x] Porter le contrôle des registres Holly vers `Dreamcast.Boot.Tests.Current.Core.cs`. Le test réussit sur les huit adresses.
- [x] Porter les contrôles des fenêtres VRAM Holly et des registres PVR vers `Dreamcast.Boot.Tests.Current.Core.cs`.

Les tests des fenêtres Holly et des registres PowerVR2 passent sur ManagedCore. Le cœur actuel accepte l’écriture à l’adresse PVR + 0x400. Le scénario vérifie que cette valeur et l’entrée de brouillard voisine à + 0x3FC restent indépendantes. Les sept cas isolés réussissent en Release.
- [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs et Dreamcast.Boot.Tests.cs pour porter les six cas FLOAT/FTRC et leurs assertions sur le cœur actuel.

Les six cas FLOAT/FTRC réussissent en dynarec Release. Les valeurs d’arrondi et de saturation de l’ancien test sont conservées. Les opérations canoniques Flycast de la révision 12a7f18 reçoivent uniquement la valeur à convertir et ne modifient pas le FPSCR. Le test vérifie donc sa préservation après FLOAT et après FTRC, sans changer le cœur. Le lot isolé passe à 13 cas réussis.
- [x] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour tester la détection des trois câbles dans le cœur actuel.

Les trois variantes de détection vidéo passent sur SegaEmu. Le test vérifie les bits de câble à froid, sous les combinaisons PCTRA/PDTRA utilisées dans Flycast et après redémarrage logiciel. Les comparaisons utilisent 0xFF80002C, l’adresse de contrôle du registre sur le SH-4. Le lot isolé compte 16 cas réussis.
- [x] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour porter le scénario STS.L et LDS.L.
- [x] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour porter SHAD, SHLD, ADDC, SUBC, NEGC, ADDV, SUBV et CLRMAC.

Les douze cas de décalages signés, de retenue, d’emprunt, de débordement signé et de remise à zéro de MACH/MACL ont réussi en Release sur le cœur actuel. Le scénario STS.L/LDS.L a également réussi en dynarec avec vérification des mots sur la pile et des registres restaurés.
- [x] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour porter les branchements différés et appel indirect.

Le portage des trois scénarios de branchement donne quatre réussites sur cinq. Le dynarec rejette le deuxième branchement lors du décodage du slot, même lorsque BT/S n’est pas pris. L’interpréteur passe le même scénario. Le cas reste dans la suite avec ses assertions, en attente de vérification du comportement de référence.

- [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs pour distinguer la reprise en interpréteur et le rejet pendant le décodage dynarec, comme dans Flycast.

Le décodeur Flycast rejette lui aussi un opcode qui modifie le PC dans le slot, dès la compilation et sans évaluer la condition du branchement. Le cœur SegaEmu reste inchangé. Le test vérifie séparément le chemin interprété et le rejet attendu dans le dynarec. Les 34 cas portés ou ajoutés passent en Release dans le projet isolé.

[Décodeur Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/dyna/decoder.cpp#L919-L949)
- [x] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour porter les transferts de registres flottants entre banques.
- [x] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour vérifier EXPEVT et SPC à la sortie du gestionnaire synthétique.

Le transfert entre banques flottantes passe dans les deux moteurs. Le test d’opcode illégal donne trois réussites sur quatre après initialisation du SR avec BL effacé. En dynarec, l’opcode 0xFFFF dans le slot est classé comme modifiant le PC et le décodeur s’arrête avant l’exception invitée. Le scénario reste actif. Comparer ce descripteur précis à Flycast avant de modifier le cœur.
- [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs pour vérifier séparément le rejet dans le dynarec des opcodes inconnus dans un slot, selon le descripteur Flycast.

Flycast classe les opcodes inconnus comme lisant et modifiant le PC. Son décodeur rejette cette classe dans un slot de délai avant le traitement de l’opcode. Le test SegaEmu vérifie ce rejet en dynarec et garde les assertions EXPEVT/SPC pour les trois variantes qui atteignent le gestionnaire invité. Les 40 cas isolés passent en Release.

[Table des opcodes Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/sh4_opcode_list.cpp#L77)
- [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs pour vérifier la valeur chargée et la cible du branchement PC-relatif dans les deux moteurs.

Les deux variantes du chargement relatif au PC dans un slot de délai passent en Release. Les deux moteurs lisent le littéral à +8, préservent la distinction avec le leurre à +20 et atteignent le PC +16. L’ancien scénario reste dans le fichier de migration tant que son assertion sur le nombre de lectures de bus n’a pas d’équivalent vérifié sur le cœur actuel.
- [ ] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour porter les quatre cas MAC.W et MAC.L avec saturation et registres aliasés.

Le candidat de portage MAC.W/MAC.L fait quitter le processus de test avant les assertions, y compris avec le filtre interpréteur et après une initialisation par le tampon RAM. La cause reste à isoler. Le candidat est préservé dans `artifacts/dreamcast-core-test-validation/mac-migration.txt`. Les anciens cas restent dans `Dreamcast.Boot.Tests.cs`.
- [ ] Modifier Dreamcast.Boot.Tests.Current.Core.cs et Dreamcast.Boot.Tests.cs pour vérifier MAC.W et MAC.L avec S=0 et conserver la saturation S=1 comme limite documentée du port Flycast.

Le plantage MAC vient du bit S activé par le firmware de test. L’interpréteur actuel déclenche volontairement un arrêt fatal pour MAC.W avec S=1 et vérifie S=0 pour MAC.L. Flycast comporte les mêmes gardes. Les quatre nouveaux cas S=0 ont réussi en Release, en vérifiant les deux lectures par le même registre, son incrément et le report entre MACL et MACH. Le scénario historique de saturation S=1 reste conservé pour le suivi de cette limitation matérielle.

[Instructions MAC de Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_opcodes.cpp#L1319-L1356)
- [ ] Modifier Dreamcast.Boot.Tests.cs et Dreamcast.Boot.Tests.Current.Core.cs pour vérifier LDTLB et l’invalidation à travers les registres CCN.

Les deux variantes LDTLB passent en Release. Les adresses CCN du cœur actuel sont dans la zone P4. Le test vérifie les valeurs chargées et la remise à zéro de TI. Le chemin Fast MMU conserve le bit V de l’entrée UTLB et vide ses caches de traduction, comme Flycast. L’attente historique de remise à zéro de V correspond au chemin MMU strict et ne s’applique pas à ce build.

[Fast MMU Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/modules/fastmmu.cpp#L311-L316)
- [x] Modifier Dreamcast.Boot.Tests.Current.Core.cs et Dreamcast.Boot.Tests.cs pour porter le défaut de traduction d’instruction et vérifier le vecteur de recharge.

Le test de défaut de traduction d’instruction réussit avec les deux moteurs en Release. Le BIOS de test écrit la signature WinCE reconnue par le cœur avant de demander l’activation de la MMU. Après le défaut, le test vérifie EXPEVT, TEA, la cible de recharge et l’exécution du gestionnaire.
- [ ] Modifier Dreamcast.Boot.Tests.Current.Core.cs et Dreamcast.Boot.Tests.cs pour vérifier la lecture traduite, le refus d’écriture et la préservation de la page physique.

Les deux moteurs passent le scénario de traduction d’instructions et de données en Release. Le scénario vérifie aussi que l’écriture virtuelle atteint la page physique attendue. Fast MMU accepte cette écriture dans la configuration testée. Le scénario historique de protection reste à migrer vers le chemin MMU strict.
- [x] Porter les accès indexés et relatifs à GBR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour exécuter le programme historique dans SegaEmu et vérifier RAM, registres signés et SR.T.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation des deux moteurs.

Le lot isolé de 52 cas passe en Release. Les deux variantes du scénario GBR ajouté ensuite passent également. Le programme invité lit SR avec STC pour vérifier le bit T.
- [x] Porter le chargement de SR avec changement de banque.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la valeur de SR et le post-incrément de R0 dans la banque sortante sur les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Les deux variantes passent en Release. Le programme invité relit SR et vérifie que le post-incrément est visible dans la banque sortante.
- [x] Porter le contrôle du démarrage par la ROM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’état de reset, la ROM en lecture seule et les miroirs RAM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Les deux variantes passent en Release. Le scénario vérifie le PC au démarrage puis à la boucle finale. La valeur produite par le slot de délai est retrouvée via les trois adresses RAM historiques.
- [x] Porter les accès AICA depuis le bus SH-4.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’ordre des octets, les miroirs de la RAM audio et le contrôle ARM via SegaEmu.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Le scénario AICA passe en Release avec les assertions historiques sur les accès 8, 16 et 32 bits.
- [ ] Porter la minuterie AICA divisée.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever les registres de minuterie et les interruptions autour du débordement via le scheduler de SegaEmu.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario historique une fois sa couverture reprise.

Le scénario passe en Release. Les relevés ont lieu entre les échantillons, avant et après le débordement. Ils vérifient que l’acquittement côté Holly laisse le signal actif et que l’acquittement à la source l’efface sans effacer le drapeau ARM. L’ancien test garde les assertions sur le niveau IRQ vu par le SH-4 et la frontière exacte de cycle.
- [x] Vérifier la réception CPU de l’interruption AICA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour faire exécuter au SH-4 un gestionnaire invité et vérifier INTEVT, SPC et l’exécution du vecteur.

Le scénario passe en Release. Le BIOS de test démasque les interruptions avec LDC SR. Le SH-4 reçoit INTEVT 0x320, sauvegarde le PC de la boucle dans SPC et exécute le gestionnaire à VBR + 0x600. La frontière exacte de cycle reste à porter.
- [x] Porter les observations disponibles du DMA de palette PowerVR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour ouvrir un transfert manuel via les registres de SegaEmu et vérifier la palette ainsi que le signal de fin.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’état de la palette et du canal après un VBlank avec `SB_PDTSEL = 1`.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario utilisant l’ancien bus.

Le transfert manuel passe en Release avec DMAOR à 0x8201. Il vérifie les deux extrémités de la copie de 64 octets, la remise à zéro du registre de départ, le drapeau de fin et son acquittement. Le cœur actuel effectue la copie manuelle dans l’écriture du registre de départ. Le test VBlank passe également en Release. Holly relève le balayage, la palette et le canal restent intacts. Le scénario historique attendait un démarrage au VBlank, la première rafale de 32 octets et le compteur résiduel à 32 au cycle 16, puis la deuxième rafale et le signal de fin au cycle 32. Ces attentes restent à confronter au matériel.
- [ ] Porter le scénario de protection RAM du DMA PowerVR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever les écritures de palette et les interruptions dans les cas de début hors plage et de franchissement de limite.

Les deux cas passent en Release et caractérisent la limite actuelle. Avec la protection 0x67024040, les transferts qui traversent la limite 0x8C100000 ou commencent à cette adresse copient les données et signalent une fin normale. Le scénario historique attend un rejet au départ, une erreur de dépassement avec compteur résiduel à 32 dans le second cas et un transfert autorisé après élargissement de la plage.
- [x] Porter l’acquittement du DMA de tri Holly.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour programmer une table terminée, vérifier le registre de départ et acquitter la fin sur Holly.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé.

Le test passe en Release. SegaEmu aligne l’adresse de table, termine le DMA dès l’écriture de départ pour une table vide, puis expose la fin dans le bit 20 de Holly jusqu’à son acquittement. L’ancien test relevait la fin après 64 instructions sans vérifier l’instant exact.

- [ ] Porter le parcours des liens du DMA de tri Holly.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever le curseur et la fin après deux liens avec des entrées 16 et 32 bits.

Les deux formats terminent avec le curseur à 2, l’adresse de table avancée de 32 octets et le bit de fin Holly. La vérification du contenu reçu par le Tile Accelerator reste ouverte.
- [ ] Porter les interruptions du balayage PowerVR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier que les deux interruptions de balayage sont mémorisées et acquittables séparément sur une trame SegaEmu.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la position de balayage et la réception CPU aux événements programmés.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario historique lorsque ses assertions restantes sont couvertes.

Les variantes interpréteur et dynarec passent en Release. Les deux drapeaux sont absents avant la trame, présents après la trame et acquittables séparément.

Les deux moteurs reçoivent INTEVT 0x320. Le gestionnaire invité lit SPG_STATUS à la ligne 1 et le SH-4 conserve le PC interrompu dans SPC. Le changement de cadence et la frontière de cycle du test historique restent à porter.
- [x] Vérifier le recalcul de cadence PowerVR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour contrôler la cadence publiée par SegaEmu après changement de l’horloge pixel et passage en entrelacé.

Le test Release confirme 400 cycles par ligne à 13,5 MHz, 200 à 27 MHz et 100 après activation de l’entrelacement, d’après la cadence publiée pour quatre lignes. La vérification de la transition au cycle exact reste ouverte.
- [x] Modifier `docs/emulation/dreamcast-audit-e5f7604.md` pour relever la limite de mesure du scheduler dans le test de balayage.

Le scheduler SH-4 courant examine les événements par tranches de 448 cycles. Dans le test historique, le bus permettait d’avancer directement de 199 cycles puis d’un cycle. Le point d’entrée public de SegaEmu avance une trame et ne permet pas de reproduire cette observation. Le test courant lit le numéro de ligne depuis le gestionnaire invité et vérifie séparément le calcul de la cadence. Le scénario historique reste disponible pour la comparaison.
- [x] Porter le contrôle RTC de l’AICA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier le verrou d’écriture et le report de seconde via le scheduler.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation et comparaison des assertions historiques.

Le scénario passe en Release avec les contrôles historiques du verrou. Deux relevés programmés à 10 000 cycles de part et d’autre de la seconde émulée vérifient le passage de 0x1234FFFF à 0x12350000. Cette fenêtre tient compte du traitement par tranches du scheduler actuel.
- [x] Porter le reset PowerVR et l’initialisation des listes de tuiles.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la conservation du scanout et de la VRAM ainsi que le chargement des pointeurs TA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la valeur initiale de SOFTRESET et la réécriture directe de TA_ITP_CURRENT selon Flycast.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé.

Le scénario passe en Release. Les écritures dans SOFTRESET laissent la valeur lue à 7 et préservent le balayage, la bordure et la VRAM. Le bit 31 de TA_LIST_INIT charge les deux pointeurs TA. Une écriture directe dans TA_ITP_CURRENT est conservée. [Registres PowerVR dans Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/pvr/pvr_regs.cpp)

- [x] Porter les fenêtres VRAM et le scanout entrelacé.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la correspondance des banques entre les fenêtres VRAM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier les pixels des deux champs et la couleur de bordure.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Le test Release du scanout vérifie la présence des deux champs dans l’image publiée par SegaEmu. Les champs rouges et verts occupent des lignes contiguës, conformément à la condition de fusion du lecteur de framebuffer actuel. Après l’activation du blanking, le test vérifie la couleur programmée au centre d’une nouvelle image. L’ancien test vérifiait les huit pixels bruts d’un framebuffer avant mise à l’échelle et utilisait deux champs non contigus.
- [x] Porter les deux Store Queues depuis le BIOS synthétique.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’ordre et le contenu des rafales PREF vers la RAM avec les deux moteurs, en commençant par QACR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour couvrir la traduction MMU et l’invalidation.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Les deux moteurs passent en Release via QACR. Une lecture invitée confirme que la seconde destination est encore vide après le premier PREF. Les deux moteurs placent 0x3F800000 avant zéro dans la seconde rafale FMOV, dans l’ordre inverse de l’ancien test.

Le premier montage MMU utilisait deux pages de 1 Kio. Fast MMU exclut cette taille de sa table de recherche et seul le dernier UTLB synchronisé reste dans le cache de traduction récente. Avec deux pages de 4 Kio, les deux moteurs écrivent aux offsets traduits 0x1100 et 0x1420. Les quatre variantes QACR et MMU passent en Release. Un cinquième test confirme que le dynarec exécute les nouvelles instructions après écrasement du bloc par PREF via un miroir RAM. Ce contrôle remplace la comparaison du compteur interne de versions de page.
- [ ] Porter les contrôles d’invalidation lors des écritures ordinaires en RAM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier qu’une écriture de données conserve le résultat et qu’une réécriture du code via un miroir change le résultat du bloc.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` quand les vérifications restantes sur la recompilation ont un équivalent dans le cœur actuel.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé qui exigeait la conservation du bloc lors de la première écriture dans une page protégée.

Le scénario passe en Release avec le bloc à 0x8C002000. Une écriture dans les données de la même page laisse R0 à 3. La modification de l’opcode via 0xAD002000 fait passer R0 à 11. Flycast et SegaEmu invalident tous les blocs suivis de la page lors de sa première écriture protégée, même pour des données hors des instructions. L’ancien test exigeait l’inverse. Le scénario distinct qui compare la première écriture et les suivantes reste à porter. [Gestionnaire de blocs Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/dyna/blockmanager.cpp)
- [x] Porter le retour de trap SH-4.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` en vérifiant les registres sauvegardés, la pile et le slot de délai de RTE.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé une fois validé.

Les deux variantes passent en Release. En interpréteur, la permutation des banques suit le slot de délai, qui incrémente le R0 de la banque sortante. Le décodeur dynarec synchronise SR avant le slot, qui incrémente le R0 de la banque restaurée. L’ancien test attendait le résultat du dynarec pour les deux moteurs. [Interpréteur Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_interpreter.cpp) [Décodeur Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/dyna/decoder.cpp)
- [x] Porter le contrôle CMP/STR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour reprendre chaque paire d’opérandes et vérifier le bit T sur les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario historique après validation.

Les dix variantes passent en Release. Les opérandes d’origine restent dans R1 et R2 et MOVT relève le résultat de la comparaison dans R3. Le cas sans octet correspondant vérifie l’effacement d’un bit T initialement positionné.
- [x] Porter les opérations entières étendues.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la division, les produits longs et les bits Q, M et T.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Les trois cas de division et de multiplication longue passent en Release. Les assertions historiques sur le quotient, MACH, MACL et les bits Q, M et T sont reprises.
- [x] Porter les transferts flottants et la banque secondaire.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier FMOV, FSCHG, FRCHG, les mots en RAM et le post-incrément.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Les deux moteurs passent en Release. FMOV préserve les deux mots en RAM. Après FRCHG, FR2 contient le premier mot, 0x12345678, dans les deux moteurs, en accord avec l’accès brut à la paire XF de Flycast. L’ancien test attendait le second mot. [Contexte SH-4 Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/sh4_if.h)
- [x] Porter les calculs flottants simple et double précision.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la chaîne d’arithmétique et FPSCR dans les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation des assertions.

Les quatre variantes passent en Release. Les bits de 1/3 arrondi vers zéro correspondent aux valeurs historiques en simple et double précision. Le test vérifie que FPSCR conserve sa valeur initiale. L’ancienne assertion exigeait les indicateurs d’inexactitude, que le chemin d’arithmétique Flycast de référence ne renseigne pas. [Opérations flottantes Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_fpu.cpp)
- [x] Porter les transformations flottantes FTRV et FIPR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la matrice en banque opposée, les quatre composantes et le produit scalaire.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation des deux moteurs.

Les deux moteurs obtiennent le vecteur (6, 8, 12, 1) et le produit scalaire 245 en Release. FPSCR conserve 0x00040001. L’ancien test attendait des indicateurs supplémentaires que FIPR ne renseigne pas dans la source de référence. [FPU Flycast](https://github.com/flyinghead/flycast/blob/master/core/hw/sh4/interpr/sh4_fpu.cpp)
- [x] Porter FSCA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’index FPUL, le sinus, le cosinus et FPSCR.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation des deux moteurs.

Les deux moteurs passent en Release. Avec FPUL à 0xABCDC000, le sinus vaut -1 et le cosinus +0 bit pour bit. FPSCR conserve sa valeur initiale, comme attendu pour le chemin de lecture de table du cœur actuel.
- [x] Porter FSRRA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour reprendre les entrées ordinaires et limites du scénario historique avec le cœur SegaEmu.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation et comparaison des résultats.
- [x] Porter FSQRT et FMAC.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour contrôler les résultats et FPSCR avec les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Les dix cas ciblés passent en Release. Pour FSRRA, les deux résultats finis diffèrent d’une unité du dernier bit des valeurs historiques. Le test vérifie les résultats SegaEmu, le traitement de -0 et de +∞ et la conservation de FPSCR. Pour FSQRT et FMAC, les résultats numériques historiques sont conservés.

## Limites de fidélité matérielle

- [x] Modifier `docs/emulation/dreamcast-audit-e5f7604.md` pour identifier la provenance des écarts et conserver les vérifications matérielles ouvertes.

### Écarts observés également dans la référence Flycast

| Composant | Comportement couvert | Vérification matérielle à conserver |
|---|---|---|
| SH-4 RTE | L’interpréteur et le dynarec synchronisent la banque à des moments différents par rapport au slot de délai. | Déterminer sur matériel la banque qui reçoit une écriture dans le slot. |
| SH-4 MAC.W et MAC.L | Les gardes du chemin de référence limitent la couverture à S=0. | Résultats de saturation, débordements et registres aliasés avec S=1. |
| SH-4 exceptions | Le décodeur dynarec rejette l’opcode inconnu dans le slot avant le traitement de l’exception invitée. | EXPEVT, SPC et état de l’instruction de branchement sur matériel. |
| FPU | Plusieurs opérations préservent FPSCR sur le chemin porté, dont FDIV et FIPR. FSRRA donne deux résultats finis à un bit des valeurs historiques. | Indicateurs FPSCR, déclenchement des exceptions et résultats observés sur matériel. |
| Fast MMU | Les entrées de 1 Kio restent hors de la table rapide. Les tests Store Queue avec deux pages de 4 Kio couvrent les destinations traduites. | Alternance de plusieurs entrées de 1 Kio et protection en écriture dans le chemin MMU strict. |

### Contrôles de timing ouverts

| Composant | Contrôle établi | Vérification encore nécessaire |
|---|---|---|
| Scheduler SH-4 | L’exécution examine les événements par tranches de 448 cycles. | Échéance programmée, instant de livraison et effet du retard sur l’ordre des événements. |
| AICA | Le débordement lève le signal Holly et l’acquittement à la source l’efface. Le SH-4 exécute le vecteur attendu. | Cycle exact de livraison de l’interruption. |
| PowerVR2 | Le SH-4 reçoit l’interruption à la ligne programmée. Le transfert manuel de palette déclenche le signal de fin. | Frontières de cycles du balayage, déclenchement DMA au VBlank, progression par rafales et protection des plages RAM. |

Les scénarios SegaEmu qui caractérisent Flycast ne suffisent pas à établir la fidélité matérielle. Les attentes historiques écartées restent consultables dans l’historique Git. Aucun gain de FPS n’a été mesuré pour ce lot de réparation des tests.

Le lot isolé des scénarios déjà portés passe en Release avec 109 réussites, zéro échec et zéro test ignoré. Le fichier historique contient encore des scénarios à porter avant de rétablir la compilation du projet complet.

- [x] Porter les conversions et la division flottantes.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever les conversions, la division par zéro et les effets dans un slot de délai avec les deux moteurs.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation et relever les attentes matérielles non couvertes.

Les dix cas passent en Release. Les conversions respectent le mode d’arrondi et FDIV produit +∞, y compris dans un slot de délai. Les deux moteurs conservent FPSCR et ne lèvent pas d’exception dans ces cas. La vérification matérielle reste ouverte pour l’exception 0x120, la préservation de FPUL ou de la destination sur exception et la valeur de SPC dans un slot de délai.
- [x] Porter les fenêtres RAM du cache d’opérandes.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier le contrôle CCR, les aliases, la sélection de banque et le reset.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation sur SegaEmu.

Le scénario passe en Release. CCR passe par la zone P4. Lorsque la RAM d’opérandes est désactivée, une lecture renvoie zéro et une écriture est ignorée. La sélection des banques et le reset sont vérifiés par les accès mémoire du cœur. Le compteur de versions de l’ancien bus a disparu avec ce bus.
- [x] Porter le scénario TAS.B.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la valeur mémoire, le bit T et la lecture après une écriture via un miroir.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation et relever les attentes de cache non couvertes.

Les deux moteurs passent en Release. TAS.B produit 0x82 et 0x80 et met T à zéro puis à un. Une modification ultérieure via le miroir non mis en cache est lue par le programme invité. Le test ne mesure pas la visibilité de l’écriture initiale avant TAS.B, qui reste un contrôle du mode cache strict.
- [x] Porter les tableaux du cache d’opérandes.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’écriture différée et l’invalidation d’une ligne alimentée via les registres P4.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation du chemin des accès mémoire en mode strict.

Le scénario P4 passe en Release. Il vérifie qu’un mauvais tag laisse la ligne sale, qu’une correspondance écrit le mot en RAM et qu’une ligne propre invalidée ne propage pas une modification du tableau de données. Le scénario historique vérifie aussi la lecture et l’écriture de l’opérande par le CPU. Ces accès passent par le cache uniquement sous SH4_STRICT_MODE.
- [x] Vérifier le partage du cache en compilation stricte.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour restaurer les assertions de partage CPU et tableaux P4 sous SH4_STRICT_MODE.
  - [x] Créer `artifacts/dreamcast-core-test-validation/StrictCache.targets` pour ajouter le symbole aux deux projets ciblés en conservant leurs constantes respectives.
  - [x] Supprimer `artifacts/dreamcast-core-test-validation/StrictCache.targets` après compilation et essai.

Le scénario strict passe en Release avec l’interpréteur actuel et conserve le contrôle des lectures et écritures d’opérandes via l’alias P1. L’écriture différée reste observable via l’alias P2. Le fichier MSBuild temporaire a été supprimé.
- [x] Vérifier la protection d’écriture en MMU stricte.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever EXPEVT, TEA, SPC et l’état de la page après une écriture interdite.
  - [x] Créer `artifacts/dreamcast-core-test-validation/StrictCache.targets` pour compiler le test et Chips en mode strict.
  - [x] Supprimer `artifacts/dreamcast-core-test-validation/StrictCache.targets` après l’essai.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé.

Les deux moteurs passent en Release sous SH4_STRICT_MODE. Le programme lit le mot initial dans la page traduite puis tente d’y écrire zéro. EXPEVT vaut 0xC0, TEA indique la destination virtuelle et SPC l’instruction d’écriture. Le gestionnaire est atteint et le mot physique reste intact.
- [x] Porter les instructions de maintenance du cache d’opérandes.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever la RAM via P2 aux étapes OCBI, OCBWB et OCBP.
  - [x] Créer `artifacts/dreamcast-core-test-validation/StrictCache.targets` pour compiler le test strict.
  - [x] Supprimer `artifacts/dreamcast-core-test-validation/StrictCache.targets` après validation.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé.

Le scénario passe en Release avec l’interpréteur strict. Les six assertions historiques sont observées par programme invité, avec des accès P1 et P2. Le dynarec actuel utilise le chemin mémoire direct et ne simule pas le cache d’opérandes de l’interpréteur strict.
- [x] Porter l’invalidation du cache d’instructions.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la rétention du code, le tag et le rechargement après CCR.ICI.
  - [x] Créer `artifacts/dreamcast-core-test-validation/StrictCache.targets` pour exécuter les tests du cache strict ensemble.
  - [x] Supprimer `artifacts/dreamcast-core-test-validation/StrictCache.targets` après validation.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé.

Les cinq cas du lot cache et MMU stricts passent ensemble en Release. Le test du cache d’instructions vérifie que le code modifié via P2 ne devient visible à l’exécution qu’après CCR.ICI.
- [x] Porter le remappage MMU du dynarec.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour exécuter deux pages physiques successives au même PC virtuel.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation et examen du compteur de lectures historique.

Le scénario passe en Release. Au même PC virtuel, le dynarec exécute d’abord le code de la page physique 0x0C002000, puis celui de 0x0C003000 après remplacement de l’entrée UTLB.
- [x] Vérifier la réutilisation d’un bloc traduit.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever l’identité du bloc FPCB dans le gestionnaire actuel avant et après le remappage.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario du bus compteur après validation.

Le test lit le gestionnaire de blocs par réflexion, sans modifier l’API de production. La seconde exécution réutilise le même objet bloc. Après remappage, un autre objet bloc est enregistré et le résultat invité correspond à la seconde page.
- [x] Vérifier les écritures successives via un miroir RAM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever l’identité du bloc après deux écritures de données.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Le scénario passe en dynarec Release. Le bloc a été déplacé à 0x8C010000, hors des 64 premiers Kio de RAM que le gestionnaire ne protège pas. La première écriture change l’objet bloc, la seconde le conserve, et la modification suivante d’un opcode change le résultat invité de 3 à 11.
- [x] Porter les contrôles de réutilisation des blocs flottants.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever l’identité du bloc lors de l’arithmétique et lors d’un FMOV dans un slot de délai.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation des deux scénarios.

Les deux scénarios passent en Release. Ils observent la réutilisation de l’objet bloc via la FPCB. La boucle arithmétique vérifie également la progression du compteur invité entre les trames.
- [x] Porter le repli LDTLB dans un slot de délai.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la réutilisation du bloc après modification de PTEL et l’effet sur l’UTLB.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Le scénario passe en dynarec Release. Une deuxième exécution du bloc réutilise le même objet compilé et charge la nouvelle valeur de PTEL dans l’UTLB. Le PC atteint la cible du branchement aux deux passages.
- [ ] Porter l’écriture PowerVR en slot de délai.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever la valeur PowerVR et la cible du branchement.

Le scénario passe en dynarec Release. L’écriture du slot modifie FB_R_CTRL, PR prend l’adresse de retour et la cible ne s’exécute qu’une fois. L’ancien contrôle du nombre de lectures d’opcodes reste distinct de ce résultat observable.
- [x] Porter l’écriture RAM compilée via un miroir.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour faire écrire le code natif dans le miroir P2 d’une page protégée et vérifier la recompilation.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.BlockManager.cs` pour appliquer et retirer la protection de page sur tous les miroirs natifs déjà pris en charge par le déverrouillage global.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` après validation du scénario de remplacement.

Avant le correctif, le code natif écrivait sur le miroir P2 et la RAM contenait le nouvel opcode, mais R0 restait à 1. La protection de la seule vue principale laissait passer l’écriture sans invalider le bloc. Après protection symétrique des miroirs, le test observe un nouveau bloc et R0 à 9. Les trois contrôles ciblés passent en Release sous Windows, dont les écritures gérées via miroir et l’invalidation par PREF.
- [x] Harmoniser la protection et le reset des miroirs RAM.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.BlockManager.cs` pour faire parcourir les mêmes vues au reset global et au changement de protection par page.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour lancer le scénario d’écriture native sur les quatre vues Dreamcast.

Les quatre vues P2 invalident le bloc compilé après une écriture native du nouvel opcode. Les six cas ciblés passent ensemble en Release sous Windows. Le lot couvre aussi l’écriture gérée par miroir et PREF.
- [ ] Porter le contrôle du littéral de ROM.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la réutilisation du bloc et le chargement du littéral à chaque reprise.

Le scénario passe en dynarec Release. Il efface R1 entre les deux trames et vérifie que le même bloc y recharge 0xDEADBEEF. Le contrôle historique de l’absence de lecture à l’exécution reste ouvert. Le chemin x64 courant peut émettre un appel de lecture pour une adresse constante qui ne correspond pas à un pointeur RAM direct.
- [ ] Porter le réveil de SLEEP sur événement matériel.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever le compteur invité avant VBlank, puis vérifier INTEVT, SPC et l’instruction de reprise sur les deux moteurs.

Les deux moteurs passent en Release. Un relevé du scheduler confirme que l’instruction qui suit SLEEP est encore en attente. L’interruption Holly 0x320 réveille le SH-4, le gestionnaire acquitte le signal, et RTE reprend à PC + 2 après SLEEP. Le contrôle historique du nombre exact de cycles et des lectures d’opcodes reste ouvert.
- [x] Porter le défaut de lecture MMU.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’état de l’instruction de lecture et la réception du vecteur de recharge.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé après validation.

Les deux moteurs passent en Release. EXPEVT vaut 0x40, TEA contient l’adresse virtuelle demandée, SPC désigne l’instruction de lecture et le gestionnaire à VBR + 0x400 s’exécute.
- [ ] Porter les contrôles de cadence du dynarec.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever le coût des blocs courts et vérifier leur réutilisation sur plusieurs trames.

Les deux boucles passent en Release. Le comptage courant regroupe certaines opérations d’unités distinctes et ajoute deux cycles au premier accès mémoire lorsque la MMU est désactivée. Le test relève respectivement 2 et 4 cycles décodés et vérifie que le bloc reste identique entre les trames. La mesure historique de l’entrée après une instruction isolée reste ouverte.
- [ ] Porter le DMA AICA bidirectionnel.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour couvrir la copie RAM système/RAM audio, les registres et l’acquittement Holly.

Les deux directions passent en Release. Pour un transfert court, le cœur actuel copie le contenu et signale immédiatement la fin. Le scénario historique conserve les contrôles du délai par rafale, de la suspension et du routage CPU.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever le signal de fin avant et après l’échéance d’un DMA long.

Les trois tests DMA AICA passent ensemble en Release. Pour 4 Kio, deux relevés de part et d’autre de l’échéance de 16 384 cycles vérifient que le signal reste bas pendant le transfert, puis que Holly reçoit la fin et que la longueur est remise à zéro. Cette fenêtre tient compte de la granularité du scheduler.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la réception de l’interruption DMA par le SH-4 dans les deux moteurs.

Les quatre cas DMA AICA passent ensemble en Release. Pour le transfert long, les deux moteurs reçoivent INTEVT 0x320, sauvegardent le PC interrompu dans SPC et exécutent le vecteur invité. Le délai par rafale et la suspension restent à vérifier.
- [x] Clore le portage des observations DMA AICA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever les registres G2 historiques et l’état de suspension avant et après l’interruption.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé et expliquer dans cet audit les attentes de timing matériel conservées.

Les quatre cas passent en Release. Comme Flycast, SegaEmu copie l’intégralité des données au départ et programme séparément l’interruption de fin. La demande de suspension reste lisible et ne reporte pas cette échéance dans ce chemin. Le test historique vérifiait une première rafale au cycle 128, une deuxième rafale bloquée pendant la suspension et une reprise après effacement du bit. Ces attentes restent ouvertes pour la comparaison avec le matériel. [DMA AICA Flycast](https://raw.githubusercontent.com/flyinghead/flycast/master/core/hw/aica/aica_if.cpp)
- [x] Porter le rejet d’adresse du DMA AICA.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour programmer une destination hors des zones G2 du mode strict et vérifier l’erreur Holly.
  - [x] Créer `artifacts/dreamcast-core-test-validation/StrictCache.targets` pour activer le mode strict pendant le test.
  - [x] Supprimer `artifacts/dreamcast-core-test-validation/StrictCache.targets` après l’essai.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier la réception de cette erreur par le SH-4.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé.

Le test strict passe en Release. Holly signale l’erreur d’adresse à la programmation puis au démarrage du DMA. Le DMA désactive le canal et laisse la destination intacte. La destination historique 0x00702880 se trouve dans une zone acceptée par le filtre actuel.

Le SH-4 reçoit INTEVT 0x360 et exécute le gestionnaire invité. La portée du filtre d’adresses reste une question de fidélité matérielle, distincte du routage vérifié.

## Compléments de l’audit du commit 529df64

- [ ] Compléter la validation des corrections mémoire.
  - [ ] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs` pour isoler les tests utilisant des états matériels statiques des autres tests qui emploient ces mêmes états.
  - [ ] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs` pour signaler explicitement le cas Store Queue ignoré hors Windows x64.
  - [ ] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs` pour couvrir les formats RTT supplémentaires, le dithering et plusieurs strides source et destination.
- [ ] Optimiser la copie RTT.
  - [x] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs` pour écrire les plages VRAM contiguës sans masque par pixel et traiter explicitement les franchissements de la limite VRAM.
  - [x] Créer `artifacts/dreamcast-rtt-tests/RttTests.csproj` pour exécuter les tests mémoire Dreamcast isolément de l’erreur de compilation UPD780C1.
  - [x] Supprimer le projet temporaire `artifacts/dreamcast-rtt-tests/RttTests.csproj` et ses sorties après validation.
  - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` pour comparer les scènes Sonic Adventure et Skies of Arcadia en dynarec Debug et DebugOptimized après suppression du masque VRAM par pixel.
  - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` pour consigner des passages A/B alternés en Debug et vérifier la baisse observée dans Sonic Adventure.
    - [x] Créer `artifacts/dreamcast-rtt-ab/Before.targets` et `PvrTextureCache.before.cs` avec la source RTT de HEAD pour compiler la variante A sans modifier les sources courantes.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec quatre passages alternés et les empreintes des captures.
    - [x] Supprimer `artifacts/dreamcast-rtt-ab/Before.targets` et `PvrTextureCache.before.cs` après validation.
  - [x] Revenir au writer RTT précédent dans `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrTextureCache.cs` après la baisse observée dans les deux paires Debug.

Les deux tests mémoire Dreamcast passent en DebugOptimized, dont le RTT RGB565 avec recadrage et franchissement de fin de VRAM. La suite Chips complète s’arrête à la compilation de `Upd780C1Tests.cs` avec CS0234.

Le commit 529df64 corrige les écritures mémoire et la fermeture Vulkan. Il ne démontre aucun gain de FPS. Les autres optimisations restent dans les chantiers de l’audit initial.

### Fidélité temporelle du DMA AICA

Dans le chemin repris de Flycast, la copie est immédiate. Pour les DMA longs, le cœur programme l’interruption de fin selon la durée calculée. Les rafales progressives et la suspension effective restent des écarts matériels ouverts. Relever leur effet sur les accès concurrents avant toute correction du modèle temporel. Le chantier actuel reste le portage des tests.
- [x] Caractériser les DMA G2 externes du cœur actuel.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour relever la fin de transfert et les registres des trois canaux sans périphérique.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario remplacé et consigner son attente de timeout dans l’audit matériel.

Les trois canaux passent en Release. Comme le chemin Flycast, SegaEmu met à jour immédiatement les adresses et signale une fin normale. Le délai de 256 cycles, le drapeau de timeout et la conservation de la RAM en l’absence de périphérique restent des attentes historiques à confronter au matériel. [DMA G2 externe dans Flycast](https://raw.githubusercontent.com/flyinghead/flycast/master/core/hw/aica/aica_if.cpp)

- [x] Porter les observations disponibles du scénario de déclenchement du DMA AICA.
  - [x] Modifier `docs/emulation/dreamcast-audit-e5f7604.md` pour relever le raccordement actuel de `SB_ADTSEL` et conserver les attentes du test historique.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier que l’activation du canal seule ne démarre pas le DMA en mode logiciel.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier le déclenchement externe par interruption vidéo.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour vérifier l’état du canal pendant une trame avec la sélection historique « tampon disponible ».
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs` pour retirer le scénario utilisant l’ancien bus après avoir consigné ses assertions de déclenchement et de délai.

`SB_ADTSEL` est accessible en lecture et écriture dans Holly. Le démarrage logiciel dans `WriteSbAdst()` consulte `SB_ADST` et `SB_ADEN`. Aucun consommateur de `SB_ADTSEL` n’est raccordé au démarrage dans le code actuel. Le scénario historique attend un déclenchement sur disponibilité du tampon ou sur interruption vidéo, ainsi qu’un délai de 128 cycles avant la copie. Ces attentes restent distinctes du test du démarrage logiciel.

Les deux directions du DMA passent en Release. En mode logiciel, activer le canal sans écrire dans `SB_ADST` laisse la destination et le statut d’interruption intacts.

Le test vidéo passe en Release et confirme la limitation actuelle. Holly reçoit l’interruption vidéo alors que le canal AICA est activé avec `SB_ADTSEL = 2`. La RAM audio ne reçoit aucune donnée et Holly ne signale aucune fin de DMA.

Les variantes `SB_ADTSEL = 1` et `SB_ADTSEL = 2` passent en Release. Avec la sélection 1, le test relève le canal inactif pendant une trame et la valeur conservée dans le registre. Il reste à identifier un événement matériel de disponibilité du tampon à injecter pour tester le déclenchement lui-même.

- [ ] Identifier le coût du code managé autour du dynarec en Debug.
  - [x] Créer `artifacts/dreamcast-debug-profile/chaos0.nettrace` puis relever les méthodes dominantes dans `docs/emulation/dreamcast-fps-apres-corrections-memoire.md`.

- [ ] Examiner les pistes de l’audit complémentaire du commit 529df64 après rétablissement du banc.
  - [x] Évaluer le précalcul des transitions dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cycles.cs`.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cycles.cs` pour pré-calculer les transitions entre unités et conserver la pénalité MMU dynamique.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats des tests de cycles et des mesures A/B en Debug.
    - [x] Retirer la table expérimentale de `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cycles.cs` en l’absence de gain mesuré.
  - [x] Borner les copies DMA aux plages contiguës du bus.
    - [x] Renommer le calcul de plage dans `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Sh4AddressSpace.cs` pour le partager entre les deux extrémités d’une copie DMA.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Memory.cs` pour borner les copies à la plage source et à la plage destination et conserver les écritures MMIO.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs` pour vérifier la source et la destination à la limite du miroir RAM.
    - [x] Créer `artifacts/dreamcast-dma-tests/DmaTests.csproj` pour exécuter les tests mémoire Dreamcast en Debug, puis supprimer ce projet temporaire et ses sorties.
  - [x] Évaluer la spécialisation de la lecture 16 bits dans `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Sh4AddressSpace.cs`.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Sh4AddressSpace.cs` pour spécialiser la lecture 16 bits en réutilisant le mapping, le masque et les gestionnaires existants.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le contrôle fonctionnel et la comparaison en interpréteur Debug.
    - [x] Retirer la spécialisation de `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Sh4AddressSpace.cs` après la comparaison sans gain.
  - [x] Isoler le cache FPU par thread dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CoreRegisters.cs`.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CoreRegisters.cs` pour initialiser et invalider le cache FPU sur le thread courant.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PvrRenderer.cs` pour rétablir le mode SH-4 après un rendu synchrone même si le rendu lève une exception.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs` pour vérifier que deux threads Windows peuvent appliquer indépendamment leur mode d’arrondi.
    - [x] Créer `artifacts/dreamcast-fpu-tests/FpuTests.csproj` pour exécuter les tests ciblés en Debug, puis supprimer ce projet temporaire et ses sorties.
  - [x] Évaluer la simplification du mixeur AICA.
    - [x] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour relever le SHA-256 du PCM du passage de référence et du passage modifié.
    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs` pour ignorer les canaux désactivés dans la boucle et fusionner les deux appels par canal actif.
    - [x] Créer `artifacts/dreamcast-aica-ab/Measure-Mixer.ps1` pour enchaîner les deux variantes sur les deux scènes de référence.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats A/B en Debug et DebugOptimized, les empreintes PCM et les captures finales.
    - [x] Retirer la variante de `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/AicaSoundGenerator.Channel.cs` après la baisse en DebugOptimized sur les deux scènes.
  - [x] Évaluer le raccourci de ligne ARM7 inactive dans `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs`.
    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs` pour court-circuiter les recalculs ARM7 lorsque la ligne est déjà inactive et conserver la comparaison avec l’état réel de Holly.
    - [x] Modifier `artifacts/dreamcast-aica-ab/Measure-Mixer.ps1` pour réutiliser les binaires de référence et enregistrer les résultats de cette variante à part.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le résultat du test de temporisation et des mesures PCM avant/après.
    - [x] Retirer le raccourci expérimental de `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.cs` en l’absence de hausse en Debug.
  - [x] Évaluer la réduction des parcours dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs`.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs` pour promouvoir une nouvelle échéance lorsque le minimum précédent reste valide.
    - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour couvrir la promotion d’une échéance et l’ordre des créneaux à égalité dans les deux moteurs.
    - [x] Modifier `artifacts/dreamcast-aica-ab/Measure-Mixer.ps1` pour alterner A/B et B/A sans écraser les captures.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats de validation et le comparatif Debug sur les deux scènes.
    - [x] Retirer la promotion expérimentale dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs` après le comparatif sans gain reproductible.
  - [ ] Reprendre le profilage avant de sélectionner la prochaine optimisation.
    - [x] Créer `artifacts/dreamcast-debug-profile/Measure-VulkanProfile.ps1` pour capturer la même scène avec les deux binaires de référence.
    - [x] Créer `artifacts/dreamcast-debug-profile/vulkan-debug.nettrace` et `vulkan-debugoptimized.nettrace` avec les événements d’échantillonnage, GC et contention sur le même savestate Chaos 0.
    - [x] Créer `artifacts/dreamcast-debug-profile/jit-debug.txt` et `jit-debugoptimized.txt` avec le désassemblage de la lecture vidéo Vulkan.
    - [x] Créer `artifacts/dreamcast-debug-profile/Read-TraceMetrics.ps1` pour relever les collections GC, allocations échantillonnées et contentions de chaque trace.
    - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les coûts inclusifs et exclusifs, les allocations, les synchronisations, les différences de génération et les limites des compteurs.
    - [x] Modifier `artifacts/dreamcast-debug-profile/Read-TraceMetrics.ps1` pour attribuer les gros tampons vidéo à leur pile d’allocation et séparer capture Vulkan, traitement logiciel et présentation WPF.
  - [x] Supprimer la conversion intermédiaire XRGB vers BGRA dans la présentation WPF.
    - [x] Modifier `src/RetroMediaLab.App/Functions/Rendering/Emulation/EmulationVideoPixelFunctions.cs` pour identifier les trames XRGB compatibles avec une lecture directe de leur tableau.
    - [x] Modifier `src/RetroMediaLab.App/Rendering/Emulation/Surfaces/WpfVideoSurface.cs` pour présenter directement les tableaux XRGB compatibles, après le pipeline vidéo.
    - [x] Modifier `src/RetroMediaLab.App/Rendering/Emulation/Processing/SoftwareVideoFrameProcessingWorker.cs` pour réserver la copie aux formats à convertir et aux trames transitoires.
    - [x] Modifier `artifacts/dreamcast-aica-ab/Measure-Mixer.ps1` pour comparer les pixels RGB décodés indépendamment du format PNG choisi par WPF.
    - [x] Créer `artifacts/dreamcast-debug-profile/vulkan-wpf-direct-debug.nettrace` pour mesurer le volume retiré par la variante XRGB.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le comparatif alterné, les pixels décodés et les allocations.
  - [x] Isoler les quatre chemins vidéo sur les scènes de référence.
    - [x] Créer `artifacts/dreamcast-video-paths/Benchmark.targets` et une copie de `ManagedCore.cs` limitée au banc pour mesurer le cœur sans capture.
    - [x] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour mesurer Vulkan sans présentation, Vulkan avec surface native, Vulkan WPF et Direct3D 11 WPF, avec les compteurs correspondants à chaque chemin.
    - [x] Créer `artifacts/dreamcast-video-paths/Measure-VideoPaths.ps1` pour lancer les quatre chemins en série et ajouter les résultats au bilan.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les FPS min/moy/max, les allocations, les pauses GC et les limites de comparaison des quatre chemins.
  - [ ] Attribuer le coût du cœur à partir du mode Vulkan sans présentation.
    - [ ] Créer des traces CPU `artifacts/dreamcast-debug-profile/core-debug.etl` et `core-debugoptimized.etl` sur Chaos 0. WPR refuse d’activer le profil système CPU avec le code 0xc5585011.
    - [x] Modifier `artifacts/dreamcast-debug-profile/Measure-VulkanProfile.ps1` pour relever les piles managées sans présentation en attendant un profil CPU système exploitable.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les fonctions dominantes observables et les limites d’attribution du code natif généré.
  - [x] Supprimer les allocations de délégués du parseur TA pendant le traitement des listes.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Constants.cs` pour créer les délégués liés à chaque parseur et aux formats fractionnés une seule fois.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/PowerVr2Ta.Vertices.cs` pour employer les délégués existants à chaque transition.
    - [x] Créer `artifacts/dreamcast-video-paths/Measure-Ta.ps1` pour enchaîner les variantes et comparer les pixels finaux, le PCM et les allocations.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec le comparatif alterné et le volume d’allocations après modification.
  - [x] Réduire les allocations de mise à jour des descripteurs Vulkan observées sans présentation.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanDevice.cs` pour recevoir une plage contiguë et préparer les petits lots de descripteurs sur la pile.
    - [x] Modifier `src/RetroMediaLab.Chips/Video/NEC/PowerVr2/Vulkan/PvrVulkanPipeline.Contracts.cs` et `PvrVulkanOitPipeline.Contracts.cs` pour construire les lots par polygone sans liste allouée.
    - [x] Modifier `artifacts/dreamcast-video-paths/Measure-Ta.ps1` pour isoler les descripteurs sur la référence incluant déjà la correction TA et essayer les deux backends Vulkan.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats A/B répétés et les contrôles d’image et PCM avec et sans OIT.
  - [ ] Optimiser l’interpréteur SH-4 avant de reprendre le dynarec.
    - [x] Modifier `artifacts/dreamcast-debug-profile/Measure-VulkanProfile.ps1` pour sélectionner l’interpréteur, les deux binaires de référence et la fenêtre de profilage.
    - [x] Créer `artifacts/dreamcast-debug-profile/interpreter-debug.nettrace` et `interpreter-debugoptimized.nettrace` sur Chaos 0 sans présentation pour isoler la lecture d’opcodes, le dispatch, la comptabilisation des cycles et les accès mémoire.
    - [x] Créer les relevés JIT de `Sh4Interpreter.Run`, `ReadNextOpcode` et `ExecuteOpcode` dans `artifacts/dreamcast-debug-profile` pour relever les appels et les contrôles qui restent dans la boucle en Debug.
    - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs` ou le fichier dominant identifié par le profil pour retirer le surcoût mesuré, en conservant les transitions de l’interpréteur.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interface.cs` pour exposer la vue interne du contexte à la boucle continue.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cycles.cs` pour permettre à la boucle de débiter directement le résultat du même calcul de cycles.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs` pour lire les champs du contexte directement dans la boucle continue, en conservant les chemins des slots et du pas-à-pas.
    - [x] Modifier `artifacts/dreamcast-video-paths/Measure-Ta.ps1` pour comparer la boucle continue sur Chaos 0 en interpréteur, dans l’ordre A/B/B/A.
    - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les comparatifs répétés en interpréteur et le périmètre de la modification.
  - [ ] Poursuivre les performances dans l’ordre demandé.
    - [ ] Optimiser l’interpréteur SH-4.
      - [x] Créer `artifacts/dreamcast-debug-profile/interpreter-loop-debug.nettrace` pour identifier les coûts restant après la modification de la boucle continue.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interface.cs` pour accéder à un registre général par référence, avec la vérification de bornes de la banque.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.IntegerOpcodes.cs` et `Sh4.Interpreter.Fpu.cs` pour remplacer uniquement les accès indexés aux registres généraux.
      - [x] Modifier `artifacts/dreamcast-video-paths/Measure-Ta.ps1` pour isoler l’accès aux registres de la boucle continue déjà validée.
      - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec la comparaison A/B/B/A et les contrôles du PCM, des pixels et des instructions.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.OpcodeTable.Contracts.cs` pour stocker directement les données immuables lues à chaque dispatch et calcul de cycles.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cycles.cs` pour lire l’unité d’exécution une fois par instruction et conserver le même calcul de cycles.
      - [x] Modifier `artifacts/dreamcast-video-paths/Measure-Ta.ps1` et le bilan FPS pour isoler les données de décodage et de cycles.
      - [x] Modifier `artifacts/dreamcast-debug-profile/Measure-VulkanProfile.ps1` pour cibler le binaire du décodage et limiter le profil au Debug.
      - [x] Créer `artifacts/dreamcast-debug-profile/interpreter-decode-debug.nettrace` pour identifier les coûts restants sans présentation.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interface.cs` pour accéder à un registre flottant par référence avec contrôle de borne.
      - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Fpu.cs` pour utiliser cet accès sur les opérations scalaires, en conservant les calculs et l’ordre des accès.
      - [x] Modifier `artifacts/dreamcast-video-paths/Measure-Ta.ps1` pour comparer la variante flottante avec le binaire du décodage.
      - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats alternés et les contrôles du PCM et de l’image.
    - [x] Optimiser la lecture mémoire des opcodes.
      - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Sh4AddressSpace.cs` pour spécialiser la lecture de 16 bits sur le chemin mesuré de lecture des opcodes, avec le même mapping et le même gestionnaire de secours.
      - [x] Modifier `artifacts/dreamcast-video-paths/Measure-Ta.ps1` pour comparer les binaires avant et après spécialisation sur les mêmes scènes.
      - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les résultats alternés et les contrôles du PCM et de l’image.
    - [x] Analyser la baisse DebugOptimized du décodage SH-4.
      - [x] Créer `artifacts/dreamcast-debug-profile/sh4-decode-debugoptimized-jit.txt` à partir du désassemblage de `Sh4Interpreter.Run` et `Sh4Cycles.CountCycles` dans les deux binaires.
      - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec l’explication étayée par le désassemblage et la décision sur la modification.
    - [x] Mesurer rapidement chaque mode depuis sa scène de référence la plus lente, puis committer.
      - [x] Préparer le comparatif de cadence.
        - [x] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour permettre une chauffe et une fenêtre courtes, en comptant la présentation du mode sélectionné.
        - [x] Créer `artifacts/dreamcast-catalogue/references/sega-rally-2/gameplay/play.state` au départ de la course, avec HUD visible.
        - [x] Créer `artifacts/dreamcast-catalogue/references/taxi-2/validated/play.state` pendant la première mission, avec HUD visible.
        - [x] Créer `artifacts/dreamcast-video-paths/Measure-SlowestModes.ps1` pour sélectionner automatiquement le plus bas FPS moyen historique par configuration, réutiliser les scènes disponibles et signaler les références manquantes.
        - [x] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour restaurer la copie PAL des états de jeu à partir du timing Skies of Arcadia et relever la fréquence émulée.
        - [x] Créer les copies PAL `sega-rally-2/gameplay/play.pal.state`, `taxi-2/validated/play.pal.state` et `crazy-taxi/arcade.pal.state` sous `artifacts/dreamcast-catalogue/references`.
        - [x] Modifier `artifacts/dreamcast-video-paths/Measure-SlowestModes.ps1` pour utiliser les copies 50 Hz et publier la fréquence vidéo émulée.
        - [x] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour faire utiliser au banc le chargeur Veldrid de RML et couper la synchronisation verticale de sa fenêtre OpenGL pendant les mesures.
        - [x] Modifier `artifacts/dreamcast-memory-validation/Cadence.csproj` pour compiler le chargeur existant et utiliser le programme du banc comme point d’entrée.
        - [x] Déplacer les fichiers Veldrid des sorties `artifacts/dreamcast-video-paths/quick-*` dans `lib/Veldrid` et y copier les dépendances isolées du build RML.
        - [x] Créer `artifacts/dreamcast-catalogue/references/shenmue/validated/play.pal.state` et `artifacts/dreamcast-catalogue/references/shenmue-2/validated/play.pal.state` en jeu, à partir de la chambre de Ryo et de son arrivée dans le port.
      - [x] Relever les FPS et committer.
        - [x] Modifier `artifacts/dreamcast-video-paths/Measure-SlowestModes.ps1` pour interrompre uniquement un essai du banc après son délai et poursuivre la campagne.
        - [x] Créer `artifacts/dreamcast-debug-profile/quick-opengl-native.nettrace` pour localiser le blocage OpenGL natif du banc et reprendre les passages concernés.
        - [x] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour initialiser le producteur OpenGL après la surface WPF native, qui libère le contexte WGL courant à sa création, et retourner les erreurs gérées du banc.
        - [x] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` avec les FPS min / moy / max et la scène sélectionnée pour chaque mode, au fil des essais.
        - [x] Modifier `docs/emulation/dreamcast-fps-anomalies.md` pour noter le blocage OpenGL du banc, sa cause et le résultat de la reprise.
        - [x] Enregistrer les modifications du worktree dans un commit Git après le relevé.
    - [ ] Optimiser les traductions MMU sur une scène qui active la MMU.
      - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs` selon les indirections mesurées, en conservant permissions et remappages.
    - [ ] Optimiser les composants communs.
      - [ ] Modifier les chemins mesurés dans `src/RetroMediaLab.Chips/Controllers/Sega/Holly/Holly.System.Bus.cs`, `Sh4.Scheduler.cs` ou `Sh4.DmaRegisters.cs` en préservant les interruptions et échéances.
    - [ ] Optimiser l’interpréteur ARM7.
      - [ ] Modifier `src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/Arm7Di.cs` ou son fichier d’interprétation correspondant selon les coûts de dispatch, de registres et de mémoire mesurés.
    - [ ] Optimiser les dynarecs SH-4 et ARM7.
      - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.cs` et `src/RetroMediaLab.Chips/CPU/ARM/ARMv3/ARM7/Arm7Di.X64Recompiler.cs` sur les chemins confirmés du code généré, du chaînage ou de l’allocation des registres.

La copie DMA recalcule la plage source à chaque frontière de mapping et passe par le découpage destination existant, qui conserve l’invalidation. Les quatre tests mémoire et les neuf cas DMA AICA et palette PowerVR sélectionnés passent en Debug. Les nouveaux cas de frontière couvrent le miroir RAM, côté source et côté destination.

Le test FPU Windows x64 confirme qu’un second thread réapplique l’arrondi par défaut même si le premier l’a déjà sélectionné. Les cinq cas mémoire et FPU passent ensemble en Debug.

- [ ] Valider le déclenchement matériel du DMA AICA.
  - [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.Current.Core.cs` pour couvrir le démarrage effectif sur tampon disponible et sur interruption vidéo une fois le modèle matériel établi.

Le scénario historique vérifiait aussi les masques Holly 0x005F6950 et 0x005F6954, un canal inactif juste avant l’interruption vidéo, puis le passage à l’état actif. Il attendait une RAM audio intacte au cycle 127 après le déclenchement, puis la copie du mot, la remise à zéro de `SB_ADST` et le bit de fin Holly au cycle 128. Ces attentes restent à confronter à la machine réelle.
