# Dynarec commun natif — révision complète fondée sur les références

État : code appliqué au worktree à la demande de l’utilisateur. Chips compile en Debug et Release, sans erreur ni avertissement. Les résultats d’application sont consignés en section 13. Aucun test fonctionnel, benchmark ou essai d’exécution multiplateforme de ce moteur n’a été réalisé.

## Exigences conservées

**Phase initiale du 18 décembre : écrire et corriger uniquement le Markdown. La demande suivante d’appliquer son code est consignée en section 13 ; elle autorise l’application réalisée et sa compilation ciblée.**

Le livrable contient les fichiers à créer, remplacer ou supprimer, les passages remplacés et le code complet. Il couvre la chaîne de compilation, pas seulement la gestion de blocs. Chaque famille d’algorithmes doit être rattachée aux fonctions réellement étudiées dans les références et ses adaptations doivent être précisées.

Le frontend de chaque puce reste propriétaire du décodage, des cycles et des effets matériels. Le commun fournit l’IR, ses transformations, la compilation native et l’exécution. Les plateformes hôtes visées sont Windows, Linux et macOS, sur les architectures de processus effectivement disponibles parmi x86, x86-64 et ARM64. macOS moderne ne propose pas de processus x86 32 bits ; le support d’un runtime .NET Linux x86 ne doit pas être inventé.

## Plan de réalisation du document

- [x] Références et correspondance des algorithmes.
  - [x] Modifier ce document avec les fonctions sources, commits, comportements repris et adaptations.
- [x] IR et chaîne de compilation.
  - [x] Écrire dans ce document les fichiers complets de contrats, construction, vérification, optimisations, vivacité et allocation des registres.
- [x] Génération native et exécution.
  - [x] Écrire dans ce document les fichiers complets des backends x86/x64/ARM64, des conventions d’appel et des relocations.
- [x] Mémoire et cache.
  - [x] Écrire dans ce document les fichiers complets des arènes, du chaînage, du fastmem et de l’invalidation par pages.
- [x] Compilation des blocs coûteux.
  - [x] Écrire dans ce document les fichiers complets de capture, file de compilation, publication et arrêt du worker.
- [ ] Relecture et corrections du code proposé dans le document.
  - [x] Modifier ce document pour vérifier par lecture les contrats entre tous les fichiers proposés, sans créer ni exécuter de projet de tests.
  - [x] Corriger les fichiers proposés dans ce document selon la relecture et les références, avec les raisons des corrections.
  - [x] Consolider dans ce document les fichiers de production à remplacer/supprimer et les validations non exécutées.
  - [ ] Faire une boucle de corrections jusqu'a avoir du code parfait , optimisé et fonctionnel sur toutes les plateformes hôtes disponibles en respectant les sources des émulateurs et les algorithmes de compilation des familles de dynarec.


- [x] Écrire les premières transformations de l’IR après ses contrats.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.IR.Dead.Code.cs`, avec conservation des effets, des checkpoints et des valeurs du terminal.

- [x] Réduire les copies SSA dans le document.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.IR.Identity.cs`, en réécrivant également les arguments des helpers et le terminal.

- [x] Ajouter le repliement entier des constantes.
  - [x] Écrire dans `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.IR.Constant.Folding.cs`, sans évaluer les opérations flottantes dans l’environnement du rédacteur ou du compilateur.

- [x] Raccorder les transformations sans boucle de réécriture instable.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.IR.Optimization.cs`, avec une passe à point fixe et des simplifications entières respectant les effets.

- [x] Réduire les accès à l’état invité avec des barrières explicites.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.IR.State.Forwarding.cs`, puis son appel dans `Jit.IR.Optimization.cs` ; conserver les stores observables aux checkpoints et aux appels.

- [x] Décrire puis calculer la vivacité et les emplacements natifs.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` les fichiers complets `Contracts/Jit.Allocation.Contracts.cs` et `Services/Jit.Liveness.cs`, avec les usages du terminal et les arguments variables des helpers.
  - [x] Ajouter dans le même document `Services/Jit.Register.Allocator.cs`, `Services/Jit.Register.Reservation.cs` et `Constants/Jit.Register.Pools.cs`, avec éviction par prochaine utilisation, rechargement, constantes rematérialisables et paires x86.

- [x] Fixer le contrat d’entrée natif commun avant les backends.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Contracts/Jit.Execution.Frame.cs`, avec slots de 16 octets, pointeurs propres à l’instance et offsets calculés pour l’architecture du processus.
  - [x] Ajouter dans le même document les fichiers d’émission du trampoline et leurs compléments SIMD pour les émetteurs existants, sans générateur de code parallèle.

- [x] Posséder la frame et ses tampons sans allocation à chaque exécution.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.Frame.Memory.cs`, avec une réservation exclusive sans allocation, libérée en `finally` et empêchant la destruction des tampons en cours d’utilisation.

- [x] Définir l’identité exacte du code partagé et sa durée de vie.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Contracts/Jit.Code.Identity.cs`, incluant IR, snapshot, dépendances, cible, options et ordre des espaces mémoire.
  - [x] Ajouter dans le même document `Services/Native.Shared.Code.Cache.cs`, avec référence par utilisateur, retrait au dernier utilisateur et libération hors du verrou de cache.

- [x] Rendre les liens propres à chaque instance et retirables avant le code.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` les fichiers complets `Contracts/Jit.Block.Links.cs` et `Services/Jit.Link.Memory.cs` ; publier l’adresse d’entrée en dernier et l’effacer en premier.
  - [x] Ajouter dans le même document `Services/Jit.Block.Binding.cs`, avec liens inverses, retrait sur le thread propriétaire et ressources conservées jusqu’au retour natif.

- [x] Indexer les dépendances et invalider les compilations devenues obsolètes.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` les fichiers complets `Services/Jit.Dependency.Index.cs`, `Services/Jit.Dependency.Ticket.cs` et `Services/Jit.Dependency.Invalidation.cs`, avec recherche bornée des pages, liens retirés avant libération et tickets de compilation vérifiables.

- [x] Préserver l’achèvement d’une instruction qui modifie du code.
  - [x] Modifier dans `docs/chips/Common/Dynarec.Portable.Proposition.md` le contrat `Jit.Execution.Frame.cs` et la description des checkpoints : séparer faute immédiate et demande de sortie différée, puis appliquer ce contrat dans les backends à écrire.

- [x] Écrire la traduction native x64 de l’IR, puis ses accès mémoire et sorties.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` les fichiers complets `Services/Compilation/X64/Jit.X64.Values.cs`, `Jit.X64.Integer.cs`, `Jit.X64.Vector.cs` et `Jit.X64.State.cs`, en utilisant les emplacements du plan et les instructions de l’émetteur commun.
  - [x] Ajouter dans le même document les fichiers complets de contrôle, appels, fastmem et publication x64 ; ne pas présenter le backend comme terminé avant leur raccordement.

- [x] Décrire le prototype unique des callbacks natifs.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` les fichiers complets `Constants/Jit.Callback.Constants.cs` et `Services/Jit.Callback.Convention.cs`, et les exigences de tampons dans `Jit.Code.Identity.cs`.

- [x] Décrire les tables fastmem communes sans embarquer une MMU de machine.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` les fichiers complets `Constants/Jit.Memory.Constants.cs` et `Contracts/Jit.Memory.Layout.cs` ; inclure leur disposition dans l’identité du code partagé.
  - [x] Ajouter dans le même document les fichiers complets de tables natives, alias physiques et chemins lents, puis raccorder les gardes des backends.

- [x] Raccorder les alias physiques et les changements de mapping.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.Native.Memory.Aliases.cs`, avec enregistrement transactionnel et propagation des gardes d’écriture.
  - [x] Ajouter dans le même document `Services/Jit.Native.Memory.Mapping.cs`, puis vérifier par lecture le rollback avant publication et le retrait des alias avant libération des feuilles.

- [x] Aligner les chemins lents mémoire sur les transferts natifs.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.Memory.Value.Codec.cs`, sans allocation et avec les mêmes conventions de signe et d’ordre des octets que les backends.
  - [x] Ajouter dans le même document `Services/Jit.Native.Memory.Access.cs`, avec limites de plage, permissions et notification avant écriture physique.

- [x] Préserver les coûts variables et les cycles déjà avancés par les helpers.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Contracts/Jit.Callback.Effect.cs`, puis les champs de timing de `Jit.Execution.Frame.cs`.
  - [x] Modifier dans le même document les builders et la vérification IR pour les positions temporelles des appels ; modifier la comptabilisation x64 et le traitement des nouvelles échéances.
  - [x] Écrire dans ce document la comptabilisation effective des effets des helpers dans le pilote et les thunks.

- [x] Définir les contrats du frontend et la comptabilisation d’exécution.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Contracts/Jit.Frontend.cs`, avec captures temporaires distinctes des instructions non prises en charge et effets temporels explicites.
  - [x] Ajouter dans le même document les fichiers de pilote et de thunks utilisant ces contrats ; laisser cette tâche ouverte tant que leur gestion des cycles et des ressources n’est pas écrite.

- [x] Compiler les captures en arrière-plan sans emprunter le frontend au travailleur.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.Compilation.Work.cs`, avec transfert explicite du bail de code et destruction du ticket sur le propriétaire.
  - [x] Ajouter dans le même document `Services/Jit.Compilation.Queue.cs` et `Services/Jit.Compilation.Queue.Lifecycle.cs`, avec déduplication, annulation et attente effective des travaux.

- [x] Distinguer une indisponibilité native d’un défaut du compilateur.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Native.Availability.cs`, avec classification typée des erreurs connues et sans analyse de leurs messages.
  - [x] Ajouter dans le même document les fichiers de contrôle flottant et de lecture du masque MXCSR réel ; ne pas supposer la disponibilité de DAZ.

- [x] Corriger la description Windows x64 des frames réellement émises.
  - [x] Modifier dans `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu de `Native.Windows.Unwind.Encoding.cs` : supprimer le SET_FPREG synthétique et déclarer l’absence de FrameRegister quand RSP reste la référence.

- [x] Écrire la synchronisation temporelle effectivement utilisée par les callbacks.
  - [x] Ajouter à `docs/chips/Common/Dynarec.Portable.Proposition.md` le contenu complet de `Services/Jit.Pending.Signals.cs`, sans perte des demandes concurrentes.
  - [x] Ajouter dans le même document `Services/Jit.Execution.Clock.cs`, avec coûts variables, cycles déjà engagés et échéance recalculée.
  - [x] Raccorder `Jit.Execution.Clock.cs` aux thunks et au pilote écrits dans ce document.

- [x] Raccorder les appels natifs au frontend sans exception traversant le code généré.
  - [x] Modifier dans ce document `Contracts/Jit.Code.Identity.cs` : exposer le coût de base immuable du bloc pour synchroniser les callbacks.
  - [x] Ajouter dans ce document `Services/Jit.Callback.Bridge.cs` : table de trois thunks, bail natif, synchronisation des cycles et du contexte flottant, libération des ressources.

- [x] Compléter et corriger le raccordement des ressources par instance.
  - [x] Corriger dans ce document `Services/Jit.Callback.Bridge.cs` : chemin de référence ARMeilleure et conversions explicites des capacités natives.
  - [x] Ajouter dans ce document `Services/Jit.Memory.Context.cs` : accès contrôlé aux mappings et invalidation avant mutation des octets, puis détachement sans destruction de RAM empruntée.

- [x] Relier la publication et le retrait des blocs à la durée d’exécution native.
  - [x] Ajouter dans ce document `Services/Jit.Binding.Registry.cs` : installation transactionnelle, index par clé et table de liens, retrait différé sans allocation et destruction après retour natif.

- [x] Corriger la propriété du bail pendant la publication.
  - [x] Modifier dans ce document `Services/Jit.Binding.Registry.cs` : consommer le bail sur tous les chemins, défaire les index avant destruction et expliciter le contrat pour le pilote.

- [x] Écrire le pilote propriétaire du moteur.
  - [x] Modifier dans ce document `Services/Jit.Binding.Registry.cs` : mémoriser les capacités maximales des blocs installés pour dimensionner la frame hors exécution native.
  - [x] Ajouter dans ce document `Contracts/Jit.Runtime.Policy.cs` : paramètres logiciels explicites de chauffe, capacité et reprise, sans temporisations matérielles inventées.
  - [x] Ajouter dans ce document `Services/Jit.Execution.Engine.cs` : construction transactionnelle, raccordement mémoire, callbacks et état possédé.
  - [x] Ajouter dans ce document `Services/Jit.Execution.Compilation.cs` : capture, tickets et publication des résultats encore valides.
  - [x] Ajouter dans ce document `Services/Jit.Execution.Run.cs` : boucle de dispatch, entrée native, budgets et chemin interprété.
  - [x] Ajouter dans ce document `Services/Jit.Execution.Lifecycle.cs` : arrêt des compilations, détachement et libération après retour natif.

- [x] Compléter les diagnostics utilisés par le pilote.
  - [x] Modifier dans ce document `Constants/Jit.IR.Diagnostics.cs` : ajouter les diagnostics centralisés d’état natif et d’absence d’avancement interprété.

- [x] Corriger la reprise après indisponibilité de l’entrée native.
  - [x] Modifier dans ce document `Services/Jit.Execution.Run.cs` : temporiser les nouvelles demandes d’allocation par passages au dispatch et éviter de recapturer un bloc déjà installé.
- [x] Écrire la traduction ARM64 dans l’ordre de ses dépendances.
  - [x] Ajouter dans ce document `Arm64/Constants/Arm64.Jit.Encoding.cs` et `Arm64/Services/Arm64.Emitter.Jit.cs` : décalages variables, sélection, complément et inversion d’octets selon Oaknut.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Values.cs` : matérialisation des emplacements et transferts du plan d’allocation.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Integer.cs` : opérations entières natives, comparaisons, sélection et conversions.

- [x] Compléter les chemins de valeurs ARM64.
  - [x] Modifier dans ce document `Services/Compilation/Arm64/Jit.Arm64.Integer.cs` : traiter les bitcasts entre représentations de même famille comme des copies de bits.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Vector.cs` : copies, SIMD et flottants sans helpers arithmétiques.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.State.cs` : accès typés à l’état avec grands offsets.

- [x] Raccorder le contrôle et les callbacks ARM64.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Control.cs` : gardes, checkpoints, coûts et sorties natives.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Calls.cs` : arguments, sauvegardes ABI, environnement flottant et appels aux trois thunks.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Links.cs` : terminaux conditionnels et sauts de bloc sans retour managé.

- [x] Terminer les accès mémoire et le compilateur ARM64.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Memory.Lookup.cs` : gardes, tables plates/radix et permissions natives.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Memory.Data.cs` : transferts, extension signée et ordre des octets sans altérer les valeurs SSA.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Memory.cs` : convergence des chemins directs et des callbacks lents.
  - [x] Ajouter dans ce document `Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` : sélection des opérations à la compilation et publication de l’image native complète.

- [x] Écrire les dépendances natives du backend x86.
  - [x] Ajouter dans ce document `X86/Enums/X86.Shift.cs` et `X86/Constants/X86.Jit.Encoding.cs` : groupes d’opcodes et champs réutilisés pour les opérations 32 bits et les paires 64 bits.
  - [x] Ajouter dans ce document `X86/Services/X86.Emitter.Jit.cs` : arithmétique mémoire, doubles décalages, comparaisons, échanges et transferts courts selon les formes Xbyak.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Values.cs` : lecture et écriture des valeurs scalaires, paires et vecteurs.

- [x] Écrire l’arithmétique multi-mots x86.
  - [x] Modifier dans ce document `X86/Constants/X86.Jit.Encoding.cs` et `X86/Services/X86.Emitter.Jit.cs` : nommer IMUL et ajouter SHRD/SHLD vers une destination mémoire.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Integer.cs` : opérations 32/64 bits et comparaison lexicographique des paires.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Shifts.cs` : décalages et rotations 64 bits, avec chemins constants spécialisés.

- [x] Compléter les chemins de valeurs x86.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Vector.cs` : copies, SIMD, bitcasts et sélection sans retour à l’interpréteur.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.State.cs` : lecture et écriture de l’état invité avec paires 64 bits.

- [x] Raccorder le contrôle et les callbacks x86.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Control.cs` : comptabilité 64 bits des cycles, gardes, checkpoints et retours au trampoline.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Calls.cs` : slots, pile Cdecl réservée, sauvegardes et environnement MXCSR.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Links.cs` : clés 64 bits et liens natifs propres à l’instance.

- [x] Terminer les accès mémoire et le compilateur x86.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Memory.Lookup.cs` : gardes d’adresse complète, recherche radix multi-mots et permissions.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Memory.Data.cs` : transferts courts, paires, SIMD et ordre des octets.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Memory.cs` : raccordement des chemins directs et des thunks lents.
  - [x] Ajouter dans ce document `Services/Compilation/X86/Jit.X86.Compiler.cs` : émission de tous les opérateurs IR déclarés et image native.

- [x] Raccorder les backends au service de compilation partagé.
  - [x] Ajouter dans ce document `Services/Jit.Compilation.Service.cs` : choix x86/x64/ARM64, caches de corps et de trampolines, concurrence bornée et fermeture après le dernier client.
  - [x] Modifier dans ce document `Services/Jit.Execution.Engine.cs` et `Services/Jit.Execution.Lifecycle.cs` : adopter le bail du service après construction réussie, puis le rendre après l’arrêt des workers et la libération des blocs.

- [x] Unifier l’allocation utilisée par les consommateurs existants.
  - [x] Remplacer dans ce document `Services/Native.ExecutableMemory.cs` par une possession `SafeHandle` des mêmes allocations `CodePool`, en conservant son contrat existant.
  - [x] Indiquer dans ce document la suppression de `Platforms/Windows/Windows.ExecutableMemory.cs` et `Platforms/Linux/Linux.ExecutableMemory.cs`, rendus inutiles par les mappings communs.

- [x] Corriger les défauts de raccordement relevés par relecture.
  - [x] Modifier dans ce document `Services/Jit.Execution.Engine.cs` et `Services/Jit.Execution.Run.cs` : mettre en cache le délégué de publication au lieu de le reconstruire au dispatch.
  - [x] Modifier dans ce document `Services/Jit.Callback.Bridge.cs` et `Services/Jit.Execution.Engine.cs` : remplacer les patterns null non applicables aux pointeurs par des comparaisons de pointeurs.
  - [x] Modifier dans ce document `Services/Native.ExecutableMemory.cs` : maintenir un bail `SafeHandle` pendant `Write()`, y compris pour son tampon de construction.
  - [x] Modifier dans ce document `Platforms/Linux/Linux.Code.Mapping.cs` : synchroniser les alias d’écriture et d’exécution ARM64, et préciser l’adaptation aux références.

- [x] Adapter le consommateur qui écrivait directement dans l’ancienne vue native.
  - [x] Ajouter dans ce document `X64/Constants/X64.CodeBuffer.Constants.cs` : disposition de la table Windows et paramètres de validation de l’API existante.
  - [x] Remplacer dans ce document la méthode complète `X64.CodeBuffer.Create(code, unwindInfo)` : écrire sa table via `ExecutableMemory.Write()` avant publication.

- [x] Préserver les demandes concurrentes et expliciter le format hôte.
  - [x] Modifier dans ce document `Services/Jit.Execution.Run.cs` : conserver les interruptions prises en même temps qu’une demande d’arrêt.
  - [x] Modifier dans ce document `Services/Jit.Entry.cs` : refuser explicitement un format hôte big-endian incompatible avec les descripteurs proposés.
- [x] Consolider le document livré.
  - [x] Ajouter dans ce document un inventaire ordonné des fichiers proposés et des remplacements/suppressions, sans recopier une nouvelle fois leur code.
  - [x] Ajouter dans ce document le bilan de relecture, les limites de portée et les validations expressément non exécutées.

- [x] Préserver le refus de compilation des consommateurs actuels.
  - [x] Modifier dans ce document `Services/Native.ExecutableMemory.cs` : rendre les indisponibilités reconnues par la famille d’exceptions déjà gérée par ses consommateurs, sans masquer les erreurs de paramètres.

- [x] Clore la rédaction sans confondre code proposé et validation.
  - [x] Modifier `docs/chips/Common/Dynarec.Portable.Proposition.md` : actualiser les cases de rédaction du pilote et des thunks effectivement écrits, ainsi que l’état introductif des fichiers proposés.

## Examen des familles de compilation

Base RML : `0b9e8eda250b2307be6ab3a4ce8685d14ff247cf`. Aucun autre fichier de production modifié. L’examen porte sur les chemins CPU, caches, allocation et ABI ; il ne prétend pas vérifier tous les opcodes de chaque projet.

| Projet | Fichiers examinés / repères | Conséquence pour le socle commun |
|---|---|---|
| shadPS4 | `src/core/cpu_patches.cpp`, `src/shader_recompiler/` | Distinguer patchs CPU x64 et IR de shaders ; ne pas copier un backend SPIR-V pour compiler un CPU. |
| Kyty | `source/emulator/src/Loader/RuntimeLinker.cpp`, `Loader/Jit.h` | `run_entry` appelle le code x64 chargé ; ce n’est pas un traducteur général ARM/x86. |
| Ryubing | `src/ARMeilleure/Translation/Translator.cs`, `Translation/Cache/JitCache.cs`, `CodeGen/RegisterAllocators/LinearScanAllocator.cs`, `CodeGen/Arm64/CallingConvention.cs`, `Native/macos_jit_support/support.c` | Séparer traduction, code natif, ABI, cache et mémoire ; conserver les registres entre instructions et isoler les sorties. |
| Azahar / Dynarmic | `src/core/arm/`, `externals/dynarmic/src/dynarmic/{ir,backend/x64,backend/arm64}/`, notamment `backend/arm64/address_space.h` | Clé de compilation plus riche que le PC ; invalidation, références entre blocs et protection de la mémoire ne sont pas un simple dictionnaire adresse/délégué. |
| RPCS3 | `rpcs3/Emu/Cell/SPUASMJITRecompiler.cpp`, `SPULLVMRecompiler.cpp` | Garder les optimisations de sémantique Cell hors du commun ; LLVM/AsmJit ne sont pas les émetteurs RML. |
| PCSX2 | `pcsx2/x86/iCore.cpp`, `iCore.h`, `iR5900.h` | Allocation des registres, état dirty et synchronisations nécessaires plutôt que relecture systématique de tous les registres. |
| DuckStation | `src/core/cpu_recompiler.h`, `cpu_recompiler_x64.cpp`, `cpu_recompiler_arm64.cpp` | Backend spécialisé et cache de code commun ; les delay slots restent dans la traduction du CPU. |
| PPSSPP | `Core/MIPS/IR/IRJit.cpp`, `Core/MIPS/x86/X64IRJit.cpp` | IR spécifique invité, invalidation ciblée et allocation de registres ; ne pas imposer une interface virtuelle par opcode. |
| Dolphin | `Source/Core/Core/PowerPC/JitCommon/JitCache.cpp`, `Jit64/`, `JitArm64/Jit.cpp` | Clés avec caractéristiques, invalidation et linking sûrs ; ne pas conserver un pointeur vers un bloc libéré. |
| Mupen64Plus | `src/device/r4300/new_dynarec/new_dynarec.c`, `arm64/assem_arm64.c` | Lier code, traduction mémoire et invalidation ; le TLB de la N64 ne devient pas un mécanisme universel. |
| DOSBox Staging | `src/cpu/core_dynrec.cpp`, `core_dyn_x86.cpp` | Sorties de blocs explicites et budget ; distinguer backend hôte et jeu d’instructions invité x86. |
| Flycast | `docs/Dynarec Architecture.md`, `core/hw/sh4/dyna/ssa_regalloc.h`, `core/rec-{x86,x64,ARM64}/` | Mutualiser sans reproduire une IR dépendante des flags x86 ; le document historique explique aussi les surcoûts possibles d’une généralisation. |
| 86Box | `src/codegen/codegen_allocator.c`, `codegen_backend_arm64.c` | Allocation et recyclage indépendants du décodeur ; aucune copie du mapping RWX sans adapter la politique de publication. |
| PCem | `src/codegen/codegen_allocator.c`, `includes/private/codegen/codegen_backend_*.h` | Les versions x86/x64/ARM64 ne justifient pas de recopier des permissions RWX permanentes sous tous les OS. |
| VARCem | `src/cpu/386_dynarec.c`, `src/cpu/codegen.c`, `codegen_accumulate_{x86,x64}.c` | Référence x86 historique ; pas preuve d’un backend ARM64. |
| RPCEmu | `src/ArmDynarec.c`, `codegen_{x86,amd64}.c`, `dynarec.txt` | Invalidation des pages de code et génération native ; ne pas confondre les wrappers des blocs et l’interpréteur. |
| beebjit | `jit_compiler.c`, `jit_optimizer.c`, `asm/{x64,arm64}/` | Réduire les accès d’état et traiter explicitement le code automodifié. |
| Arculator | moteur ARM et `podules/pccard/src/pcem/386_dynarec.c` | Le dynarec de la carte PC n’est pas un dynarec ARM26. |
| ArcEm, B-em, b2 | arbres CPU et documentation des dépôts | Références d’interprétation et d’intégration ; aucun dynarec CPU général identifié dans ces copies. |
| Anciennes références Saturn | Yabause : `yabause/src/{sh2_jit,scu_dsp_jit,scsp_dsp_jit}.cpp` ; YabaSanshiro : `yabause/src/q68/q68-jit.c` et backends | Le DSP est aussi un invité programmable ; pas de dépendance à la machine dans le cache commun. Kronos, Saturnin et Mednafen locaux n’apportent pas ici de backend général supplémentaire identifié. |

Les chemins sont relatifs aux dépôts listés dans `artifacts/References/Machines/Emulator.Sources.md`. Révisions utilisées :

- `Acorn/Acorn Archimedes/Arculator` : `03685ef4f2487e337731832e580357e0e883439d`.
- `Acorn/Acorn Archimedes/ArcEm` : `020f258f474265a4823442ba811e74efac40ec0a`.
- `Acorn/Risc PC et A7000/RPCEmu` : `dc997a7b6f238639b95a2a1b707694e501192bfb`.
- `Acorn/BBC Micro/beebjit` : `80ed51d4a865bc48700af5a817f100fd989896d7`.
- `Acorn/BBC Micro/B-em` : `a76c3655140a9fc3c70ecef25660932e0890b1e5`.
- `Acorn/BBC Micro/b2` : `2cd8e53a8ab3c366f8b0c015770f724fe49d8533`.
- `Sony/PlayStation 3/RPCS3` : `253dc1f6cf3abf9269ea14320e115e5a4e3a852f`.
- `Sony/PlayStation 4/shadPS4` : `620a7e1348746cca129265ced1e489e5c127bc5a`.
- `Sony/PlayStation 2/PCSX2` : `08745a627738cb0c0f5413d79284904042610970`.
- `Sony/PlayStation/DuckStation` : `30b867eaa9855b270af64e9a08cff2b463a51b1e`.
- `Sony/PlayStation Portable/PPSSPP` : `cff8ff8fc30f6402ce731dc8cd92848865925974`.
- `Nintendo/GameCube et Wii/Dolphin` : `a33da0457293a4eafff6f7f2aabd86c739f4b58c`.
- `Nintendo/Nintendo 64/Mupen64Plus` : `eb403312affbf1e17ad3338367e9a998b2dc90a0`.
- `IBM/PC compatibles/DOSBox Staging` : `2d9f522c9de7e3d704f0b335cf9b9e48d1e36e56`.
- `Sega/Dreamcast/Flycast` : `fbe185a064750d94dea8d6a81657a1a89b49d1a9`.
- `IBM/PC compatibles/86Box` : `a6931697dbcf6597712b85075d8ce1fbd5127dff`.
- `IBM/PC compatibles/VARCem` : `ff76e8526266489a828c4486895ffe28bdc0f020`.
- `IBM/PC compatibles/PCem` : `aba65f98e4318bede286238c4f888bc90302f935`.
- `Nintendo/Nintendo 3DS/Azahar` : `9103e90217ea1ca7252dd03e2cc73d366fe0c91f`.
- `Sony/PlayStation 4 et PlayStation 5/Kyty` : `4733b7e1c91b10554a52007903d74dc76c39a230`.
- `Nintendo/Nintendo Switch/Ryubing` : `cefc4b470e3d2b2678db1702f6da4e91d8c39e16`.


## Correspondance des algorithmes et références

Les commits des dépôts sont identifiés ci-dessus. Les correspondances suivantes concernent le code déjà écrit ; elles ne constituent pas une déclaration de validation des backends encore à compléter.

| Proposition RML | Référence locale et fonction | Adaptation explicite |
| --- | --- | --- |
| ABI scalaire | Ryubing `src/ARMeilleure/CodeGen/{X86,Arm64}/CallingConvention.cs` | Prototype typé et cas Darwin ; aucune déduction des agrégats/varargs. |
| Arène et plages libres | Ryubing `src/ARMeilleure/Translation/Cache/CacheMemoryAllocator.cs`, `Allocate`, `Insert` | First-fit, division et fusion des plages ; synchronisation sur les chemins froids. |
| Mapping macOS | DuckStation `src/common/memmap.cpp`, `MemMap::AllocateJITMemoryAt` ; Ryubing `src/ARMeilleure/Native/macos_jit_support/support.c` | Région MAP_JIT ARM64, protection écriture par thread, invalidation I-cache avant retour au code managé. |
| Unwind x64 | Ryubing `src/ARMeilleure/Translation/Cache/JitUnwindWindows.cs`, `PackUnwindOp` | Frame fixe RML, publication et retrait liés à la durée de vie du code. |
| SSA et effets | Dynarmic `src/dynarmic/ir/{basic_block.h,value.h,microinstruction.h}` | Bloc linéaire et terminal explicite ; cycles et effets matériels restent au frontend. |
| Code mort | Dynarmic `src/dynarmic/ir/opt/dead_code_elimination_pass.cpp`, `DeadCodeElimination` | Propagation de vivacité inverse dans des tableaux SSA ; conservation des effets FP observables. |
| Identités | Dynarmic `src/dynarmic/ir/opt/identity_removal_pass.cpp`, `IdentityRemovalPass` | Tableau de représentants ; réécriture des arguments externes aux nœuds et du terminal. |
| Accès à l’état | Dynarmic `src/dynarmic/ir/opt/a32_get_set_elimination_pass.cpp`, `RegisterPass`, `do_get`, `do_set` | Plages typées génériques, recouvrements partiels et barrières aux checkpoints/appels. |
| Allocation et éviction | Flycast `core/hw/sh4/dyna/ssa_regalloc.h`, `AllocSourceReg`, `AllocDestReg`, `SpillReg` ; ARMeilleure `LinearScanAllocator` | Prochain usage précalculé, rechargement après éviction, classes séparées et vraies paires x86. |
| Liens inverses | Dynarmic `backend/arm64/address_space.cpp`, `LinkBlockLinks`, `RelinkForDescriptor`, `InvalidateBasicBlocks` | Tables de liens par instance plutôt que réécriture du code partagé ; retrait avant libération. |
| Dépendances et écritures | 86Box `src/codegen/codegen_block.c`, `codegen_check_flush` | Index des pages touchées et contrôle exact des plages ; tickets gardés pendant la compilation asynchrone. |
| Compléments SSE/SSE2 et A64 | Azahar `externals/xbyak/xbyak/xbyak_mnemonic.h` et `externals/oaknut/include/oaknut/impl/mnemonics_*v8.0.inc.hpp` | Encodages ajoutés aux émetteurs RML existants, sans générateur parallèle. |

Le format de métadonnées Windows ARM64 et l’enregistrement DWARF Darwin suivent leurs protocoles système spécifiques ; ils ne sont pas attribués à l’encodeur x64 d’ARMeilleure.

## Fichiers proposés

Le document a été complété sur place, par ajouts et corrections successifs. Les sections suivantes fournissent le code proposé dans l’ordre de ses dépendances. Aucune restauration du premier socle ni modification de production n’a été effectuée pendant cette rédaction.

## 1. Plateforme et ABI

Référence : Ryubing/ARMeilleure `CodeGen/X86/CallingConvention.cs`, `CodeGen/Arm64/CallingConvention.cs` et `CodeGen/PreAllocatorCommon.cs` pour l’affectation des registres, les registres préservés et la préparation des appels. Adaptations : conservation des API des consommateurs RML, signature scalaire typée, classement Darwin des arguments étroits sur pile. Les varargs et agrégats doivent être encapsulés dans des helpers au prototype fixe, pas déduits d’un simple compteur d’arguments.

### Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Abi.cs`

Supprimer le contenu actuel du fichier et le remplacer par le code complet suivant. La correction du calcul de pile utilise le décalage d’entrée négatif de l’adresse de retour ; elle couvre notamment le cas Linux x86 où l’adresse de retour occupe 4 octets et l’alignement est de 16 octets.

```csharp
using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal readonly record struct ArgumentLocation(int Register, int StackOffset)
    {
        internal bool IsRegister => Register >= 0;
    }

    internal enum ScalarArgument : byte
    {
        Unsigned8, Signed8, Unsigned16, Signed16, Int32, Int64, Pointer, Float32, Float64
    }
    internal enum ArgumentExtension : byte { None, Zero32, Sign32 }
    internal readonly record struct TypedArgumentLocation(
        int Register, bool VectorRegister, int StackOffset, int Bytes, ArgumentExtension Extension);
    internal sealed record SignatureLayout(TypedArgumentLocation[] Arguments, int StackBytes);

    internal sealed class Abi
    {
        private readonly int[] _integerArguments;
        private readonly int[] _floatingArguments;
        internal CallingConvention Convention { get; }
        internal int PointerBytes { get; }
        internal int StackAlignment { get; }
        internal int ReturnAddressBytes { get; }
        internal int ShadowBytes { get; }
        internal ReadOnlySpan<int> IntegerArguments => _integerArguments;
        internal ReadOnlySpan<int> FloatingArguments => _floatingArguments;
        internal ulong PreservedRegisters { get; }
        internal ulong PreservedVectors { get; }
        internal int PreservedVectorBits { get; }
        internal bool CalleePopsArguments { get; }
        internal int LinkRegister { get; }
        internal ulong ReservedRegisters { get; }

        internal Abi(CallingConvention convention, int pointerBytes, int stackAlignment,
            int returnAddressBytes, int shadowBytes, int[] integerArguments, int[] floatingArguments,
            ulong preservedRegisters, ulong preservedVectors, int preservedVectorBits,
            bool calleePopsArguments = false, int linkRegister = -1, ulong reservedRegisters = 0)
        {
            if (pointerBytes is not (4 or 8) || stackAlignment <= 0 ||
                !BitOperations.IsPow2((uint)stackAlignment) || returnAddressBytes < 0 || shadowBytes < 0)
                throw new ArgumentException(AbiErrors.Description);
            Convention = convention;
            PointerBytes = pointerBytes;
            StackAlignment = stackAlignment;
            ReturnAddressBytes = returnAddressBytes;
            ShadowBytes = shadowBytes;
            _integerArguments = (int[])integerArguments.Clone();
            _floatingArguments = (int[])floatingArguments.Clone();
            PreservedRegisters = preservedRegisters;
            PreservedVectors = preservedVectors;
            PreservedVectorBits = preservedVectorBits;
            CalleePopsArguments = calleePopsArguments;
            LinkRegister = linkRegister;
            ReservedRegisters = reservedRegisters;
        }

        // Existing callers use this method only for pointer-sized integer arguments.
        internal ArgumentLocation IntegerArgument(int index)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            return index < _integerArguments.Length
                ? new(_integerArguments[index], -1)
                : new(-1, checked(ReturnAddressBytes + ShadowBytes +
                    (index - _integerArguments.Length) * PointerBytes));
        }

        internal bool IsPreserved(int register)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, 64);
            return (PreservedRegisters & (1UL << register)) != 0;
        }

        internal bool IsVolatile(int register)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, 64);
            return ((PreservedRegisters | ReservedRegisters) & (1UL << register)) == 0;
        }

        internal int CallStackBytes(int stackArguments, int bytesAlreadyConsumed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(stackArguments);
            return CallStackBytesForPayload(checked(ShadowBytes + stackArguments * PointerBytes),
                bytesAlreadyConsumed);
        }

        internal int CallStackBytesForPayload(int payloadBytes, int bytesAlreadyConsumed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(payloadBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(bytesAlreadyConsumed);
            // Entry SP = aligned caller SP - pushed return address.
            int padding = (int)((-(long)ReturnAddressBytes - bytesAlreadyConsumed - payloadBytes)
                & (StackAlignment - 1));
            return checked(payloadBytes + padding);
        }

        internal SignatureLayout Layout(ReadOnlySpan<ScalarArgument> arguments)
        {
            var locations = new TypedArgumentLocation[arguments.Length];
            int integerIndex = 0, vectorIndex = 0, stack = ShadowBytes;
            bool windowsX64 = Convention == CallingConvention.WindowsX64;
            bool x86 = PointerBytes == sizeof(uint);
            bool darwinArm64 = Convention == CallingConvention.MacOSArm64;
            for (int i = 0; i < arguments.Length; i++)
            {
                ScalarArgument argument = arguments[i];
                bool floating = argument is ScalarArgument.Float32 or ScalarArgument.Float64;
                int size = argument switch
                {
                    ScalarArgument.Unsigned8 or ScalarArgument.Signed8 => sizeof(byte),
                    ScalarArgument.Unsigned16 or ScalarArgument.Signed16 => sizeof(ushort),
                    ScalarArgument.Int32 or ScalarArgument.Float32 => sizeof(uint),
                    ScalarArgument.Int64 or ScalarArgument.Float64 => sizeof(ulong),
                    ScalarArgument.Pointer => PointerBytes,
                    _ => throw new ArgumentOutOfRangeException(nameof(arguments))
                };
                ArgumentExtension extension = argument switch
                {
                    ScalarArgument.Unsigned8 or ScalarArgument.Unsigned16 => ArgumentExtension.Zero32,
                    ScalarArgument.Signed8 or ScalarArgument.Signed16 => ArgumentExtension.Sign32,
                    _ => ArgumentExtension.None
                };
                int register = -1;
                if (!x86)
                {
                    if (windowsX64)
                    {
                        if (i < _integerArguments.Length)
                            register = floating ? _floatingArguments[i] : _integerArguments[i];
                    }
                    else if (floating)
                    {
                        if (vectorIndex < _floatingArguments.Length)
                            register = _floatingArguments[vectorIndex++];
                    }
                    else if (integerIndex < _integerArguments.Length)
                        register = _integerArguments[integerIndex++];
                }
                if (register >= 0)
                {
                    locations[i] = new(register, floating, -1, size, extension);
                    continue;
                }
                int alignment = darwinArm64 ? size : x86 ? sizeof(uint) : PointerBytes;
                int occupied = darwinArm64 ? size : Align(size, x86 ? sizeof(uint) : PointerBytes);
                stack = Align(stack, alignment);
                locations[i] = new(-1, false, checked(ReturnAddressBytes + stack), size, extension);
                stack = checked(stack + occupied);
            }
            return new(locations, Align(stack, PointerBytes));
        }

        private static int Align(int value, int alignment)
            => checked((value + alignment - 1) & -alignment);
    }

    internal static class AbiErrors
    {
        internal const string Description = "Invalid native ABI description.";
        internal const string Platform = "No native backend is available for this process ABI.";
    }
}
```

### Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Enums/Native.CallingConvention.cs`

Remplacer l’énumération existante par celle-ci. Les deux valeurs Darwin sont ajoutées à la fin, sans renuméroter les conventions déjà utilisées par les puces.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum CallingConvention
    {
        WindowsX86Cdecl, WindowsX86Stdcall, WindowsX64, WindowsArm64,
        LinuxX86Cdecl, LinuxX64SystemV, LinuxArm64,
        MacOSX64SystemV, MacOSArm64
    }
}
```

### Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Platform.cs`

Références : ARMeilleure `Translation/Compiler.cs` pour la sélection du backend et `CodeGen/*/HardwareCapabilities.cs` pour les capacités hôtes. Adaptation : conserver les émetteurs RML et exposer TryGetTarget pour que le pilote puisse rester interprété sur un hôte inconnu. Les capacités font partie de la clé du code natif partagé. Remplacer le fichier entier.

```csharp
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    [Flags]
    internal enum HostFeatures : ulong
    {
        None = 0, Sse2 = 1UL << 0, Avx2 = 1UL << 1, Fma = 1UL << 2,
        Neon = 1UL << 3, Lzcnt = 1UL << 4, Popcnt = 1UL << 5, Daz = 1UL << 6
    }

    internal readonly record struct Target(
        Architecture Architecture, CallingConvention Convention, HostFeatures Features)
    {
        internal Abi Abi => Convention switch
        {
            CallingConvention.WindowsX86Cdecl => Windows.X86.Abi,
            CallingConvention.WindowsX86Stdcall => Windows.X86.Stdcall,
            CallingConvention.WindowsX64 => Windows.X64.Abi,
            CallingConvention.WindowsArm64 => Windows.Arm64.Abi,
            CallingConvention.LinuxX86Cdecl => Linux.X86.Abi,
            CallingConvention.LinuxX64SystemV => Linux.X64.Abi,
            CallingConvention.LinuxArm64 => Linux.Arm64.Abi,
            CallingConvention.MacOSX64SystemV => MacOS.X64.Abi,
            CallingConvention.MacOSArm64 => MacOS.Arm64.Abi,
            _ => throw new PlatformNotSupportedException(AbiErrors.Platform)
        };
    }

    internal static class Platform
    {
        private static readonly Target? Detected = Detect();
        internal static bool IsSupported => Detected.HasValue;
        internal static Target Current => Detected ?? throw new PlatformNotSupportedException(AbiErrors.Platform);
        internal static Architecture Architecture => Current.Architecture;
        internal static CallingConvention CallingConvention => Current.Convention;
        internal static Abi Abi => Current.Abi;
        internal static bool TryGetTarget(out Target target)
        {
            target = Detected.GetValueOrDefault();
            return Detected.HasValue;
        }

        private static Target? Detect()
        {
            Architecture? architecture = RuntimeInformation.ProcessArchitecture switch
            {
                System.Runtime.InteropServices.Architecture.X86 => Native.Architecture.X86,
                System.Runtime.InteropServices.Architecture.X64 => Native.Architecture.X64,
                System.Runtime.InteropServices.Architecture.Arm64 => Native.Architecture.Arm64,
                _ => null
            };
            if (!architecture.HasValue) return null;
            CallingConvention? convention;
            if (OperatingSystem.IsWindows())
                convention = architecture.Value switch
                {
                    Native.Architecture.X86 => Native.CallingConvention.WindowsX86Cdecl,
                    Native.Architecture.X64 => Native.CallingConvention.WindowsX64,
                    Native.Architecture.Arm64 => Native.CallingConvention.WindowsArm64,
                    _ => null
                };
            else if (OperatingSystem.IsLinux())
                convention = architecture.Value switch
                {
                    Native.Architecture.X86 => Native.CallingConvention.LinuxX86Cdecl,
                    Native.Architecture.X64 => Native.CallingConvention.LinuxX64SystemV,
                    Native.Architecture.Arm64 => Native.CallingConvention.LinuxArm64,
                    _ => null
                };
            else if (OperatingSystem.IsMacOS())
                convention = architecture.Value switch
                {
                    Native.Architecture.X64 => Native.CallingConvention.MacOSX64SystemV,
                    Native.Architecture.Arm64 => Native.CallingConvention.MacOSArm64,
                    _ => null
                };
            else return null;
            if (!convention.HasValue) return null;
            HostFeatures features = HostFeatures.None;
            if (Sse2.IsSupported) features |= HostFeatures.Sse2;
            if (Avx2.IsSupported) features |= HostFeatures.Avx2;
            if (Fma.IsSupported) features |= HostFeatures.Fma;
            if (AdvSimd.IsSupported) features |= HostFeatures.Neon;
            if (Lzcnt.IsSupported) features |= HostFeatures.Lzcnt;
            if (Popcnt.IsSupported) features |= HostFeatures.Popcnt;
            var target = new Target(architecture.Value, convention.Value, features);
            if (TryReadMxcsrMask(target, out uint mask) &&
                (mask & FloatingConstants.MxcsrDenormalsZero) != 0)
                features |= HostFeatures.Daz;
            return new(architecture.Value, convention.Value, features);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.X64.Abi.cs`

Référence : branche SystemV de ARMeilleure `CodeGen/X86/CallingConvention.cs`. Les identifiants sont ceux des registres matériels des émetteurs RML ; cette déclaration concerne les prototypes scalaires fixes.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class MacOS
{
    internal static partial class X64
    {
        internal static Native.Abi Abi { get; } = new(
            Native.CallingConvention.MacOSX64SystemV,
            pointerBytes: 8, stackAlignment: 16, returnAddressBytes: 8, shadowBytes: 0,
            integerArguments: [7, 6, 2, 1, 8, 9],
            floatingArguments: [0, 1, 2, 3, 4, 5, 6, 7],
            preservedRegisters: 0xf038UL, preservedVectors: 0, preservedVectorBits: 0);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.Arm64.Abi.cs`

Référence : ARMeilleure `CodeGen/Arm64/CallingConvention.cs` pour X19–X28, D8–D15 et les registres réservés. Particularités Darwin : le nouveau Native.Abi.Layout utilise la taille naturelle des arguments débordant sur la pile et renseigne les extensions des arguments étroits. Ne pas utiliser IntegerArgument pour classifier un mélange arbitraire de types.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class MacOS
{
    internal static partial class Arm64
    {
        internal static Native.Abi Abi { get; } = new(
            Native.CallingConvention.MacOSArm64,
            pointerBytes: 8, stackAlignment: 16, returnAddressBytes: 0, shadowBytes: 0,
            integerArguments: [0, 1, 2, 3, 4, 5, 6, 7],
            floatingArguments: [0, 1, 2, 3, 4, 5, 6, 7],
            preservedRegisters: 0xbff80000UL, preservedVectors: 0xff00UL,
            preservedVectorBits: 64, linkRegister: 30, reservedRegisters: 1UL << 18);
    }
}
```

## 2. Mémoire exécutable, arènes et publication

Le code est partagé par arène. Les allocations de blocs sont des sous-plages alignées ; elles ne déclenchent pas un VirtualAlloc/mmap par bloc. Sous Windows/Linux, les vues d’écriture et d’exécution sont distinctes et désignent le même stockage, selon le mécanisme de mémoire partagée étudié dans Ryubing `Ryujinx.Memory/MemoryManagementWindows.cs` et `MemoryManagementUnix.cs`. Sous macOS, la copie respecte le mécanisme natif JIT décrit dans `ARMeilleure/Native/macos_jit_support/support.c` et l’allocation JIT de DuckStation `common/memmap.cpp`.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Code.Mapping.Constants.cs`

Constantes d’API utilisées par les fournisseurs de mémoire partagée étudiés dans Ryubing et DuckStation. La protection maximale du stockage Windows ne signifie pas que les deux vues sont RWX : les vues créées sont respectivement RW et RX.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class MappingConstants
    {
        internal const string WindowsLibrary = "kernel32.dll";
        internal const string LibC = "libc";
        internal const string LibGcc = "libgcc_s.so.1";
        internal const string DarwinLibrary = "/usr/lib/libSystem.B.dylib";
        internal const string MacLibrary = "retromedialab.chips.dynarec.macos";
        internal const string RegionName = "RML.NativeCode";
        internal static readonly nint AnonymousFile = -1;
        internal static readonly nint InvalidMap = -1;
        internal const uint WindowsMaximumProtection = 0x40;
        internal const uint WindowsReadWriteView = 0x0004 | 0x0002;
        internal const uint WindowsReadExecuteView = 0x0004 | 0x0020;
        internal const uint LinuxCloseOnExec = 0x0001;
        internal const int UnixReadWrite = 0x01 | 0x02;
        internal const int UnixReadExecute = 0x01 | 0x04;
        internal const int UnixShared = 0x01;
        internal const int CodeAlignment = 16;
        internal const int DefaultArenaBytes = 16 * 1024 * 1024;
        internal const int Arm64InstructionBytes = sizeof(uint);
    }
    internal static class MappingErrors
    {
        internal const string NullAddress = "A native code mapping cannot use the null address.";
        internal const string Unavailable = "Native compilation is unavailable for this execution.";
        internal const string Unwind = "Invalid native frame description.";
        internal const string FloatingControl = "Invalid native floating-point execution control.";
        internal const string PoolBusy = "Executable arena capacity cannot change while allocations are live.";
        internal const string Full = "The executable code arena is full.";
        internal const string Published = "Published native code is immutable.";
        internal const string Relocation = "Native code relocation is outside its supported range.";
        internal const string Allocation = "Invalid executable arena allocation.";
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Mapping.cs`

Remplace l’utilisation d’une allocation exécutable individuelle par bloc dans le nouveau moteur. Les anciens consommateurs d’ExecutableMemory sont conservés jusqu’à leur raccordement explicite ; ils ne sont pas présentés comme utilisant déjà les arènes. L’arène n’est libérée qu’après ses allocations et leurs tables de désenroulement.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    // One mapping owns an arena, not one allocation per translated block.
    internal abstract class CodeMapping : SafeHandle
    {
        private readonly PendingReleases.Record _release;
        internal int Length { get; }
        public override bool IsInvalid => handle == 0 || handle == -1;
        internal nint ExecutableAddress
        {
            get { ObjectDisposedException.ThrowIf(IsClosed, this); return handle; }
        }
        protected CodeMapping(int length) : base(0, true)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            Length = length;
            _release = new PendingReleases.Record(TryReleaseResources);
        }

        internal void Write(int offset, ReadOnlySpan<byte> code)
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (offset < 0 || offset > Length || code.Length > Length - offset)
                throw new ArgumentOutOfRangeException(nameof(offset));
            if (code.IsEmpty) return;
            bool borrowed = false;
            try
            {
                DangerousAddRef(ref borrowed);
                Copy(offset, code);
                Synchronize(offset, code.Length);
                Thread.MemoryBarrier();
            }
            finally { if (borrowed) DangerousRelease(); }
        }

        protected abstract void Copy(int offset, ReadOnlySpan<byte> code);
        protected abstract void Synchronize(int offset, int length);
        protected abstract bool TryReleaseResources();
        protected sealed override bool ReleaseHandle() => PendingReleases.ReleaseOrQueue(_release);
        protected void AbortConstruction() => PendingReleases.ReleaseOrQueue(_release);

        internal static CodeMapping Create(int length)
        {
            if (OperatingSystem.IsWindows()) return new Windows.CodeMapping(length);
            if (OperatingSystem.IsLinux()) return new Linux.CodeMapping(length);
            if (OperatingSystem.IsMacOS()) return new MacOS.CodeMapping(length);
            throw new PlatformNotSupportedException(AbiErrors.Platform);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.Code.Mapping.cs`

Référence : Ryubing `Ryujinx.Memory/MemoryManagementWindows.cs`, `CreateSharedMemory`, `MapView`. Adaptation au code natif RML : stockage partagé entre une vue RW et une vue RX, avec synchronisation du cache d’instructions avant publication. Le handle de mapping et chaque vue sont libérés séparément, y compris si le constructeur échoue.

```csharp
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Windows
{
    internal sealed unsafe class CodeMapping : Native.CodeMapping
    {
        private nint _mapping;
        private nint _writable;
        private nint _executable;

        internal CodeMapping(int length) : base(length)
        {
            bool complete = false;
            nint executable = 0;
            try
            {
                _mapping = CreateFileMappingW(Native.MappingConstants.AnonymousFile, 0,
                    Native.MappingConstants.WindowsMaximumProtection, 0, (uint)length, 0);
                if (_mapping == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                _writable = MapViewOfFile(_mapping, Native.MappingConstants.WindowsReadWriteView,
                    0, 0, (nuint)length);
                if (_writable == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                executable = MapViewOfFile(_mapping, Native.MappingConstants.WindowsReadExecuteView,
                    0, 0, (nuint)length);
                if (executable == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                _executable = executable;
                SetHandle(executable);
                complete = true;
            }
            finally
            {
                if (!complete) AbortConstruction();
            }
        }

        protected override void Copy(int offset, ReadOnlySpan<byte> code)
            => code.CopyTo(new Span<byte>((void*)(_writable + offset), code.Length));

        protected override void Synchronize(int offset, int length)
        {
            if (length != 0 && !FlushInstructionCache(GetCurrentProcess(), handle + offset, (nuint)length))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        protected override bool TryReleaseResources()
        {
            bool complete = true;
            if (_executable != 0)
            {
                if (UnmapViewOfFile(_executable)) _executable = 0;
                else complete = false;
            }
            if (_writable != 0)
            {
                if (UnmapViewOfFile(_writable)) _writable = 0;
                else complete = false;
            }
            if (_mapping != 0)
            {
                if (CloseHandle(_mapping)) _mapping = 0;
                else complete = false;
            }
            return complete;
        }

        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint CreateFileMappingW(nint file, nint attributes, uint protection,
            uint maximumHigh, uint maximumLow, nint name);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint MapViewOfFile(nint mapping, uint access, uint offsetHigh,
            uint offsetLow, nuint bytes);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnmapViewOfFile(nint address);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
        [DllImport(Native.MappingConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FlushInstructionCache(nint process, nint address, nuint bytes);
        [DllImport(Native.MappingConstants.WindowsLibrary)]
        private static extern nint GetCurrentProcess();
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.Code.Mapping.cs`

Références : DuckStation `common/memmap.cpp` pour memfd_create et la mémoire partagée ; Ryubing `Ryujinx.Memory/MemoryManagementUnix.cs` pour les vues partagées. Adaptation : deux adresses différentes pour RW et RX, fermeture immédiate du descripteur après les mappings, et nettoyage de tout mapping partiellement créé. Les relocations utilisent toujours l’adresse RX finale, jamais l’adresse RW. L’export __clear_cache reprend le fournisseur Linux ARM64 déjà utilisé dans RML.

```csharp
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Linux
{
    internal sealed unsafe class CodeMapping : Native.CodeMapping
    {
        private nint _writable = Native.MappingConstants.InvalidMap;
        private nint _executable = Native.MappingConstants.InvalidMap;
        internal CodeMapping(int length) : base(length)
        {
            int descriptor = -1;
            nint executable = Native.MappingConstants.InvalidMap;
            bool complete = false;
            try
            {
                descriptor = MemfdCreate(Native.MappingConstants.RegionName,
                    Native.MappingConstants.LinuxCloseOnExec);
                if (descriptor < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
                if (Truncate(descriptor, length) != 0)
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                _writable = Map(0, (nuint)length, Native.MappingConstants.UnixReadWrite,
                    Native.MappingConstants.UnixShared, descriptor, 0);
                if (_writable == Native.MappingConstants.InvalidMap)
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                executable = Map(0, (nuint)length, Native.MappingConstants.UnixReadExecute,
                    Native.MappingConstants.UnixShared, descriptor, 0);
                _executable = executable;
                if (executable == Native.MappingConstants.InvalidMap)
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                if (executable == 0 || _writable == 0)
                    throw new InvalidOperationException(Native.MappingErrors.NullAddress);
                SetHandle(executable);
                complete = true;
            }
            finally
            {
                if (descriptor >= 0) Close(descriptor);
                if (!complete) AbortConstruction();
            }
        }

        protected override void Copy(int offset, ReadOnlySpan<byte> code)
            => code.CopyTo(new Span<byte>((void*)(_writable + offset), code.Length));

        protected override void Synchronize(int offset, int length)
        {
            if (length != 0 && RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64)
            {
                ClearCache(_writable + offset, _writable + offset + length);
                ClearCache(handle + offset, handle + offset + length);
            }
        }

        protected override bool TryReleaseResources()
        {
            bool complete = true;
            if (_executable != Native.MappingConstants.InvalidMap)
            {
                if (Unmap(_executable, (nuint)Length) == 0) _executable = Native.MappingConstants.InvalidMap;
                else complete = false;
            }
            if (_writable != Native.MappingConstants.InvalidMap)
            {
                if (Unmap(_writable, (nuint)Length) == 0) _writable = Native.MappingConstants.InvalidMap;
                else complete = false;
            }
            return complete;
        }

        [DllImport(Native.MappingConstants.LibC, EntryPoint = "memfd_create", SetLastError = true)]
        private static extern int MemfdCreate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint flags);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "ftruncate", SetLastError = true)]
        private static extern int Truncate(int descriptor, nint length);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "mmap", SetLastError = true)]
        private static extern nint Map(nint address, nuint bytes, int protection, int flags,
            int descriptor, nint offset);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "munmap", SetLastError = true)]
        private static extern int Unmap(nint address, nuint bytes);
        [DllImport(Native.MappingConstants.LibC, EntryPoint = "close", SetLastError = true)]
        private static extern int Close(int descriptor);
        [DllImport(Native.MappingConstants.LibGcc, EntryPoint = "__clear_cache")]
        private static extern void ClearCache(nint begin, nint end);
    }
}
```

La synchronisation Linux reprend le rôle de `__builtin___clear_cache` dans DuckStation `src/common/memmap.cpp` et PCSX2 `common/Linux/LnxHostSys.cpp`. Adaptation au double mapping : nettoyer la vue écrite avant de synchroniser la vue exécutée. Ces appels restent sur le chemin froid de publication ; ils ne sont pas ajoutés aux entrées de blocs.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.Code.Mapping.cs`

Référence : Ryubing `ARMeilleure/Native/macos_jit_support/support.c`, fonction armeilleure_jit_memcpy, pour entourer memcpy par les protections JIT et synchroniser le cache d’instructions. Adaptation : la bibliothèque possède une arène entière et des copies par sous-plage ; le C# ne revient pas entre désactivation et réactivation de la protection. Les droits de signature restent ceux du processus hôte macOS.

```csharp
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class MacOS
{
    internal sealed unsafe class CodeMapping : Native.CodeMapping
    {
        private readonly nint _region;
        internal CodeMapping(int length) : base(length)
        {
            _region = CreateRegion(length, out nint executable, out int error);
            if (_region == 0) throw new Win32Exception(error);
            if (executable == 0)
            {
                AbortConstruction();
                throw new InvalidOperationException(Native.MappingErrors.NullAddress);
            }
            SetHandle(executable);
        }

        protected override void Copy(int offset, ReadOnlySpan<byte> code)
        {
            fixed (byte* source = code)
            {
                int error = WriteRegion(_region, offset, source, code.Length);
                if (error != 0) throw new Win32Exception(error);
            }
        }

        // The native copy restores write protection and flushes the I-cache.
        protected override void Synchronize(int offset, int length) { }
        protected override bool TryReleaseResources() => DestroyRegion(_region) == 0;

        [DllImport(Native.MappingConstants.MacLibrary, EntryPoint = "rml_jit_region_create",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern nint CreateRegion(int bytes, out nint executable, out int error);
        [DllImport(Native.MappingConstants.MacLibrary, EntryPoint = "rml_jit_region_write",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int WriteRegion(nint region, int offset, byte* source, int bytes);
        [DllImport(Native.MappingConstants.MacLibrary, EntryPoint = "rml_jit_region_destroy",
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int DestroyRegion(nint region);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.h`

Contrat privé du pont natif. L’arène est possédée par le pool commun ; ce fichier ne contient ni CPU invité, ni décodeur, ni format de média.

```c
#ifndef RML_JIT_MAPPING_H
#define RML_JIT_MAPPING_H

#include <stddef.h>
#include <stdint.h>
#include <pthread.h>
#include <sys/mman.h>
#include <mach/mach.h>
#include <mach/mach_vm.h>

#define RML_JIT_EXPORT __attribute__((visibility("default")))
#define RML_JIT_RWX (PROT_READ | PROT_WRITE | PROT_EXEC)
#define RML_JIT_FLAGS (MAP_PRIVATE | MAP_ANON | MAP_JIT)

typedef struct rml_jit_region {
    unsigned char *address;
    size_t bytes;
} rml_jit_region;

RML_JIT_EXPORT void *rml_jit_region_create(int bytes, void **address, int *error);
RML_JIT_EXPORT int rml_jit_region_write(void *region, int offset, const void *source, int bytes);
RML_JIT_EXPORT int rml_jit_region_destroy(void *region);

#endif
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.c`

Référence : DuckStation `MemMap::AllocateJITMemoryAt` pour la distinction Mach VM Intel / MAP_JIT ARM64. Adaptation : un pool commun par processus, refus explicite d’une seconde arène indépendante pour ne jamais renvoyer le même stockage à deux allocateurs différents. La copie et la destruction ci-dessous terminent le pont natif. La protection est rétablie avant de revenir au C# ; les sous-allocations de blocs restent dans le pool commun et ne sont pas arrondies à une page chacune. Les erreurs Mach d’allocation/protection sont classées ENOMEM/EACCES ; elles ne sont pas présentées comme des errno Mach exacts.

```c
#define _DARWIN_C_SOURCE 1
#include <errno.h>
#include <stdlib.h>
#include <string.h>
#include <libkern/OSCacheControl.h>
#include "Native.Jit.Mapping.h"

static pthread_mutex_t region_gate = PTHREAD_MUTEX_INITIALIZER;
static rml_jit_region *active_region;

RML_JIT_EXPORT void *rml_jit_region_create(int bytes, void **address, int *error)
{
    if (address == NULL || error == NULL) return NULL;
    *address = NULL;
    *error = 0;
    if (bytes <= 0) { *error = EINVAL; return NULL; }
    pthread_mutex_lock(&region_gate);
    if (active_region != NULL) {
        *error = EBUSY;
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    rml_jit_region *region = calloc(1, sizeof(*region));
    if (region == NULL) {
        *error = ENOMEM;
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
#if defined(__aarch64__) || defined(__arm64__)
    void *base = mmap(NULL, (size_t)bytes, RML_JIT_RWX, RML_JIT_FLAGS, -1, 0);
    if (base == MAP_FAILED) {
        *error = errno;
        free(region);
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    if (!pthread_jit_write_protect_supported_np()) {
        munmap(base, (size_t)bytes);
        free(region);
        *error = ENOTSUP;
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    pthread_jit_write_protect_np(1);
#else
    mach_vm_address_t allocated = 0;
    kern_return_t result = mach_vm_allocate(mach_task_self(), &allocated,
        (mach_vm_size_t)bytes, VM_FLAGS_ANYWHERE);
    if (result != KERN_SUCCESS) {
        *error = ENOMEM;
        free(region);
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    result = mach_vm_protect(mach_task_self(), allocated, (mach_vm_size_t)bytes,
        FALSE, VM_PROT_READ | VM_PROT_WRITE | VM_PROT_EXECUTE);
    if (result != KERN_SUCCESS) {
        mach_vm_deallocate(mach_task_self(), allocated, (mach_vm_size_t)bytes);
        *error = EACCES;
        free(region);
        pthread_mutex_unlock(&region_gate);
        return NULL;
    }
    void *base = (void *)(uintptr_t)allocated;
#endif
    region->address = base;
    region->bytes = (size_t)bytes;
    active_region = region;
    *address = base;
    pthread_mutex_unlock(&region_gate);
    return region;
}

RML_JIT_EXPORT int rml_jit_region_write(void *opaque, int offset, const void *source, int bytes)
{
    if (opaque == NULL || offset < 0 || bytes < 0 || (bytes != 0 && source == NULL)) return EINVAL;
    pthread_mutex_lock(&region_gate);
    rml_jit_region *region = opaque;
    if (region != active_region || (size_t)offset > region->bytes ||
        (size_t)bytes > region->bytes - (size_t)offset) {
        pthread_mutex_unlock(&region_gate);
        return EINVAL;
    }
    if (bytes != 0) {
#if defined(__aarch64__) || defined(__arm64__)
        pthread_jit_write_protect_np(0);
#endif
        memcpy(region->address + (size_t)offset, source, (size_t)bytes);
#if defined(__aarch64__) || defined(__arm64__)
        pthread_jit_write_protect_np(1);
#endif
        sys_icache_invalidate(region->address + (size_t)offset, (size_t)bytes);
    }
    pthread_mutex_unlock(&region_gate);
    return 0;
}

RML_JIT_EXPORT int rml_jit_region_destroy(void *opaque)
{
    if (opaque == NULL) return 0;
    pthread_mutex_lock(&region_gate);
    rml_jit_region *region = opaque;
    if (region != active_region) {
        pthread_mutex_unlock(&region_gate);
        return EINVAL;
    }
#if defined(__aarch64__) || defined(__arm64__)
    int error = munmap(region->address, region->bytes) == 0 ? 0 : errno;
#else
    kern_return_t result = mach_vm_deallocate(mach_task_self(),
        (mach_vm_address_t)(uintptr_t)region->address, (mach_vm_size_t)region->bytes);
    int error = result == KERN_SUCCESS ? 0 : EIO;
#endif
    if (error == 0) {
        active_region = NULL;
        free(region);
    }
    pthread_mutex_unlock(&region_gate);
    return error;
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Region.Allocator.cs`

Référence de l’algorithme : Ryubing `src/ARMeilleure/Translation/Cache/CacheMemoryAllocator.cs`, méthodes Allocate et Insert. Portage de la recherche first-fit, du découpage et de la fusion par ordre d’adresse. Adaptations : une seule arène native partagée, calculs checked et rejet des libérations qui se recouvrent. La recherche est sur le chemin froid de publication, jamais à chaque instruction ou bloc exécuté.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    // Cold path. The owning arena serializes access to this allocator.
    internal sealed class RegionAllocator
    {
        private readonly record struct FreeBlock(int Offset, int Size) : IComparable<FreeBlock>
        {
            public int CompareTo(FreeBlock other) => Offset.CompareTo(other.Offset);
        }
        private readonly int _capacity;
        private readonly List<FreeBlock> _blocks = [];

        internal RegionAllocator(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            _capacity = capacity;
            _blocks.Add(new(0, capacity));
        }

        internal int Allocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            for (int i = 0; i < _blocks.Count; i++)
            {
                FreeBlock block = _blocks[i];
                if (block.Size < bytes) continue;
                if (block.Size == bytes) _blocks.RemoveAt(i);
                else _blocks[i] = new(checked(block.Offset + bytes), block.Size - bytes);
                return block.Offset;
            }
            return -1;
        }

        internal void Free(int offset, int bytes)
        {
            if (offset < 0 || bytes <= 0 || offset > _capacity || bytes > _capacity - offset)
                throw new ArgumentOutOfRangeException(nameof(offset));
            var block = new FreeBlock(offset, bytes);
            int index = _blocks.BinarySearch(block);
            if (index >= 0) throw new InvalidOperationException(MappingErrors.Allocation);
            index = ~index;
            int end = checked(offset + bytes);
            if (index < _blocks.Count && end > _blocks[index].Offset)
                throw new InvalidOperationException(MappingErrors.Allocation);
            if (index > 0 && _blocks[index - 1].Offset + _blocks[index - 1].Size > offset)
                throw new InvalidOperationException(MappingErrors.Allocation);
            if (index < _blocks.Count && end == _blocks[index].Offset)
            {
                block = new(block.Offset, checked(block.Size + _blocks[index].Size));
                _blocks.RemoveAt(index);
            }
            if (index > 0)
            {
                FreeBlock previous = _blocks[index - 1];
                if (previous.Offset + previous.Size == block.Offset)
                {
                    block = new(previous.Offset, checked(previous.Size + block.Size));
                    _blocks.RemoveAt(--index);
                }
            }
            _blocks.Insert(index, block);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Pool.cs`

Référence : ARMeilleure `JitCache.Allocate/Map/Unmap` et `CacheMemoryAllocator`. Adaptation : pool unique nécessaire à la région JIT macOS, sous-plages de 16 octets, publication immuable, et destruction de la région à la dernière allocation. Allocation ne possède pas de finaliseur indépendant : le propriétaire du code doit d’abord retirer ses métadonnées de désenroulement, puis restituer la plage. L’ordre ne doit pas être inversé par les finaliseurs. La file PendingReleases est utilisée sur les chemins froids et fournie ci-après.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class CodePool
    {
        private static readonly object Gate = new();
        private static int _capacity = MappingConstants.DefaultArenaBytes;
        private static CodeMapping? _mapping;
        private static RegionAllocator? _allocator;
        private static int _active;

        internal static void Configure(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            int page = Environment.SystemPageSize;
            int aligned = checked((capacity + page - 1) / page * page);
            lock (Gate)
            {
                if (_active != 0) throw new InvalidOperationException(MappingErrors.PoolBusy);
                _capacity = aligned;
            }
        }

        internal static Allocation Allocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            int aligned = checked((bytes + MappingConstants.CodeAlignment - 1)
                & -MappingConstants.CodeAlignment);
            PendingReleases.Drain();
            lock (Gate)
            {
                if (_mapping is null)
                {
                    var allocator = new RegionAllocator(_capacity);
                    var mapping = CodeMapping.Create(_capacity);
                    _allocator = allocator;
                    _mapping = mapping;
                }
                int offset = _allocator!.Allocate(aligned);
                if (offset < 0)
                {
                    if (_active == 0) CloseMapping();
                    throw new OutOfMemoryException(MappingErrors.Full);
                }
                try
                {
                    var allocation = new Allocation(_mapping, offset, bytes, aligned);
                    _active = checked(_active + 1);
                    return allocation;
                }
                catch
                {
                    _allocator.Free(offset, aligned);
                    if (_active == 0) CloseMapping();
                    throw;
                }
            }
        }

        private static void Return(CodeMapping mapping, int offset, int reserved)
        {
            lock (Gate)
            {
                if (!ReferenceEquals(mapping, _mapping) || _active <= 0)
                    throw new InvalidOperationException(MappingErrors.Allocation);
                _allocator!.Free(offset, reserved);
                if (--_active == 0) CloseMapping();
            }
        }

        private static void CloseMapping()
        {
            CodeMapping? mapping = _mapping;
            _mapping = null;
            _allocator = null;
            mapping?.Dispose();
        }

        internal sealed class Allocation : IDisposable
        {
            private readonly object _gate = new();
            private readonly CodeMapping _mapping;
            private readonly int _offset;
            private readonly int _reserved;
            private bool _published;
            private bool _disposed;
            internal int Length { get; }
            internal nint Address
            {
                get
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    return _mapping.ExecutableAddress + _offset;
                }
            }

            internal Allocation(CodeMapping mapping, int offset, int length, int reserved)
            {
                _mapping = mapping;
                _offset = offset;
                Length = length;
                _reserved = reserved;
            }

            internal void Publish(ReadOnlySpan<byte> finalCode)
            {
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    if (_published) throw new InvalidOperationException(MappingErrors.Published);
                    if (finalCode.Length != Length) throw new ArgumentException(MappingErrors.Allocation);
                    _mapping.Write(_offset, finalCode);
                    _published = true;
                }
            }

            public void Dispose()
            {
                lock (_gate)
                {
                    if (_disposed) return;
                    _disposed = true;
                    Return(_mapping, _offset, _reserved);
                }
            }
        }
    }
}
```

### Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.ExecutableMemory.cs`

Ancien passage supprimé : allocation directe de `Windows.ExecutableMemory` ou `Linux.ExecutableMemory`, puis protection de chaque allocation séparément. Le remplacement complet conserve `SafeHandle`, `Address`, `Length`, `IsExecutable`, `Write` et `Publish` utilisés par `X64.CodeBuffer`, le compilateur ARM26 existant et le runtime DSP du SCU. Il réutilise le même `CodePool` que le nouveau moteur, y compris sur macOS.

Le tampon managé n’existe que pendant la construction de code ancien. Il permet de conserver les écritures successives avant publication sans ouvrir une page exécutable pendant un appel managé sur macOS. Le nouveau chemin `CodeOwner.Publish(MachineImage)` fournit directement son image et n’ajoute pas ce tampon de construction.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal sealed class ExecutableMemory : SafeHandle, IExecutableMemory
    {
        private readonly object _gate = new();
        private readonly CodePool.Allocation _allocation;
        private byte[] _construction;
        private bool _publicationStarted;
        private bool _executable;
        public int Length { get; }
        public override bool IsInvalid => handle == 0;
        public nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                return handle;
            }
        }
        public bool IsExecutable
        {
            get
            {
                lock (_gate)
                    return !IsClosed && _executable;
            }
        }

        private ExecutableMemory(int length) : base(0, ownsHandle: true)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            Length = length;
            _construction = new byte[length];
            _allocation = CodePool.Allocate(length);
            SetHandle(_allocation.Address);
        }
        internal static ExecutableMemory Allocate(int length)
        {
            try
            {
                return new ExecutableMemory(length);
            }
            catch (Exception exception) when (TryClassifyUnavailable(exception, out _))
            {
                // Existing callers already handle this refusal family.
                // The original resource/library failure remains in InnerException.
                throw new PlatformNotSupportedException(MappingErrors.Unavailable, exception);
            }
        }

        public void Write(int offset, ReadOnlySpan<byte> bytes)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                if (_publicationStarted)
                    throw new InvalidOperationException(MappingErrors.Published);
                if (offset < 0 || offset > Length || bytes.Length > Length - offset)
                    throw new ArgumentOutOfRangeException(nameof(offset));
                bool borrowed = false;
                try
                {
                    DangerousAddRef(ref borrowed);
                    bytes.CopyTo(_construction.AsSpan(offset));
                }
                finally
                {
                    if (borrowed)
                        DangerousRelease();
                }
            }
        }
        public void Publish()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                if (_executable)
                    return;
                bool borrowed = false;
                try
                {
                    DangerousAddRef(ref borrowed);
                    _publicationStarted = true;
                    _allocation.Publish(_construction);
                    _executable = true;
                    _construction = [];
                }
                finally
                {
                    if (borrowed)
                        DangerousRelease();
                }
            }
        }
        protected override bool ReleaseHandle()
        {
            try
            {
                _allocation.Dispose();
                return true;
            }
            finally
            {
                _construction = [];
                handle = 0;
            }
        }
    }
}
```

Les consommateurs ARM26 existants traitent déjà `PlatformNotSupportedException`, `Win32Exception`, `DllNotFoundException` et `EntryPointNotFoundException`. La fabrique conserve ce refus contrôlé pour les indisponibilités reconnues de l’arène ; elle ne convertit pas une erreur d’argument ou de structure. Le nouveau moteur utilise directement les classifications détaillées de `CodeOwner` et ne passe pas par cette adaptation.

Les utilisateurs d’un pointeur exécutable conservent leur bail de `SafeHandle` pendant son utilisation. Le maintien de cette règle protège aussi les tables de pile existantes : leur enregistrement possède déjà sa référence de mémoire jusqu’au désenregistrement. La classe ne reprend pas cette responsabilité une seconde fois.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Constants/X64.CodeBuffer.Constants.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal static class CodeBufferConstants
    {
        internal const byte UnwindVersion = 1;
        internal const int UnwindHeaderBytes = 4;
        internal const int UnwindSlotBytes = 2;
        internal const int UnwindAlignment = sizeof(uint);
        internal const int RuntimeFunctionBytes = 3 * sizeof(uint);
        internal const string UnwindDescription = "Expected aligned Windows x64 UNWIND_INFO v1 without a frame register or handlers.";
    }
}
```

### Modifier `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.CodeBuffer.cs`

Remplacer uniquement la surcharge complète `Create(ReadOnlySpan<byte> code, ReadOnlySpan<byte> unwindInfo)`. Supprimer son écriture `uint* entry = (uint*)table; entry[0] = ...` : `Address` identifie désormais la vue RX, pas un tampon de construction modifiable. Les autres méthodes du fichier sont conservées.

```csharp
        public static unsafe X64.CodeBuffer Create(ReadOnlySpan<byte> code, ReadOnlySpan<byte> unwindInfo)
        {
            if (!OperatingSystem.IsWindows() ||
                RuntimeInformation.ProcessArchitecture != System.Runtime.InteropServices.Architecture.X64)
                throw new PlatformNotSupportedException(Native.AbiErrors.Platform);
            if (code.IsEmpty)
                throw new ArgumentException(Native.MappingErrors.Allocation, nameof(code));
            int alignment = CodeBufferConstants.UnwindAlignment;
            if (!unwindInfo.IsEmpty &&
                (unwindInfo.Length < CodeBufferConstants.UnwindHeaderBytes ||
                 unwindInfo[0] != CodeBufferConstants.UnwindVersion ||
                 unwindInfo[1] > code.Length || unwindInfo[3] != 0 ||
                 unwindInfo.Length != ((CodeBufferConstants.UnwindHeaderBytes +
                    unwindInfo[2] * CodeBufferConstants.UnwindSlotBytes + alignment - 1) & ~(alignment - 1))))
                throw new ArgumentException(CodeBufferConstants.UnwindDescription, nameof(unwindInfo));
            RetryPendingReleases();
            var buffer = new X64.CodeBuffer(code.Length);
            int unwindOffset = checked((code.Length + alignment - 1) & ~(alignment - 1));
            int tableOffset = checked(unwindOffset + unwindInfo.Length);
            int size = unwindInfo.IsEmpty ? code.Length
                : checked(tableOffset + CodeBufferConstants.RuntimeFunctionBytes);
            bool published = false;
            try
            {
                buffer._allocation = Native.ExecutableMemory.Allocate(size);
                buffer.SetHandle(buffer._allocation.Address);
                buffer._allocation.DangerousAddRef(ref buffer._allocationLease);
                buffer._allocation.Write(0, code);
                nint table = 0;
                if (!unwindInfo.IsEmpty)
                {
                    buffer._allocation.Write(unwindOffset, unwindInfo);
                    Span<byte> entry = stackalloc byte[CodeBufferConstants.RuntimeFunctionBytes];
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(entry, 0);
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(
                        entry.Slice(sizeof(uint)), checked((uint)code.Length));
                    System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(
                        entry.Slice(2 * sizeof(uint)), checked((uint)unwindOffset));
                    buffer._allocation.Write(tableOffset, entry);
                    table = buffer.handle + tableOffset;
                }
                buffer._allocation.Publish();
                if (table != 0)
                {
                    Windows.Unwind.Register(table, buffer.handle);
                    buffer._functionTable = table;
                }
                buffer._entry = Marshal.GetDelegateForFunctionPointer<Entry>(buffer.handle);
                published = true;
                return buffer;
            }
            finally
            {
                if (!published)
                    buffer.Dispose();
            }
        }
```

Les imports `System.Runtime.InteropServices` déjà présents sont conservés. Le remplacement ne transforme pas cette ancienne API Windows x64 en trampoline multiplateforme : le nouveau moteur utilise `BuildEntry`, `CodeOwner` et le backend correspondant à la cible. Il conserve ici le contrat des consommateurs existants en unifiant effectivement leur mémoire native.

### Supprimer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.ExecutableMemory.cs`

Supprimer entièrement cette ancienne sous-classe : elle n’est plus construite. La création, la publication et la libération Windows appartiennent à `Windows.Code.Mapping.cs`.

### Supprimer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.ExecutableMemory.cs`

Supprimer entièrement cette ancienne sous-classe : elle n’est plus construite. La création, la publication et la libération Linux appartiennent à `Linux.Code.Mapping.cs`.

`Interfaces/Native.ExecutableMemory.Interface.cs` est conservé sans modification. Les recherches des consommateurs actuels ne montrent aucune construction directe des deux sous-classes en dehors de l’ancienne fabrique remplacée.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Pending.Releases.cs`

Référence RML existante : `X64.CodeBuffer.ReleaseHandle`, `TryReleaseAllocation` et `RetryPendingReleases`. Le même ordre de propriété est généralisé aux ressources du nouveau moteur : conserver une racine forte après un retrait refusé, puis réessayer sur un chemin froid. Le Record est préalloué ; une libération refusée depuis un finaliseur ne crée pas une nouvelle structure de file. Un échec de retrait des tables OS ne libère jamais le code encore référencé.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class PendingReleases
    {
        internal sealed class Record(Func<bool> release)
        {
            private readonly object _gate = new();
            private bool _done;
            internal bool Queued;
            internal Record? Next;
            internal Exception? LastFailure { get; private set; }
            internal bool TryNow()
            {
                lock (_gate)
                {
                    if (_done) return true;
                    try
                    {
                        if (!release()) return false;
                        _done = true;
                        LastFailure = null;
                        return true;
                    }
                    catch (Exception exception)
                    {
                        LastFailure = exception;
                        return false;
                    }
                }
            }
        }

        private static readonly object Gate = new();
        private static Record? _head;
        private static Record? _tail;
        private static int _count;
        internal static int Count { get { lock (Gate) return _count; } }

        internal static bool ReleaseOrQueue(Record record)
        {
            if (record.TryNow()) return true;
            Enqueue(record);
            return false;
        }

        private static void Enqueue(Record record)
        {
            lock (Gate)
            {
                if (record.Queued) return;
                record.Queued = true;
                record.Next = null;
                if (_tail is null) _head = record;
                else _tail.Next = record;
                _tail = record;
                _count++;
            }
        }

        internal static int Drain()
        {
            int attempts;
            lock (Gate) attempts = _count;
            int released = 0;
            for (int i = 0; i < attempts; i++)
            {
                Record? record;
                lock (Gate)
                {
                    record = _head;
                    if (record is null) break;
                    _head = record.Next;
                    if (_head is null) _tail = null;
                    record.Next = null;
                    record.Queued = false;
                    _count--;
                }
                if (record.TryNow()) released++;
                else Enqueue(record);
            }
            return released;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Relocation.cs`

Références : les fixups des émetteurs RML et `Dynarmic/backend/arm64/emit_arm64.h` pour les relocations de blocs. Adaptation : l’adresse d’exécution finale et les symboles externes sont appliqués après réservation de l’arène. TargetOffset est un offset dans la même image ; ExternalTarget est réservé aux fonctions/adresses statiques dont la durée de vie est garantie, jamais aux données d’une instance.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum RelocationKind : byte
    {
        Absolute32, Absolute64, Relative32, Relative32X86, Arm64Branch26, Arm64PageAddress, Arm64Move64
    }
    internal readonly record struct Relocation(
        int Offset, RelocationKind Kind, int TargetOffset, nuint ExternalTarget,
        bool IsExternal = false, long Addend = 0);

    internal static class RelocationConstants
    {
        internal const int BranchBits = 26;
        internal const uint BranchMask = (1u << BranchBits) - 1;
        internal const int ArmPageShift = 12;
        internal const ulong ArmPageMask = (1UL << ArmPageShift) - 1;
        internal const int ArmPageImmediateBits = 21;
        internal const uint ArmPageImmediateMask = 0x60ffffe0;
        internal const uint ArmAddImmediateMask = 0x007ffc00;
        internal const uint ArmMoveImmediateMask = 0x001fffe0;
        internal const int ArmWordBytes = sizeof(uint);
        internal const int ArmMoveChunks = sizeof(ulong) / sizeof(ushort);
        internal const int ArmMoveChunkBits = sizeof(ushort) * 8;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Relocations.cs`

Algorithmes : fixups rel32 de `X64.Emitter.PatchJump`, fixups ARM64 de `Arm64.Emitter.Patch`, complétés par les formes ADRP/ADD et MOVZ/MOVK utilisées pour les adresses AArch64. L’application se fait sur une copie de l’image, à partir de l’adresse RX finale, avant CodePool.Allocation.Publish. Le calcul ADRP utilise les pages architecturales de 4 Kio, indépendamment de la taille des pages VM du Mac. Une relocation hors portée est refusée ; elle n’est pas tronquée pour produire une adresse incorrecte.

```csharp
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class Relocations
    {
        internal static void Apply(Span<byte> image, nuint executionAddress,
            ReadOnlySpan<Relocation> relocations)
        {
            foreach (Relocation relocation in relocations)
            {
                Int128 target = relocation.IsExternal ? (Int128)relocation.ExternalTarget
                    : (Int128)executionAddress + relocation.TargetOffset;
                if (!relocation.IsExternal &&
                    (relocation.TargetOffset < 0 || relocation.TargetOffset > image.Length)) Reject();
                target += relocation.Addend;
                if (target < 0 || target > ulong.MaxValue) Reject();
                Int128 site = (Int128)executionAddress + relocation.Offset;
                switch (relocation.Kind)
                {
                    case RelocationKind.Absolute32:
                        if (target > uint.MaxValue) Reject();
                        BinaryPrimitives.WriteUInt32LittleEndian(Range(image, relocation.Offset, sizeof(uint)), (uint)target);
                        break;
                    case RelocationKind.Absolute64:
                        BinaryPrimitives.WriteUInt64LittleEndian(Range(image, relocation.Offset, sizeof(ulong)), (ulong)target);
                        break;
                    case RelocationKind.Relative32:
                        Int128 relative = target - (site + sizeof(uint));
                        if (relative < int.MinValue || relative > int.MaxValue) Reject();
                        BinaryPrimitives.WriteInt32LittleEndian(Range(image, relocation.Offset, sizeof(uint)), (int)relative);
                        break;
                    case RelocationKind.Relative32X86:
                        if (target > uint.MaxValue || site + sizeof(uint) > (Int128)uint.MaxValue + 1) Reject();
                        uint wrapped = unchecked((uint)target - (uint)(site + sizeof(uint)));
                        BinaryPrimitives.WriteUInt32LittleEndian(Range(image, relocation.Offset, sizeof(uint)), wrapped);
                        break;
                    case RelocationKind.Arm64Branch26:
                        ArmAligned(relocation.Offset);
                        Span<byte> branch = Range(image, relocation.Offset, sizeof(uint));
                        Int128 displacement = target - site;
                        if ((displacement & 3) != 0) Reject();
                        Int128 words = displacement >> 2;
                        if (words < -(((Int128)1) << (RelocationConstants.BranchBits - 1)) ||
                            words >= (((Int128)1) << (RelocationConstants.BranchBits - 1))) Reject();
                        uint word = BinaryPrimitives.ReadUInt32LittleEndian(branch);
                        BinaryPrimitives.WriteUInt32LittleEndian(branch,
                            (word & ~RelocationConstants.BranchMask) |
                            (unchecked((uint)(int)words) & RelocationConstants.BranchMask));
                        break;
                    case RelocationKind.Arm64PageAddress:
                        ArmAligned(relocation.Offset);
                        Span<byte> pair = Range(image, relocation.Offset, 2 * sizeof(uint));
                        Int128 pages = (target >> RelocationConstants.ArmPageShift)
                            - (site >> RelocationConstants.ArmPageShift);
                        if (pages < -(((Int128)1) << (RelocationConstants.ArmPageImmediateBits - 1)) ||
                            pages >= (((Int128)1) << (RelocationConstants.ArmPageImmediateBits - 1))) Reject();
                        uint immediate = unchecked((uint)(int)pages);
                        uint adrp = BinaryPrimitives.ReadUInt32LittleEndian(pair);
                        uint add = BinaryPrimitives.ReadUInt32LittleEndian(pair.Slice(sizeof(uint)));
                        adrp = (adrp & ~RelocationConstants.ArmPageImmediateMask)
                            | ((immediate & 3) << 29) | (((immediate >> 2) & 0x7ffff) << 5);
                        add = (add & ~RelocationConstants.ArmAddImmediateMask)
                            | ((uint)((ulong)target & RelocationConstants.ArmPageMask) << 10);
                        BinaryPrimitives.WriteUInt32LittleEndian(pair, adrp);
                        BinaryPrimitives.WriteUInt32LittleEndian(pair.Slice(sizeof(uint)), add);
                        break;
                    case RelocationKind.Arm64Move64:
                        ArmAligned(relocation.Offset);
                        Span<byte> moves = Range(image, relocation.Offset,
                            RelocationConstants.ArmMoveChunks * sizeof(uint));
                        for (int i = 0; i < RelocationConstants.ArmMoveChunks; i++)
                        {
                            Span<byte> instruction = moves.Slice(i * sizeof(uint), sizeof(uint));
                            uint encoded = BinaryPrimitives.ReadUInt32LittleEndian(instruction);
                            uint part = (uint)(((ulong)target >> (i * RelocationConstants.ArmMoveChunkBits)) & ushort.MaxValue);
                            BinaryPrimitives.WriteUInt32LittleEndian(instruction,
                                (encoded & ~RelocationConstants.ArmMoveImmediateMask) | (part << 5));
                        }
                        break;
                    default:
                        Reject();
                        break;
                }
            }
        }

        private static Span<byte> Range(Span<byte> image, int offset, int bytes)
        {
            if (offset < 0 || bytes > image.Length || offset > image.Length - bytes) Reject();
            return image.Slice(offset, bytes);
        }
        private static void ArmAligned(int offset)
        {
            if ((offset & (RelocationConstants.ArmWordBytes - 1)) != 0) Reject();
        }
        private static void Reject() => throw new ArgumentException(MappingErrors.Relocation);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Relocations.cs`

Extension de l’émetteur existant, pas second générateur x64. Correction nécessaire : MoveImmediate(0, ..., Qword) choisit actuellement une forme imm32 étendue, qui ne réserve pas les huit octets nécessaires à une adresse finale arbitraire. ReserveAddress force MOV r64, imm64 et retourne l’offset du champ à reloger.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal partial class Emitter
    {
        // Unlike MoveImmediate(0), this always reserves the complete imm64 field.
        public int ReserveAddress(X64.Register destination)
        {
            if ((uint)destination > (uint)X64.Register.R15)
                throw new ArgumentOutOfRangeException(nameof(destination));
            Prefix(X64.Width.Qword, null, destination);
            Byte(0xb8 | ((int)destination & 7));
            int offset = Position;
            Integer(0, sizeof(ulong));
            return offset;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Relocations.cs`

Réutilise MoveImmediate de l’émetteur x86 existant : l’immédiat occupe exactement quatre octets après l’opcode. Le champ est appliqué avec Absolute32 ; aucune troncature d’adresse hôte 64 bits n’est autorisée.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public int ReserveAddress(Register destination)
        {
            int offset = checked(Position + sizeof(byte));
            MoveImmediate(0, destination);
            return offset;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Relocations.cs`

Extension de l’émetteur commun ARM64. ReserveAddress réserve les quatre demi-mots MOVZ/MOVK même lorsque la valeur provisoire est zéro : une adresse finale ne doit pas déborder d’un emplacement qui n’aurait réservé qu’une instruction. ReservePageAddress fournit la paire ADRP/ADD pour une relocation à portée contrôlée.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Arm64
{
    internal static class AddressEncoding
    {
        internal const uint MoveZero64 = 0xd2800000u;
        internal const uint MoveKeep64 = 0xf2800000u;
        internal const uint PageAddress = 0x90000000u;
        internal const uint AddAddress = 0x91000000u;
        internal const int HalfwordShift = 21;
    }

    internal sealed partial class Emitter
    {
        public int ReserveAddress(Register destination)
        {
            if ((uint)destination > (uint)Register.X30)
                throw new ArgumentOutOfRangeException(nameof(destination));
            uint rd = Reg(destination);
            int offset = Position;
            for (int i = 0; i < Native.RelocationConstants.ArmMoveChunks; i++)
                Word((i == 0 ? AddressEncoding.MoveZero64 : AddressEncoding.MoveKeep64)
                    | ((uint)i << AddressEncoding.HalfwordShift) | rd);
            return offset;
        }

        public int ReservePageAddress(Register destination)
        {
            if ((uint)destination > (uint)Register.X30)
                throw new ArgumentOutOfRangeException(nameof(destination));
            uint rd = Reg(destination);
            int offset = Position;
            Word(AddressEncoding.PageAddress | rd);
            Word(AddressEncoding.AddAddress | (rd << 5) | rd);
            return offset;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Entry.Layout.cs`

Références : ABI ARMeilleure et `Dynarmic/backend/arm64/abi.cpp` pour les sauvegardes de registres ; les émetteurs et les métadonnées utilisent ici la même description. L’entrée native sauvegarde une fois les registres de l’hôte. Les blocs chaînés partagent cette frame et ne répètent pas un prologue managé par instruction. Le prologue ARM64 est canonique : zone X19–X28/D8–D15, puis paire FP/LR ; seuls les 64 bits non volatils des registres SIMD ARM64 sont sauvegardés à l’entrée.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal readonly record struct SavedRegister(int Register, int DwarfRegister, int CfaOffset, int Bytes, bool Vector);
    internal sealed record EntryLayout(
        Target Target, int StackBytes, int FrameBytes, int ContextRegister, int ScratchRegister,
        int[] GeneralRegisters, int[] VectorRegisters, SavedRegister[] Saved)
    {
        internal static EntryLayout For(Target target)
        {
            Abi abi = target.Abi;
            var saved = new List<SavedRegister>();
            switch (target.Architecture)
            {
                case Architecture.X86:
                {
                    int[] general = [3, 5, 6, 7];
                    for (int i = 0; i < general.Length; i++)
                        saved.Add(new(general[i], general[i], checked((i + 2) * sizeof(uint)), sizeof(uint), false));
                    int stack = abi.CallStackBytesForPayload(2 * sizeof(uint), general.Length * sizeof(uint));
                    return new(target, stack, checked(sizeof(uint) + general.Length * sizeof(uint) + stack),
                        6, 7, general, [], saved.ToArray());
                }
                case Architecture.X64:
                {
                    bool windows = target.Convention == CallingConvention.WindowsX64;
                    int[] general = windows ? [3, 5, 6, 7, 12, 13, 14, 15] : [3, 5, 12, 13, 14, 15];
                    int[] vectors = windows ? Enumerable.Range(6, 10).ToArray() : [];
                    int stack = abi.CallStackBytesForPayload(
                        checked(abi.ShadowBytes + vectors.Length * 2 * sizeof(ulong)),
                        general.Length * sizeof(ulong));
                    int frame = checked(sizeof(ulong) + general.Length * sizeof(ulong) + stack);
                    for (int i = 0; i < general.Length; i++)
                        saved.Add(new(general[i], X64Dwarf(general[i]), checked((i + 2) * sizeof(ulong)), sizeof(ulong), false));
                    for (int i = 0; i < vectors.Length; i++)
                        saved.Add(new(vectors[i], 17 + vectors[i],
                            checked(frame - abi.ShadowBytes - i * 2 * sizeof(ulong)), 2 * sizeof(ulong), true));
                    return new(target, stack, frame, 15, 14, general, vectors, saved.ToArray());
                }
                case Architecture.Arm64:
                {
                    int[] general = Enumerable.Range(19, 10).ToArray();
                    int[] vectors = Enumerable.Range(8, 8).ToArray();
                    int saves = checked((general.Length + vectors.Length) * sizeof(ulong));
                    int frame = checked(saves + 2 * sizeof(ulong));
                    for (int i = 0; i < general.Length; i++)
                        saved.Add(new(general[i], general[i], saves - i * sizeof(ulong), sizeof(ulong), false));
                    for (int i = 0; i < vectors.Length; i++)
                        saved.Add(new(vectors[i], 64 + vectors[i],
                            vectors.Length * sizeof(ulong) - i * sizeof(ulong), sizeof(ulong), true));
                    saved.Add(new(29, 29, frame, sizeof(ulong), false));
                    saved.Add(new(30, 30, frame - sizeof(ulong), sizeof(ulong), false));
                    return new(target, 0, frame, 28, 27, general, vectors, saved.ToArray());
                }
                default:
                    throw new PlatformNotSupportedException(AbiErrors.Platform);
            }
        }

        private static int X64Dwarf(int register) => register switch
        {
            0 => 0, 1 => 2, 2 => 1, 3 => 3, 4 => 7, 5 => 6, 6 => 4, 7 => 5,
            >= 8 and <= 15 => register,
            _ => throw new ArgumentOutOfRangeException(nameof(register))
        };
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Machine.Image.cs`

Référence : ARMeilleure `CompiledFunction` et `CodeGen/Unwinding/UnwindInfo`, qui accompagnent les octets émis d’une description de leur prologue. Adaptation : image immutable et relocations séparées. Une entrée construit la frame ; un corps chaîné utilise cette frame déjà construite et doit avoir des métadonnées de fragment, pas être déclaré artificiellement fonction feuille.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum CodeShape : byte { Entry, Body }
    internal enum FrameActionKind : byte
    {
        PushGeneral, PopGeneral, AllocateStack, ReleaseStack,
        SaveGeneral, RestoreGeneral, SaveVector, RestoreVector, SetFramePointer
    }
    internal readonly record struct FrameAction(
        int CodeOffset, FrameActionKind Kind, int Register, int Bytes, int CfaOffset);
    internal sealed record UnwindDefinition(
        EntryLayout Layout, CodeShape Shape, int CodeBytes, int PrologBytes,
        FrameAction[] Actions)
    {
        internal void Validate()
        {
            if (CodeBytes <= 0 || PrologBytes < 0 || PrologBytes > CodeBytes)
                throw new ArgumentException(MappingErrors.Unwind);
            int previous = 0;
            foreach (FrameAction action in Actions)
            {
                if (action.CodeOffset < previous || action.CodeOffset > CodeBytes || action.Bytes < 0)
                    throw new ArgumentException(MappingErrors.Unwind);
                previous = action.CodeOffset;
            }
            if (Shape == CodeShape.Body && (PrologBytes != 0 || Actions.Length != 0))
                throw new ArgumentException(MappingErrors.Unwind);
        }
    }

    internal sealed class MachineImage
    {
        private readonly byte[] _bytes;
        private readonly Relocation[] _relocations;
        internal Target Target { get; }
        internal int EntryOffset { get; }
        internal UnwindDefinition Unwind { get; }
        internal ReadOnlySpan<byte> Bytes => _bytes;
        internal ReadOnlySpan<Relocation> Fixups => _relocations;

        internal MachineImage(Target target, ReadOnlySpan<byte> bytes, int entryOffset,
            ReadOnlySpan<Relocation> relocations, UnwindDefinition unwind)
        {
            if (bytes.IsEmpty || entryOffset != 0 || unwind.CodeBytes != bytes.Length)
                throw new ArgumentException(MappingErrors.Allocation);
            unwind.Validate();
            if (target != unwind.Layout.Target) throw new ArgumentException(MappingErrors.Unwind);
            Target = target;
            EntryOffset = entryOffset;
            Unwind = unwind with { Actions = (FrameAction[])unwind.Actions.Clone() };
            _bytes = bytes.ToArray();
            _relocations = relocations.ToArray();
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Windows.Unwind.Encoding.cs`

Référence : Ryubing `JitUnwindWindows.FunctionTableHandler` et PackUnwindOp pour les codes PUSH_NONVOL, ALLOC_SMALL/LARGE, SAVE_XMM128 et SET_FPREG. Adaptation : la frame fixe du trampoline permet un encodage déterministe. Le corps chaîné reçoit une description de frame déjà construite, avec prologue de longueur zéro ; il n’est pas assimilé à une fonction feuille.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static partial class WindowsUnwindEncoding
    {
        private const byte Version = 1;
        private const int PushNonvolatile = 0;
        private const int AllocateLarge = 1;
        private const int AllocateSmall = 2;
        private const int SaveVector128 = 8;

        internal static byte[] EncodeX64(UnwindDefinition definition)
        {
            definition.Validate();
            if (definition.Layout.Target.Architecture != Architecture.X64 || definition.PrologBytes > byte.MaxValue)
                throw new ArgumentException(MappingErrors.Unwind);
            EntryLayout layout = definition.Layout;
            FrameAction[] actions = definition.Shape == CodeShape.Body
                ? BodyActions(layout) : definition.Actions.Where(a => a.CodeOffset <= definition.PrologBytes).ToArray();
            var codes = new List<ushort>();
            for (int i = actions.Length - 1; i >= 0; i--)
            {
                FrameAction action = actions[i];
                int offset = definition.Shape == CodeShape.Body ? 0 : action.CodeOffset;
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        codes.Add(Pack(offset, PushNonvolatile, action.Register));
                        break;
                    case FrameActionKind.AllocateStack:
                        if (action.Bytes <= 128 && action.Bytes >= sizeof(ulong) && action.Bytes % sizeof(ulong) == 0)
                            codes.Add(Pack(offset, AllocateSmall, action.Bytes / sizeof(ulong) - 1));
                        else if (action.Bytes > 0 && action.Bytes % sizeof(ulong) == 0 && action.Bytes / sizeof(ulong) <= ushort.MaxValue)
                        {
                            codes.Add(Pack(offset, AllocateLarge, 0));
                            codes.Add((ushort)(action.Bytes / sizeof(ulong)));
                        }
                        else throw new ArgumentException(MappingErrors.Unwind);
                        break;
                    case FrameActionKind.SaveVector:
                        int position = layout.FrameBytes - action.CfaOffset;
                        if (position < 0 || position % 16 != 0 || position / 16 > ushort.MaxValue)
                            throw new ArgumentException(MappingErrors.Unwind);
                        codes.Add(Pack(offset, SaveVector128, action.Register));
                        codes.Add((ushort)(position / 16));
                        break;
                    default:
                        throw new ArgumentException(MappingErrors.Unwind);
                }
            }
            if (codes.Count > byte.MaxValue) throw new ArgumentException(MappingErrors.Unwind);
            var buffer = new CodeBuffer();
            buffer.WriteByte(Version);
            buffer.WriteByte((byte)definition.PrologBytes);
            buffer.WriteByte((byte)codes.Count);
            buffer.WriteByte(0);
            foreach (ushort code in codes) buffer.WriteUInt16(code);
            if ((codes.Count & 1) != 0) buffer.WriteUInt16(0);
            return buffer.ToArray();
        }

        private static ushort Pack(int offset, int operation, int info)
        {
            if ((uint)offset > byte.MaxValue || (uint)info > 15)
                throw new ArgumentException(MappingErrors.Unwind);
            return (ushort)(offset | (operation << 8) | (info << 12));
        }

        private static FrameAction[] BodyActions(EntryLayout layout)
        {
            var actions = new List<FrameAction>();
            foreach (int register in layout.GeneralRegisters)
                actions.Add(new(0, FrameActionKind.PushGeneral, register, sizeof(ulong), 0));
            if (layout.StackBytes != 0) actions.Add(new(0, FrameActionKind.AllocateStack, 0, layout.StackBytes, 0));
            foreach (SavedRegister saved in layout.Saved.Where(s => s.Vector))
                actions.Add(new(0, FrameActionKind.SaveVector, saved.Register, saved.Bytes, saved.CfaOffset));
            return actions.ToArray();
        }
    }
}
```

Le trampoline x64 ne fait pas de `mov rbp, rsp` : son FrameRegister Windows vaut donc zéro. Les corps chaînés décrivent les sauvegardes existantes, sans inventer un `SET_FPREG`. Le CFA DWARF reste également basé sur RSP.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Windows.Arm64.Unwind.Encoding.cs`

La frame ARM64 commune suit le prologue canonique documenté par Microsoft ; le corps chaîné est décrit comme fragment sans prologue ni épilogue. Les grands corps sont découpés en entrées de couverture, pas en programmes invités différents. Les bits de packed unwind ne sont pas inventés à partir des bits x64. Référence complémentaire : [ARM64 exception handling](https://learn.microsoft.com/en-us/cpp/build/arm64-exception-handling?view=msvc-170). L’entrée native courte conserve ses propres offsets de prologue ; les corps utilisent Flag=2.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static partial class WindowsUnwindEncoding
    {
        private const uint ArmMaximumWords = 0x7ff;
        private const int ArmLengthShift = 2;
        private const int ArmFloatShift = 13;
        private const int ArmIntegerShift = 16;
        private const int ArmChainShift = 21;
        private const int ArmFrameShift = 23;
        private const uint ArmChainedFrame = 3;
        private const uint ArmEntryFlag = 1;
        private const uint ArmFragmentFlag = 2;

        internal static byte[] EncodeArm64Table(UnwindDefinition definition)
        {
            definition.Validate();
            EntryLayout layout = definition.Layout;
            if (layout.Target.Architecture != Architecture.Arm64 ||
                (definition.CodeBytes & (sizeof(uint) - 1)) != 0 ||
                layout.GeneralRegisters.Length != 10 || layout.VectorRegisters.Length != 8 ||
                layout.FrameBytes != 160)
                throw new ArgumentException(MappingErrors.Unwind);
            uint words = checked((uint)definition.CodeBytes / sizeof(uint));
            if (definition.Shape == CodeShape.Entry && words > ArmMaximumWords)
                throw new ArgumentException(MappingErrors.Unwind);
            var table = new CodeBuffer();
            uint offset = 0;
            while (words != 0)
            {
                uint count = Math.Min(words, ArmMaximumWords);
                uint flag = definition.Shape == CodeShape.Entry ? ArmEntryFlag : ArmFragmentFlag;
                uint packed = flag | (count << ArmLengthShift)
                    | ((uint)(layout.VectorRegisters.Length - 1) << ArmFloatShift)
                    | ((uint)layout.GeneralRegisters.Length << ArmIntegerShift)
                    | (ArmChainedFrame << ArmChainShift)
                    | ((uint)(layout.FrameBytes / 16) << ArmFrameShift);
                table.WriteUInt32(offset);
                table.WriteUInt32(packed);
                offset = checked(offset + count * sizeof(uint));
                words -= count;
            }
            return table.ToArray();
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Dwarf.Unwind.Encoding.cs`

Référence : enregistrement DWARF du fournisseur Linux RML existant, complété par une CIE/FDE générée depuis la description réelle de la frame. Les adresses de code sont absolues dans la FDE : recopier les métadonnées dans leur allocation finale ne laisse pas de références pcrel calculées pour un autre tampon. Le retour FdeOffset permet le protocole macOS qui enregistre la FDE et non le début de la CIE.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal readonly record struct DwarfImage(byte[] Bytes, int FdeOffset);
    internal static partial class DwarfUnwindEncoding
    {
        private const byte CfaDef = 0x0c;
        private const byte CfaOffset = 0x0e;
        private const byte OffsetExtended = 0x05;
        private const byte RestoreExtended = 0x06;
        private const byte SameValue = 0x08;
        private const byte AdvanceBase = 0x40;
        private const byte Advance1 = 0x02;
        private const byte Advance2 = 0x03;
        private const byte Advance4 = 0x04;

        internal static DwarfImage Build(UnwindDefinition definition, nuint codeAddress)
        {
            definition.Validate();
            EntryLayout layout = definition.Layout;
            int word = layout.Target.Abi.PointerBytes;
            int sp = layout.Target.Architecture switch
            {
                Architecture.X86 => 4,
                Architecture.X64 => 7,
                Architecture.Arm64 => 31,
                _ => throw new PlatformNotSupportedException(AbiErrors.Platform)
            };
            int returnRegister = layout.Target.Architecture switch
            {
                Architecture.X86 => 8, Architecture.X64 => 16, Architecture.Arm64 => 30,
                _ => throw new PlatformNotSupportedException(AbiErrors.Platform)
            };
            var buffer = new CodeBuffer();
            buffer.WriteUInt32(0);
            buffer.WriteUInt32(0);
            buffer.WriteByte(1);
            buffer.WriteByte((byte)'z'); buffer.WriteByte((byte)'R'); buffer.WriteByte(0);
            Uleb(buffer, 1);
            buffer.WriteByte((byte)(-word & 0x7f));
            buffer.WriteByte((byte)returnRegister);
            Uleb(buffer, 1);
            buffer.WriteByte(0);
            buffer.WriteByte(CfaDef); Uleb(buffer, (ulong)sp); Uleb(buffer, (ulong)layout.Target.Abi.ReturnAddressBytes);
            foreach (SavedRegister saved in layout.Saved)
            {
                buffer.WriteByte(SameValue);
                Uleb(buffer, (ulong)saved.DwarfRegister);
            }
            if (layout.Target.Architecture != Architecture.Arm64)
                WriteSaved(buffer, returnRegister, word, word);
            Pad(buffer, word);
            buffer.PatchUInt32(0, checked((uint)buffer.Length - sizeof(uint)));

            int fde = buffer.Length;
            buffer.WriteUInt32(0);
            buffer.WriteUInt32(checked((uint)fde + sizeof(uint)));
            Pointer(buffer, codeAddress, word);
            Pointer(buffer, checked((nuint)definition.CodeBytes), word);
            Uleb(buffer, 0);
            if (definition.Shape == CodeShape.Body)
            {
                buffer.WriteByte(CfaOffset); Uleb(buffer, (ulong)layout.FrameBytes);
                foreach (SavedRegister saved in layout.Saved)
                    WriteSaved(buffer, saved.DwarfRegister, saved.CfaOffset, word);
            }
            else WriteActions(buffer, definition, word);
            Pad(buffer, word);
            buffer.PatchUInt32(fde, checked((uint)(buffer.Length - fde - sizeof(uint))));
            buffer.WriteUInt32(0);
            return new(buffer.ToArray(), fde);
        }

        private static void Uleb(CodeBuffer buffer, ulong value)
        {
            do
            {
                byte part = (byte)(value & 0x7f);
                value >>= 7;
                buffer.WriteByte(value == 0 ? part : (byte)(part | 0x80));
            } while (value != 0);
        }
        private static void Pad(CodeBuffer buffer, int alignment)
        {
            while (buffer.Length % alignment != 0) buffer.WriteByte(0);
        }
        private static void Pointer(CodeBuffer buffer, nuint value, int bytes)
        {
            if (bytes == sizeof(ulong)) buffer.WriteUInt64(value);
            else buffer.WriteUInt32(checked((uint)value));
        }
        private static void WriteSaved(CodeBuffer buffer, int register, int offset, int word)
        {
            if (offset < 0 || offset % word != 0) throw new ArgumentException(MappingErrors.Unwind);
            buffer.WriteByte(OffsetExtended);
            Uleb(buffer, checked((ulong)register));
            Uleb(buffer, checked((ulong)(offset / word)));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Dwarf.Unwind.Actions.cs`

Les lignes CFI suivent les changements de pile réellement enregistrés par les émetteurs, jusqu’à l’épilogue. Une position située au milieu du prologue n’utilise donc pas à tort la taille finale de frame. Le corps chaîné, lui, reçoit directement l’état complet de la frame à son entrée.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static partial class DwarfUnwindEncoding
    {
        private static void WriteActions(CodeBuffer buffer, UnwindDefinition definition, int word)
        {
            int previous = 0;
            int cfa = definition.Layout.Target.Abi.ReturnAddressBytes;
            foreach (FrameAction action in definition.Actions)
            {
                Advance(buffer, action.CodeOffset - previous);
                previous = action.CodeOffset;
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        cfa = checked(cfa + action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        Save(buffer, definition.Layout, action.Register, false, word);
                        break;
                    case FrameActionKind.PopGeneral:
                        Restore(buffer, definition.Layout, action.Register, false);
                        cfa = checked(cfa - action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        break;
                    case FrameActionKind.AllocateStack:
                        cfa = checked(cfa + action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        break;
                    case FrameActionKind.ReleaseStack:
                        cfa = checked(cfa - action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        break;
                    case FrameActionKind.SaveGeneral:
                        Save(buffer, definition.Layout, action.Register, false, word);
                        break;
                    case FrameActionKind.SaveVector:
                        Save(buffer, definition.Layout, action.Register, true, word);
                        break;
                    case FrameActionKind.RestoreGeneral:
                        Restore(buffer, definition.Layout, action.Register, false);
                        break;
                    case FrameActionKind.RestoreVector:
                        Restore(buffer, definition.Layout, action.Register, true);
                        break;
                    case FrameActionKind.SetFramePointer:
                        break;
                    default:
                        throw new ArgumentException(MappingErrors.Unwind);
                }
            }
        }

        private static SavedRegister Find(EntryLayout layout, int register, bool vector)
        {
            foreach (SavedRegister saved in layout.Saved)
                if (saved.Register == register && saved.Vector == vector) return saved;
            throw new ArgumentException(MappingErrors.Unwind);
        }
        private static void Save(CodeBuffer buffer, EntryLayout layout, int register, bool vector, int word)
        {
            SavedRegister saved = Find(layout, register, vector);
            WriteSaved(buffer, saved.DwarfRegister, saved.CfaOffset, word);
        }
        private static void Restore(CodeBuffer buffer, EntryLayout layout, int register, bool vector)
        {
            SavedRegister saved = Find(layout, register, vector);
            buffer.WriteByte(RestoreExtended);
            Uleb(buffer, checked((ulong)saved.DwarfRegister));
        }
        private static void SetCfaOffset(CodeBuffer buffer, int bytes)
        {
            if (bytes < 0) throw new ArgumentException(MappingErrors.Unwind);
            buffer.WriteByte(CfaOffset); Uleb(buffer, (ulong)bytes);
        }
        private static void Advance(CodeBuffer buffer, int bytes)
        {
            if (bytes < 0) throw new ArgumentException(MappingErrors.Unwind);
            if (bytes == 0) return;
            if (bytes < 64) buffer.WriteByte((byte)(AdvanceBase | bytes));
            else if (bytes <= byte.MaxValue)
            {
                buffer.WriteByte(Advance1); buffer.WriteByte((byte)bytes);
            }
            else if (bytes <= ushort.MaxValue)
            {
                buffer.WriteByte(Advance2); buffer.WriteUInt16((ushort)bytes);
            }
            else
            {
                buffer.WriteByte(Advance4); buffer.WriteUInt32((uint)bytes);
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Unavailable.cs`

Une indisponibilité du JIT est distincte d’une IR invalide ou d’un défaut du compilateur. Le pilote pourra conserver le chemin interprété et réessayer les indisponibilités temporaires ; il ne transformera pas toute exception de programmation en faux succès interprété.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum UnavailableReason : byte
    {
        UnsupportedAbi, ExecutableMemory, NativeLibrary, UnwindRegistration, CompilerBusy
    }
    internal sealed class UnavailableException(UnavailableReason reason, Exception? inner = null)
        : Exception(MappingErrors.Unavailable, inner)
    {
        internal UnavailableReason Reason { get; } = reason;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Availability.cs`

Les erreurs de paramètres, d’IR, de relocations ou de métadonnées de pile ne sont pas classées comme une absence de JIT. Les refus de politique, bibliothèques absentes et épuisements de ressources reconnus sont distingués sans analyser une phrase de diagnostic. Un refus de `RtlAddFunctionTable` avec une API présente reste une erreur à examiner ; il n’est pas transformé en succès interprété.

```csharp
using System.ComponentModel;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal readonly record struct Availability(UnavailableReason Reason, bool Retryable);

    internal static class AvailabilityErrors
    {
        internal const int WindowsAccessDenied = 5;
        internal const int WindowsNotEnoughMemory = 8;
        internal const int WindowsOutOfMemory = 14;
        internal const int WindowsCommitmentLimit = 1455;
        internal const int WindowsDynamicCodeBlocked = 1655;
        internal const int UnixPermission = 1;
        internal const int UnixNoMemory = 12;
        internal const int UnixAccessDenied = 13;
        internal const int LinuxNotImplemented = 38;
        internal const int LinuxNotSupported = 95;
        internal const int DarwinNotSupported = 45;
        internal const int DarwinBusy = 16;
    }

    internal static bool TryClassifyUnavailable(Exception exception, out Availability availability)
    {
        availability = default;
        if (exception is UnavailableException unavailable)
        {
            bool retry = unavailable.Reason is UnavailableReason.ExecutableMemory or UnavailableReason.CompilerBusy;
            availability = new Availability(unavailable.Reason, retry);
            return true;
        }
        if (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            availability = new Availability(UnavailableReason.NativeLibrary, false);
            return true;
        }
        if (exception is PlatformNotSupportedException)
        {
            availability = new Availability(UnavailableReason.UnsupportedAbi, false);
            return true;
        }
        if (exception is OutOfMemoryException)
        {
            availability = new Availability(UnavailableReason.ExecutableMemory, true);
            return true;
        }
        if (exception is Win32Exception native)
        {
            int error = native.NativeErrorCode;
            bool memory;
            bool policy;
            if (OperatingSystem.IsWindows())
            {
                memory = error is AvailabilityErrors.WindowsNotEnoughMemory or
                    AvailabilityErrors.WindowsOutOfMemory or AvailabilityErrors.WindowsCommitmentLimit;
                policy = error is AvailabilityErrors.WindowsAccessDenied or AvailabilityErrors.WindowsDynamicCodeBlocked;
            }
            else
            {
                memory = error == AvailabilityErrors.UnixNoMemory;
                policy = error is AvailabilityErrors.UnixPermission or AvailabilityErrors.UnixAccessDenied;
                policy |= OperatingSystem.IsLinux() &&
                    error is AvailabilityErrors.LinuxNotImplemented or AvailabilityErrors.LinuxNotSupported;
                policy |= OperatingSystem.IsMacOS() &&
                    error is AvailabilityErrors.DarwinNotSupported or AvailabilityErrors.DarwinBusy;
            }
            if (memory || policy)
            {
                availability = new Availability(UnavailableReason.ExecutableMemory, memory);
                return true;
            }
        }
        if (exception is AggregateException aggregate && aggregate.InnerExceptions.Count != 0)
        {
            bool retryable = true;
            Availability selected = default;
            bool first = true;
            foreach (Exception inner in aggregate.InnerExceptions)
            {
                if (!TryClassifyUnavailable(inner, out Availability classified))
                    return false;
                if (first || !classified.Retryable)
                    selected = classified;
                first = false;
                retryable &= classified.Retryable;
            }
            availability = selected with { Retryable = retryable };
            return true;
        }
        return false;
    }
}
```

### Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.Unwind.cs`

Le passage remplacé est le fichier complet. La méthode existante `Register` conserve son contrat ; `TryRegister` accepte le nombre de fragments ARM64 calculé par l’encodeur. Référence : `RtlAddFunctionTable` utilisé par `ARMeilleure/Translation/Cache/JitUnwindWindows.cs`. La table et les pages restent possédées par le propriétaire du code jusqu’à la réussite de `Unregister`.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Windows
{
    internal static class Unwind
    {
        internal static void Register(nint table, nint baseAddress)
        {
            if (!TryRegister(table, baseAddress, 1))
                throw new InvalidOperationException(Native.MappingErrors.Unwind);
        }

        internal static bool TryRegister(
            nint table,
            nint baseAddress,
            uint count)
        {
            if (table == 0 || count == 0)
                return false;

            return RtlAddFunctionTable(
                table,
                count,
                unchecked((ulong)(nuint)baseAddress));
        }

        internal static bool Unregister(nint table)
            => RtlDeleteFunctionTable(table);

        [DllImport(Native.MappingConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlAddFunctionTable(
            nint table,
            uint count,
            ulong baseAddress);

        [DllImport(Native.MappingConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlDeleteFunctionTable(nint table);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Dwarf.Registration.cs`

La référence Linux enregistre le début du groupe CIE/FDE ; libunwind Darwin attend le FDE lui-même. Ces deux adresses ne sont donc pas interchangeables. Le propriétaire conserve le tampon encodé et les pages exécutables jusqu’à `Dispose`. Cette classe possède uniquement sa copie des métadonnées.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
internal sealed unsafe class DwarfRegistration : IDisposable
{
    private readonly object _gate = new();
    private nint _storage;
    private nint _registeredAddress;
    private readonly bool _darwin;

    internal DwarfRegistration(
        ReadOnlySpan<byte> bytes,
        int fdeOffset)
    {
        if (bytes.IsEmpty || (uint)fdeOffset >= (uint)bytes.Length)
            throw new ArgumentOutOfRangeException(nameof(fdeOffset));

        _darwin = OperatingSystem.IsMacOS();
        if (!_darwin && !OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException();

        nint storage = (nint)NativeMemory.Alloc((nuint)bytes.Length);
        if (storage == 0)
            throw new OutOfMemoryException();

        bool transferred = false;
        try
        {
            bytes.CopyTo(new Span<byte>((void*)storage, bytes.Length));
            nint address = _darwin ? storage + fdeOffset : storage;

            if (_darwin)
                DarwinRegister(address);
            else
                LinuxRegister(address);

            _storage = storage;
            _registeredAddress = address;
            transferred = true;
        }
        finally
        {
            if (!transferred)
                NativeMemory.Free((void*)storage);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_storage == 0)
                return;

            if (_darwin)
                DarwinDeregister(_registeredAddress);
            else
                LinuxDeregister(_registeredAddress);

            NativeMemory.Free((void*)_storage);
            _storage = 0;
            _registeredAddress = 0;
        }
    }

    [DllImport(MappingConstants.LibGcc, EntryPoint = "__register_frame")]
    private static extern void LinuxRegister(nint address);

    [DllImport(MappingConstants.LibGcc, EntryPoint = "__deregister_frame")]
    private static extern void LinuxDeregister(nint address);

    [DllImport(MappingConstants.DarwinLibrary, EntryPoint = "__register_frame")]
    private static extern void DarwinRegister(nint address);

    [DllImport(MappingConstants.DarwinLibrary, EntryPoint = "__deregister_frame")]
    private static extern void DarwinDeregister(nint address);
}
}
```

Cette classe n’a volontairement pas de finaliseur indépendant : le propriétaire commun doit retirer les informations de pile avant de rendre la plage de code à l’arène. Deux finaliseurs indépendants rendraient cet ordre indéterminé. Le retrait n’intervient qu’après la fin des exécutions utilisant le code.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Owner.cs`

Cette unité possède ensemble le code et son enregistrement système. Référence : durée de vie des blocs de `ARMeilleure/Translation/Cache/JitCache.cs`, avec adaptation à l’arène commune RML. Elle est transférée au cache seulement après publication et enregistrement réussis. Son propriétaire ne doit appeler `Dispose` qu’après le retrait des liens et la dernière exécution ; la gestion de ces références appartient au cache décrit ensuite.

```csharp
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal sealed unsafe class CodeOwner : IDisposable
    {
        private const int X64RuntimeFunctionBytes = 3 * sizeof(uint);
        private const int Arm64RuntimeFunctionBytes = 2 * sizeof(uint);
        private const int UnwindAlignment = sizeof(uint);

        private readonly CodePool.Allocation _allocation;
        private readonly PendingReleases.Record _release;
        private nint _windowsTable;
        private bool _windowsRegistered;
        private DwarfRegistration? _dwarf;
        private int _disposed;

        private CodeOwner(CodePool.Allocation allocation)
        {
            _allocation = allocation;
            _release = new PendingReleases.Record(ReleaseResources);
        }

        internal nint Entry
        {
            get
            {
                ObjectDisposedException.ThrowIf(
                    Volatile.Read(ref _disposed) != 0, this);
                return _allocation.Address;
            }
        }

        internal static CodeOwner Publish(MachineImage image)
        {
            bool windows = OperatingSystem.IsWindows();
            byte[]? x64Unwind = windows && image.Target.Architecture == Architecture.X64
                ? WindowsUnwindEncoding.EncodeX64(image.Unwind)
                : null;
            int unwindOffset = checked(
                (image.Bytes.Length + UnwindAlignment - 1) & -UnwindAlignment);
            int allocationBytes = x64Unwind is null
                ? image.Bytes.Length
                : checked(unwindOffset + x64Unwind.Length);

            var bytes = new byte[allocationBytes];
            image.Bytes.CopyTo(bytes);
            if (x64Unwind is not null)
                x64Unwind.CopyTo(bytes, unwindOffset);

            CodePool.Allocation? allocation = CodePool.Allocate(allocationBytes);
            CodeOwner? owner = null;
            bool transferred = false;
            try
            {
                owner = new CodeOwner(allocation);
                allocation = null;

                Relocations.Apply(
                    bytes.AsSpan(0, image.Bytes.Length),
                    unchecked((nuint)owner._allocation.Address),
                    image.Fixups);
                owner._allocation.Publish(bytes);

                if (windows)
                    owner.RegisterWindows(image, unwindOffset);
                else
                {
                    DwarfImage dwarf = DwarfUnwindEncoding.Build(
                        image.Unwind,
                        unchecked((nuint)owner._allocation.Address));
                    owner._dwarf = new DwarfRegistration(dwarf.Bytes, dwarf.FdeOffset);
                }

                transferred = true;
                return owner;
            }
            finally
            {
                if (!transferred)
                {
                    // Once the owner exists, only it may release the allocation.
                    // A failed unregister must retain both table and executable pages.
                    if (owner is not null)
                        owner.Dispose();
                    else
                        allocation?.Dispose();
                }
            }
        }

        private void RegisterWindows(MachineImage image, int unwindOffset)
        {
            byte[] table;
            int recordBytes;
            switch (image.Target.Architecture)
            {
                case Architecture.X64:
                    table = new byte[X64RuntimeFunctionBytes];
                    BinaryPrimitives.WriteUInt32LittleEndian(table.AsSpan(sizeof(uint)),
                        checked((uint)image.Bytes.Length));
                    BinaryPrimitives.WriteUInt32LittleEndian(table.AsSpan(2 * sizeof(uint)),
                        checked((uint)unwindOffset));
                    recordBytes = X64RuntimeFunctionBytes;
                    break;

                case Architecture.Arm64:
                    table = WindowsUnwindEncoding.EncodeArm64Table(image.Unwind);
                    recordBytes = Arm64RuntimeFunctionBytes;
                    break;

                case Architecture.X86:
                    // Windows x86 has no RUNTIME_FUNCTION registration protocol.
                    // No managed exception is permitted to unwind through generated code.
                    return;

                default:
                    throw new UnavailableException(UnavailableReason.UnsupportedAbi);
            }

            _windowsTable = (nint)NativeMemory.Alloc((nuint)table.Length);
            if (_windowsTable == 0)
                throw new OutOfMemoryException();
            table.CopyTo(new Span<byte>((void*)_windowsTable, table.Length));
            if (!Windows.Unwind.TryRegister(
                _windowsTable,
                _allocation.Address,
                checked((uint)(table.Length / recordBytes))))
            {
                throw new InvalidOperationException(MappingErrors.Unwind);
            }
            _windowsRegistered = true;
        }

        private bool ReleaseResources()
        {
            if (_windowsRegistered)
            {
                if (!Windows.Unwind.Unregister(_windowsTable))
                    return false;
                _windowsRegistered = false;
            }

            _dwarf?.Dispose();
            _dwarf = null;

            if (_windowsTable != 0)
            {
                NativeMemory.Free((void*)_windowsTable);
                _windowsTable = 0;
            }

            _allocation.Dispose();
            return true;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;
            PendingReleases.ReleaseOrQueue(_release);
            GC.SuppressFinalize(this);
        }

        ~CodeOwner()
        {
            // A constructor can fail before the preallocated release record exists.
            if (_release is not null)
                PendingReleases.ReleaseOrQueue(_release);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Floating.Probe.cs`

La capacité DAZ est lue dans `MXCSR_MASK`, pas déduite d’un nom de processeur. Le probe ne modifie pas l’environnement flottant : FXSAVE écrit son image dans un tampon aligné, dont seul le masque est lu. Le code est une véritable fonction feuille ; sa description de pile ne prétend pas avoir construit la frame du moteur.

La publication utilise les mêmes arènes et métadonnées que les autres fonctions natives. Les ressources sont rendues en `finally`. Si la politique d’exécution ou une bibliothèque nécessaire est indisponible, DAZ n’est pas annoncé ; une erreur de génération n’est pas absorbée.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    private static unsafe bool TryReadMxcsrMask(Target target, out uint mask)
    {
        mask = 0;
        bool hostMatches = target.Architecture switch
        {
            Architecture.X64 => RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.X64,
            Architecture.X86 => RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.X86,
            _ => false
        };
        if (!hostMatches || (target.Features & HostFeatures.Sse2) == 0)
            return false;
        bool abiMatches = target.Convention switch
        {
            CallingConvention.WindowsX64 or CallingConvention.WindowsX86Cdecl => OperatingSystem.IsWindows(),
            CallingConvention.LinuxX64SystemV or CallingConvention.LinuxX86Cdecl => OperatingSystem.IsLinux(),
            CallingConvention.MacOSX64SystemV => OperatingSystem.IsMacOS(),
            _ => false
        };
        if (!abiMatches || target.Abi.PointerBytes != IntPtr.Size)
            return false;

        void* buffer = null;
        CodeOwner? code = null;
        try
        {
            buffer = NativeMemory.AlignedAlloc(FloatingConstants.FxSaveBytes, FloatingConstants.FxSaveAlignment);
            if (buffer == null)
                throw new OutOfMemoryException();
            NativeMemory.Clear(buffer, FloatingConstants.FxSaveBytes);
            code = CodeOwner.Publish(BuildFloatingProbe(target));
            var capture = (delegate* unmanaged[Cdecl]<nint, void>)code.Entry;
            capture((nint)buffer);
            mask = *(uint*)((byte*)buffer + FloatingConstants.MxcsrMaskOffset);
            return true;
        }
        catch (Exception exception) when (TryClassifyUnavailable(exception, out _))
        {
            return false;
        }
        finally
        {
            try
            {
                code?.Dispose();
            }
            finally
            {
                NativeMemory.AlignedFree(buffer);
            }
        }
    }

    private static MachineImage BuildFloatingProbe(Target target)
    {
        byte[] bytes;
        ArgumentLocation argument = target.Abi.IntegerArgument(0);
        if (target.Architecture == Architecture.X64)
        {
            if (!argument.IsRegister)
                throw new ArgumentException(AbiErrors.Description);
            var emitter = new X64.Emitter();
            emitter.SaveFloatingState((X64.Register)argument.Register, 0);
            emitter.Return();
            bytes = emitter.ToArray();
        }
        else if (target.Architecture == Architecture.X86)
        {
            var emitter = new X86.Emitter();
            emitter.Load(X86.Register.Esp, argument.StackOffset, X86.Register.Eax);
            emitter.SaveFloatingState(X86.Register.Eax, 0);
            emitter.Return();
            bytes = emitter.ToArray();
        }
        else
            throw new ArgumentException(AbiErrors.Platform);

        var layout = new EntryLayout(target, 0, target.Abi.ReturnAddressBytes,
            0, 0, [], [], []);
        var unwind = new UnwindDefinition(layout, CodeShape.Entry, bytes.Length, 0, []);
        return new MachineImage(target, bytes, 0, [], unwind);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.targets`

Le pont C déjà décrit doit être livré avec l’assembly : un `DllImport` sans bibliothèque construite ne constitue pas un raccordement. Le fichier suivant construit une bibliothèque universelle macOS, depuis macOS, et l’inclut dans les éléments copiés aux consommateurs. Une compilation croisée depuis Windows/Linux doit fournir `RmlMacJitLibrary` explicitement ; elle ne produit pas silencieusement un binaire macOS manquant. Aucun droit JIT n’est ajouté au processus hôte par ce fichier.

```xml
<Project>
  <PropertyGroup>
    <RmlMacJitName>libretromedialab.chips.dynarec.macos.dylib</RmlMacJitName>
    <RmlMacJitHost>$([MSBuild]::IsOSPlatform('OSX'))</RmlMacJitHost>
    <RmlMacJitNeeded Condition="'$(RmlMacJitHost)' == 'true' Or $([System.String]::Copy('$(RuntimeIdentifier)').StartsWith('osx-'))">true</RmlMacJitNeeded>
    <RmlMacJitCompiler Condition="'$(RmlMacJitCompiler)' == ''">clang</RmlMacJitCompiler>
    <RmlMacJitDirectory>$([System.IO.Path]::Combine('$(MSBuildProjectDirectory)', '$(IntermediateOutputPath)', 'native', 'macos'))/</RmlMacJitDirectory>
    <RmlMacJitBuild Condition="'$(RmlMacJitLibrary)' == '' And '$(RmlMacJitHost)' == 'true'">true</RmlMacJitBuild>
    <RmlMacJitSource>$(MSBuildThisFileDirectory)Native.Jit.Mapping.c</RmlMacJitSource>
    <RmlMacJitHeader>$(MSBuildThisFileDirectory)Native.Jit.Mapping.h</RmlMacJitHeader>
    <RmlMacJitLibrary Condition="'$(RmlMacJitLibrary)' == '' And '$(RmlMacJitHost)' == 'true'">$(RmlMacJitDirectory)$(RmlMacJitName)</RmlMacJitLibrary>
  </PropertyGroup>

  <ItemGroup Condition="'$(RmlMacJitNeeded)' == 'true' And '$(RmlMacJitLibrary)' != ''">
    <None Include="$(RmlMacJitLibrary)"
          Link="$(RmlMacJitName)"
          TargetPath="$(RmlMacJitName)"
          CopyToOutputDirectory="PreserveNewest"
          CopyToPublishDirectory="PreserveNewest"
          Pack="true"
          PackagePath="runtimes/osx/native/$(RmlMacJitName)" />
  </ItemGroup>

  <Target Name="ValidateRmlMacJitLibrary"
          BeforeTargets="PrepareForBuild;GetCopyToOutputDirectoryItems"
          Condition="'$(RmlMacJitNeeded)' == 'true'">
    <Error Condition="'$(RmlMacJitLibrary)' == ''"
           Text="A macOS target requires RmlMacJitLibrary when building outside macOS." />
    <Error Condition="'$(RmlMacJitBuild)' != 'true' And !Exists('$(RmlMacJitLibrary)')"
           Text="RmlMacJitLibrary does not identify an existing macOS native library." />
  </Target>

  <Target Name="BuildRmlMacJitLibrary"
          BeforeTargets="PrepareForBuild;GetCopyToOutputDirectoryItems"
          DependsOnTargets="ValidateRmlMacJitLibrary"
          Inputs="$(RmlMacJitSource);$(RmlMacJitHeader);$(MSBuildThisFileFullPath)"
          Outputs="$(RmlMacJitLibrary)"
          Condition="'$(RmlMacJitBuild)' == 'true' And '$(RmlMacJitNeeded)' == 'true'">
    <MakeDir Directories="$([System.IO.Path]::GetDirectoryName('$(RmlMacJitLibrary)'))" />
    <Exec Command="&quot;$(RmlMacJitCompiler)&quot; -dynamiclib -O2 -Wall -Wextra -Werror -fvisibility=hidden -arch arm64 -arch x86_64 -mmacosx-version-min=11.0 -Wl,-install_name,@rpath/$(RmlMacJitName) &quot;$(RmlMacJitSource)&quot; -o &quot;$(RmlMacJitLibrary)&quot;" />
  </Target>
</Project>
```

### Modifier `src/RetroMediaLab.Chips/RetroMediaLab.Chips.csproj`

Ajouter immédiatement avant le `</Project>` final, en conservant toutes les propriétés, références et déclarations `InternalsVisibleTo` existantes :

```xml
  <Import Project="Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.targets" />
```

La construction et le déploiement restent à exécuter ultérieurement : aucun des outils décrits ci-dessus n’est lancé pendant la rédaction.

## 3. IR typée et construction des blocs

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs`

Référence directe : Dynarmic `ir/basic_block.h` (bloc ordonné et terminal unique), `ir/microinstruction.h` et `ir/value.h` (valeurs typées, définitions et usages). Adaptation : représentation C# en tableaux, types invités indépendants du CPU, champs explicites pour état et mémoire. Ce fichier définit l’IR commune ; aucun opcode d’une machine n’est décodé ici.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal enum IrType : byte { I32, I64, F32, F64, V128 }
    internal enum IrOp : byte
    {
        Constant, Copy, LoadState, StoreState,
        Add, Subtract, Multiply, And, Or, Xor, Not, Negate,
        ShiftLeft, ShiftRight, ShiftArithmetic, RotateRight,
        Equal, LessSigned, LessUnsigned, Select,
        ZeroExtend, SignExtend, Truncate, Bitcast,
        FloatAdd, FloatSubtract, FloatMultiply, FloatDivide, FloatSqrt,
        VectorAnd, VectorOr, VectorXor, VectorAddF32, VectorMultiplyF32,
        ReadMemory, WriteMemory, Call, Checkpoint
    }

    internal readonly record struct Value(int Id, IrType Type)
    {
        internal static Value None => new(-1, default);
        internal bool IsNone => Id < 0;
    }

    internal readonly record struct Key(ulong Pc, ulong Mode, ulong Variant);
    internal readonly record struct Dependency(ulong Space, ulong Address, ulong Length)
    {
        internal bool Overlaps(Dependency other)
            => Space == other.Space && Length != 0 && other.Length != 0 &&
               (Address <= other.Address ? other.Address - Address < Length
                                        : Address - other.Address < other.Length);
        internal void Validate()
        {
            if (Length == 0 || Length - 1 > ulong.MaxValue - Address)
                throw new ArgumentOutOfRangeException(nameof(Length));
        }
    }

    internal enum ByteOrder : byte { Little, Big }
    internal enum Exit : uint { Dispatch, Budget, Interrupt, Fault, CodeChanged, Interpret, Halt, Stopped }
    internal readonly record struct Access(
        ulong Space, int Bytes, int Alignment, ByteOrder Order, bool SignExtend);
    internal readonly record struct Destination(Value Pc, Value Mode, Value Variant);
    internal readonly record struct Terminal(
        Value Condition, Destination Taken, Destination NotTaken, uint Cycles, Exit Reason);

    internal readonly record struct Instruction(
        IrOp Op, Value Result, Value A, Value B, Value C,
        ulong Immediate = 0, ulong High = 0, int Offset = 0, int Auxiliary = 0)
    {
        internal bool HasEffects => Op is IrOp.StoreState or IrOp.ReadMemory
            or IrOp.WriteMemory or IrOp.Call or IrOp.Checkpoint;
        internal bool IsBarrier => Op is IrOp.ReadMemory or IrOp.WriteMemory or IrOp.Call;
    }

    internal sealed class CallSite
    {
        private readonly Value[] _arguments;
        internal int Helper { get; }
        internal ReadOnlySpan<Value> Arguments => _arguments;
        internal CallSite(int helper, ReadOnlySpan<Value> arguments)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(helper);
            Helper = helper;
            _arguments = arguments.ToArray();
        }
    }

    internal sealed class IrBlock
    {
        internal Key Key { get; }
        internal int StateBytes { get; }
        internal Instruction[] Instructions { get; }
        internal IrType[] Types { get; }
        internal Access[] Accesses { get; }
        internal CallSite[] Calls { get; }
        internal bool FloatingStatusObservable { get; }
        internal Dependency[] Dependencies { get; }
        internal byte[] GuestSnapshot { get; }
        internal Terminal Terminal { get; }

        internal IrBlock(Key key, int stateBytes, Instruction[] instructions,
            IrType[] types, Access[] accesses, CallSite[] calls, Dependency[] dependencies,
            ReadOnlySpan<byte> guestSnapshot, Terminal terminal, bool floatingStatusObservable = true)
        {
            Key = key;
            StateBytes = stateBytes;
            Instructions = (Instruction[])instructions.Clone();
            Types = (IrType[])types.Clone();
            Accesses = (Access[])accesses.Clone();
            Calls = calls.Select(c => new CallSite(c.Helper, c.Arguments)).ToArray();
            FloatingStatusObservable = floatingStatusObservable;
            Dependencies = (Dependency[])dependencies.Clone();
            GuestSnapshot = guestSnapshot.ToArray();
            Terminal = terminal;
        }
    }

    internal static int Bytes(IrType type) => type switch
    {
        IrType.I32 or IrType.F32 => sizeof(uint),
        IrType.I64 or IrType.F64 => sizeof(ulong),
        IrType.V128 => 2 * sizeof(ulong),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
```


### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs`

Références : Dynarmic `Block::AppendNewInst` et `IR::IREmitter` ; ARMeilleure `EmitterContext` et `Operand.Factory`. Adaptation : constructeur de bloc SSA linéaire, chaque résultat défini une fois, mémoire et checkpoints ordonnés. La vérification complète est exécutée avant que le frontend puisse soumettre le bloc à la compilation.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class Builder(Key key, int stateBytes, bool floatingStatusObservable = true)
    {
        private readonly List<Instruction> _instructions = [];
        private readonly List<IrType> _types = [];
        private readonly List<Access> _accesses = [];
        private readonly List<CallSite> _calls = [];
        private bool _finished;

        private Value Define(IrType type)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            var value = new Value(_types.Count, type);
            _types.Add(type);
            return value;
        }

        internal Value Constant(uint value) => Constant(IrType.I32, value);
        internal Value Constant(ulong value) => Constant(IrType.I64, value);
        internal Value Constant(IrType type, ulong low, ulong high = 0)
        {
            Value result = Define(type);
            _instructions.Add(new(IrOp.Constant, result, Value.None, Value.None, Value.None,
                type is IrType.I32 or IrType.F32 ? (uint)low : low, high));
            return result;
        }

        internal Value Unary(IrOp op, Value source, IrType type)
        {
            Value result = Define(type);
            _instructions.Add(new(op, result, source, Value.None, Value.None));
            return result;
        }

        internal Value Binary(IrOp op, Value left, Value right, IrType type)
        {
            Value result = Define(type);
            _instructions.Add(new(op, result, left, right, Value.None));
            return result;
        }

        internal Value Choose(Value condition, Value taken, Value notTaken)
        {
            Value result = Define(taken.Type);
            _instructions.Add(new(IrOp.Select, result, condition, taken, notTaken));
            return result;
        }

        internal Value LoadState(int offset, IrType type)
        {
            Value result = Define(type);
            _instructions.Add(new(IrOp.LoadState, result, Value.None, Value.None, Value.None,
                Offset: offset));
            return result;
        }

        internal void StoreState(int offset, Value value)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.StoreState, Value.None, value, Value.None, Value.None,
                Offset: offset));
        }

        internal Value Read(Value address, IrType type, Access access, uint cyclesBeforeAccess = 0)
        {
            Value result = Define(type);
            int index = _accesses.Count;
            _accesses.Add(access);
            _instructions.Add(new(IrOp.ReadMemory, result, address, Value.None, Value.None,
                Immediate: cyclesBeforeAccess, Auxiliary: index));
            return result;
        }

        internal void Write(Value address, Value value, Access access, uint cyclesBeforeAccess = 0)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            int index = _accesses.Count;
            _accesses.Add(access);
            _instructions.Add(new(IrOp.WriteMemory, Value.None, address, value, Value.None,
                Immediate: cyclesBeforeAccess, Auxiliary: index));
        }

        internal Value Call(int helper, IrType? resultType, ReadOnlySpan<Value> arguments, uint cyclesBeforeCall = 0)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            Value result = resultType is IrType type ? Define(type) : Value.None;
            int index = _calls.Count;
            _calls.Add(new CallSite(helper, arguments));
            _instructions.Add(new(IrOp.Call, result, Value.None, Value.None, Value.None,
                Immediate: cyclesBeforeCall, Auxiliary: index));
            return result;
        }

        internal void Checkpoint(ulong guestPc, uint cyclesBefore)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.Checkpoint, Value.None, Value.None, Value.None, Value.None,
                guestPc, cyclesBefore));
        }

        internal IrBlock Finish(Terminal terminal, ReadOnlySpan<byte> snapshot,
            ReadOnlySpan<Dependency> dependencies)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            var block = new IrBlock(key, stateBytes, _instructions.ToArray(), _types.ToArray(),
                _accesses.ToArray(), _calls.ToArray(), dependencies.ToArray(), snapshot, terminal,
                floatingStatusObservable);
            Verify(block);
            _finished = true;
            return block;
        }
    }
}
```


### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs`

Références : Dynarmic `ir/opt/verification_pass.cpp` (vérification des types, définitions et usages) et ARMeilleure `IntermediateRepresentation/OperandType.cs`. Adaptation : dominance linéaire du bloc, bornes du contexte, effets mémoire et checkpoints de sortie. Une IR invalide est refusée avant émission, sans tenter de l’exécuter.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static void Verify(IrBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(block.StateBytes);
        var defined = new bool[block.Types.Length];
        foreach (IrType type in block.Types) Require(Enum.IsDefined(type));
        Span<Value> inputs = stackalloc Value[3];
        bool checkpoint = false;
        ulong previousCycles = 0;
        ulong latestAccess = 0;
        foreach (Dependency dependency in block.Dependencies) dependency.Validate();
        foreach (Access access in block.Accesses)
        {
            if (access.Bytes is not (1 or 2 or 4 or 8 or 16) || access.Alignment <= 0 ||
                !System.Numerics.BitOperations.IsPow2((uint)access.Alignment) ||
                access.Alignment > access.Bytes || (uint)access.Order > (uint)ByteOrder.Big)
                throw new ArgumentException(IrErrors.Access);
        }

        foreach (Instruction node in block.Instructions)
        {
            if (!Enum.IsDefined(node.Op)) throw new ArgumentException(IrErrors.Operation);
            foreach (Value input in Inputs(block, node, inputs))
            {
                if ((uint)input.Id >= (uint)defined.Length || !defined[input.Id] ||
                    block.Types[input.Id] != input.Type)
                    throw new ArgumentException(IrErrors.Definition);
            }
            bool effectOnly = node.Op is IrOp.StoreState or IrOp.WriteMemory or IrOp.Checkpoint;
            if (node.Op != IrOp.Call && effectOnly != node.Result.IsNone)
                throw new ArgumentException(IrErrors.Result);
            if (!node.Result.IsNone)
            {
                if ((uint)node.Result.Id >= (uint)defined.Length || defined[node.Result.Id] ||
                    block.Types[node.Result.Id] != node.Result.Type)
                    throw new ArgumentException(IrErrors.Definition);
            }
            switch (node.Op)
            {
                case IrOp.Constant:
                    Require(node.A.IsNone && node.B.IsNone && node.C.IsNone);
                    Require(node.Result.Type == IrType.V128 || node.High == 0);
                    Require(node.Result.Type is not (IrType.I32 or IrType.F32) || node.Immediate <= uint.MaxValue);
                    break;
                case IrOp.Copy:
                    Require(node.Result.Type == node.A.Type);
                    break;
                case IrOp.LoadState:
                case IrOp.StoreState:
                    int width = Bytes(node.Op == IrOp.LoadState ? node.Result.Type : node.A.Type);
                    Require(node.Offset >= 0 && node.Offset <= block.StateBytes - width);
                    break;
                case IrOp.Select:
                    Require(node.A.Type == IrType.I32 && node.B.Type == node.C.Type && node.Result.Type == node.B.Type);
                    break;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                    Require(node.A.Type == IrType.I32 && node.Result.Type == IrType.I64);
                    break;
                case IrOp.Truncate:
                    Require(node.A.Type == IrType.I64 && node.Result.Type == IrType.I32);
                    break;
                case IrOp.Bitcast:
                    Require(Bytes(node.A.Type) == Bytes(node.Result.Type));
                    break;
                case IrOp.Not:
                case IrOp.Negate:
                    Require(Integer(node.A.Type) && node.Result.Type == node.A.Type);
                    break;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    Require(Integer(node.A.Type) && node.B.Type == node.A.Type && node.Result.Type == IrType.I32);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    Require(Integer(node.A.Type) && node.B.Type == IrType.I32 && node.Result.Type == node.A.Type);
                    break;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    Require(Integer(node.A.Type) && node.A.Type == node.B.Type && node.Result.Type == node.A.Type);
                    break;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                    Require(Floating(node.A.Type) && node.A.Type == node.B.Type && node.Result.Type == node.A.Type);
                    break;
                case IrOp.FloatSqrt:
                    Require(Floating(node.A.Type) && node.Result.Type == node.A.Type);
                    break;
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                case IrOp.VectorAddF32:
                case IrOp.VectorMultiplyF32:
                    Require(node.A.Type == IrType.V128 && node.B.Type == IrType.V128 && node.Result.Type == IrType.V128);
                    break;
                case IrOp.ReadMemory:
                case IrOp.WriteMemory:
                    Require(checkpoint && Integer(node.A.Type) && (uint)node.Auxiliary < (uint)block.Accesses.Length);
                    ObserveCallbackTime(node);
                    Access access = block.Accesses[node.Auxiliary];
                    IrType dataType = node.Op == IrOp.ReadMemory ? node.Result.Type : node.B.Type;
                    Require(access.Bytes == Bytes(dataType) || (dataType == IrType.I32 && access.Bytes < sizeof(uint)));
                    Require(!access.SignExtend || (node.Op == IrOp.ReadMemory &&
                        dataType == IrType.I32 && access.Bytes < sizeof(uint)));
                    break;
                case IrOp.Call:
                    Require(checkpoint && (uint)node.Auxiliary < (uint)block.Calls.Length);
                    ObserveCallbackTime(node);
                    break;
                case IrOp.Checkpoint:
                    Require(node.High >= previousCycles && node.High >= latestAccess && node.High <= block.Terminal.Cycles);
                    previousCycles = node.High;
                    checkpoint = true;
                    break;
                default:
                    throw new ArgumentException(IrErrors.Operation);
            }
            if (!node.Result.IsNone) defined[node.Result.Id] = true;
        }
        if (!block.Terminal.Condition.IsNone)
            CheckTerminalValue(block.Terminal.Condition, IrType.I32);
        CheckDestination(block.Terminal.Taken);
        if (!block.Terminal.Condition.IsNone) CheckDestination(block.Terminal.NotTaken);
        Require(Enum.IsDefined(block.Terminal.Reason));
        Require(block.Terminal.Cycles != 0 || block.Terminal.Reason != Exit.Dispatch);

        void ObserveCallbackTime(Instruction node)
        {
            Require(node.Immediate <= block.Terminal.Cycles - previousCycles);
            ulong position = previousCycles + node.Immediate;
            Require(position >= latestAccess);
            latestAccess = position;
        }

        void CheckTerminalValue(Value value, IrType type)
            => Require(value.Type == type && (uint)value.Id < (uint)defined.Length && defined[value.Id]);
        void CheckDestination(Destination destination)
        {
            CheckTerminalValue(destination.Pc, IrType.I64);
            CheckTerminalValue(destination.Mode, IrType.I64);
            CheckTerminalValue(destination.Variant, IrType.I64);
        }
    }

    internal static bool Integer(IrType type) => type is IrType.I32 or IrType.I64;
    internal static bool Floating(IrType type) => type is IrType.F32 or IrType.F64;
    private static void Require(bool condition)
    {
        if (!condition) throw new ArgumentException(IrErrors.Type);
    }

    internal static ReadOnlySpan<Value> Inputs(IrBlock block, Instruction node, Span<Value> scratch)
    {
        if (node.Op == IrOp.Call)
        {
            if ((uint)node.Auxiliary >= (uint)block.Calls.Length)
                throw new ArgumentException(IrErrors.Access);
            return block.Calls[node.Auxiliary].Arguments;
        }
        int count = node.Op switch
        {
            IrOp.Constant or IrOp.LoadState or IrOp.Checkpoint => 0,
            IrOp.Copy or IrOp.StoreState or IrOp.Not or IrOp.Negate or IrOp.ZeroExtend or
            IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast or IrOp.FloatSqrt or IrOp.ReadMemory => 1,
            IrOp.Select => 3,
            _ => 2
        };
        if (count > 0) scratch[0] = node.A;
        if (count > 1) scratch[1] = node.B;
        if (count > 2) scratch[2] = node.C;
        return scratch.Slice(0, count);
    }

    internal static bool HasEffects(IrBlock block, Instruction node)
        => node.HasEffects || block.FloatingStatusObservable && (node.Op is
            IrOp.FloatAdd or IrOp.FloatSubtract or IrOp.FloatMultiply or IrOp.FloatDivide or
            IrOp.FloatSqrt or IrOp.VectorAddF32 or IrOp.VectorMultiplyF32);

}
```


### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.IR.Diagnostics.cs`

Diagnostics techniques centralisés conformément à l’organisation de Chips. Aucun libellé propre à une machine et aucune dépendance vers Emulation ou MediaEngine.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class IrErrors
    {
        internal const string Access = "Invalid IR memory access descriptor.";
        internal const string Operation = "Unknown IR operation.";
        internal const string Definition = "IR values must be defined once before use with their declared type.";
        internal const string Result = "IR operation has an invalid result.";
        internal const string Type = "IR operand type, state range or terminal contract is invalid.";
        internal const string Allocation = "Invalid native register or spill-home ownership.";
        internal const string FrameBusy = "The native execution frame is already in use.";
        internal const string CallbackTiming = "A callback advanced cycles outside its declared instruction boundary.";
        internal const string State = "Invalid native guest state storage.";
        internal const string Progress = "An interpreted instruction returned without advancing or stopping.";
        internal const string Capture = "A frontend returned an inconsistent code capture.";
        internal const string Compilation = "Invalid background compilation ownership or lifecycle.";
        internal const string Link = "Invalid native block link or owner thread.";
        internal const string MemoryLayout = "Invalid software fast-memory layout or mapping.";
    }
}
```


## 4. Transformations de l’IR

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Dead.Code.cs`

Algorithme repris : Dynarmic, `ir/opt/dead_code_elimination_pass.cpp`, `Optimization::DeadCodeElimination` : parcours inverse, élimination d’un résultat sans utilisation et sans effet secondaire. Adaptation aux tableaux SSA : les racines sont les valeurs du terminal ; seules les instructions conservées rendent leurs opérandes vivants. Le parcours inverse propage cette propriété en une passe. Les appels, lectures susceptibles de faute, écritures, checkpoints et opérations flottantes dont les flags sont observables sont conservés.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock EliminateDeadCode(IrBlock block)
    {
        var live = new bool[block.Types.Length];
        var keep = new bool[block.Instructions.Length];
        Mark(block.Terminal.Condition);
        MarkDestination(block.Terminal.Taken);
        if (!block.Terminal.Condition.IsNone)
            MarkDestination(block.Terminal.NotTaken);

        int retained = 0;
        Span<Value> scratch = stackalloc Value[3];
        for (int index = block.Instructions.Length - 1; index >= 0; index--)
        {
            Instruction node = block.Instructions[index];
            bool used = node.Result.Id >= 0 && live[node.Result.Id];
            if (!used && !HasEffects(block, node))
                continue;

            keep[index] = true;
            retained++;
            foreach (Value input in Inputs(block, node, scratch))
                Mark(input);
        }

        if (retained == block.Instructions.Length)
            return block;

        var instructions = new Instruction[retained];
        int output = 0;
        for (int index = 0; index < keep.Length; index++)
        {
            if (keep[index])
                instructions[output++] = block.Instructions[index];
        }

        // Value identities stay stable. Unused type entries require no native register.
        return new IrBlock(
            block.Key,
            block.StateBytes,
            instructions,
            block.Types,
            block.Accesses,
            block.Calls,
            block.Dependencies,
            block.GuestSnapshot,
            block.Terminal,
            block.FloatingStatusObservable);

        void Mark(Value value)
        {
            if (value.Id >= 0)
                live[value.Id] = true;
        }

        void MarkDestination(Destination destination)
        {
            Mark(destination.Pc);
            Mark(destination.Mode);
            Mark(destination.Variant);
        }
    }
}
```

Aucune assertion de gain mesuré : cette passe est écrite et confrontée au parcours de la référence, mais elle n’est ni compilée ni exécutée dans ce travail documentaire.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Identity.cs`

Algorithme repris : Dynarmic `IdentityRemovalPass`, résolution des chaînes d’identités dans les arguments avant retrait des instructions Identity. Adaptation : la forme SSA linéaire autorise un tableau de représentants déjà résolus, sans recherche répétée à l’exécution native. Les arguments d’appels, conservés hors des instructions, et les destinations du terminal sont réécrits aussi.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock RemoveIdentities(IrBlock block)
    {
        var representatives = new Value[block.Types.Length];
        for (int id = 0; id < representatives.Length; id++)
            representatives[id] = new Value(id, block.Types[id]);

        var instructions = new List<Instruction>(block.Instructions.Length);
        var calls = new List<CallSite>();
        bool changed = false;
        foreach (Instruction original in block.Instructions)
        {
            Instruction node = original with
            {
                A = Resolve(original.A),
                B = Resolve(original.B),
                C = Resolve(original.C)
            };

            if (node.Op == IrOp.Copy)
            {
                representatives[node.Result.Id] = node.A;
                changed = true;
                continue;
            }

            if (node.Op == IrOp.Call)
            {
                CallSite oldCall = block.Calls[node.Auxiliary];
                var arguments = new Value[oldCall.Arguments.Length];
                for (int index = 0; index < arguments.Length; index++)
                {
                    Value old = oldCall.Arguments[index];
                    arguments[index] = Resolve(old);
                    changed |= old != arguments[index];
                }
                node = node with { Auxiliary = calls.Count };
                calls.Add(new CallSite(oldCall.Helper, arguments));
            }

            changed |= node.A != original.A || node.B != original.B || node.C != original.C;
            instructions.Add(node);
        }

        if (!changed)
            return block;

        Terminal oldTerminal = block.Terminal;
        var terminal = oldTerminal with
        {
            Condition = Resolve(oldTerminal.Condition),
            Taken = ResolveDestination(oldTerminal.Taken),
            NotTaken = oldTerminal.Condition.IsNone
                ? oldTerminal.NotTaken
                : ResolveDestination(oldTerminal.NotTaken)
        };
        return new IrBlock(
            block.Key,
            block.StateBytes,
            instructions.ToArray(),
            block.Types,
            block.Accesses,
            calls.ToArray(),
            block.Dependencies,
            block.GuestSnapshot,
            terminal,
            block.FloatingStatusObservable);

        Value Resolve(Value value)
            => value.IsNone ? value : representatives[value.Id];

        Destination ResolveDestination(Destination destination)
            => new(
                Resolve(destination.Pc),
                Resolve(destination.Mode),
                Resolve(destination.Variant));
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Constant.Folding.cs`

Référence : ARMeilleure `CodeGen/Optimizations/ConstantFolding.cs`, `RunPass`, `EvaluateBinaryI32` et `EvaluateBinaryI64`. Les constantes connues sont propagées dans l’ordre SSA ; le calcul entier respecte la largeur de l’opération. Les décalages de l’IR sont définis modulo 32 ou 64 ; le frontend doit exprimer séparément les règles de son ISA pour les grands décalages et la retenue. Aucune opération arithmétique flottante n’est évaluée par cette passe : son résultat et ses flags dépendent de l’environnement invité.

```csharp
using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock FoldConstants(IrBlock block)
    {
        var known = new bool[block.Types.Length];
        var low = new ulong[block.Types.Length];
        var high = new ulong[block.Types.Length];
        var instructions = (Instruction[])block.Instructions.Clone();
        bool changed = false;

        for (int index = 0; index < instructions.Length; index++)
        {
            Instruction node = instructions[index];
            if (node.Result.IsNone)
                continue;

            if (node.Op == IrOp.Constant)
            {
                Remember(node.Result, node.Immediate, node.High);
                continue;
            }

            if (node.Op == IrOp.Select && IsKnown(node.A))
            {
                Value selected = low[node.A.Id] != 0 ? node.B : node.C;
                node = new Instruction(IrOp.Copy, node.Result, selected, Value.None, Value.None);
                instructions[index] = node;
                changed = true;
            }

            if (!TryEvaluate(node, out ulong value, out ulong upper))
                continue;

            if (Bytes(node.Result.Type) == sizeof(uint))
                value = unchecked((uint)value);
            if (node.Result.Type != IrType.V128)
                upper = 0;

            instructions[index] = new Instruction(
                IrOp.Constant, node.Result, Value.None, Value.None, Value.None,
                value, upper);
            Remember(node.Result, value, upper);
            changed = true;
        }

        return !changed ? block : new IrBlock(
            block.Key, block.StateBytes, instructions, block.Types,
            block.Accesses, block.Calls, block.Dependencies,
            block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);

        bool IsKnown(Value value) => !value.IsNone && known[value.Id];

        void Remember(Value result, ulong value, ulong upper)
        {
            known[result.Id] = true;
            low[result.Id] = value;
            high[result.Id] = upper;
        }

        bool TryEvaluate(Instruction node, out ulong value, out ulong upper)
        {
            value = upper = 0;
            if (!IsKnown(node.A))
                return false;
            ulong a = low[node.A.Id];
            ulong ah = high[node.A.Id];

            switch (node.Op)
            {
                case IrOp.Copy:
                case IrOp.Bitcast:
                    value = a;
                    upper = ah;
                    return true;
                case IrOp.ZeroExtend:
                    value = unchecked((uint)a);
                    return true;
                case IrOp.SignExtend:
                    value = unchecked((ulong)(long)(int)a);
                    return true;
                case IrOp.Truncate:
                    value = unchecked((uint)a);
                    return true;
                case IrOp.Not:
                    value = ~a;
                    return true;
                case IrOp.Negate:
                    value = unchecked(0UL - a);
                    return true;
            }

            if (!IsKnown(node.B))
                return false;
            ulong b = low[node.B.Id];
            bool narrow = node.A.Type == IrType.I32;
            int shift = unchecked((int)b);
            switch (node.Op)
            {
                case IrOp.Add: value = unchecked(a + b); break;
                case IrOp.Subtract: value = unchecked(a - b); break;
                case IrOp.Multiply: value = unchecked(a * b); break;
                case IrOp.And: value = a & b; break;
                case IrOp.Or: value = a | b; break;
                case IrOp.Xor: value = a ^ b; break;
                case IrOp.Equal: value = a == b ? 1UL : 0UL; break;
                case IrOp.LessUnsigned: value = a < b ? 1UL : 0UL; break;
                case IrOp.LessSigned:
                    value = (narrow
                        ? unchecked((int)a) < unchecked((int)b)
                        : unchecked((long)a) < unchecked((long)b)) ? 1UL : 0UL;
                    break;
                case IrOp.ShiftLeft:
                    value = narrow ? unchecked((uint)a << shift) : a << shift;
                    break;
                case IrOp.ShiftRight:
                    value = narrow ? unchecked((uint)a >> shift) : a >> shift;
                    break;
                case IrOp.ShiftArithmetic:
                    value = narrow
                        ? unchecked((uint)((int)a >> shift))
                        : unchecked((ulong)((long)a >> shift));
                    break;
                case IrOp.RotateRight:
                    value = narrow
                        ? BitOperations.RotateRight(unchecked((uint)a), shift)
                        : BitOperations.RotateRight(a, shift);
                    break;
                case IrOp.VectorAnd:
                    value = a & b;
                    upper = ah & high[node.B.Id];
                    break;
                case IrOp.VectorOr:
                    value = a | b;
                    upper = ah | high[node.B.Id];
                    break;
                case IrOp.VectorXor:
                    value = a ^ b;
                    upper = ah ^ high[node.B.Id];
                    break;
                default:
                    return false;
            }
            return true;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Optimization.cs`

Référence : ARMeilleure `Optimizer.RunPass`, répétition des éliminations, du repliement et de la propagation des copies jusqu’à stabilité. Adaptation : les passes renvoient le bloc original lorsqu’elles ne changent rien. Chaque réécriture réduit le nombre d’instructions utiles ou remplace une opération par une constante/copie ; aucune passe ne recrée l’opération supprimée. Les identités algébriques ci-dessous sont exclusivement entières.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static IrBlock Optimize(IrBlock input)
    {
        Verify(input);
        IrBlock block = input;
        while (true)
        {
            IrBlock previous = block;
            block = RemoveIdentities(block);
            block = FoldConstants(block);
            block = ForwardState(block);
            block = SimplifyIntegers(block);
            block = RemoveIdentities(block);
            block = EliminateDeadCode(block);
            if (ReferenceEquals(previous, block))
                break;
        }
        Verify(block);
        return block;
    }

    private static IrBlock SimplifyIntegers(IrBlock block)
    {
        var constants = new Dictionary<int, ulong>();
        Instruction[]? rewritten = null;
        for (int index = 0; index < block.Instructions.Length; index++)
        {
            Instruction node = block.Instructions[index];
            if (node.Op == IrOp.Constant)
            {
                if (Integer(node.Result.Type))
                    constants.Add(node.Result.Id, node.Immediate);
                continue;
            }
            if (node.Result.IsNone || !Integer(node.Result.Type))
                continue;

            bool aKnown = constants.TryGetValue(node.A.Id, out ulong a);
            bool bKnown = constants.TryGetValue(node.B.Id, out ulong b);
            Instruction replacement = node;
            switch (node.Op)
            {
                case IrOp.Select when node.B == node.C:
                    replacement = Copy(node, node.B);
                    break;
                case IrOp.Add:
                case IrOp.Or:
                case IrOp.Xor:
                    if (bKnown && b == 0)
                        replacement = Copy(node, node.A);
                    else if (aKnown && a == 0)
                        replacement = Copy(node, node.B);
                    else if (node.Op == IrOp.Xor && node.A == node.B)
                        replacement = Zero(node);
                    break;
                case IrOp.Subtract:
                    if (node.A == node.B)
                        replacement = Zero(node);
                    else if (bKnown && b == 0)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.Multiply:
                    if ((aKnown && a == 0) || (bKnown && b == 0))
                        replacement = Zero(node);
                    else if (aKnown && a == 1)
                        replacement = Copy(node, node.B);
                    else if (bKnown && b == 1)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.And:
                    if ((aKnown && a == 0) || (bKnown && b == 0))
                        replacement = Zero(node);
                    else if (node.A == node.B)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    if (bKnown && b == 0)
                        replacement = Copy(node, node.A);
                    break;
                case IrOp.Equal when node.A == node.B:
                    replacement = new Instruction(
                        IrOp.Constant, node.Result, Value.None, Value.None, Value.None, 1);
                    break;
                case IrOp.LessSigned when node.A == node.B:
                case IrOp.LessUnsigned when node.A == node.B:
                    replacement = Zero(node);
                    break;
            }

            if (replacement == node)
                continue;
            rewritten ??= (Instruction[])block.Instructions.Clone();
            rewritten[index] = replacement;
            if (replacement.Op == IrOp.Constant)
                constants.Add(replacement.Result.Id, replacement.Immediate);
        }

        return rewritten is null ? block : new IrBlock(
            block.Key, block.StateBytes, rewritten, block.Types,
            block.Accesses, block.Calls, block.Dependencies,
            block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);

        static Instruction Copy(Instruction node, Value source)
            => new(IrOp.Copy, node.Result, source, Value.None, Value.None);

        static Instruction Zero(Instruction node)
            => new(IrOp.Constant, node.Result, Value.None, Value.None, Value.None);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.State.Forwarding.cs`

Algorithme de référence : Dynarmic `ir/opt/a32_get_set_elimination_pass.cpp`, `RegisterPass`, `do_get` et `do_set` : mémoriser la valeur SSA d’un registre, remplacer les lectures répétées et éliminer une écriture remplacée avant observation. Adaptation générique : des plages d’octets remplacent les numéros de registres A32. Les recouvrements partiels sont traités explicitement. Contrairement à un tableau fixe de registres A32, un slot partiellement écrasé n’est jamais réutilisé comme valeur complète.

`LoadState` et `StoreState` désignent exclusivement l’état privé du frontend, sans sémantique volatile. MMIO et accès physiques passent par `ReadMemory`, `WriteMemory` ou un helper. Un checkpoint peut devenir un point de sortie ; tous les stores antérieurs y restent observables. Les barrières oublient donc les valeurs et les candidats à suppression.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    private readonly record struct StateValue(
        int Offset, IrType Type, Value Value, int StoreIndex)
    {
        internal int End => checked(Offset + Bytes(Type));
    }

    internal static IrBlock ForwardState(IrBlock block)
    {
        var values = new List<StateValue>();
        var removed = new bool[block.Instructions.Length];
        Instruction[]? rewritten = null;

        for (int index = 0; index < block.Instructions.Length; index++)
        {
            Instruction node = block.Instructions[index];
            if (node.IsBarrier || node.Op == IrOp.Checkpoint)
            {
                values.Clear();
                continue;
            }

            if (node.Op == IrOp.LoadState)
            {
                int end = checked(node.Offset + Bytes(node.Result.Type));
                int exact = values.FindIndex(v =>
                    v.Offset == node.Offset && v.Type == node.Result.Type);
                if (exact >= 0)
                {
                    rewritten ??= (Instruction[])block.Instructions.Clone();
                    rewritten[index] = new Instruction(
                        IrOp.Copy, node.Result, values[exact].Value, Value.None, Value.None);
                    continue;
                }

                // This read remains a real load. It observes every overlapping store.
                for (int slot = 0; slot < values.Count; slot++)
                {
                    StateValue old = values[slot];
                    if (old.Offset < end && node.Offset < old.End)
                        values[slot] = old with { StoreIndex = -1 };
                }
                values.Add(new StateValue(node.Offset, node.Result.Type, node.Result, -1));
                continue;
            }

            if (node.Op != IrOp.StoreState)
                continue;

            int storeEnd = checked(node.Offset + Bytes(node.A.Type));
            for (int slot = values.Count - 1; slot >= 0; slot--)
            {
                StateValue old = values[slot];
                if (old.Offset >= storeEnd || node.Offset >= old.End)
                    continue;

                if (old.StoreIndex >= 0 && node.Offset <= old.Offset && storeEnd >= old.End)
                {
                    removed[old.StoreIndex] = true;
                    rewritten ??= (Instruction[])block.Instructions.Clone();
                }
                values.RemoveAt(slot);
            }
            values.Add(new StateValue(node.Offset, node.A.Type, node.A, index));
        }

        if (rewritten is null)
            return block;

        var instructions = new List<Instruction>(rewritten.Length);
        for (int index = 0; index < rewritten.Length; index++)
        {
            if (!removed[index])
                instructions.Add(rewritten[index]);
        }
        return new IrBlock(
            block.Key, block.StateBytes, instructions.ToArray(), block.Types,
            block.Accesses, block.Calls, block.Dependencies,
            block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);
    }
}
```

## 5. Vivacité et allocation des registres

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Allocation.Contracts.cs`

Les emplacements sont calculés avant l’émission native. Les transferts `Before` sont émis avant l’instruction ; ses sources sont lues avant l’écriture de sa destination, qui peut réutiliser un registre devenu mort. Les sauvegardes `AcrossCall` concernent seulement le chemin qui appelle effectivement un helper, notamment le chemin lent mémoire.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class AllocationConstants
    {
        internal const int SlotBytes = 16;
        internal const int NoRegister = -1;
        internal const int NoPosition = -1;
    }

    internal enum LocationKind : byte { Discard, Constant, Register, Home }
    internal enum TransferKind : byte { Save, Reload }

    internal readonly record struct Location(
        LocationKind Kind,
        IrType Type,
        int ValueId,
        int Register = AllocationConstants.NoRegister,
        int HighRegister = AllocationConstants.NoRegister,
        ulong Low = 0,
        ulong High = 0)
    {
        internal int HomeOffset => checked(ValueId * AllocationConstants.SlotBytes);
        internal bool IsVector => Type is IrType.F32 or IrType.F64 or IrType.V128;
    }

    internal readonly record struct RegisterTransfer(TransferKind Kind, Location Location);

    internal sealed record InstructionAllocation(
        Location[] Inputs,
        Location Result,
        RegisterTransfer[] Before,
        Location[] AcrossCall);

    internal sealed record RegisterPlan(
        InstructionAllocation[] Instructions,
        Location[] TerminalInputs,
        int HomeBytes,
        int MaxHelperArguments);

    internal sealed class LiveValue
    {
        internal Value Value { get; }
        internal int Definition { get; }
        internal int[] Uses { get; }
        internal bool IsConstant { get; }
        internal ulong Low { get; }
        internal ulong High { get; }
        internal int LastUse => Uses.Length == 0 ? Definition : Uses[^1];

        internal LiveValue(Value value, int definition, int[] uses,
            bool constant, ulong low, ulong high)
        {
            Value = value;
            Definition = definition;
            Uses = uses;
            IsConstant = constant;
            Low = low;
            High = high;
        }

        internal int NextUse(int position)
        {
            int index = Array.BinarySearch(Uses, position);
            if (index < 0)
                index = ~index;
            return index < Uses.Length ? Uses[index] : int.MaxValue;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Liveness.cs`

Référence : ARMeilleure `LinearScanAllocator.BuildIntervals` pour l’identification des définitions et usages, et Flycast `RegAlloc::SpillReg` pour la recherche de la prochaine utilisation. Adaptation au bloc SSA linéaire : une liste triée d’usages par valeur remplace un parcours de CFG et permet une recherche binaire. Les entrées de type devenues inutilisées après optimisation n’obtiennent pas d’intervalle fictif.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static LiveValue?[] AnalyzeLiveness(IrBlock block)
    {
        var uses = new List<int>?[block.Types.Length];
        var definitions = new int[block.Types.Length];
        Array.Fill(definitions, AllocationConstants.NoPosition);
        var constants = new bool[block.Types.Length];
        var low = new ulong[block.Types.Length];
        var high = new ulong[block.Types.Length];
        Span<Value> scratch = stackalloc Value[3];

        for (int position = 0; position < block.Instructions.Length; position++)
        {
            Instruction node = block.Instructions[position];
            foreach (Value value in Inputs(block, node, scratch))
                Use(value, position);
            if (node.Result.IsNone)
                continue;
            int id = node.Result.Id;
            definitions[id] = position;
            if (node.Op == IrOp.Constant)
            {
                constants[id] = true;
                low[id] = node.Immediate;
                high[id] = node.High;
            }
        }

        int terminalPosition = block.Instructions.Length;
        Use(block.Terminal.Condition, terminalPosition);
        UseDestination(block.Terminal.Taken);
        if (!block.Terminal.Condition.IsNone)
            UseDestination(block.Terminal.NotTaken);

        var result = new LiveValue?[block.Types.Length];
        for (int id = 0; id < result.Length; id++)
        {
            if (definitions[id] == AllocationConstants.NoPosition)
                continue;
            result[id] = new LiveValue(
                new Value(id, block.Types[id]), definitions[id],
                uses[id]?.ToArray() ?? [], constants[id], low[id], high[id]);
        }
        return result;

        void Use(Value value, int position)
        {
            if (value.IsNone)
                return;
            List<int> positions = uses[value.Id] ??= [];
            if (positions.Count == 0 || positions[^1] != position)
                positions.Add(position);
        }

        void UseDestination(Destination destination)
        {
            Use(destination.Pc, terminalPosition);
            Use(destination.Mode, terminalPosition);
            Use(destination.Variant, terminalPosition);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Register.Pools.cs`

Les registres scratch, de contexte, de pile, de frame et réservés par la plateforme ne sont jamais candidats. X18 reste réservé sur ARM64. Les paires I64 x86 utilisent deux vrais registres 32 bits ; aucun registre 64 bits fictif n’est introduit.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class RegisterPools
    {
        internal const int HardwareRegisterCount = 32;
        internal const int VectorScratchCount = 2;
        internal const int X86VectorCount = 8;
        internal const int X64VectorCount = 16;
        internal const int Arm64VectorCount = 32;
        internal const int MemoryHelperArguments = 3;

        internal static readonly int[] X86General =
        [
            (int)X86.Register.Ebx, (int)X86.Register.Ebp
        ];
        internal static readonly int[] X64General =
        [
            (int)X64.Register.Rbx, (int)X64.Register.Rsi, (int)X64.Register.Rdi,
            (int)X64.Register.R8, (int)X64.Register.R9, (int)X64.Register.R10,
            (int)X64.Register.R12, (int)X64.Register.R13
        ];
        internal static readonly int[] Arm64General =
        [
            (int)Arm64.Register.X9, (int)Arm64.Register.X10,
            (int)Arm64.Register.X11, (int)Arm64.Register.X12,
            (int)Arm64.Register.X13, (int)Arm64.Register.X14,
            (int)Arm64.Register.X15, (int)Arm64.Register.X19,
            (int)Arm64.Register.X20, (int)Arm64.Register.X21,
            (int)Arm64.Register.X22, (int)Arm64.Register.X23,
            (int)Arm64.Register.X24, (int)Arm64.Register.X25,
            (int)Arm64.Register.X26
        ];

        internal static int[] General(Native.Architecture architecture)
            => architecture switch
            {
                Native.Architecture.X86 => X86General,
                Native.Architecture.X64 => X64General,
                Native.Architecture.Arm64 => Arm64General,
                _ => throw new PlatformNotSupportedException(Native.AbiErrors.Platform)
            };

        internal static int[] Vectors(Native.Architecture architecture)
        {
            int count = architecture switch
            {
                Native.Architecture.X86 => X86VectorCount,
                Native.Architecture.X64 => X64VectorCount,
                Native.Architecture.Arm64 => Arm64VectorCount,
                _ => throw new PlatformNotSupportedException(Native.AbiErrors.Platform)
            };
            return Enumerable.Range(VectorScratchCount, count - VectorScratchCount).ToArray();
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs`

Algorithmes repris : Flycast `RegAlloc::OpBegin`, `AllocSourceReg`, `AllocDestReg`, `SpillReg` et les évictions différées jusqu’après lecture des sources ; ARMeilleure `LinearScanAllocator` pour la séparation des classes de registres et des emplacements de secours. Adaptation : plan d’émission immuable par instruction, calculé une fois sur la SSA générique. Une valeur évincée peut revenir en registre lors d’un usage ultérieur : elle n’est pas condamnée à rester en mémoire pour tout son intervalle.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class RegisterAllocator
    {
        private readonly IrBlock _block;
        private readonly Native.Target _target;
        private readonly LiveValue?[] _live;
        private readonly Location?[] _locations;
        private readonly bool[] _homeValid;
        private readonly int[] _general;
        private readonly int[] _vectors;
        private readonly int[] _generalOwners = new int[RegisterPools.HardwareRegisterCount];
        private readonly int[] _vectorOwners = new int[RegisterPools.HardwareRegisterCount];
        private readonly List<int> _active = [];
        private readonly HashSet<int> _protected = [];
        private readonly List<RegisterTransfer> _before = [];
        private bool _built;

        internal RegisterAllocator(IrBlock block, Native.Target target)
        {
            Verify(block);
            _block = block;
            _target = target;
            _live = AnalyzeLiveness(block);
            _locations = new Location?[block.Types.Length];
            _homeValid = new bool[block.Types.Length];
            _general = RegisterPools.General(target.Architecture);
            _vectors = RegisterPools.Vectors(target.Architecture);
            Array.Fill(_generalOwners, AllocationConstants.NoRegister);
            Array.Fill(_vectorOwners, AllocationConstants.NoRegister);
        }

        internal RegisterPlan Build()
        {
            ObjectDisposedException.ThrowIf(_built, this);
            _built = true;
            var allocations = new InstructionAllocation[_block.Instructions.Length];
            int maxArguments = RegisterPools.MemoryHelperArguments;
            Span<Value> scratch = stackalloc Value[3];
            for (int position = 0; position < allocations.Length; position++)
            {
                Instruction node = _block.Instructions[position];
                ReadOnlySpan<Value> inputs = Inputs(_block, node, scratch);
                ExpireBefore(position);
                _protected.Clear();
                _before.Clear();
                foreach (Value input in inputs)
                    _protected.Add(input.Id);

                var sourceLocations = new Location[inputs.Length];
                for (int index = 0; index < inputs.Length; index++)
                    sourceLocations[index] = Source(inputs[index], position);

                // No reload follows this release. The backend reads all sources before
                // committing the result, so their registers can host that result.
                foreach (Value input in inputs)
                {
                    if (Live(input.Id).LastUse == position)
                        Release(input.Id);
                }

                Location result = Destination(node, position);
                var across = new List<Location>();
                if (node.IsBarrier)
                {
                    foreach (int id in _active)
                    {
                        if (id != node.Result.Id && Live(id).LastUse > position)
                            across.Add(Current(id));
                    }
                }

                if (node.Op == IrOp.Call)
                    maxArguments = Math.Max(maxArguments, inputs.Length);
                allocations[position] = new InstructionAllocation(
                    sourceLocations, result, _before.ToArray(), across.ToArray());
            }

            var terminal = new List<Location>();
            if (!_block.Terminal.Condition.IsNone)
                terminal.Add(Current(_block.Terminal.Condition.Id));
            AddDestination(_block.Terminal.Taken);
            if (!_block.Terminal.Condition.IsNone)
                AddDestination(_block.Terminal.NotTaken);

            return new RegisterPlan(
                allocations,
                terminal.ToArray(),
                checked(_block.Types.Length * AllocationConstants.SlotBytes),
                maxArguments);

            void AddDestination(Destination destination)
            {
                terminal.Add(Current(destination.Pc.Id));
                terminal.Add(Current(destination.Mode.Id));
                terminal.Add(Current(destination.Variant.Id));
            }
        }

        private LiveValue Live(int id)
            => _live[id] ?? throw new ArgumentException(IrErrors.Definition);

        private Location Current(int id)
            => _locations[id] ?? throw new ArgumentException(IrErrors.Definition);

        private Location Source(Value value, int position)
        {
            Location old = Current(value.Id);
            if (old.Kind is LocationKind.Constant or LocationKind.Register)
                return old;
            if (!_homeValid[value.Id])
                throw new InvalidOperationException(IrErrors.Allocation);
            if (!Reserve(value, position, out Location location))
                return old;
            _before.Add(new RegisterTransfer(TransferKind.Reload, location));
            return location;
        }

        private Location Destination(Instruction node, int position)
        {
            if (node.Result.IsNone || Live(node.Result.Id).Uses.Length == 0)
                return new Location(LocationKind.Discard, node.Result.Type, node.Result.Id);

            Value value = node.Result;
            LiveValue live = Live(value.Id);
            if (live.IsConstant)
            {
                var constant = new Location(LocationKind.Constant, value.Type, value.Id,
                    Low: live.Low, High: live.High);
                _locations[value.Id] = constant;
                return constant;
            }

            if (Reserve(value, position, out Location register))
            {
                _homeValid[value.Id] = false;
                return register;
            }
            var home = new Location(LocationKind.Home, value.Type, value.Id);
            _locations[value.Id] = home;
            _homeValid[value.Id] = true;
            return home;
        }

        private void ExpireBefore(int position)
        {
            for (int index = _active.Count - 1; index >= 0; index--)
            {
                int id = _active[index];
                if (Live(id).LastUse < position)
                    Release(id);
            }
        }

        private void Release(int id)
        {
            Location? optional = _locations[id];
            if (optional is not Location location || location.Kind != LocationKind.Register)
                return;
            int[] owners = location.IsVector ? _vectorOwners : _generalOwners;
            owners[location.Register] = AllocationConstants.NoRegister;
            if (location.HighRegister != AllocationConstants.NoRegister)
                owners[location.HighRegister] = AllocationConstants.NoRegister;
            _active.Remove(id);
            _locations[id] = new Location(LocationKind.Home, location.Type, id);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Reservation.cs`

La prochaine utilisation la plus éloignée détermine l’éviction, comme `RegAlloc::SpillReg` de Flycast. Différence explicite : les positions sont précalculées, plutôt que de reparcourir les opcodes invités. Une copie de secours encore valide n’est pas réécrite. Les valeurs constantes sont rematérialisées et ne passent pas par cette éviction.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class RegisterAllocator
    {
        private bool Reserve(Value value, int position, out Location location)
        {
            bool vector = value.Type is IrType.F32 or IrType.F64 or IrType.V128;
            int[] pool = vector ? _vectors : _general;
            int[] owners = vector ? _vectorOwners : _generalOwners;
            int required = !vector && value.Type == IrType.I64 &&
                _target.Architecture == Native.Architecture.X86 ? 2 : 1;

            int possible = 0;
            foreach (int register in pool)
            {
                int owner = owners[register];
                if (owner == AllocationConstants.NoRegister || !_protected.Contains(owner))
                    possible++;
            }
            if (possible < required)
            {
                location = default;
                return false;
            }

            while (CountFree(pool, owners) < required)
            {
                int victim = AllocationConstants.NoRegister;
                int latestUse = AllocationConstants.NoPosition;
                foreach (int id in _active)
                {
                    Location current = Current(id);
                    if (current.IsVector != vector || _protected.Contains(id))
                        continue;
                    int next = Live(id).NextUse(position);
                    if (victim == AllocationConstants.NoRegister || next > latestUse)
                    {
                        victim = id;
                        latestUse = next;
                    }
                }
                if (victim == AllocationConstants.NoRegister)
                    throw new InvalidOperationException(IrErrors.Allocation);
                Evict(victim);
            }

            int first = AllocationConstants.NoRegister;
            int second = AllocationConstants.NoRegister;
            foreach (int register in pool)
            {
                if (owners[register] != AllocationConstants.NoRegister)
                    continue;
                if (first == AllocationConstants.NoRegister)
                    first = register;
                else
                    second = register;
                if (required == 1 || second != AllocationConstants.NoRegister)
                    break;
            }

            owners[first] = value.Id;
            if (required == 2)
                owners[second] = value.Id;
            location = new Location(LocationKind.Register, value.Type, value.Id,
                first, required == 2 ? second : AllocationConstants.NoRegister);
            _locations[value.Id] = location;
            _active.Add(value.Id);
            return true;
        }

        private void Evict(int id)
        {
            Location old = Current(id);
            if (old.Kind != LocationKind.Register)
                throw new InvalidOperationException(IrErrors.Allocation);
            if (!_homeValid[id])
            {
                _before.Add(new RegisterTransfer(TransferKind.Save, old));
                _homeValid[id] = true;
            }
            Release(id);
        }

        private static int CountFree(int[] pool, int[] owners)
        {
            int count = 0;
            foreach (int register in pool)
            {
                if (owners[register] == AllocationConstants.NoRegister)
                    count++;
            }
            return count;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Jit.Encoding.cs`

Les champs d’encodage proviennent directement d’Oaknut, `impl/mnemonics_generic_v8.0.inc.hpp` : `LSLV`, `LSRV`, `ASRV`, `RORV`, `CSEL`, `CSET`, `MVN`, `REV` et `REV16`. L’adaptation conserve ces formats et réutilise `Word`, `Reg` et `Three` de l’émetteur commun.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Arm64
{
    internal static class JitEncoding
    {
        internal const uint Wide = 1u << 31;
        internal const uint ShiftLeftVariable = 0x1ac02000;
        internal const uint ShiftRightVariable = 0x1ac02400;
        internal const uint ShiftArithmeticVariable = 0x1ac02800;
        internal const uint RotateVariable = 0x1ac02c00;
        internal const uint Select = 0x1a800000;
        internal const uint SetCondition = 0x1a9f07e0;
        internal const uint Complement = 0x2a2003e0;
        internal const uint ReverseWord = 0x5ac00800;
        internal const uint ReverseDoubleWord = 0xdac00c00;
        internal const uint ReverseHalfWords = 0x5ac00400;
        internal const int ConditionShift = 12;
        internal const int RightRegisterShift = 16;
        internal const int LeftRegisterShift = 5;
        internal const int ScalarMemoryImmediate = 4095;
        internal const int SignedMemoryMinimum = -256;
        internal const int SignedMemoryMaximum = 255;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Jit.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void ShiftLeftVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.ShiftLeftVariable, source, count, destination, wide);
        public void ShiftRightVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.ShiftRightVariable, source, count, destination, wide);
        public void ShiftArithmeticVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.ShiftArithmeticVariable, source, count, destination, wide);
        public void RotateRightVariable(Register source, Register count, Register destination, bool wide = true)
            => Three(JitEncoding.RotateVariable, source, count, destination, wide);
        public void Select(Register whenTrue, Register whenFalse, Register destination,
            Condition condition, bool wide = true)
        {
            if ((uint)condition > (uint)Condition.Always)
                throw new ArgumentOutOfRangeException(nameof(condition));
            Word(JitEncoding.Select | (wide ? JitEncoding.Wide : 0) |
                (Reg(whenFalse) << JitEncoding.RightRegisterShift) |
                ((uint)condition << JitEncoding.ConditionShift) |
                (Reg(whenTrue) << JitEncoding.LeftRegisterShift) | Reg(destination));
        }
        public void SetCondition(Condition condition, Register destination)
        {
            if ((uint)condition >= (uint)Condition.Always)
                throw new ArgumentOutOfRangeException(nameof(condition));
            Word(JitEncoding.SetCondition | (((uint)condition ^ 1u) << JitEncoding.ConditionShift) |
                Reg(destination));
        }
        public void Complement(Register source, Register destination, bool wide = true)
            => Word(JitEncoding.Complement | (wide ? JitEncoding.Wide : 0) |
                (Reg(source) << JitEncoding.RightRegisterShift) | Reg(destination));
        public void ReverseBytes(Register source, Register destination, bool wide = true)
            => Word((wide ? JitEncoding.ReverseDoubleWord : JitEncoding.ReverseWord) |
                (Reg(source) << JitEncoding.LeftRegisterShift) | Reg(destination));
        public void ReverseHalfWords(Register source, Register destination)
            => Word(JitEncoding.ReverseHalfWords |
                (Reg(source) << JitEncoding.LeftRegisterShift) | Reg(destination));
    }
}
```

Ces méthodes n’exécutent pas l’opération IR ; elles écrivent son instruction hôte pendant la compilation. Les décalages variables utilisent le masquage natif des comptes, conforme au contrat modulo 32 ou 64 de l’IR.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Enums/X86.Shift.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal enum Shift : byte { RotateLeft, RotateRight, Left = 4, Right, ArithmeticRight = 7 }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Jit.Encoding.cs`

Référence : Xbyak `xbyak_mnemonic.h`, `shld`, `shrd`, `movzx`, `mul`, `neg`, et `xbyak.h`, `opShxd`, `xchg`. Les groupes ModR/M et les formes immédiates/CL sont conservés ; l’écriture des octets reste dans l’émetteur RML existant.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal static class JitEncoding
    {
        internal const int ArithmeticLoad = 3;
        internal const int ArithmeticStore = 1;
        internal const int ArithmeticShift = 3;
        internal const int ShiftImmediate = 0xc1;
        internal const int ShiftCl = 0xd3;
        internal const int DoubleLeftImmediate = 0xa4;
        internal const int DoubleLeftCl = 0xa5;
        internal const int DoubleRightImmediate = 0xac;
        internal const int DoubleRightCl = 0xad;
        internal const int SetCondition = 0x90;
        internal const int ZeroExtendByte = 0xb6;
        internal const int ZeroExtendWord = 0xb7;
        internal const int MoveByteStore = 0x88;
        internal const int MoveStore = 0x89;
        internal const int OperandWord = 0x66;
        internal const int Unary = 0xf7;
        internal const int ComplementField = 2;
        internal const int NegateField = 3;
        internal const int MultiplyField = 4;
        internal const int MultiplySigned = 0xaf;
        internal const int Exchange = 0x87;
        internal const int MaximumByteRegister = 3;
        internal const int MaximumShift = 31;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Jit.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void BinaryLoad(Arithmetic operation, Register @base, int offset, Register destination)
        {
            Byte((Op(operation) << JitEncoding.ArithmeticShift) | JitEncoding.ArithmeticLoad);
            Memory(Reg(destination), @base, offset);
        }
        public void BinaryStore(Arithmetic operation, Register source, Register @base, int offset)
        {
            Byte((Op(operation) << JitEncoding.ArithmeticShift) | JitEncoding.ArithmeticStore);
            Memory(Reg(source), @base, offset);
        }
        private static int ShiftField(Shift shift)
            => shift is Shift.RotateLeft or Shift.RotateRight or Shift.Left or Shift.Right or Shift.ArithmeticRight
                ? (int)shift : throw new ArgumentOutOfRangeException(nameof(shift));
        public void ShiftImmediate(Shift shift, Register destination, byte count)
        {
            if (count > JitEncoding.MaximumShift)
                throw new ArgumentOutOfRangeException(nameof(count));
            Byte(JitEncoding.ShiftImmediate);
            ModRm(ShiftField(shift), destination);
            Byte(count);
        }
        public void ShiftCl(Shift shift, Register destination)
        {
            Byte(JitEncoding.ShiftCl);
            ModRm(ShiftField(shift), destination);
        }
        public void DoubleShiftCl(Register source, Register destination, bool right)
        {
            Byte(InstructionEncoding.Escape);
            Byte(right ? JitEncoding.DoubleRightCl : JitEncoding.DoubleLeftCl);
            ModRm(Reg(source), destination);
        }
        public void DoubleShiftClMemory(Register source, Register @base, int offset, bool right)
        {
            Byte(InstructionEncoding.Escape);
            Byte(right ? JitEncoding.DoubleRightCl : JitEncoding.DoubleLeftCl);
            Memory(Reg(source), @base, offset);
        }
        public void DoubleShiftImmediate(Register source, Register destination, byte count, bool right)
        {
            if (count > JitEncoding.MaximumShift)
                throw new ArgumentOutOfRangeException(nameof(count));
            Byte(InstructionEncoding.Escape);
            Byte(right ? JitEncoding.DoubleRightImmediate : JitEncoding.DoubleLeftImmediate);
            ModRm(Reg(source), destination);
            Byte(count);
        }
        public void SetCondition(Condition condition, Register destination)
        {
            if ((uint)condition > (uint)Condition.Greater || Reg(destination) > JitEncoding.MaximumByteRegister)
                throw new ArgumentOutOfRangeException(nameof(condition));
            Byte(InstructionEncoding.Escape);
            Byte(JitEncoding.SetCondition + (int)condition);
            ModRm(0, destination);
        }
        public void ZeroExtendByte(Register source, Register destination)
        {
            if (Reg(source) > JitEncoding.MaximumByteRegister)
                throw new ArgumentOutOfRangeException(nameof(source));
            Byte(InstructionEncoding.Escape);
            Byte(JitEncoding.ZeroExtendByte);
            ModRm(Reg(destination), source);
        }
        public void LoadUnsigned(Register @base, int offset, Register destination, int bytes)
        {
            if (bytes == sizeof(uint))
            {
                Load(@base, offset, destination);
                return;
            }
            if (bytes is not (sizeof(byte) or sizeof(ushort)))
                throw new ArgumentOutOfRangeException(nameof(bytes));
            Byte(InstructionEncoding.Escape);
            Byte(bytes == sizeof(byte) ? JitEncoding.ZeroExtendByte : JitEncoding.ZeroExtendWord);
            Memory(Reg(destination), @base, offset);
        }
        public void StoreSized(Register source, Register @base, int offset, int bytes)
        {
            if (bytes is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)) ||
                bytes == sizeof(byte) && Reg(source) > JitEncoding.MaximumByteRegister)
                throw new ArgumentOutOfRangeException(nameof(bytes));
            if (bytes == sizeof(ushort))
                Byte(JitEncoding.OperandWord);
            Byte(bytes == sizeof(byte) ? JitEncoding.MoveByteStore : JitEncoding.MoveStore);
            Memory(Reg(source), @base, offset);
        }
        public void Complement(Register destination)
        {
            Byte(JitEncoding.Unary);
            ModRm(JitEncoding.ComplementField, destination);
        }
        public void Negate(Register destination)
        {
            Byte(JitEncoding.Unary);
            ModRm(JitEncoding.NegateField, destination);
        }
        public void MultiplyUnsigned(Register source)
        {
            Byte(JitEncoding.Unary);
            ModRm(JitEncoding.MultiplyField, source);
        }
        public void MultiplyUnsignedMemory(Register @base, int offset)
        {
            Byte(JitEncoding.Unary);
            Memory(JitEncoding.MultiplyField, @base, offset);
        }
        public void MultiplySignedMemory(Register @base, int offset, Register destination)
        {
            Byte(InstructionEncoding.Escape);
            Byte(JitEncoding.MultiplySigned);
            Memory(Reg(destination), @base, offset);
        }
        public void Exchange(Register first, Register second)
        {
            Byte(JitEncoding.Exchange);
            ModRm(Reg(first), second);
        }
        public void SwapBytes(Register destination)
        {
            Byte(InstructionEncoding.Escape);
            Byte(InstructionEncoding.ByteSwap + Reg(destination));
        }
    }
}
```

Les accès courts ont des contraintes explicites de registres octet. Le backend utilise EAX/ECX/EDX pour ces formes et ne tente pas d’encoder les registres bas de type SIL/DIL inexistants en mode x86.

## 6. Contrat d’exécution et entrée native

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Execution.Frame.cs`

Références : blocs avec contexte explicite de Dynarmic et registres de contexte réservés des backends Flycast. Adaptation : le code partagé ne contient aucun pointeur d’instance. Les pages, helpers, liens et données d’état sont toujours atteints depuis la frame de l’instance courante. Le passage par un helper est explicite dans l’IR ou appartient au chemin lent mémoire ; il n’appelle pas un décodeur d’opcodes invité.

Les champs d’environnement flottant sont distincts : l’hôte retrouve son état avant un appel managé et au retour final. Les offsets sont calculés dans le processus cible ; une constante x64 n’est pas réutilisée sur x86. Une image native n’est jamais chargée sur une architecture différente de celle qui l’a compilée.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    [Flags]
    internal enum PendingExit : uint
    {
        None = 0,
        Interrupt = 1u << 0,
        CodeChanged = 1u << 1,
        Stop = 1u << 2,
        Deadline = 1u << 3
    }

    internal enum CallbackResult : uint { Completed, Fault }

    [StructLayout(LayoutKind.Sequential, Size = AllocationConstants.SlotBytes)]
    internal struct Slot
    {
        internal ulong Low;
        internal ulong High;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct ExecutionFrame
    {
        internal void* State;
        internal nuint StateBytes;
        internal Slot* Homes;
        internal nuint HomeBytes;
        internal Slot* Arguments;
        internal nuint ArgumentCapacity;
        internal Slot Result;

        internal nint Entry;
        internal nint ReturnAddress;
        internal nint CurrentLinks;
        internal nint MissLinks;
        internal int MissSlot;
        internal nint HelperTable;
        internal nuint HelperCount;
        internal nint MemorySpaces;
        internal nuint MemorySpaceCount;
        internal nint OwnerHandle;

        internal ulong Pc;
        internal ulong Mode;
        internal ulong Variant;
        internal long RemainingCycles;
        internal ulong ExecutedCycles;
        internal ulong CheckpointPc;
        internal uint CallbackCycles;
        internal uint CallbackLimit;
        internal ulong DynamicCycles;
        internal uint BlockCycles;
        internal uint Pending;
        internal Exit Reason;
        internal int HelperId;
        internal int ArgumentCount;
        internal int AccessId;

        internal uint HostMxcsr;
        internal uint GuestMxcsr;
        internal ulong HostFpcr;
        internal ulong HostFpsr;
        internal ulong GuestFpcr;
        internal ulong GuestFpsr;
    }

    internal static class FrameOffsets
    {
        internal static readonly int State = Offset(nameof(ExecutionFrame.State));
        internal static readonly int StateBytes = Offset(nameof(ExecutionFrame.StateBytes));
        internal static readonly int Homes = Offset(nameof(ExecutionFrame.Homes));
        internal static readonly int HomeBytes = Offset(nameof(ExecutionFrame.HomeBytes));
        internal static readonly int Arguments = Offset(nameof(ExecutionFrame.Arguments));
        internal static readonly int ArgumentCapacity = Offset(nameof(ExecutionFrame.ArgumentCapacity));
        internal static readonly int Result = Offset(nameof(ExecutionFrame.Result));
        internal static readonly int Entry = Offset(nameof(ExecutionFrame.Entry));
        internal static readonly int ReturnAddress = Offset(nameof(ExecutionFrame.ReturnAddress));
        internal static readonly int CurrentLinks = Offset(nameof(ExecutionFrame.CurrentLinks));
        internal static readonly int MissLinks = Offset(nameof(ExecutionFrame.MissLinks));
        internal static readonly int MissSlot = Offset(nameof(ExecutionFrame.MissSlot));
        internal static readonly int HelperTable = Offset(nameof(ExecutionFrame.HelperTable));
        internal static readonly int HelperCount = Offset(nameof(ExecutionFrame.HelperCount));
        internal static readonly int MemorySpaces = Offset(nameof(ExecutionFrame.MemorySpaces));
        internal static readonly int MemorySpaceCount = Offset(nameof(ExecutionFrame.MemorySpaceCount));
        internal static readonly int OwnerHandle = Offset(nameof(ExecutionFrame.OwnerHandle));
        internal static readonly int Pc = Offset(nameof(ExecutionFrame.Pc));
        internal static readonly int Mode = Offset(nameof(ExecutionFrame.Mode));
        internal static readonly int Variant = Offset(nameof(ExecutionFrame.Variant));
        internal static readonly int RemainingCycles = Offset(nameof(ExecutionFrame.RemainingCycles));
        internal static readonly int ExecutedCycles = Offset(nameof(ExecutionFrame.ExecutedCycles));
        internal static readonly int CheckpointPc = Offset(nameof(ExecutionFrame.CheckpointPc));
        internal static readonly int CallbackCycles = Offset(nameof(ExecutionFrame.CallbackCycles));
        internal static readonly int CallbackLimit = Offset(nameof(ExecutionFrame.CallbackLimit));
        internal static readonly int DynamicCycles = Offset(nameof(ExecutionFrame.DynamicCycles));
        internal static readonly int BlockCycles = Offset(nameof(ExecutionFrame.BlockCycles));
        internal static readonly int Pending = Offset(nameof(ExecutionFrame.Pending));
        internal static readonly int Reason = Offset(nameof(ExecutionFrame.Reason));
        internal static readonly int HelperId = Offset(nameof(ExecutionFrame.HelperId));
        internal static readonly int ArgumentCount = Offset(nameof(ExecutionFrame.ArgumentCount));
        internal static readonly int AccessId = Offset(nameof(ExecutionFrame.AccessId));
        internal static readonly int HostMxcsr = Offset(nameof(ExecutionFrame.HostMxcsr));
        internal static readonly int GuestMxcsr = Offset(nameof(ExecutionFrame.GuestMxcsr));
        internal static readonly int HostFpcr = Offset(nameof(ExecutionFrame.HostFpcr));
        internal static readonly int HostFpsr = Offset(nameof(ExecutionFrame.HostFpsr));
        internal static readonly int GuestFpcr = Offset(nameof(ExecutionFrame.GuestFpcr));
        internal static readonly int GuestFpsr = Offset(nameof(ExecutionFrame.GuestFpsr));

        private static int Offset(string field)
            => checked((int)Marshal.OffsetOf<ExecutionFrame>(field));
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Instruction.Encoding.Constants.cs`

La référence Xbyak `bswap(const Reg32e&)` utilise la carte `0F`, puis `C8 + registre`, avec REX.W pour la forme 64 bits. Ces constantes sont communes aux extensions Intel.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal static class InstructionEncoding
    {
        internal const int Escape = 0x0f;
        internal const int ByteSwap = 0xc8;
        internal const int RegisterMask = 7;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Simd.Encoding.Constants.cs`

Les codes communs SSE/SSE2 sont utilisés par les extensions des deux émetteurs Intel. Référence exacte : Azahar `externals/xbyak/xbyak/xbyak_mnemonic.h`, `addsd`, `movsd`, `movups`, `andps`, `movd`, `movq`. Seuls les préfixes et opcodes nécessaires complètent les encodeurs RML existants.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal static class SimdEncoding
    {
        internal const int PrefixSingle = 0xf3;
        internal const int PrefixDouble = 0xf2;
        internal const int PrefixInteger = 0x66;
        internal const int Escape = InstructionEncoding.Escape;
        internal const int RegisterMode = 0xc0;
        internal const int RegisterMask = InstructionEncoding.RegisterMask;
        internal const int RegisterShift = 3;
        internal const int X86RegisterCount = 8;
        internal const int X64RegisterCount = 16;
        internal const int Load = 0x10;
        internal const int Store = 0x11;
        internal const int MoveAligned = 0x28;
        internal const int Add = 0x58;
        internal const int Subtract = 0x5c;
        internal const int Multiply = 0x59;
        internal const int Divide = 0x5e;
        internal const int Sqrt = 0x51;
        internal const int And = 0x54;
        internal const int Or = 0x56;
        internal const int Xor = 0x57;
        internal const int FromGeneral = 0x6e;
        internal const int ToGeneral = 0x7e;
        internal const int Environment = 0xae;
        internal const int LoadEnvironmentExtension = 2;
        internal const int StoreEnvironmentExtension = 3;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Simd.Common.cs`

Extension de `X64.Emitter` : elle réutilise `Byte`, `Prefix` et `VectorMemory`. Les accès 128 bits sont non alignés, car les champs de résultats de la frame et les adresses invitées n’offrent pas tous une garantie d’alignement de 16 octets.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        public void LoadSingle(X64.Register @base, int offset, int destination)
            => SseMemory(X86.SimdEncoding.PrefixSingle, X86.SimdEncoding.Load, destination, @base, offset);
        public void StoreSingle(int source, X64.Register @base, int offset)
            => SseMemory(X86.SimdEncoding.PrefixSingle, X86.SimdEncoding.Store, source, @base, offset);
        public void LoadDouble(X64.Register @base, int offset, int destination)
            => SseMemory(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Load, destination, @base, offset);
        public void StoreDouble(int source, X64.Register @base, int offset)
            => SseMemory(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Store, source, @base, offset);
        public void LoadVector128(X64.Register @base, int offset, int destination)
            => SseMemory(0, X86.SimdEncoding.Load, destination, @base, offset);
        public void StoreVector128(int source, X64.Register @base, int offset)
            => SseMemory(0, X86.SimdEncoding.Store, source, @base, offset);
        public void MoveVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.MoveAligned, source, destination);
        public void AddDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Add, source, destination);
        public void SubtractDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Subtract, source, destination);
        public void MultiplyDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Multiply, source, destination);
        public void DivideDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Divide, source, destination);
        public void SqrtDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Sqrt, source, destination);
        public void AndVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.And, source, destination);
        public void OrVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.Or, source, destination);
        public void XorVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.Xor, source, destination);

        private static void SseRegisterNumber(int value)
        {
            if ((uint)value >= X86.SimdEncoding.X64RegisterCount)
                throw new ArgumentOutOfRangeException(nameof(value));
        }

        private void SseRegister(int prefix, int opcode, int source, int destination)
        {
            SseRegisterNumber(source);
            SseRegisterNumber(destination);
            if (prefix != 0) Byte(prefix);
            Prefix(X64.Width.Dword, (X64.Register)destination, (X64.Register)source);
            Byte(X86.SimdEncoding.Escape);
            Byte(opcode);
            Byte(X86.SimdEncoding.RegisterMode |
                ((destination & X86.SimdEncoding.RegisterMask) << X86.SimdEncoding.RegisterShift) |
                (source & X86.SimdEncoding.RegisterMask));
        }

        private void SseMemory(int prefix, int opcode, int vector, X64.Register @base, int offset)
        {
            SseRegisterNumber(vector);
            if (prefix != 0) Byte(prefix);
            Prefix(X64.Width.Dword, (X64.Register)vector, @base, memory: true);
            Byte(X86.SimdEncoding.Escape);
            Byte(opcode);
            VectorMemory(vector, @base, offset, 1);
        }

        public void MoveGeneralToScalar(X64.Register source, int destination, X64.Width width)
            => SseGeneralMove(X86.SimdEncoding.FromGeneral, source, destination, width);

        public void MoveScalarToGeneral(int source, X64.Register destination, X64.Width width)
            => SseGeneralMove(X86.SimdEncoding.ToGeneral, destination, source, width);

        private void SseGeneralMove(int opcode, X64.Register general, int vector, X64.Width width)
        {
            SseRegisterNumber(vector);
            if (general > X64.Register.R15 || width is not (X64.Width.Dword or X64.Width.Qword))
                throw new ArgumentOutOfRangeException(nameof(width));
            Byte(X86.SimdEncoding.PrefixInteger);
            Prefix(width, (X64.Register)vector, general);
            Byte(X86.SimdEncoding.Escape);
            Byte(opcode);
            Byte(X86.SimdEncoding.RegisterMode |
                ((vector & X86.SimdEncoding.RegisterMask) << X86.SimdEncoding.RegisterShift) |
                ((int)general & X86.SimdEncoding.RegisterMask));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Byte.Order.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal partial class Emitter
    {
        public void SwapBytes(X64.Register register, X64.Width width)
        {
            if (width is not (X64.Width.Dword or X64.Width.Qword) || register > X64.Register.R15)
                throw new ArgumentOutOfRangeException(nameof(width));
            Prefix(width, null, register);
            Byte(X86.InstructionEncoding.Escape);
            Byte(X86.InstructionEncoding.ByteSwap |
                ((int)register & X86.InstructionEncoding.RegisterMask));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Simd.Common.cs`

Même encodage SSE/SSE2 de référence, en réutilisant `X86.Emitter.Memory` et sa validation des registres. Les valeurs 64 bits ne sont pas transférées par un prétendu MOVQ vers un GPR x86 : leurs deux moitiés sont assemblées dans un slot, ou exploitées comme paire entière par le backend.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void LoadDouble(Register @base, int offset, int destination)
            => SseCommonMemory(SimdEncoding.PrefixDouble, SimdEncoding.Load, destination, @base, offset);
        public void StoreDouble(int source, Register @base, int offset)
            => SseCommonMemory(SimdEncoding.PrefixDouble, SimdEncoding.Store, source, @base, offset);
        public void LoadVector128(Register @base, int offset, int destination)
            => LoadSingle(@base, offset, destination, scalar: false);
        public void StoreVector128(int source, Register @base, int offset)
            => StoreSingle(source, @base, offset, scalar: false);
        public void MoveVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.MoveAligned, source, destination);
        public void AddDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Add, source, destination);
        public void SubtractDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Subtract, source, destination);
        public void MultiplyDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Multiply, source, destination);
        public void DivideDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Divide, source, destination);
        public void SqrtDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Sqrt, source, destination);
        public void AndVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.And, source, destination);
        public void OrVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.Or, source, destination);
        public void XorVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.Xor, source, destination);

        private void SseCommonRegister(int prefix, int opcode, int source, int destination)
        {
            Xmm(source);
            Xmm(destination);
            if (prefix != 0) Byte(prefix);
            Byte(SimdEncoding.Escape);
            Byte(opcode);
            Byte(SimdEncoding.RegisterMode |
                (destination << SimdEncoding.RegisterShift) | source);
        }

        private void SseCommonMemory(int prefix, int opcode, int vector, Register @base, int offset)
        {
            Xmm(vector);
            Reg(@base);
            if (prefix != 0) Byte(prefix);
            Byte(SimdEncoding.Escape);
            Byte(opcode);
            Memory(vector, @base, offset);
        }

        public void MoveGeneralToScalar(Register source, int destination)
            => SseCommonGeneralMove(SimdEncoding.FromGeneral, source, destination);
        public void MoveScalarToGeneral(int source, Register destination)
            => SseCommonGeneralMove(SimdEncoding.ToGeneral, destination, source);

        private void SseCommonGeneralMove(int opcode, Register general, int vector)
        {
            Reg(general);
            Xmm(vector);
            Byte(SimdEncoding.PrefixInteger);
            Byte(SimdEncoding.Escape);
            Byte(opcode);
            Byte(SimdEncoding.RegisterMode |
                (vector << SimdEncoding.RegisterShift) | (int)general);
        }

        internal void LoadMxcsr(Register @base, int offset)
            => SseEnvironment(SimdEncoding.LoadEnvironmentExtension, @base, offset);
        internal void StoreMxcsr(Register @base, int offset)
            => SseEnvironment(SimdEncoding.StoreEnvironmentExtension, @base, offset);

        private void SseEnvironment(int extension, Register @base, int offset)
        {
            Reg(@base);
            Byte(SimdEncoding.Escape);
            Byte(SimdEncoding.Environment);
            Memory(extension, @base, offset);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Floating.Constants.cs`

Les bits MXCSR et leur rôle sont explicités dans Dynarmic `backend/x64/a32_jitstate.cpp`, `SetFpscr` et son tableau de correspondance. Les tailles et offsets FXSAVE décrivent le format architectural Intel du tampon de sauvegarde hôte. Ce tampon ne représente pas un contexte de CPU invité.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class FloatingConstants
    {
        internal const int FxSaveBytes = 512;
        internal const int FxSaveAlignment = 16;
        internal const int MxcsrMaskOffset = 28;
        internal const int FxSaveExtension = 0;
        internal const uint MxcsrFlags = 0x3f;
        internal const uint MxcsrExceptionMasks = 0x1f80;
        internal const uint MxcsrRounding = 3u << 13;
        internal const uint MxcsrFlushOutput = 1u << 15;
        internal const uint MxcsrDenormalsZero = 1u << 6;
        internal const uint MxcsrBaseline = MxcsrFlags | MxcsrExceptionMasks | MxcsrRounding | MxcsrFlushOutput;
        internal const ulong ArmRounding = 3UL << 22;
        internal const ulong ArmFlush = 1UL << 24;
        internal const ulong ArmDefaultNaN = 1UL << 25;
        internal const ulong ArmAlternativeHalf = 1UL << 26;
        internal const ulong ArmControl = ArmRounding | ArmFlush | ArmDefaultNaN | ArmAlternativeHalf;
        internal const ulong ArmExceptionFlags = 0x1f;
        internal const ulong ArmInputDenormal = 1UL << 7;
        internal const ulong ArmSaturation = 1UL << 27;
        internal const ulong ArmStatus = ArmExceptionFlags | ArmInputDenormal | ArmSaturation;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Floating.State.cs`

Cette instruction complète l’émetteur commun ; elle n’introduit pas un encodeur propre au probe. Le pointeur de tampon doit être aligné sur 16 octets par son propriétaire.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal partial class Emitter
    {
        public void SaveFloatingState(X64.Register @base, int offset)
        {
            Prefix(X64.Width.Dword, null, @base, memory: true);
            Byte(X86.InstructionEncoding.Escape);
            Byte(X86.SimdEncoding.Environment);
            Memory(Native.FloatingConstants.FxSaveExtension, @base, offset);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Floating.State.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void SaveFloatingState(Register @base, int offset)
        {
            Reg(@base);
            Byte(InstructionEncoding.Escape);
            Byte(SimdEncoding.Environment);
            Memory(Native.FloatingConstants.FxSaveExtension, @base, offset);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.X64.cs`

Références : les prologues ABI de Dynarmic et ARMeilleure, et l’entrée/sortie de blocs de Flycast. Adaptation : un seul prologue par appel d’exécution, partagé par les blocs chaînés. Les registres non volatils de l’hôte et son MXCSR sont restaurés au retour. Aucune adresse de frame ou d’état d’une instance n’est inscrite dans le code partagé.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static Native.MachineImage BuildX64Entry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.X64)
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target);
        var emitter = new X64.Emitter();
        var actions = new List<Native.FrameAction>();
        bool windows = target.Convention == Native.CallingConvention.WindowsX64;
        X64.Register context = (X64.Register)layout.ContextRegister;
        X64.Register homes = (X64.Register)layout.ScratchRegister;

        foreach (int register in layout.GeneralRegisters)
        {
            emitter.Push((X64.Register)register);
            Native.SavedRegister saved = Saved(register, false);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PushGeneral,
                register, sizeof(ulong), saved.CfaOffset));
        }
        if (layout.StackBytes != 0)
        {
            emitter.AllocateStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.AllocateStack,
                (int)X64.Register.Rsp, layout.StackBytes, 0));
        }
        for (int index = 0; index < layout.VectorRegisters.Length; index++)
        {
            int register = layout.VectorRegisters[index];
            emitter.StoreVector128(register, X64.Register.Rsp,
                checked(target.Abi.ShadowBytes + index * AllocationConstants.SlotBytes));
            actions.Add(new(emitter.Position, Native.FrameActionKind.SaveVector,
                register, AllocationConstants.SlotBytes, Saved(register, true).CfaOffset));
        }
        int prologBytes = emitter.Position;

        emitter.Move(windows ? X64.Register.Rcx : X64.Register.Rdi, context, X64.Width.Qword);
        emitter.Load(context, FrameOffsets.Homes, homes, X64.Width.Qword);
        emitter.StoreMxcsr(context, FrameOffsets.HostMxcsr);
        emitter.LoadMxcsr(context, FrameOffsets.GuestMxcsr);
        int returnFixup = emitter.ReserveAddress(X64.Register.Rax);
        emitter.Store(X64.Register.Rax, context, FrameOffsets.ReturnAddress, X64.Width.Qword);
        emitter.Load(context, FrameOffsets.Entry, X64.Register.Rax, X64.Width.Qword);
        emitter.JumpRegister(X64.Register.Rax);

        int returnOffset = emitter.Position;
        emitter.StoreMxcsr(context, FrameOffsets.GuestMxcsr);
        emitter.LoadMxcsr(context, FrameOffsets.HostMxcsr);
        for (int index = layout.VectorRegisters.Length - 1; index >= 0; index--)
        {
            int register = layout.VectorRegisters[index];
            emitter.LoadVector128(X64.Register.Rsp,
                checked(target.Abi.ShadowBytes + index * AllocationConstants.SlotBytes), register);
            actions.Add(new(emitter.Position, Native.FrameActionKind.RestoreVector,
                register, AllocationConstants.SlotBytes, Saved(register, true).CfaOffset));
        }
        if (layout.StackBytes != 0)
        {
            emitter.ReleaseStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.ReleaseStack,
                (int)X64.Register.Rsp, layout.StackBytes, 0));
        }
        for (int index = layout.GeneralRegisters.Length - 1; index >= 0; index--)
        {
            int register = layout.GeneralRegisters[index];
            emitter.Pop((X64.Register)register);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PopGeneral,
                register, sizeof(ulong), Saved(register, false).CfaOffset));
        }
        emitter.Return();

        byte[] bytes = emitter.ToArray();
        var unwind = new Native.UnwindDefinition(
            layout, Native.CodeShape.Entry, bytes.Length, prologBytes, actions.ToArray());
        Native.Relocation[] fixups =
        [
            new(returnFixup, Native.RelocationKind.Absolute64, returnOffset, 0)
        ];
        return new Native.MachineImage(target, bytes, 0, fixups, unwind);

        Native.SavedRegister Saved(int register, bool vector)
            => layout.Saved.Single(s => s.Register == register && s.Vector == vector);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.X86.cs`

L’interface d’entrée du moteur utilise Cdecl sur x86. Les ABI Stdcall déjà exposées par RML restent disponibles pour leurs consommateurs existants ; elles ne sont pas confondues avec le prototype de cette entrée. Le pointeur de frame est chargé depuis la pile après les sauvegardes, avec le décalage dérivé de la taille réelle de la frame.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static Native.MachineImage BuildX86Entry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.X86 ||
            target.Convention is not (Native.CallingConvention.WindowsX86Cdecl or
                Native.CallingConvention.LinuxX86Cdecl))
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target);
        var emitter = new X86.Emitter();
        var actions = new List<Native.FrameAction>();
        X86.Register context = (X86.Register)layout.ContextRegister;
        X86.Register homes = (X86.Register)layout.ScratchRegister;

        foreach (int register in layout.GeneralRegisters)
        {
            emitter.Push((X86.Register)register);
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && !s.Vector);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PushGeneral,
                register, sizeof(uint), saved.CfaOffset));
        }
        if (layout.StackBytes != 0)
        {
            emitter.AllocateStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.AllocateStack,
                (int)X86.Register.Esp, layout.StackBytes, 0));
        }
        int prologBytes = emitter.Position;
        emitter.Load(X86.Register.Esp, layout.FrameBytes, context);
        emitter.Load(context, FrameOffsets.Homes, homes);
        emitter.StoreMxcsr(context, FrameOffsets.HostMxcsr);
        emitter.LoadMxcsr(context, FrameOffsets.GuestMxcsr);
        int returnFixup = emitter.ReserveAddress(X86.Register.Eax);
        emitter.Store(X86.Register.Eax, context, FrameOffsets.ReturnAddress);
        emitter.Load(context, FrameOffsets.Entry, X86.Register.Eax);
        emitter.JumpRegister(X86.Register.Eax);

        int returnOffset = emitter.Position;
        emitter.StoreMxcsr(context, FrameOffsets.GuestMxcsr);
        emitter.LoadMxcsr(context, FrameOffsets.HostMxcsr);
        if (layout.StackBytes != 0)
        {
            emitter.ReleaseStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.ReleaseStack,
                (int)X86.Register.Esp, layout.StackBytes, 0));
        }
        for (int index = layout.GeneralRegisters.Length - 1; index >= 0; index--)
        {
            int register = layout.GeneralRegisters[index];
            emitter.Pop((X86.Register)register);
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && !s.Vector);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PopGeneral,
                register, sizeof(uint), saved.CfaOffset));
        }
        emitter.Return();
        byte[] bytes = emitter.ToArray();
        var unwind = new Native.UnwindDefinition(
            layout, Native.CodeShape.Entry, bytes.Length, prologBytes, actions.ToArray());
        Native.Relocation[] fixups =
        [
            new(returnFixup, Native.RelocationKind.Absolute32, returnOffset, 0)
        ];
        return new Native.MachineImage(target, bytes, 0, fixups, unwind);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Frame.Encoding.Constants.cs`

Référence exacte : Oaknut fourni avec Azahar, `impl/mnemonics_generic_v8.0.inc.hpp` (`STP`, `LDP`, `MRS`, `MSR`) et `impl/enum.hpp` (`FPCR`, `FPSR`). Les constantes décrivent les encodages A64, pas des offsets de structures managées.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal static class FrameEncoding
    {
        internal const uint StorePairGeneral = 0xa9000000;
        internal const uint LoadPairGeneral = 0xa9400000;
        internal const uint StorePairPre = 0xa9800000;
        internal const uint LoadPairPost = 0xa8c00000;
        internal const uint StorePairDouble = 0x6d000000;
        internal const uint LoadPairDouble = 0x6d400000;
        internal const uint ReadFpcr = 0xd53b4400;
        internal const uint WriteFpcr = 0xd51b4400;
        internal const uint ReadFpsr = 0xd53b4420;
        internal const uint WriteFpsr = 0xd51b4420;
        internal const int PairScale = sizeof(ulong);
        internal const int PairMin = -64;
        internal const int PairMax = 63;
        internal const uint PairMask = 0x7f;
        internal const int PairImmediateShift = 15;
        internal const int PairSecondShift = 10;
        internal const int BaseShift = 5;
        internal const int StackAlignment = 16;
        internal const int IntegerSaveBytes = 10 * sizeof(ulong);
        internal const int VectorSaveBytes = 8 * sizeof(ulong);
        internal const int SaveAreaBytes = IntegerSaveBytes + VectorSaveBytes;
        internal const int FramePointerBytes = 2 * sizeof(ulong);
        internal const int CanonicalFrameBytes = SaveAreaBytes + FramePointerBytes;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Frame.cs`

Les surcharges à taille explicite complètent `PushPair` et `PopPair` existants ; les signatures antérieures restent inchangées. Le trampoline sauvegarde les registres selon la frame canonique décrite par ses métadonnées Windows ARM64.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void PushPair(Register first, Register second, int frameBytes)
        {
            if (frameBytes <= 0 || frameBytes % FrameEncoding.StackAlignment != 0)
                throw new ArgumentOutOfRangeException(nameof(frameBytes));
            EmitFramePair(FrameEncoding.StorePairPre, Reg(first), Reg(second),
                Register.Sp, checked(-frameBytes));
        }

        public void PopPair(Register first, Register second, int frameBytes)
        {
            if (frameBytes <= 0 || frameBytes % FrameEncoding.StackAlignment != 0 || first == second)
                throw new ArgumentOutOfRangeException(nameof(frameBytes));
            EmitFramePair(FrameEncoding.LoadPairPost, Reg(first), Reg(second), Register.Sp, frameBytes);
        }

        public void StorePair(Register first, Register second, Register @base, int offset)
            => EmitFramePair(FrameEncoding.StorePairGeneral, Reg(first), Reg(second), @base, offset);

        public void LoadPair(Register @base, int offset, Register first, Register second)
        {
            if (first == second)
                throw new ArgumentException(Native.MappingErrors.Unwind);
            EmitFramePair(FrameEncoding.LoadPairGeneral, Reg(first), Reg(second), @base, offset);
        }

        public void StoreDoublePair(int first, int second, Register @base, int offset)
            => EmitFramePair(FrameEncoding.StorePairDouble, Vector(first), Vector(second), @base, offset);

        public void LoadDoublePair(Register @base, int offset, int first, int second)
        {
            if (first == second)
                throw new ArgumentException(Native.MappingErrors.Unwind);
            EmitFramePair(FrameEncoding.LoadPairDouble, Vector(first), Vector(second), @base, offset);
        }

        private void EmitFramePair(uint opcode, uint first, uint second, Register @base, int offset)
        {
            if (@base == Register.Zero || offset % FrameEncoding.PairScale != 0)
                throw new ArgumentOutOfRangeException(nameof(offset));
            int scaled = offset / FrameEncoding.PairScale;
            if (scaled is < FrameEncoding.PairMin or > FrameEncoding.PairMax)
                throw new ArgumentOutOfRangeException(nameof(offset));
            Word(opcode |
                ((unchecked((uint)scaled) & FrameEncoding.PairMask) << FrameEncoding.PairImmediateShift) |
                (second << FrameEncoding.PairSecondShift) |
                (Reg(@base, true) << FrameEncoding.BaseShift) | first);
        }

        public void ReadFpcr(Register destination) => Word(FrameEncoding.ReadFpcr | Reg(destination));
        public void ReadFpsr(Register destination) => Word(FrameEncoding.ReadFpsr | Reg(destination));
        public void WriteFpcr(Register source) => Word(FrameEncoding.WriteFpcr | Reg(source));
        public void WriteFpsr(Register source) => Word(FrameEncoding.WriteFpsr | Reg(source));
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.Arm64.cs`

Référence : prologue et changement d’environnement FP dans Dynarmic `backend/arm64/abi.cpp` et `a64_address_space.cpp`. Adaptation Windows : ordre canonique commun à l’émetteur et à l’encodage packed unwind. Les autres systèmes utilisent les mêmes instructions de sauvegarde avec une description DWARF calculée depuis les actions effectivement émises.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static Native.MachineImage BuildArm64Entry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.Arm64)
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target);
        var emitter = new Arm64.Emitter();
        var actions = new List<Native.FrameAction>();
        Arm64.Register context = (Arm64.Register)layout.ContextRegister;
        Arm64.Register homes = (Arm64.Register)layout.ScratchRegister;

        emitter.PushPair((Arm64.Register)layout.GeneralRegisters[0],
            (Arm64.Register)layout.GeneralRegisters[1], Arm64.FrameEncoding.SaveAreaBytes);
        Allocate(Arm64.FrameEncoding.SaveAreaBytes);
        Save(layout.GeneralRegisters[0], false);
        Save(layout.GeneralRegisters[1], false);
        for (int index = 2; index < layout.GeneralRegisters.Length; index += 2)
        {
            emitter.StorePair((Arm64.Register)layout.GeneralRegisters[index],
                (Arm64.Register)layout.GeneralRegisters[index + 1], Arm64.Register.Sp,
                checked(index * sizeof(ulong)));
            Save(layout.GeneralRegisters[index], false);
            Save(layout.GeneralRegisters[index + 1], false);
        }
        for (int index = 0; index < layout.VectorRegisters.Length; index += 2)
        {
            emitter.StoreDoublePair(layout.VectorRegisters[index], layout.VectorRegisters[index + 1],
                Arm64.Register.Sp, checked(Arm64.FrameEncoding.IntegerSaveBytes + index * sizeof(ulong)));
            Save(layout.VectorRegisters[index], true);
            Save(layout.VectorRegisters[index + 1], true);
        }
        emitter.PushPair(Arm64.Register.X29, Arm64.Register.X30, Arm64.FrameEncoding.FramePointerBytes);
        Allocate(Arm64.FrameEncoding.FramePointerBytes);
        Save((int)Arm64.Register.X29, false);
        Save((int)Arm64.Register.X30, false);
        emitter.AddImmediate(Arm64.Register.Sp, 0, Arm64.Register.X29);
        actions.Add(new(emitter.Position, Native.FrameActionKind.SetFramePointer,
            (int)Arm64.Register.X29, 0, 0));
        int prologBytes = emitter.Position;

        emitter.Move(Arm64.Register.X0, context);
        emitter.Load(context, FrameOffsets.Homes, homes);
        emitter.ReadFpcr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.HostFpcr);
        emitter.ReadFpsr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.HostFpsr);
        emitter.Load(context, FrameOffsets.GuestFpcr, Arm64.Register.X16);
        emitter.WriteFpcr(Arm64.Register.X16);
        emitter.Load(context, FrameOffsets.GuestFpsr, Arm64.Register.X16);
        emitter.WriteFpsr(Arm64.Register.X16);
        int returnFixup = emitter.ReserveAddress(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.ReturnAddress);
        emitter.Load(context, FrameOffsets.Entry, Arm64.Register.X16);
        emitter.JumpRegister(Arm64.Register.X16);

        int returnOffset = emitter.Position;
        emitter.ReadFpcr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.GuestFpcr);
        emitter.ReadFpsr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.GuestFpsr);
        emitter.Load(context, FrameOffsets.HostFpcr, Arm64.Register.X16);
        emitter.WriteFpcr(Arm64.Register.X16);
        emitter.Load(context, FrameOffsets.HostFpsr, Arm64.Register.X16);
        emitter.WriteFpsr(Arm64.Register.X16);

        emitter.PopPair(Arm64.Register.X29, Arm64.Register.X30, Arm64.FrameEncoding.FramePointerBytes);
        Restore((int)Arm64.Register.X29, false);
        Restore((int)Arm64.Register.X30, false);
        Release(Arm64.FrameEncoding.FramePointerBytes);
        for (int index = layout.VectorRegisters.Length - 2; index >= 0; index -= 2)
        {
            emitter.LoadDoublePair(Arm64.Register.Sp,
                checked(Arm64.FrameEncoding.IntegerSaveBytes + index * sizeof(ulong)),
                layout.VectorRegisters[index], layout.VectorRegisters[index + 1]);
            Restore(layout.VectorRegisters[index], true);
            Restore(layout.VectorRegisters[index + 1], true);
        }
        for (int index = layout.GeneralRegisters.Length - 2; index >= 2; index -= 2)
        {
            emitter.LoadPair(Arm64.Register.Sp, checked(index * sizeof(ulong)),
                (Arm64.Register)layout.GeneralRegisters[index],
                (Arm64.Register)layout.GeneralRegisters[index + 1]);
            Restore(layout.GeneralRegisters[index], false);
            Restore(layout.GeneralRegisters[index + 1], false);
        }
        emitter.PopPair((Arm64.Register)layout.GeneralRegisters[0],
            (Arm64.Register)layout.GeneralRegisters[1], Arm64.FrameEncoding.SaveAreaBytes);
        Restore(layout.GeneralRegisters[0], false);
        Restore(layout.GeneralRegisters[1], false);
        Release(Arm64.FrameEncoding.SaveAreaBytes);
        emitter.Return();

        byte[] bytes = emitter.ToArray();
        var unwind = new Native.UnwindDefinition(
            layout, Native.CodeShape.Entry, bytes.Length, prologBytes, actions.ToArray());
        Native.Relocation[] fixups =
        [
            new(returnFixup, Native.RelocationKind.Arm64Move64, returnOffset, 0)
        ];
        return new Native.MachineImage(target, bytes, 0, fixups, unwind);

        void Allocate(int bytes)
            => actions.Add(new(emitter.Position, Native.FrameActionKind.AllocateStack,
                (int)Arm64.Register.Sp, bytes, 0));

        void Release(int bytes)
            => actions.Add(new(emitter.Position, Native.FrameActionKind.ReleaseStack,
                (int)Arm64.Register.Sp, bytes, 0));

        void Save(int register, bool vector)
        {
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && s.Vector == vector);
            actions.Add(new(emitter.Position,
                vector ? Native.FrameActionKind.SaveVector : Native.FrameActionKind.SaveGeneral,
                register, saved.Bytes, saved.CfaOffset));
        }

        void Restore(int register, bool vector)
        {
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && s.Vector == vector);
            actions.Add(new(emitter.Position,
                vector ? Native.FrameActionKind.RestoreVector : Native.FrameActionKind.RestoreGeneral,
                register, saved.Bytes, saved.CfaOffset));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Simd.Common.Constants.cs`

Référence : Oaknut `impl/mnemonics_fpsimd_v8.0.inc.hpp`, `FMOV`, `FADD`, `FSUB`, `FMUL`, `FDIV`, `FSQRT`, `AND`, `ORR`, `EOR`, `LDR` et `STR`. Les offsets de mémoire utilisent les formes immédiates encodables ; le backend construit une adresse scratch pour les autres offsets.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal static class SimdCommonEncoding
    {
        internal const int VectorBytes = 16;
        internal const uint AddDouble = 0x1e602800;
        internal const uint SubtractDouble = 0x1e603800;
        internal const uint MultiplyDouble = 0x1e600800;
        internal const uint DivideDouble = 0x1e601800;
        internal const uint SqrtDouble = 0x1e61c000;
        internal const uint And = 0x4e201c00;
        internal const uint Or = 0x4ea01c00;
        internal const uint Xor = 0x6e201c00;
        internal const uint GeneralToSingle = 0x1e270000;
        internal const uint SingleToGeneral = 0x1e260000;
        internal const uint GeneralToDouble = 0x9e670000;
        internal const uint DoubleToGeneral = 0x9e660000;
        internal const uint StoreSingle = 0xbd000000;
        internal const uint StoreDouble = 0xfd000000;
        internal const uint StoreVector = 0x3d800000;
        internal const uint StoreSingleUnscaled = 0xbc000000;
        internal const uint StoreDoubleUnscaled = 0xfc000000;
        internal const uint StoreVectorUnscaled = 0x3c800000;
        internal const uint LoadBit = 0x00400000;
        internal const int UnsignedMaximum = 4095;
        internal const int SignedMinimum = -256;
        internal const int SignedMaximum = 255;
        internal const uint SignedMask = 0x1ff;
        internal const int UnsignedShift = 10;
        internal const int SignedShift = 12;
        internal const int BaseShift = 5;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Simd.Common.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void AddDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.AddDouble, left, right, destination);
        public void SubtractDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.SubtractDouble, left, right, destination);
        public void MultiplyDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.MultiplyDouble, left, right, destination);
        public void DivideDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.DivideDouble, left, right, destination);
        public void SqrtDouble(int source, int destination)
            => Word(SimdCommonEncoding.SqrtDouble |
                (Vector(source) << SimdCommonEncoding.BaseShift) | Vector(destination));
        public void AndVector128(int left, int right, int destination)
            => Floating(SimdCommonEncoding.And, left, right, destination);
        public void OrVector128(int left, int right, int destination)
            => Floating(SimdCommonEncoding.Or, left, right, destination);
        public void XorVector128(int left, int right, int destination)
            => Floating(SimdCommonEncoding.Xor, left, right, destination);
        public void MoveVector128(int source, int destination)
            => OrVector128(source, source, destination);

        public void MoveGeneralToScalar(Register source, int destination, bool wide)
            => Word((wide ? SimdCommonEncoding.GeneralToDouble : SimdCommonEncoding.GeneralToSingle) |
                (Reg(source) << SimdCommonEncoding.BaseShift) | Vector(destination));
        public void MoveScalarToGeneral(int source, Register destination, bool wide)
            => Word((wide ? SimdCommonEncoding.DoubleToGeneral : SimdCommonEncoding.SingleToGeneral) |
                (Vector(source) << SimdCommonEncoding.BaseShift) | Reg(destination));

        public void LoadDouble(Register @base, int offset, int destination)
            => CommonVectorMemory(true, destination, @base, offset, sizeof(ulong));
        public void StoreDouble(int source, Register @base, int offset)
            => CommonVectorMemory(false, source, @base, offset, sizeof(ulong));
        public void LoadVector128(Register @base, int offset, int destination)
            => CommonVectorMemory(true, destination, @base, offset, SimdCommonEncoding.VectorBytes);
        public void StoreVector128(int source, Register @base, int offset)
            => CommonVectorMemory(false, source, @base, offset, SimdCommonEncoding.VectorBytes);

        private void CommonVectorMemory(bool load, int value, Register @base, int offset, int bytes)
        {
            if (@base == Register.Zero)
                throw new ArgumentOutOfRangeException(nameof(@base));
            uint opcode;
            uint immediate;
            if (offset >= 0 && offset % bytes == 0 && offset / bytes <= SimdCommonEncoding.UnsignedMaximum)
            {
                opcode = bytes switch
                {
                    sizeof(uint) => SimdCommonEncoding.StoreSingle,
                    sizeof(ulong) => SimdCommonEncoding.StoreDouble,
                    SimdCommonEncoding.VectorBytes => SimdCommonEncoding.StoreVector,
                    _ => throw new ArgumentOutOfRangeException(nameof(bytes))
                };
                immediate = checked((uint)(offset / bytes)) << SimdCommonEncoding.UnsignedShift;
            }
            else if (offset is >= SimdCommonEncoding.SignedMinimum and <= SimdCommonEncoding.SignedMaximum)
            {
                opcode = bytes switch
                {
                    sizeof(uint) => SimdCommonEncoding.StoreSingleUnscaled,
                    sizeof(ulong) => SimdCommonEncoding.StoreDoubleUnscaled,
                    SimdCommonEncoding.VectorBytes => SimdCommonEncoding.StoreVectorUnscaled,
                    _ => throw new ArgumentOutOfRangeException(nameof(bytes))
                };
                immediate = (unchecked((uint)offset) & SimdCommonEncoding.SignedMask) << SimdCommonEncoding.SignedShift;
            }
            else
                throw new ArgumentOutOfRangeException(nameof(offset));
            Word(opcode | (load ? SimdCommonEncoding.LoadBit : 0) | immediate |
                (Reg(@base, true) << SimdCommonEncoding.BaseShift) | Vector(value));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.cs`

La compilation est native au processus courant : la structure de frame contient des pointeurs de sa taille. Le moteur ne prétend donc pas produire une image ARM64 depuis un processus x64 en réutilisant ses offsets. Les services existants d’encodage restent utilisables séparément pour leurs autres consommateurs.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static void ValidateExecutionTarget(Native.Target target)
    {
        if (!BitConverter.IsLittleEndian ||
            !Native.Platform.TryGetTarget(out Native.Target current) ||
            target.Architecture != current.Architecture ||
            target.Convention != current.Convention ||
            target.Abi.PointerBytes != IntPtr.Size ||
            (target.Features & ~current.Features) != 0)
        {
            throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi);
        }

        Native.HostFeatures required = target.Architecture == Native.Architecture.Arm64
            ? Native.HostFeatures.Neon
            : Native.HostFeatures.Sse2;
        if ((target.Features & required) != required)
            throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi);
    }

    internal static Native.MachineImage BuildEntry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        return target.Architecture switch
        {
            Native.Architecture.X86 => BuildX86Entry(target),
            Native.Architecture.X64 => BuildX64Entry(target),
            Native.Architecture.Arm64 => BuildArm64Entry(target),
            _ => throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi)
        };
    }
}
```

Une faute de lecture/écriture est une sortie immédiate au checkpoint précédant l’opération. En revanche, une écriture réussie qui invalide du code renvoie `CallbackResult.Completed` et pose `PendingExit.CodeChanged`. Le backend termine les effets de l’instruction courante, puis traite cette demande au checkpoint suivant ou au terminal. Un callback ne renvoie donc pas une faute fictive pour provoquer une sortie rapide.

`Checkpoint` est une frontière d’instruction invitée, avec PC de reprise et cycles déjà terminés. Un changement de mode ou de variante de traduction termine le bloc : les checkpoints intermédiaires conservent ceux de la clé initiale. Les checkpoints restent des métadonnées lorsque rien ne peut demander une sortie ; ils ne provoquent pas automatiquement un appel managé ni une écriture en mémoire à chaque instruction.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs`

Le modèle de propriété utilise `SafeHandle.DangerousAddRef`/`DangerousRelease` : une demande de destruction concurrente ne libère pas la frame pendant une exécution. Le bail est une structure de pile ; les allocations n’ont lieu que lors d’une croissance à froid. Sa version évite une double libération si une copie du bail est détruite deux fois. L’état pointé par `State` reste la propriété du frontend et n’est jamais libéré ici.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class FrameMemory : SafeHandle
    {
        private readonly object _gate = new();
        private Slot* _homes;
        private Slot* _arguments;
        private nuint _homeBytes;
        private nuint _argumentBytes;
        private bool _executing;
        private ulong _epoch;

        internal FrameMemory() : base(0, ownsHandle: true)
        {
            nuint bytes = Align(checked((nuint)sizeof(ExecutionFrame)));
            void* frame = NativeMemory.AlignedAlloc(bytes, AllocationConstants.SlotBytes);
            if (frame == null)
                throw new OutOfMemoryException();
            NativeMemory.Clear(frame, bytes);
            SetHandle((nint)frame);
        }

        public override bool IsInvalid => handle == 0;

        internal Lease Acquire(int homeBytes, int argumentCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(homeBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(argumentCount);
            bool reference = false;
            DangerousAddRef(ref reference);
            try
            {
                lock (_gate)
                {
                    if (_executing)
                        throw new InvalidOperationException(IrErrors.FrameBusy);
                    ulong epoch = checked(_epoch + 1);
                    Grow(ref _homes, ref _homeBytes, checked((nuint)homeBytes));
                    Grow(ref _arguments, ref _argumentBytes,
                        checked((nuint)argumentCount * AllocationConstants.SlotBytes));
                    ExecutionFrame* frame = (ExecutionFrame*)DangerousGetHandle();
                    frame->Homes = _homes;
                    frame->HomeBytes = _homeBytes;
                    frame->Arguments = _arguments;
                    frame->ArgumentCapacity = _argumentBytes / AllocationConstants.SlotBytes;
                    _epoch = epoch;
                    _executing = true;
                    return new Lease(this, epoch);
                }
            }
            catch
            {
                if (reference)
                    DangerousRelease();
                throw;
            }
        }

        private ExecutionFrame* GetPointer(ulong epoch)
        {
            lock (_gate)
            {
                if (!_executing || _epoch != epoch)
                    throw new ObjectDisposedException(nameof(Lease));
                return (ExecutionFrame*)DangerousGetHandle();
            }
        }

        private void End(ulong epoch)
        {
            bool release = false;
            lock (_gate)
            {
                if (_executing && _epoch == epoch)
                {
                    _executing = false;
                    release = true;
                }
            }
            if (release)
                DangerousRelease();
        }

        private static nuint Align(nuint bytes)
            => checked(bytes + AllocationConstants.SlotBytes - 1) &
                ~(nuint)(AllocationConstants.SlotBytes - 1);

        private static void Grow(ref Slot* pointer, ref nuint capacity, nuint requested)
        {
            if (requested <= capacity)
                return;
            nuint bytes = Align(requested);
            Slot* replacement = (Slot*)NativeMemory.AlignedAlloc(bytes, AllocationConstants.SlotBytes);
            if (replacement == null)
                throw new OutOfMemoryException();
            Slot* previous = pointer;
            pointer = replacement;
            capacity = bytes;
            NativeMemory.AlignedFree(previous);
        }

        protected override bool ReleaseHandle()
        {
            NativeMemory.AlignedFree(_arguments);
            NativeMemory.AlignedFree(_homes);
            NativeMemory.AlignedFree((void*)handle);
            _arguments = null;
            _homes = null;
            handle = 0;
            return true;
        }

        internal ref struct Lease
        {
            private FrameMemory? _owner;
            private readonly ulong _epoch;
            internal Lease(FrameMemory owner, ulong epoch)
            {
                _owner = owner;
                _epoch = epoch;
            }
            internal ExecutionFrame* Pointer
                => (_owner ?? throw new ObjectDisposedException(nameof(Lease))).GetPointer(_epoch);
            public void Dispose()
            {
                FrameMemory? owner = _owner;
                _owner = null;
                owner?.End(_epoch);
            }
        }
    }
}
```

Le pilote d’exécution acquiert ce bail dans un `using` ou un `try/finally`, puis maintient également les baux de code et de liens jusqu’au retour natif. Le bail de frame ne remplace pas ces références de code.

## 7. Cache, mappings et propriété par instance

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Memory.Constants.cs`

La taille des pages est une granularité logicielle choisie par le frontend. Le découpage radix reprend les groupes de neuf bits de `Ryujinx.Memory.PageTable<T>` ; le nombre de niveaux est dérivé de la taille déclarée de l’espace, au lieu de tronquer implicitement toute adresse à 48 bits. La forme plate permet un accès plus court pour les espaces de taille raisonnable.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class MemoryConstants
    {
        internal const int AddressBits = sizeof(ulong) * 8;
        internal const int MinimumPageShift = 4;
        internal const int MaximumPageShift = 30;
        internal const int RadixBits = 9;
        internal const int RadixEntries = 1 << RadixBits;
        internal const ulong RadixMask = RadixEntries - 1;
        internal const int MaximumFlatIndexBits = 20;
        internal const byte X64PointerScale = 3;
        internal const int DescriptorShift = 5;
        internal const int DescriptorBytes = 1 << DescriptorShift;
        internal const int HostOffset = 0;
        internal const int FlagsOffset = 8;
        internal const int ValidBytesOffset = 12;
        internal const int PhysicalSpaceOffset = 16;
        internal const int PhysicalAddressOffset = 24;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Memory.Layout.cs`

Référence : `Ryujinx.Memory.PageTable<T>.Read/Map/Unmap` et les gardes de page d’`ARMeilleure/Instructions/InstEmitMemoryHelper.cs`. Adaptation : tables natives stables pour éviter de dépendre de l’emplacement d’objets managés, descripteurs de RAM et protections d’accès explicites. Les défauts de mapping, MMIO, frontières de page, permissions et écritures surveillées passent par le chemin lent ; aucun traitement particulier à une console n’est introduit.

La RAM pointée par `Host` reste possédée par son fournisseur. Une entrée directe n’est autorisée que si la lecture/écriture n’a pas d’autre effet observable. Le frontend reste responsable de traduire les changements de sa MMU en mises à jour de ces mappings.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct MemoryLayout(
        ulong Space, int AddressBits, int PageShift, bool Flat)
    {
        internal int IndexBits => Math.Max(0, AddressBits - PageShift);
        internal int Levels => Flat ? 1 : Math.Max(1,
            (IndexBits + MemoryConstants.RadixBits - 1) / MemoryConstants.RadixBits);
        internal uint PageBytes => 1u << PageShift;
        internal ulong PageMask => PageBytes - 1UL;
        internal int FlatEntries
        {
            get
            {
                Validate();
                if (!Flat) throw new ArgumentException(IrErrors.MemoryLayout);
                return 1 << IndexBits;
            }
        }

        internal void Validate()
        {
            if (AddressBits is < 1 or > MemoryConstants.AddressBits ||
                PageShift is < MemoryConstants.MinimumPageShift or > MemoryConstants.MaximumPageShift ||
                (Flat && IndexBits > MemoryConstants.MaximumFlatIndexBits))
                throw new ArgumentException(IrErrors.MemoryLayout);
        }

        internal bool Contains(ulong address)
            => AddressBits == MemoryConstants.AddressBits || address >> AddressBits == 0;
    }

    [Flags]
    internal enum PageFlags : uint
    {
        None = 0,
        Read = 1u << 0,
        Write = 1u << 1,
        Observed = 1u << 2
    }

    [StructLayout(LayoutKind.Explicit, Size = MemoryConstants.DescriptorBytes)]
    internal struct FastPage
    {
        [FieldOffset(MemoryConstants.HostOffset)] internal nint Host;
        [FieldOffset(MemoryConstants.FlagsOffset)] internal PageFlags Flags;
        [FieldOffset(MemoryConstants.ValidBytesOffset)] internal uint ValidBytes;
        [FieldOffset(MemoryConstants.PhysicalSpaceOffset)] internal ulong PhysicalSpace;
        [FieldOffset(MemoryConstants.PhysicalAddressOffset)] internal ulong PhysicalAddress;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs`

Référence : les clés de localisation de Dynarmic (`LocationDescriptor`) et le contexte de compilation/cache d’ARMeilleure. Adaptation nécessaire au partage entre instances : l’égalité porte sur le contrat complet, pas seulement sur le PC ou une empreinte de quelques octets. Le hash accélère la recherche ; une égalité exacte tranche toujours les collisions. Les pointeurs d’instance ne font partie ni de cette clé ni des constantes du frontend.

Le frontend identifie explicitement la version de son décodage, de ses cycles, de son état et de ses helpers par `FrontendContract`. L’ordre et la disposition des espaces mémoire sont conservés, car ils déterminent les indices, décalages et niveaux de tables utilisés par le code natif. L’identité possède ses propres copies et ne transmet au compilateur qu’une nouvelle copie de travail.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct FrontendContract(
        Guid Id, ulong Revision, ulong StateLayout, ulong HelperLayout);

    internal readonly record struct CodeOptions(
        bool Optimize, bool FastMemory, bool DirectLinking);

    internal sealed class CodeIdentity : IEquatable<CodeIdentity>
    {
        private readonly IrBlock _block;
        private readonly MemoryLayout[] _memoryLayouts;
        private readonly int _hash;
        internal FrontendContract Frontend { get; }
        internal Native.Target Target { get; }
        internal CodeOptions Options { get; }
        internal Key Key => _block.Key;
        internal uint BaseCycles => _block.Terminal.Cycles;
        internal int RequiredHomeBytes => checked(_block.Types.Length * AllocationConstants.SlotBytes);
        internal int RequiredArguments => Math.Max(RegisterPools.MemoryHelperArguments,
            _block.Calls.Length == 0 ? 0 : _block.Calls.Max(call => call.Arguments.Length));
        internal Access GetAccess(int index) => _block.Accesses[index];
        internal Dependency[] CopyDependencies() => (Dependency[])_block.Dependencies.Clone();
        internal ReadOnlySpan<MemoryLayout> MemoryLayouts => _memoryLayouts;

        internal CodeIdentity(FrontendContract frontend, Native.Target target,
            CodeOptions options, ReadOnlySpan<MemoryLayout> memoryLayouts, IrBlock block)
        {
            Frontend = frontend;
            Target = target;
            Options = options;
            _memoryLayouts = memoryLayouts.ToArray();
            _block = Clone(block);
            Verify(_block);
            foreach (MemoryLayout layout in _memoryLayouts) layout.Validate();
            if (_memoryLayouts.Select(layout => layout.Space).Distinct().Count() != _memoryLayouts.Length)
                throw new ArgumentException(IrErrors.Access);
            foreach (Access access in _block.Accesses)
            {
                if (!Array.Exists(_memoryLayouts, layout => layout.Space == access.Space))
                    throw new ArgumentException(IrErrors.Access);
            }
            var hash = new HashCode();
            hash.Add(Frontend);
            hash.Add(Target);
            hash.Add(Options);
            hash.Add(_block.Key);
            hash.Add(_block.StateBytes);
            hash.Add(_block.FloatingStatusObservable);
            hash.Add(_block.Terminal);
            foreach (MemoryLayout layout in _memoryLayouts) hash.Add(layout);
            foreach (Instruction node in _block.Instructions) hash.Add(node);
            foreach (IrType type in _block.Types) hash.Add(type);
            foreach (Access access in _block.Accesses) hash.Add(access);
            foreach (Dependency dependency in _block.Dependencies) hash.Add(dependency);
            foreach (byte value in _block.GuestSnapshot) hash.Add(value);
            foreach (CallSite call in _block.Calls)
            {
                hash.Add(call.Helper);
                hash.Add(call.Arguments.Length);
                foreach (Value argument in call.Arguments) hash.Add(argument);
            }
            _hash = hash.ToHashCode();
        }

        internal IrBlock CreateCompilationBlock() => Clone(_block);

        public bool Equals(CodeIdentity? other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other is null || _hash != other._hash || Frontend != other.Frontend ||
                Target != other.Target || Options != other.Options ||
                _block.Key != other._block.Key || _block.StateBytes != other._block.StateBytes ||
                _block.FloatingStatusObservable != other._block.FloatingStatusObservable ||
                _block.Terminal != other._block.Terminal ||
                !_memoryLayouts.SequenceEqual(other._memoryLayouts) ||
                !_block.Instructions.SequenceEqual(other._block.Instructions) ||
                !_block.Types.SequenceEqual(other._block.Types) ||
                !_block.Accesses.SequenceEqual(other._block.Accesses) ||
                !_block.Dependencies.SequenceEqual(other._block.Dependencies) ||
                !_block.GuestSnapshot.SequenceEqual(other._block.GuestSnapshot) ||
                _block.Calls.Length != other._block.Calls.Length)
                return false;
            for (int index = 0; index < _block.Calls.Length; index++)
            {
                CallSite left = _block.Calls[index];
                CallSite right = other._block.Calls[index];
                if (left.Helper != right.Helper || !left.Arguments.SequenceEqual(right.Arguments))
                    return false;
            }
            return true;
        }

        public override bool Equals(object? other) => other is CodeIdentity identity && Equals(identity);
        public override int GetHashCode() => _hash;

        private static IrBlock Clone(IrBlock block)
            => new(block.Key, block.StateBytes, block.Instructions, block.Types,
                block.Accesses, block.Calls, block.Dependencies,
                block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs`

La référence de cache d’ARMeilleure est adaptée au partage entre instances : la clé est possédée par le cache, et chaque utilisateur possède un bail. La compilation et le retrait des informations de pile sont effectués hors du verrou. Le dernier utilisateur retire immédiatement l’entrée ; aucun cache statique sans utilisateur ne conserve ses pages exécutables indéfiniment.

Le bail est acquis lors de l’installation d’un bloc dans une instance, pas à chaque instruction ou saut natif. L’instance garde ses baux jusqu’à la fin des exécutions pouvant atteindre les blocs, y compris les blocs retirés pendant un callback.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal sealed class SharedCodeCache<TKey> where TKey : notnull
    {
        private readonly object _gate = new();
        private readonly Dictionary<TKey, CacheEntry> _entries = [];
        private readonly Func<TKey, MachineImage> _compile;

        internal SharedCodeCache(Func<TKey, MachineImage> compile)
        {
            ArgumentNullException.ThrowIfNull(compile);
            _compile = compile;
        }

        internal sealed class CacheEntry(TKey key, CodeOwner code)
        {
            internal readonly TKey Key = key;
            internal readonly CodeOwner Code = code;
            internal int Users;
        }

        internal bool TryAcquire(TKey key, out Lease? lease)
        {
            lock (_gate)
            {
                if (_entries.TryGetValue(key, out CacheEntry? entry))
                {
                    lease = AddUser(entry);
                    return true;
                }
                lease = null;
                return false;
            }
        }

        internal Lease Acquire(TKey key)
        {
            if (TryAcquire(key, out Lease? existing))
                return existing!;

            CodeOwner? candidate = CodeOwner.Publish(_compile(key));
            Lease? failedLease = null;
            try
            {
                var entry = new CacheEntry(key, candidate);
                lock (_gate)
                {
                    // Another worker may have finished the same immutable identity.
                    if (_entries.TryGetValue(key, out CacheEntry? winner))
                        return AddUser(winner);

                    Lease lease = AddUser(entry);
                    try
                    {
                        _entries.Add(key, entry);
                        candidate = null;
                        return lease;
                    }
                    catch
                    {
                        failedLease = lease;
                        throw;
                    }
                }
            }
            finally
            {
                failedLease?.Dispose();
                candidate?.Dispose();
            }
        }

        private Lease AddUser(CacheEntry entry)
        {
            entry.Users = checked(entry.Users + 1);
            try
            {
                return new Lease(this, entry);
            }
            catch
            {
                entry.Users--;
                throw;
            }
        }

        private void Release(CacheEntry entry)
        {
            bool last;
            lock (_gate)
            {
                if (entry.Users <= 0)
                    throw new InvalidOperationException(MappingErrors.Allocation);
                entry.Users--;
                last = entry.Users == 0;
                if (last && _entries.TryGetValue(entry.Key, out CacheEntry? installed) &&
                    ReferenceEquals(installed, entry))
                {
                    _entries.Remove(entry.Key);
                }
            }
            if (last)
                entry.Code.Dispose();
        }

        internal sealed class Lease : IDisposable
        {
            private readonly SharedCodeCache<TKey> _cache;
            private CacheEntry? _entry;

            internal Lease(SharedCodeCache<TKey> cache, CacheEntry entry)
            {
                _cache = cache;
                _entry = entry;
            }

            internal nint Address
            {
                get
                {
                    CacheEntry entry = Volatile.Read(ref _entry)
                        ?? throw new ObjectDisposedException(nameof(Lease));
                    return entry.Code.Entry;
                }
            }

            private void Release()
            {
                CacheEntry? entry = Interlocked.Exchange(ref _entry, null);
                if (entry is not null)
                    _cache.Release(entry);
            }

            public void Dispose()
            {
                Release();
                GC.SuppressFinalize(this);
            }

            ~Lease() => Release();
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Block.Links.cs`

Référence : Dynarmic `AddressSpace::LinkBlockLinks`, `block_references` et `RelinkForDescriptor`, qui mémorisent les liens entrants pour pouvoir les retirer. Adaptation explicitement différente : les cibles variables sont dans une table propre à l’instance au lieu de réécrire les branches du code partagé. Le code publié reste immuable, y compris sur macOS ; le remplacement d’une cible ne réclame pas une nouvelle écriture dans une page exécutable.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class LinkConstants
    {
        internal const int Taken = 0;
        internal const int NotTaken = 1;
        internal const int Count = 2;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct LinkSlot
    {
        internal nint Entry;
        internal nint Links;
        internal ulong Pc;
        internal ulong Mode;
        internal ulong Variant;
    }

    internal static class LinkOffsets
    {
        internal static readonly int Stride = Marshal.SizeOf<LinkSlot>();
        internal static readonly int Entry = Offset(nameof(LinkSlot.Entry));
        internal static readonly int Links = Offset(nameof(LinkSlot.Links));
        internal static readonly int Pc = Offset(nameof(LinkSlot.Pc));
        internal static readonly int Mode = Offset(nameof(LinkSlot.Mode));
        internal static readonly int Variant = Offset(nameof(LinkSlot.Variant));
        private static int Offset(string field) => checked((int)Marshal.OffsetOf<LinkSlot>(field));
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Link.Memory.cs`

Le pilote ne modifie les tables de liens que sur son thread propriétaire, y compris pendant ses callbacks. Le code natif n’est pas publié avec l’adresse de cette allocation ; il utilise `ExecutionFrame.CurrentLinks`. Les opérations d’invalidation provenant d’autres threads sont remises au pilote, pas exécutées directement dans cette table.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class LinkMemory : SafeHandle
    {
        internal LinkMemory() : base(0, ownsHandle: true)
        {
            nuint bytes = checked((nuint)(LinkOffsets.Stride * LinkConstants.Count));
            void* slots = NativeMemory.AllocZeroed(bytes);
            if (slots == null)
                throw new OutOfMemoryException();
            SetHandle((nint)slots);
        }

        public override bool IsInvalid => handle == 0;
        internal nint Pointer
        {
            get
            {
                ObjectDisposedException.ThrowIf(IsClosed, this);
                return handle;
            }
        }

        internal void Publish(int index, Key key, nint entry, nint links)
        {
            if (entry == 0 || links == 0)
                throw new ArgumentException(IrErrors.Link);
            LinkSlot* slot = Get(index);
            Volatile.Write(ref slot->Entry, 0);
            slot->Links = links;
            slot->Pc = key.Pc;
            slot->Mode = key.Mode;
            slot->Variant = key.Variant;
            Volatile.Write(ref slot->Entry, entry);
        }

        internal void Clear(int index)
        {
            LinkSlot* slot = Get(index);
            Volatile.Write(ref slot->Entry, 0);
            slot->Links = 0;
            slot->Pc = 0;
            slot->Mode = 0;
            slot->Variant = 0;
        }

        private LinkSlot* Get(int index)
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if ((uint)index >= LinkConstants.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return (LinkSlot*)handle + index;
        }

        protected override bool ReleaseHandle()
        {
            NativeMemory.Free((void*)handle);
            handle = 0;
            return true;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs`

Les liens inverses reprennent le rôle de `block_references` et `RelinkForDescriptor` de Dynarmic. Le retrait distingue deux moments : `Retire` interdit les nouvelles entrées et détache les liens ; `Dispose` rend ensuite les ressources. Si le retrait survient dans un helper, le pilote conserve le binding retiré jusqu’au retour natif avant de le détruire.

Un jeton d’instance distinct du numéro de thread empêche de lier deux machines exécutées sur le même thread. Leur code peut être partagé, mais leurs tables de liens et leurs mémoires restent séparées.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class BlockBinding : IDisposable
    {
        private readonly record struct Incoming(BlockBinding Source, int Slot);
        private readonly object _instance;
        private readonly int _ownerThread;
        private readonly LinkMemory _links;
        private readonly Native.SharedCodeCache<CodeIdentity>.Lease _code;
        private readonly BlockBinding?[] _targets = new BlockBinding?[LinkConstants.Count];
        private readonly HashSet<Incoming> _incoming = [];
        private bool _retired;
        private bool _disposed;

        internal CodeIdentity Identity { get; }
        internal Key Key => Identity.Key;
        internal ulong Generation { get; }
        internal Dependency[] Dependencies { get; }
        internal BlockBinding? RetiredNext { get; set; }
        internal bool AwaitingRelease { get; set; }
        internal bool IsRetired => _retired;
        internal bool BelongsTo(object instance) => ReferenceEquals(_instance, instance);
        internal nint Links => _links.Pointer;
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(_retired || _disposed, this);
                return _code.Address;
            }
        }

        // The caller transfers the code lease only after this constructor succeeds.
        internal BlockBinding(object instance, int ownerThread, ulong generation,
            CodeIdentity identity, Native.SharedCodeCache<CodeIdentity>.Lease code)
        {
            ArgumentNullException.ThrowIfNull(instance);
            ArgumentNullException.ThrowIfNull(identity);
            ArgumentNullException.ThrowIfNull(code);
            if (ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
            _instance = instance;
            _ownerThread = ownerThread;
            Generation = generation;
            Identity = identity;
            Dependencies = identity.CopyDependencies();
            _links = new LinkMemory();
            _code = code;
        }

        internal void LinkTo(int slot, BlockBinding target)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(target);
            CheckSlot(slot);
            ObjectDisposedException.ThrowIf(_retired || target._retired || target._disposed, this);
            if (!ReferenceEquals(_instance, target._instance) || _ownerThread != target._ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
            if (ReferenceEquals(_targets[slot], target))
                return;

            Unlink(slot);
            var incoming = new Incoming(this, slot);
            target._incoming.Add(incoming);
            try
            {
                _targets[slot] = target;
                _links.Publish(slot, target.Key, target.Address, target.Links);
            }
            catch
            {
                _targets[slot] = null;
                target._incoming.Remove(incoming);
                _links.Clear(slot);
                throw;
            }
        }

        internal void Unlink(int slot)
        {
            EnsureOwner();
            CheckSlot(slot);
            _links.Clear(slot);
            BlockBinding? old = _targets[slot];
            _targets[slot] = null;
            if (old is not null)
                old._incoming.Remove(new Incoming(this, slot));
        }

        internal void Retire()
        {
            EnsureOwner();
            if (_retired)
                return;
            _retired = true;
            while (_incoming.Count != 0)
            {
                Incoming first = default;
                foreach (Incoming incoming in _incoming)
                {
                    first = incoming;
                    break;
                }
                first.Source.Unlink(first.Slot);
            }
            for (int slot = 0; slot < LinkConstants.Count; slot++)
                Unlink(slot);
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
        }

        private static void CheckSlot(int slot)
        {
            if ((uint)slot >= LinkConstants.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            Retire();
            _disposed = true;
            try
            {
                _links.Dispose();
            }
            finally
            {
                _code.Dispose();
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Dependency.Index.cs`

Références : 86Box `src/codegen/codegen_block.c`, `codegen_check_flush`, qui parcourt les listes des pages touchées ; Dynarmic `AddressSpace::InvalidateBasicBlocks`, qui retire les liens avant les entrées, y compris depuis un callback fastmem. Adaptation : index ordonné `(espace physique, page)`, puis comparaison exacte des plages pour ne pas invalider un bloc situé ailleurs dans la même page.

Le frontend fournit des dépendances dans un espace canonique commun aux alias. La granularité de l’index est un paramètre logiciel ; elle ne prétend pas représenter la taille matérielle des pages de la puce. `observationChanged` active ou retire la garde d’écriture des alias fastmem concernés. Une page surveillée par une compilation en cours reste gardée, même si aucun bloc natif n’a encore été installé.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct CodePage(ulong Space, ulong Number) : IComparable<CodePage>
    {
        public int CompareTo(CodePage other)
        {
            int space = Space.CompareTo(other.Space);
            return space != 0 ? space : Number.CompareTo(other.Number);
        }
    }

    internal sealed partial class DependencyIndex
    {
        private readonly object _instance;
        private readonly int _ownerThread;
        private readonly int _pageShift;
        private readonly Action<CodePage, bool> _observationChanged;
        private readonly SortedList<CodePage, PageRecord> _pages = [];
        private readonly Dictionary<BlockBinding, CodePage[]> _bindings = [];
        private readonly HashSet<BlockBinding> _affected = [];
        private bool _invalidating;
        internal int PageShift => _pageShift;
        internal bool BelongsTo(object instance) => ReferenceEquals(_instance, instance);

        internal sealed class PageRecord
        {
            internal readonly HashSet<BlockBinding> Blocks;
            internal ulong Version;
            internal int Watchers;
            internal PageRecord() => Blocks = [];
            internal PageRecord(HashSet<BlockBinding> blocks) => Blocks = blocks;
        }

        internal DependencyIndex(object instance, int ownerThread, int pageShift,
            Action<CodePage, bool> observationChanged)
        {
            ArgumentNullException.ThrowIfNull(instance);
            ArgumentNullException.ThrowIfNull(observationChanged);
            if ((uint)pageShift >= sizeof(ulong) * 8)
                throw new ArgumentOutOfRangeException(nameof(pageShift));
            _instance = instance;
            _ownerThread = ownerThread;
            _pageShift = pageShift;
            _observationChanged = observationChanged;
            EnsureOwner();
        }

        internal void Track(BlockBinding binding)
        {
            EnsureOwner();
            if (!binding.BelongsTo(_instance) || binding.IsRetired || _bindings.ContainsKey(binding))
                throw new InvalidOperationException(IrErrors.Link);
            _affected.EnsureCapacity(checked(_bindings.Count + 1));
            CodePage[] pages = EnumeratePages(binding.Dependencies);
            try
            {
                foreach (CodePage page in pages)
                    GetOrCreate(page).Blocks.Add(binding);
                _bindings.Add(binding, pages);
            }
            catch
            {
                foreach (CodePage page in pages)
                {
                    if (_pages.TryGetValue(page, out PageRecord? record))
                    {
                        record.Blocks.Remove(binding);
                        Trim(page, record);
                    }
                }
                throw;
            }
        }

        internal void Untrack(BlockBinding binding)
        {
            EnsureOwner();
            if (!_bindings.Remove(binding, out CodePage[]? pages))
                return;
            foreach (CodePage page in pages)
            {
                PageRecord record = _pages[page];
                record.Blocks.Remove(binding);
                Trim(page, record);
            }
        }

        internal bool IsObserved(ulong space, ulong address)
        {
            EnsureOwner();
            return _pages.ContainsKey(new CodePage(space, address >> _pageShift));
        }

        private PageRecord GetOrCreate(CodePage page)
        {
            if (_pages.TryGetValue(page, out PageRecord? existing))
                return existing;
            var record = new PageRecord();
            _pages.Add(page, record);
            try
            {
                _observationChanged(page, true);
                return record;
            }
            catch
            {
                _pages.Remove(page);
                throw;
            }
        }

        private void Trim(CodePage page, PageRecord record)
        {
            if (record.Blocks.Count == 0 && record.Watchers == 0 &&
                _pages.TryGetValue(page, out PageRecord? installed) && ReferenceEquals(record, installed))
            {
                _pages.Remove(page);
                _observationChanged(page, false);
            }
        }

        private CodePage[] EnumeratePages(ReadOnlySpan<Dependency> dependencies)
        {
            var result = new HashSet<CodePage>();
            foreach (Dependency dependency in dependencies)
            {
                dependency.Validate();
                ulong first = dependency.Address >> _pageShift;
                ulong last = checked(dependency.Address + (dependency.Length - 1)) >> _pageShift;
                for (ulong page = first; ; page++)
                {
                    result.Add(new CodePage(dependency.Space, page));
                    if (page == last) break;
                }
            }
            return result.Order().ToArray();
        }

        private void EnsureOwner()
        {
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Dependency.Ticket.cs`

Un ticket ne contient pas seulement un compteur global : il garde les pages dont les octets ont été capturés. Un travailleur compile uniquement cette capture immuable. Le thread propriétaire vérifie le ticket avant l’installation, puis le libère. Les pages restent surveillées pendant toute l’attente et la compilation.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class DependencyIndex
    {
        internal readonly record struct PageStamp(CodePage Page, PageRecord Record, ulong Version);

        internal Ticket Capture(ReadOnlySpan<Dependency> dependencies)
        {
            EnsureOwner();
            CodePage[] pages = EnumeratePages(dependencies);
            var stamps = new PageStamp[pages.Length];
            int acquired = 0;
            try
            {
                foreach (CodePage page in pages)
                {
                    PageRecord record = GetOrCreate(page);
                    record.Watchers = checked(record.Watchers + 1);
                    stamps[acquired++] = new PageStamp(page, record, record.Version);
                }
                return new Ticket(this, stamps);
            }
            catch
            {
                for (int index = 0; index < acquired; index++)
                {
                    PageStamp stamp = stamps[index];
                    stamp.Record.Watchers--;
                    Trim(stamp.Page, stamp.Record);
                }
                throw;
            }
        }

        internal sealed class Ticket : IDisposable
        {
            private DependencyIndex? _owner;
            private readonly PageStamp[] _stamps;
            private int _released;

            internal Ticket(DependencyIndex owner, PageStamp[] stamps)
            {
                _owner = owner;
                _stamps = stamps;
            }

            internal bool IsCurrent
            {
                get
                {
                    DependencyIndex? owner = _owner;
                    if (owner is null)
                        return false;
                    owner.EnsureOwner();
                    foreach (PageStamp stamp in _stamps)
                    {
                        if (!owner._pages.TryGetValue(stamp.Page, out PageRecord? record) ||
                            !ReferenceEquals(record, stamp.Record) || record.Version != stamp.Version)
                            return false;
                    }
                    return true;
                }
            }

            public void Dispose()
            {
                DependencyIndex? owner = _owner;
                if (owner is null)
                    return;
                owner.EnsureOwner();
                while (_released < _stamps.Length)
                {
                    PageStamp stamp = _stamps[_released];
                    if (stamp.Record.Watchers <= 0)
                        throw new InvalidOperationException(IrErrors.Allocation);
                    stamp.Record.Watchers--;
                    _released++;
                    owner.Trim(stamp.Page, stamp.Record);
                }
                _owner = null;
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Dependency.Invalidation.cs`

L’invalidation précède l’écriture physique. Si la collecte échoue, l’écriture n’a pas lieu : aucun nouveau contenu ne devient exécutable avec d’anciens liens. La collection des blocs affectés est dimensionnée lors de leur installation, hors exécution native. La recherche binaire commence à la première page concernée ; seules les pages surveillées dans l’intervalle sont visitées.

La saturation d’un compteur de version remplace l’objet de page plutôt que de recycler une version reconnue par un ancien ticket. Les anciens tickets deviennent obsolètes par identité d’objet. Le callback `onRetired` du pilote doit uniquement conserver le binding dans sa liste intrusive de retrait et signaler la sortie différée ; il ne compile pas et ne libère pas le code en cours d’exécution.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class DependencyIndex
    {
        internal bool BeforeWrite(Dependency range, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (range.Length == 0)
                return false;
            range.Validate();
            if (_invalidating)
                throw new InvalidOperationException(IrErrors.Link);

            _invalidating = true;
            _affected.Clear();
            try
            {
                var first = new CodePage(range.Space, range.Address >> _pageShift);
                var last = new CodePage(range.Space,
                    checked(range.Address + (range.Length - 1)) >> _pageShift);
                int index = LowerBound(first);
                while (index < _pages.Count)
                {
                    CodePage page = _pages.Keys[index];
                    if (page.CompareTo(last) > 0)
                        break;
                    PageRecord record = _pages.Values[index];
                    if (record.Version == ulong.MaxValue)
                    {
                        record = new PageRecord(record.Blocks);
                        _pages[page] = record;
                    }
                    else
                        record.Version++;

                    foreach (BlockBinding binding in record.Blocks)
                    {
                        foreach (Dependency dependency in binding.Dependencies)
                        {
                            if (dependency.Overlaps(range))
                            {
                                _affected.Add(binding);
                                break;
                            }
                        }
                    }

                    if (record.Blocks.Count == 0 && record.Watchers == 0)
                        Trim(page, record);
                    else
                        index++;
                }

                bool changed = _affected.Count != 0;
                foreach (BlockBinding binding in _affected)
                {
                    binding.Retire();
                    Untrack(binding);
                    onRetired(binding);
                }
                return changed;
            }
            finally
            {
                _affected.Clear();
                _invalidating = false;
            }
        }

        private int LowerBound(CodePage page)
        {
            int low = 0;
            int high = _pages.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (_pages.Keys[middle].CompareTo(page) < 0)
                    low = middle + 1;
                else
                    high = middle;
            }
            return low;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Callback.Constants.cs`

Les trois entrées ont exactement le prototype natif `uint Callback(ExecutionFrame*, Slot*)`. Le nombre d’arguments invités n’altère pas ce prototype : les données passent dans les slots déjà réservés. `HelperCount` désigne le nombre de helpers du frontend ; la table native possède toujours les trois entrées ci-dessous.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class CallbackSlots
    {
        internal const int Invoke = 0;
        internal const int ReadMemory = 1;
        internal const int WriteMemory = 2;
        internal const int Count = 3;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Callback.Effect.cs`

Les coûts de base appartiennent à la traduction de l’instruction. Un helper peut signaler un coût supplémentaire variable, ainsi que les cycles qu’un ancien accès de bus a déjà fait avancer. Ces informations ne sont pas déduites d’une durée hôte.

`AdvancedBaseCycles` appartient au coût de base déclaré entre la position du callback et la prochaine frontière d’instruction. `ExtraCyclesCommitted` indique si le frontend a déjà avancé les cycles supplémentaires ; sinon le pilote les transmet à son ordonnanceur. Cette séparation évite le double avancement lors du raccordement d’un bus existant.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct CallbackEffect(
        CallbackResult Result,
        uint ExtraCycles = 0,
        uint AdvancedBaseCycles = 0,
        bool ExtraCyclesCommitted = false)
    {
        internal void Validate(uint position, uint limit)
        {
            if (!Enum.IsDefined(Result) || position > limit || AdvancedBaseCycles > limit - position)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
        }
    }
}
```

Le pilote avance le matériel jusqu’à `ExecutedCycles + CallbackCycles + DynamicCycles` avant l’accès. Après le retour, il ajoute les coûts supplémentaires au bloc, tient compte de l’avancement déjà effectué, puis recalcule la prochaine échéance. Une nouvelle échéance qui ne permet plus de finir le bloc demande une sortie à la prochaine frontière d’instruction. Si plusieurs accès appartiennent à cette même instruction, les suivants passent au chemin lent tant que cette synchronisation temporelle est nécessaire.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Convention.cs`

Référence : les masques de registres caller-saved/callee-saved dans les backends ARMeilleure et Dynarmic. Le cas ARM64 distingue bien les 64 bits conservés de D8–D15 d’une valeur V128 : le maintien de la moitié basse ne suffit pas à préserver un vecteur complet.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static bool SaveAcrossCallback(Native.Abi abi, Location location)
    {
        if (location.Kind != LocationKind.Register)
            return false;
        if (location.IsVector)
        {
            bool preserved = ((abi.PreservedVectors >> location.Register) & 1UL) != 0;
            return !preserved || abi.PreservedVectorBits < Bytes(location.Type) * 8;
        }
        if (((abi.PreservedRegisters >> location.Register) & 1UL) == 0)
            return true;
        return location.HighRegister != AllocationConstants.NoRegister &&
            ((abi.PreservedRegisters >> location.HighRegister) & 1UL) == 0;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Page.Table.cs`

Algorithme repris : `Ryujinx.Memory.PageTable<T>.Read` et `Map`, création des niveaux manquants et sélection des indices par groupes de bits. Adaptations : nombre de niveaux variable, contrôle de la largeur d’adresse, feuilles natives de `FastPage` et pointeurs stables pour le code compilé. La forme plate ne crée pas de niveaux intermédiaires.

Cette classe possède uniquement les tables, pas la RAM décrite. Elle est possédée par le noyau mémoire de l’instance, dont le bail d’exécution interdit la destruction pendant un appel natif. Les modifications de mapping restent sur le thread propriétaire ; aucun pointeur de feuille n’est conservé dans une valeur SSA invitée.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativePageTable : IDisposable
    {
        private sealed class Node : IDisposable
        {
            internal nint Address { get; private set; }
            internal readonly bool Leaf;
            internal readonly Dictionary<int, Node>? Children;
            internal int Mapped;
            internal int Count => Leaf ? Mapped : Children!.Count;

            internal Node(bool leaf, int entries)
            {
                Leaf = leaf;
                Children = leaf ? null : [];
                nuint bytes = checked((nuint)entries *
                    (nuint)(leaf ? MemoryConstants.DescriptorBytes : IntPtr.Size));
                Address = (nint)NativeMemory.AllocZeroed(bytes);
                if (Address == 0)
                    throw new OutOfMemoryException();
            }

            public void Dispose()
            {
                if (Address == 0)
                    return;
                if (Children is not null)
                {
                    foreach (Node child in Children.Values)
                        child.Dispose();
                    Children.Clear();
                }
                NativeMemory.Free((void*)Address);
                Address = 0;
                Mapped = 0;
            }
        }

        internal MemoryLayout Layout { get; }
        private readonly Node _root;
        private bool _disposed;
        internal nint Root
        {
            get
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _root.Address;
            }
        }

        internal NativePageTable(MemoryLayout layout)
        {
            layout.Validate();
            Layout = layout;
            bool leaf = layout.Flat || layout.Levels == 1;
            _root = new Node(leaf, layout.Flat ? layout.FlatEntries : MemoryConstants.RadixEntries);
        }

        internal FastPage* GetPage(ulong address)
            => Locate(address, create: false, out Node? leaf, out int index)
                ? (FastPage*)leaf!.Address + index : null;

        internal FastPage* EnsurePage(ulong address)
        {
            try
            {
                if (!Locate(address, create: true, out Node? leaf, out int index))
                    throw new ArgumentOutOfRangeException(nameof(address));
                return (FastPage*)leaf!.Address + index;
            }
            catch
            {
                PruneEmptyPath(address);
                throw;
            }
        }

        private bool Locate(ulong address, bool create, out Node? leaf, out int index)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            leaf = null;
            index = 0;
            if (!Layout.Contains(address))
                return false;
            if (Layout.Flat)
            {
                leaf = _root;
                index = checked((int)(address >> Layout.PageShift));
                return true;
            }

            Node node = _root;
            for (int level = Layout.Levels - 1; level > 0; level--)
            {
                int slot = RadixIndex(address, level);
                if (!node.Children!.TryGetValue(slot, out Node? child))
                {
                    if (!create)
                        return false;
                    child = new Node(level == 1, MemoryConstants.RadixEntries);
                    try
                    {
                        node.Children.Add(slot, child);
                    }
                    catch
                    {
                        child.Dispose();
                        throw;
                    }
                    ((nint*)node.Address)[slot] = child.Address;
                }
                node = child;
            }
            leaf = node;
            index = RadixIndex(address, 0);
            return true;
        }

        private int RadixIndex(ulong address, int level)
            => (int)((address >> (Layout.PageShift + level * MemoryConstants.RadixBits)) &
                MemoryConstants.RadixMask);

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _root.Dispose();
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Page.Table.Mapping.cs`

La publication d’un mapping ne fait aucune allocation : son chemin a déjà été réservé par `EnsurePage`, et le propriétaire a préparé ses enregistrements d’alias. Les validations précèdent la modification du descripteur. Un changement de mapping doit aussi invalider les dépendances de traduction concernées par le frontend ; cette table n’invente pas la politique de sa MMU.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativePageTable
    {
        internal void PublishPage(ulong address, FastPage value)
        {
            ValidatePage(address, value);
            if (!Locate(address, create: false, out Node? leaf, out int index))
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            FastPage* page = (FastPage*)leaf!.Address + index;
            int mapped = page->Host == 0 ? checked(leaf.Mapped + 1) : leaf.Mapped;
            Volatile.Write(ref page->Host, 0);
            page->Flags = value.Flags;
            page->ValidBytes = value.ValidBytes;
            page->PhysicalSpace = value.PhysicalSpace;
            page->PhysicalAddress = value.PhysicalAddress;
            leaf.Mapped = mapped;
            Volatile.Write(ref page->Host, value.Host);
        }

        internal void ValidatePage(ulong address, FastPage value)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            const PageFlags known = PageFlags.Read | PageFlags.Write | PageFlags.Observed;
            if ((address & Layout.PageMask) != 0 || !Layout.Contains(address) ||
                value.Host == 0 || value.ValidBytes == 0 || value.ValidBytes > Layout.PageBytes ||
                (value.Flags & ~known) != 0)
                throw new ArgumentException(IrErrors.MemoryLayout);
            new Dependency(Layout.Space, address, value.ValidBytes).Validate();
            ulong last = checked(address + (value.ValidBytes - 1UL));
            if (!Layout.Contains(last))
                throw new ArgumentException(IrErrors.MemoryLayout);
            new Dependency(value.PhysicalSpace, value.PhysicalAddress, value.ValidBytes).Validate();
            nuint host = unchecked((nuint)value.Host);
            if ((nuint)(value.ValidBytes - 1) > nuint.MaxValue - host)
                throw new ArgumentException(IrErrors.MemoryLayout);
        }

        internal void UnmapPage(ulong address)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if ((address & Layout.PageMask) != 0 || !Layout.Contains(address))
                throw new ArgumentOutOfRangeException(nameof(address));
            if (Locate(address, create: false, out Node? leaf, out int index))
            {
                FastPage* page = (FastPage*)leaf!.Address + index;
                if (page->Host != 0)
                {
                    Volatile.Write(ref page->Host, 0);
                    page->Flags = PageFlags.None;
                    page->ValidBytes = 0;
                    page->PhysicalSpace = 0;
                    page->PhysicalAddress = 0;
                    leaf.Mapped--;
                }
            }
            PruneEmptyPath(address);
        }

        internal void PruneEmptyPath(ulong address)
        {
            if (_disposed || Layout.Flat || !Layout.Contains(address))
                return;
            Prune(_root, Layout.Levels - 1, address);
        }

        private void Prune(Node node, int level, ulong address)
        {
            if (level == 0)
                return;
            int slot = RadixIndex(address, level);
            if (!node.Children!.TryGetValue(slot, out Node? child))
                return;
            Prune(child, level - 1, address);
            if (child.Count == 0)
            {
                ((nint*)node.Address)[slot] = 0;
                node.Children.Remove(slot);
                child.Dispose();
            }
        }
    }
}
```

Le retrait des branches vides reprend `PageTable<T>.Unmap` et `RemoveIfAllNull` de la référence. Le compteur de mappings de feuille et le nombre d’enfants remplacent le balayage répété des 512 entrées pour déterminer si un nœud est vide.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Kernel.cs`

Le noyau possède les tables et leur tableau de racines ; il emprunte la RAM. Son `SafeHandle` est maintenu par un bail pendant l’exécution native, de sorte qu’un `Dispose` concurrent ne libère pas les tables. Les mutations de mapping sont réservées au thread propriétaire. L’index est raccordé explicitement après construction ; aucun chemin silencieux sans suivi d’écritures n’est activé.

```csharp
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel : SafeHandle
    {
        private readonly object _instance;
        private readonly int _ownerThread;
        private readonly int _codePageShift;
        private readonly MemoryLayout[] _layouts;
        private readonly NativePageTable?[] _tables;
        private readonly Dictionary<ulong, int> _spaces = [];
        private DependencyIndex? _index;

        internal NativeMemoryKernel(object instance, ReadOnlySpan<MemoryLayout> layouts,
            int ownerThread, int codePageShift) : base(0, ownsHandle: true)
        {
            ArgumentNullException.ThrowIfNull(instance);
            if (ownerThread != Environment.CurrentManagedThreadId ||
                (uint)codePageShift >= MemoryConstants.AddressBits)
                throw new ArgumentException(IrErrors.MemoryLayout);
            _ownerThread = ownerThread;
            _codePageShift = codePageShift;
            _instance = instance;
            _layouts = layouts.ToArray();
            _tables = new NativePageTable?[_layouts.Length];
            for (int position = 0; position < _layouts.Length; position++)
            {
                _layouts[position].Validate();
                _spaces.Add(_layouts[position].Space, position);
            }
            nuint bytes = checked((nuint)Math.Max(1, _layouts.Length) * (nuint)IntPtr.Size);
            void* roots = NativeMemory.AllocZeroed(bytes);
            if (roots == null)
                throw new OutOfMemoryException();
            SetHandle((nint)roots);
            try
            {
                for (int position = 0; position < _layouts.Length; position++)
                {
                    var table = new NativePageTable(_layouts[position]);
                    _tables[position] = table;
                    ((nint*)handle)[position] = table.Root;
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override bool IsInvalid => handle == 0;
        internal ReadOnlySpan<MemoryLayout> Layouts => _layouts;
        internal nint RootTable
        {
            get
            {
                EnsureOwner();
                return handle;
            }
        }

        internal void AttachIndex(DependencyIndex index)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(index);
            if (_index is not null || !index.BelongsTo(_instance) || index.PageShift != _codePageShift)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            _index = index;
        }

        private DependencyIndex Index
            => _index ?? throw new InvalidOperationException(IrErrors.MemoryLayout);

        private NativePageTable Table(ulong space)
        {
            if (!_spaces.TryGetValue(space, out int position))
                throw new ArgumentOutOfRangeException(nameof(space));
            return _tables[position] ?? throw new InvalidOperationException(IrErrors.MemoryLayout);
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
        }

        protected override bool ReleaseHandle()
        {
            try
            {
                _mappings.Clear();
                _physicalAliases.Clear();
                foreach (NativePageTable? table in _tables)
                    table?.Dispose();
            }
            finally
            {
                NativeMemory.Free((void*)handle);
                handle = 0;
            }
            return true;
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Aliases.cs`

Les liens entre pages physiques et mappings directs reprennent le rôle des masques de pages suivies de 86Box et du suivi des pages d’ARMeilleure. Un alias conserve son propre nombre de pages observées : plusieurs dépendances physiques peuvent protéger un même mapping. Une publication en préparation reçoit les changements de compteurs, mais ne modifie pas encore le descripteur utilisé par l’ancien mapping.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        private readonly record struct MappingKey(ulong Space, ulong Address);
        private sealed class Alias(FastPage value, nint descriptor, CodePage[] pages)
        {
            internal readonly FastPage Value = value;
            internal readonly nint Descriptor = descriptor;
            internal readonly CodePage[] Pages = pages;
            internal int Observed;
            internal bool Published;
        }

        private readonly Dictionary<MappingKey, Alias> _mappings = [];
        private readonly Dictionary<CodePage, HashSet<Alias>> _physicalAliases = [];
        private bool _mappingChange;

        internal void ObservationChanged(CodePage page, bool observed)
        {
            EnsureOwner();
            if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                return;
            foreach (Alias alias in aliases)
            {
                alias.Observed = checked(alias.Observed + (observed ? 1 : -1));
                if ((uint)alias.Observed > (uint)alias.Pages.Length)
                    throw new InvalidOperationException(IrErrors.MemoryLayout);
                if (!alias.Published)
                    continue;
                FastPage* descriptor = (FastPage*)alias.Descriptor;
                PageFlags flags = alias.Value.Flags;
                if (alias.Observed != 0)
                    flags |= PageFlags.Observed;
                descriptor->Flags = flags;
            }
        }

        private CodePage[] AliasPages(FastPage value)
        {
            new Dependency(value.PhysicalSpace, value.PhysicalAddress, value.ValidBytes).Validate();
            ulong first = value.PhysicalAddress >> _codePageShift;
            ulong last = checked(value.PhysicalAddress + (value.ValidBytes - 1UL)) >> _codePageShift;
            int count = checked((int)(last - first + 1));
            var pages = new CodePage[count];
            for (int position = 0; position < pages.Length; position++)
                pages[position] = new CodePage(value.PhysicalSpace, first + (ulong)position);
            return pages;
        }

        private void RegisterAlias(Alias alias)
        {
            try
            {
                foreach (CodePage page in alias.Pages)
                {
                    if (Index.IsObserved(page.Space, page.Number << _codePageShift))
                        alias.Observed++;
                    if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                    {
                        aliases = [];
                        _physicalAliases.Add(page, aliases);
                    }
                    aliases.Add(alias);
                }
            }
            catch
            {
                UnregisterAlias(alias);
                throw;
            }
        }

        private void UnregisterAlias(Alias alias)
        {
            alias.Published = false;
            foreach (CodePage page in alias.Pages)
            {
                if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                    continue;
                aliases.Remove(alias);
                if (aliases.Count == 0)
                    _physicalAliases.Remove(page);
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Mapping.cs`

Une capture de code dépend des plages de traduction logiques utilisées et des octets physiques effectivement visibles au fetch. Un changement de mapping invalide les premières ; une écriture de RAM invalide les secondes. Le noyau ne traite donc pas un remapping comme une écriture fictive de toute la RAM physique, ce qui retirerait inutilement les autres alias inchangés.

Si la puce possède un cache d’instructions non cohérent, le frontend fournit la dépendance de sa vue de fetch et signale sa modification au moment où elle devient visible. Le commun ne décide pas à la place du CPU de la politique de cohérence.

La préparation des alias et de la capacité du dictionnaire précède la publication. Un échec de préparation laisse l’ancien mapping en place. Après publication, la fin de transaction ne nécessite plus d’allocation.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        internal void Map(ulong space, ulong address, FastPage value,
            Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess || (value.Flags & PageFlags.Observed) != 0)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            DependencyIndex index = Index;
            NativePageTable table = Table(space);
            table.ValidatePage(address, value);
            var key = new MappingKey(space, address);
            _mappings.TryGetValue(key, out Alias? old);
            CodePage[] pages = AliasPages(value);
            _mappings.EnsureCapacity(checked(_mappings.Count + 1));
            _mappingChange = true;
            Alias? alias = null;
            bool published = false;
            try
            {
                FastPage* descriptor = table.EnsurePage(address);
                alias = new Alias(value, (nint)descriptor, pages);
                RegisterAlias(alias);
                index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
                if (alias.Observed != 0)
                    value.Flags |= PageFlags.Observed;
                table.PublishPage(address, value);
                published = true;
                alias.Published = true;
                _mappings[key] = alias;
                if (old is not null)
                    UnregisterAlias(old);
            }
            catch
            {
                if (!published)
                {
                    if (alias is not null)
                        UnregisterAlias(alias);
                    table.PruneEmptyPath(address);
                }
                throw;
            }
            finally
            {
                _mappingChange = false;
            }
        }

        internal void Unmap(ulong space, ulong address, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            DependencyIndex index = Index;
            NativePageTable table = Table(space);
            if (!table.Layout.Contains(address) || (address & table.Layout.PageMask) != 0)
                throw new ArgumentOutOfRangeException(nameof(address));
            var key = new MappingKey(space, address);
            if (!_mappings.TryGetValue(key, out Alias? alias))
            {
                FastPage* existing = table.GetPage(address);
                if (existing != null && existing->Host != 0)
                    throw new InvalidOperationException(IrErrors.MemoryLayout);
                table.UnmapPage(address);
                return;
            }

            _mappingChange = true;
            try
            {
                index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
                _mappings.Remove(key);
                UnregisterAlias(alias);
                table.UnmapPage(address);
            }
            finally
            {
                _mappingChange = false;
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Memory.Value.Codec.cs`

Cette conversion décrit uniquement les bits des transferts IR. Les flottants ne sont pas interprétés comme des valeurs CLR, et les exceptions/arbitrages matériels d’un bus restent dans son frontend. Elle utilise `BinaryPrimitives` sur les spans fournis, sans tampon intermédiaire alloué.

```csharp
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class MemoryValueCodec
    {
        internal static Slot Decode(ReadOnlySpan<byte> bytes, Access access)
        {
            Check(bytes.Length, access);
            bool big = access.Order == ByteOrder.Big;
            Slot value = default;
            value.Low = access.Bytes switch
            {
                sizeof(byte) => bytes[0],
                sizeof(ushort) => big ? BinaryPrimitives.ReadUInt16BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt16LittleEndian(bytes),
                sizeof(uint) => big ? BinaryPrimitives.ReadUInt32BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt32LittleEndian(bytes),
                sizeof(ulong) => big ? BinaryPrimitives.ReadUInt64BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                AllocationConstants.SlotBytes => big
                    ? BinaryPrimitives.ReadUInt64BigEndian(bytes.Slice(sizeof(ulong)))
                    : BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                _ => throw new ArgumentException(IrErrors.Access)
            };
            if (access.Bytes == AllocationConstants.SlotBytes)
            {
                value.High = big ? BinaryPrimitives.ReadUInt64BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt64LittleEndian(bytes.Slice(sizeof(ulong)));
            }
            if (access.SignExtend)
            {
                value.Low = access.Bytes switch
                {
                    sizeof(byte) => unchecked((uint)(int)(sbyte)value.Low),
                    sizeof(ushort) => unchecked((uint)(int)(short)value.Low),
                    _ => throw new ArgumentException(IrErrors.Access)
                };
            }
            return value;
        }

        internal static void Encode(Slot value, Access access, Span<byte> bytes)
        {
            Check(bytes.Length, access);
            if (access.SignExtend)
                throw new ArgumentException(IrErrors.Access);
            bool big = access.Order == ByteOrder.Big;
            switch (access.Bytes)
            {
                case sizeof(byte):
                    bytes[0] = unchecked((byte)value.Low);
                    break;
                case sizeof(ushort):
                    if (big) BinaryPrimitives.WriteUInt16BigEndian(bytes, unchecked((ushort)value.Low));
                    else BinaryPrimitives.WriteUInt16LittleEndian(bytes, unchecked((ushort)value.Low));
                    break;
                case sizeof(uint):
                    if (big) BinaryPrimitives.WriteUInt32BigEndian(bytes, unchecked((uint)value.Low));
                    else BinaryPrimitives.WriteUInt32LittleEndian(bytes, unchecked((uint)value.Low));
                    break;
                case sizeof(ulong):
                    if (big) BinaryPrimitives.WriteUInt64BigEndian(bytes, value.Low);
                    else BinaryPrimitives.WriteUInt64LittleEndian(bytes, value.Low);
                    break;
                case AllocationConstants.SlotBytes:
                    if (big)
                    {
                        BinaryPrimitives.WriteUInt64BigEndian(bytes, value.High);
                        BinaryPrimitives.WriteUInt64BigEndian(bytes.Slice(sizeof(ulong)), value.Low);
                    }
                    else
                    {
                        BinaryPrimitives.WriteUInt64LittleEndian(bytes, value.Low);
                        BinaryPrimitives.WriteUInt64LittleEndian(bytes.Slice(sizeof(ulong)), value.High);
                    }
                    break;
                default:
                    throw new ArgumentException(IrErrors.Access);
            }
        }

        private static void Check(int length, Access access)
        {
            if (length != access.Bytes || (uint)access.Order > (uint)ByteOrder.Big)
                throw new ArgumentException(IrErrors.Access);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Access.cs`

Le chemin lent peut encore servir une RAM mappée directement, notamment une écriture surveillée : il notifie l’index avant la copie. Si l’alignement, la largeur d’adresse, les limites ou les permissions ne permettent pas cette opération, il rend la main au frontend, qui conserve les règles réelles de son bus. Les transferts ne sont pas découpés arbitrairement en accès octet à des périphériques.

```csharp
using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        private bool _directAccess;

        internal bool TryRead(Access access, ulong address, out Slot value)
        {
            EnsureOwner();
            if (_mappingChange)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            ValidateAccess(access, write: false);
            if (!Resolve(access, address, write: false, out nint host, out _, out _))
            {
                value = default;
                return false;
            }
            value = MemoryValueCodec.Decode(new ReadOnlySpan<byte>((void*)host, access.Bytes), access);
            return true;
        }

        internal bool TryWrite(Access access, ulong address, Slot value,
            Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            ValidateAccess(access, write: true);
            DependencyIndex index = Index;
            if (!Resolve(access, address, write: true, out nint host,
                out Dependency physical, out bool observed))
                return false;

            Span<byte> storage = stackalloc byte[AllocationConstants.SlotBytes];
            Span<byte> bytes = storage.Slice(0, access.Bytes);
            MemoryValueCodec.Encode(value, access, bytes);
            _directAccess = true;
            try
            {
                if (observed)
                    index.BeforeWrite(physical, onRetired);
                bytes.CopyTo(new Span<byte>((void*)host, access.Bytes));
                return true;
            }
            finally
            {
                _directAccess = false;
            }
        }

        internal void BeforePhysicalWrite(Dependency physical, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            _directAccess = true;
            try
            {
                Index.BeforeWrite(physical, onRetired);
            }
            finally
            {
                _directAccess = false;
            }
        }

        private bool Resolve(Access access, ulong address, bool write,
            out nint host, out Dependency physical, out bool observed)
        {
            host = 0;
            physical = default;
            observed = false;
            NativePageTable table = Table(access.Space);
            MemoryLayout layout = table.Layout;
            if (!layout.Contains(address) ||
                (address & (uint)(access.Alignment - 1)) != 0 ||
                (ulong)(access.Bytes - 1) > ulong.MaxValue - address ||
                !layout.Contains(address + (ulong)(access.Bytes - 1)))
                return false;
            ulong offset = address & layout.PageMask;
            if ((ulong)access.Bytes > layout.PageBytes - offset)
                return false;
            FastPage* page = table.GetPage(address);
            if (page == null || page->Host == 0 ||
                (page->Flags & (write ? PageFlags.Write : PageFlags.Read)) == 0 ||
                offset > page->ValidBytes || (ulong)access.Bytes > page->ValidBytes - offset)
                return false;

            host = unchecked((nint)(unchecked((nuint)page->Host) + (nuint)offset));
            physical = new Dependency(page->PhysicalSpace,
                checked(page->PhysicalAddress + offset), checked((ulong)access.Bytes));
            observed = (page->Flags & PageFlags.Observed) != 0;
            return true;
        }

        private static void ValidateAccess(Access access, bool write)
        {
            if (access.Bytes is not (1 or 2 or 4 or 8 or AllocationConstants.SlotBytes) ||
                access.Alignment <= 0 || access.Alignment > access.Bytes ||
                !BitOperations.IsPow2((uint)access.Alignment) ||
                (uint)access.Order > (uint)ByteOrder.Big ||
                (access.SignExtend && (write || access.Bytes >= sizeof(uint))))
                throw new ArgumentException(IrErrors.Access);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs`

Le frontend traduit son ISA et conserve ses règles de bus, de faute, d’interruption et de cycles. Il n’est pas remplacé par un décodeur générique exécuté instruction par instruction dans les blocs compilés. `InterpretInstruction` sert au démarrage avant compilation, aux instructions explicitement non prises en charge et aux reliquats de budget.

Les captures temporaires ne créent pas de refus permanent. Une capture inclut les octets réellement vus par le fetch et toutes les dépendances logiques/physiques pertinentes. `Key.Variant` inclut les éléments de contexte qui modifient la traduction, notamment l’état préchargé lorsque l’ISA l’exige.

`CyclesCommitted` décrit le chemin interprété existant : si celui-ci avance déjà les puces raccordées, le pilote ne leur transmet pas une seconde fois les mêmes cycles. `CyclesUntilEvent` et `AdvanceCycles` utilisent les cycles émulés du frontend, jamais une mesure du temps hôte. Les changements d’échéance depuis un helper sont repris par le pilote.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal enum CaptureStatus : byte { Ready, Temporary, Unsupported }

    internal readonly record struct CaptureResult(CaptureStatus Status, IrBlock? Block)
    {
        internal void Validate()
        {
            if (!Enum.IsDefined(Status) || (Status == CaptureStatus.Ready) != (Block is not null))
                throw new InvalidOperationException(IrErrors.Capture);
        }
    }

    internal sealed class HelperSignature
    {
        private readonly IrType[] _arguments;
        internal IrType? Result { get; }
        internal ReadOnlySpan<IrType> Arguments => _arguments;
        internal HelperSignature(IrType? result, ReadOnlySpan<IrType> arguments)
        {
            if (result is IrType type && !Enum.IsDefined(type))
                throw new ArgumentException(IrErrors.Type);
            foreach (IrType argument in arguments)
            {
                if (!Enum.IsDefined(argument))
                    throw new ArgumentException(IrErrors.Type);
            }
            Result = result;
            _arguments = arguments.ToArray();
        }
    }

    internal readonly record struct StepResult(uint Cycles, Exit Reason, bool CyclesCommitted);
    internal readonly record struct ExecutionResult(ulong Cycles, Exit Reason);

    internal readonly record struct FloatingEnvironment(uint Mxcsr, ulong Fpcr, ulong Fpsr)
    {
        internal static FloatingEnvironment Default
            => new(Native.FloatingConstants.MxcsrExceptionMasks, 0, 0);
    }

    internal interface IFrontend
    {
        FrontendContract Contract { get; }
        nint StatePointer { get; }
        int StateBytes { get; }
        IReadOnlyList<HelperSignature> Helpers { get; }
        Key GetKey();
        void CommitKey(Key key);
        CaptureResult Capture(Key key);
        StepResult InterpretInstruction();
        StepResult HandleFault();
        StepResult HandleInterrupts();
        ulong CyclesUntilEvent { get; }
        void AdvanceCycles(ulong cycles);
        FloatingEnvironment GetFloatingEnvironment(Native.Target target);
        void SetFloatingEnvironment(Native.Target target, FloatingEnvironment environment);
        CallbackEffect InvokeHelper(int helper, ReadOnlySpan<Slot> arguments, out Slot result);
        CallbackEffect ReadMemorySlow(Access access, ulong address, Span<byte> bytes);
        CallbackEffect WriteMemorySlow(Access access, ulong address, ReadOnlySpan<byte> bytes);
        void AttachMemory(MemoryContext context);
        void DetachMemory(MemoryContext context);
    }
}
```

`FloatingEnvironment` représente l’environnement d’exécution natif, pas une copie brute des registres invités. Le frontend adapte les règles de son ISA et les comportements particuliers non représentés par les opérations IR. Le pilote valide les bits utilisables avant de charger les registres de contrôle hôtes. Il importe les flags accumulés avant de rendre la main au frontend.

Un helper sans résultat utilise `HelperSignature.Result = null` et `Builder.Call(..., resultType: null, ...)`. Aucun résultat entier factice n’est ajouté ; le callback conserve ses effets et ne reçoit pas de registre de destination.

Les positions `cyclesBeforeAccess` et `cyclesBeforeCall` sont relatives au checkpoint courant. Elles doivent être monotones et ne pas dépasser la frontière suivante. Avant un callback, le pilote synchronise les cycles antérieurs ; après son retour, il tient compte de `AdvancedBaseCycles`, de `ExtraCycles` et de `ExtraCyclesCommitted`. La faute immédiate charge le point réellement atteint, tandis qu’une demande de sortie non fautive attend l’achèvement de l’instruction. Les valeurs d’attente d’un bus restent fournies par le frontend.

Le frontend, son état et la RAM reçus par le moteur restent sous la responsabilité de leur propriétaire. Le pilote détache son contexte à la destruction ; il ne détruit pas l’objet `IFrontend` emprunté.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Work.cs`

Référence : requêtes de recompilation et déduplication de `ARMeilleure/Translation/TranslatorQueue.cs`. Adaptation : la requête possède l’identité et la capture immuables, pas uniquement une adresse à redécoder sur un autre thread. Le frontend n’est pas appelé par le travailleur. Les résultats restent à publier ou à rejeter sur le thread propriétaire.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class CompilationWork : IDisposable
    {
        internal CodeIdentity Identity { get; }
        internal DependencyIndex.Ticket Ticket { get; }
        internal ulong Generation { get; }
        internal Task Completion = Task.CompletedTask;
        internal Exception? Error;
        internal bool Cancelled;
        internal Native.SharedCodeCache<CodeIdentity>.Lease? Code;

        internal CompilationWork(CodeIdentity identity, DependencyIndex.Ticket ticket, ulong generation)
        {
            Identity = identity;
            Ticket = ticket;
            Generation = generation;
        }

        internal Native.SharedCodeCache<CodeIdentity>.Lease TakeCode()
            => Interlocked.Exchange(ref Code, null)
                ?? throw new InvalidOperationException(IrErrors.Compilation);

        internal void DiscardCode()
            => Interlocked.Exchange(ref Code, null)?.Dispose();

        // The ticket belongs to the dependency index's owner thread.
        public void Dispose()
        {
            try
            {
                DiscardCode();
            }
            finally
            {
                Ticket.Dispose();
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.cs`

La référence ARMeilleure déduplique ses requêtes et attend la fermeture des traducteurs. Adaptation : tâches du pool .NET, captures déjà figées et concurrence bornée par un sémaphore fourni par le propriétaire du service de compilation. Ce sémaphore est emprunté ; la file ne le détruit pas. Aucun thread persistant propre à une puce n’est créé.

La capacité et le nombre de compilations simultanées sont une politique de compilation fournie par l’appelant, pas des constantes matérielles. Un refus parce que la file est pleine reste temporaire.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class CompilationQueue : IDisposable
    {
        private readonly int _ownerThread;
        private readonly int _maximumPending;
        private readonly Native.SharedCodeCache<CodeIdentity> _cache;
        private readonly SemaphoreSlim _slots;
        private readonly CancellationTokenSource _stop;
        private readonly Dictionary<Key, CompilationWork> _pending = [];
        private readonly List<CompilationWork> _ready;
        private bool _disposed;
        private bool _pumping;

        internal CompilationQueue(int ownerThread, int maximumPending,
            Native.SharedCodeCache<CodeIdentity> cache, SemaphoreSlim slots)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPending);
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentNullException.ThrowIfNull(slots);
            if (ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Compilation);
            _ownerThread = ownerThread;
            _maximumPending = maximumPending;
            _cache = cache;
            _slots = slots;
            _ready = new List<CompilationWork>(maximumPending);
            _stop = new CancellationTokenSource();
        }

        internal bool CanAccept
        {
            get
            {
                EnsureOwner();
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _pending.Count < _maximumPending;
            }
        }

        internal bool IsPending(Key key)
        {
            EnsureOwner();
            return _pending.ContainsKey(key);
        }

        // True transfers the ticket to the queue. False or an exception does not.
        internal bool Request(CodeIdentity identity, DependencyIndex.Ticket ticket, ulong generation)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(identity);
            ArgumentNullException.ThrowIfNull(ticket);
            if (_pending.Count >= _maximumPending || _pending.ContainsKey(identity.Key))
                return false;
            var work = new CompilationWork(identity, ticket, generation);
            _pending.Add(identity.Key, work);
            bool suppress = !ExecutionContext.IsFlowSuppressed();
            AsyncFlowControl flow = default;
            bool suppressed = false;
            try
            {
                if (suppress)
                {
                    flow = ExecutionContext.SuppressFlow();
                    suppressed = true;
                }
                work.Completion = Task.Run(() => CompileAsync(work));
                return true;
            }
            catch
            {
                _pending.Remove(identity.Key);
                throw;
            }
            finally
            {
                if (suppressed) flow.Undo();
            }
        }

        private async Task CompileAsync(CompilationWork work)
        {
            bool entered = false;
            try
            {
                await _slots.WaitAsync(_stop.Token).ConfigureAwait(false);
                entered = true;
                _stop.Token.ThrowIfCancellationRequested();
                work.Code = _cache.Acquire(work.Identity);
                if (_stop.IsCancellationRequested)
                    work.Cancelled = true;
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
                work.Cancelled = true;
            }
            catch (Exception exception)
            {
                work.Error = exception;
            }
            finally
            {
                try
                {
                    if (work.Cancelled || work.Error is not null)
                        work.DiscardCode();
                }
                finally
                {
                    if (entered) _slots.Release();
                }
            }
        }

        private void EnsureOwner()
        {
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Compilation);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs`

La reprise des résultats attend la fin effective de leur tâche avant de transférer le code. La fermeture annule les attentes, attend aussi la compilation déjà engagée, puis libère tous les résultats et tickets sur le thread propriétaire. Une erreur de compilation n’est pas transformée ici en instruction définitivement non prise en charge : le pilote doit distinguer une indisponibilité native reconnue d’un défaut de compilation.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class CompilationQueue
    {
        internal void Pump(Action<CompilationWork> install)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(install);
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            _pumping = true;
            _ready.Clear();
            try
            {
                foreach (CompilationWork work in _pending.Values)
                {
                    if (work.Completion.IsCompleted)
                        _ready.Add(work);
                }
                foreach (CompilationWork work in _ready)
                {
                    _pending.Remove(work.Identity.Key);
                    try
                    {
                        work.Completion.GetAwaiter().GetResult();
                        install(work);
                    }
                    finally
                    {
                        work.Dispose();
                    }
                }
            }
            finally
            {
                _ready.Clear();
                _pumping = false;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            EnsureOwner();
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            _disposed = true;
            List<Exception>? errors = null;
            try
            {
                try
                {
                    _stop.Cancel();
                }
                catch (Exception exception)
                {
                    Remember(ref errors, exception);
                }
                foreach (CompilationWork work in _pending.Values)
                {
                    try
                    {
                        work.Completion.GetAwaiter().GetResult();
                        if (work.Error is not null)
                            Remember(ref errors, work.Error);
                    }
                    catch (Exception exception)
                    {
                        Remember(ref errors, exception);
                    }
                    finally
                    {
                        try
                        {
                            work.Dispose();
                        }
                        catch (Exception exception)
                        {
                            Remember(ref errors, exception);
                        }
                    }
                }
            }
            finally
            {
                _pending.Clear();
                _ready.Clear();
                _stop.Dispose();
            }
            if (errors is not null)
                throw new AggregateException(IrErrors.Compilation, errors);
        }

        private static void Remember(ref List<Exception>? errors, Exception exception)
        {
            errors ??= [];
            errors.Add(exception);
        }
    }
}
```

Le sémaphore de concurrence n’est pas détruit par cette file : son propriétaire le conserve jusqu’à la fermeture de toutes les files qui l’empruntent. Les threads du pool .NET appartiennent au runtime ; aucune boucle de travail permanente propre au moteur n’est laissée en attente.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Floating.Environment.cs`

Les exceptions flottantes invitées ne sont pas obtenues en activant des traps du processeur hôte. Le frontend les exprime dans sa traduction et ses callbacks, à partir des flags accumulés. Les contrôles natifs conservent leurs exceptions masquées afin qu’aucun signal ou exception matérielle hôte ne traverse les blocs générés.

La référence Dynarmic sépare également le MXCSR invité du MXCSR hôte dans ses transitions. Ici, les champs invités sont copiés à la préparation et aux callbacks ; les champs `Host*` restent exclusivement la sauvegarde du trampoline.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static void ValidateFloatingEnvironment(Native.Target target, FloatingEnvironment environment)
    {
        switch (target.Architecture)
        {
            case Native.Architecture.X86:
            case Native.Architecture.X64:
                uint allowed = Native.FloatingConstants.MxcsrBaseline;
                if ((target.Features & Native.HostFeatures.Daz) != 0)
                    allowed |= Native.FloatingConstants.MxcsrDenormalsZero;
                if ((environment.Mxcsr & ~allowed) != 0 ||
                    (environment.Mxcsr & Native.FloatingConstants.MxcsrExceptionMasks) !=
                        Native.FloatingConstants.MxcsrExceptionMasks)
                    throw new ArgumentException(Native.MappingErrors.FloatingControl);
                break;
            case Native.Architecture.Arm64:
                if ((environment.Fpcr & ~Native.FloatingConstants.ArmControl) != 0 ||
                    (environment.Fpsr & ~Native.FloatingConstants.ArmStatus) != 0)
                    throw new ArgumentException(Native.MappingErrors.FloatingControl);
                break;
            default:
                throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi);
        }
    }

    internal static unsafe FloatingEnvironment ReadFloatingEnvironment(ExecutionFrame* frame)
        => new(frame->GuestMxcsr, frame->GuestFpcr, frame->GuestFpsr);

    internal static unsafe void WriteFloatingEnvironment(ExecutionFrame* frame, FloatingEnvironment environment)
    {
        frame->GuestMxcsr = environment.Mxcsr;
        frame->GuestFpcr = environment.Fpcr;
        frame->GuestFpsr = environment.Fpsr;
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Pending.Signals.cs`

Les producteurs ajoutent des bits sans effacer ceux déjà présents. Le pilote peut retirer le seul bit d’échéance qu’il recalcule, ou prendre un instantané des demandes à traiter à une frontière. Les mutations de mapping demeurent sur le propriétaire ; une notification concurrente ne donne pas le droit de modifier la RAM ou les tables pendant l’exécution native.

```csharp
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal static unsafe void AddPending(ExecutionFrame* frame, PendingExit pending)
    {
        Interlocked.Or(ref Unsafe.As<uint, int>(ref frame->Pending), unchecked((int)pending));
    }

    internal static unsafe void RemovePending(ExecutionFrame* frame, PendingExit pending)
    {
        Interlocked.And(ref Unsafe.As<uint, int>(ref frame->Pending), unchecked((int)~pending));
    }

    internal static unsafe PendingExit TakePending(ExecutionFrame* frame)
        => (PendingExit)unchecked((uint)Interlocked.Exchange(
            ref Unsafe.As<uint, int>(ref frame->Pending), 0));
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Clock.cs`

Ce service compte les cycles émulés d’un appel d’exécution. Il ne possède pas le frontend et ne crée aucun timer hôte. Les accès lents peuvent synchroniser les périphériques au point déclaré par l’IR ; le reste d’un bloc est avancé en lot au retour. Un frontend dont l’interpréteur avance déjà les périphériques le signale explicitement.

La recomposition du budget conserve la limite demandée par l’appelant et la prochaine échéance matérielle. Un nouveau délai trop court pose `Deadline` ; les autres demandes restent présentes. Le corps natif finit l’instruction courante, puis rend le coût réel, y compris un éventuel dépassement atomique.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class ExecutionClock(IFrontend frontend)
    {
        private ulong _requested;
        private ulong _committed;
        internal ulong Committed => _committed;

        internal void Begin(ulong requested)
        {
            if (requested > long.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(requested));
            _requested = requested;
            _committed = 0;
        }

        internal ulong BudgetFor(ulong executed)
        {
            if (executed >= _requested)
                return 0;
            return Math.Min(_requested - executed, frontend.CyclesUntilEvent);
        }

        internal void ProcessDueEvents()
            => frontend.AdvanceCycles(0);

        internal void BeforeCallback(ExecutionFrame* frame, uint blockCycles)
        {
            if (frame->CallbackCycles > frame->CallbackLimit || frame->CallbackLimit > blockCycles)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            frame->BlockCycles = blockCycles;
            CommitTo(CallbackTime(frame));
        }

        internal void AfterCallback(ExecutionFrame* frame, CallbackEffect effect)
        {
            effect.Validate(frame->CallbackCycles, frame->CallbackLimit);
            frame->CallbackCycles = checked(frame->CallbackCycles + effect.AdvancedBaseCycles);
            frame->DynamicCycles = checked(frame->DynamicCycles + effect.ExtraCycles);
            ulong alreadyAdvanced = effect.AdvancedBaseCycles;
            if (effect.ExtraCyclesCommitted)
                alreadyAdvanced = checked(alreadyAdvanced + effect.ExtraCycles);
            _committed = checked(_committed + alreadyAdvanced);
            CommitTo(CallbackTime(frame));
            RefreshHorizon(frame);
        }

        internal void AfterNative(ExecutionFrame* frame)
            => CommitTo(frame->ExecutedCycles);

        internal ulong AfterInterpreted(ulong before, StepResult step)
        {
            if (_committed != before)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            ulong after = checked(before + step.Cycles);
            if (step.CyclesCommitted)
                _committed = after;
            else
                CommitTo(after);
            return after;
        }

        private static ulong CallbackTime(ExecutionFrame* frame)
            => checked(frame->ExecutedCycles + frame->CallbackCycles + frame->DynamicCycles);

        private void CommitTo(ulong target)
        {
            if (target < _committed)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            ulong delta = target - _committed;
            if (delta != 0)
            {
                frontend.AdvanceCycles(delta);
                _committed = target;
            }
        }

        private void RefreshHorizon(ExecutionFrame* frame)
        {
            ulong caller = frame->ExecutedCycles >= _requested ? 0 : _requested - frame->ExecutedCycles;
            ulong position = checked((ulong)frame->CallbackCycles + frame->DynamicCycles);
            ulong untilEvent = frontend.CyclesUntilEvent;
            ulong eventLimit = untilEvent > ulong.MaxValue - position ? ulong.MaxValue : position + untilEvent;
            ulong limit = Math.Min(caller, eventLimit);
            frame->RemainingCycles = checked((long)limit);
            ulong projected = checked((ulong)frame->BlockCycles + frame->DynamicCycles);
            if (projected > limit)
                AddPending(frame, PendingExit.Deadline);
            else
                RemovePending(frame, PendingExit.Deadline);
        }
    }
}
```

Un callback dont le frontend a déjà avancé le matériel doit retourner cet avancement dans `CallbackEffect`. Une position IR située avant le temps déjà engagé est une erreur de contrat signalée, pas un prétexte pour reculer l’horloge ou ralentir arbitrairement la puce.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs`

Les callbacks suivent le passage contrôlé entre code généré et services du runtime de Dynarmic (`backend/x64/emit_x64.cpp`) et d’ARMeilleure (`Instructions/NativeInterface.cs`). Adaptation .NET : trois points d’entrée `UnmanagedCallersOnly`, une référence faible pour retrouver le propriétaire et un bail qui maintient la table en vie pendant l’exécution native. Aucun décodeur invité n’est rappelé par ce pont.

La référence faible n’est pas un propriétaire de moteur. Le pilote conserve le pont, la frame et les blocs jusqu’au retour natif, et appelle `Leave()` dans son `finally`. Les blocs retirés restent consultables par leur table de liens pendant ce retour ; leur retrait logique ne libère pas un contexte utilisé par le callback courant.

```csharp
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class CallbackBridge : SafeHandle
    {
        private readonly int _ownerThread;
        private readonly Native.Target _target;
        private readonly IFrontend _frontend;
        private readonly NativeMemoryKernel _memory;
        private readonly ExecutionClock _clock;
        private readonly Func<nint, CodeIdentity> _resolveIdentity;
        private readonly Action<BlockBinding> _retire;
        private GCHandle _weakOwner;
        private ExecutionFrame* _activeFrame;
        private bool _leased;
        private ExceptionDispatchInfo? _failure;

        internal CallbackBridge(Native.Target target, IFrontend frontend,
            NativeMemoryKernel memory, ExecutionClock clock,
            Func<nint, CodeIdentity> resolveIdentity, Action<BlockBinding> retire)
            : base(0, ownsHandle: true)
        {
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(memory);
            ArgumentNullException.ThrowIfNull(clock);
            ArgumentNullException.ThrowIfNull(resolveIdentity);
            ArgumentNullException.ThrowIfNull(retire);
            ValidateExecutionTarget(target);
            _ownerThread = Environment.CurrentManagedThreadId;
            _target = target;
            _frontend = frontend;
            _memory = memory;
            _clock = clock;
            _resolveIdentity = resolveIdentity;
            _retire = retire;
            try
            {
                SetHandle((nint)NativeMemory.AllocZeroed(
                    checked((nuint)(CallbackSlots.Count * IntPtr.Size))));
                if (handle == 0)
                    throw new OutOfMemoryException();
                _weakOwner = GCHandle.Alloc(new WeakReference<CallbackBridge>(this));
                nint* table = (nint*)handle;
                table[CallbackSlots.Invoke] =
                    (nint)(delegate* unmanaged[Cdecl]<ExecutionFrame*, Slot*, uint>)&Invoke;
                table[CallbackSlots.ReadMemory] =
                    (nint)(delegate* unmanaged[Cdecl]<ExecutionFrame*, Slot*, uint>)&Read;
                table[CallbackSlots.WriteMemory] =
                    (nint)(delegate* unmanaged[Cdecl]<ExecutionFrame*, Slot*, uint>)&Write;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override bool IsInvalid => handle == 0;

        internal void Enter(ExecutionFrame* frame)
        {
            EnsureOwner();
            if (_leased || frame == null)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            bool acquired = false;
            try
            {
                DangerousAddRef(ref acquired);
                frame->OwnerHandle = GCHandle.ToIntPtr(_weakOwner);
                frame->HelperTable = handle;
                frame->HelperCount = checked((nuint)_frontend.Helpers.Count);
                _activeFrame = frame;
                _failure = null;
                _leased = true;
            }
            catch
            {
                if (acquired)
                    DangerousRelease();
                throw;
            }
        }

        internal void Leave()
        {
            EnsureOwner();
            if (!_leased)
                return;
            ExecutionFrame* frame = _activeFrame;
            _activeFrame = null;
            _leased = false;
            frame->OwnerHandle = 0;
            frame->HelperTable = 0;
            frame->HelperCount = 0;
            DangerousRelease();
        }

        internal void ThrowFailure()
        {
            EnsureOwner();
            _failure?.Throw();
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static uint Invoke(ExecutionFrame* frame, Slot* arguments)
            => Dispatch(frame, arguments, CallbackSlots.Invoke);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static uint Read(ExecutionFrame* frame, Slot* arguments)
            => Dispatch(frame, arguments, CallbackSlots.ReadMemory);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static uint Write(ExecutionFrame* frame, Slot* arguments)
            => Dispatch(frame, arguments, CallbackSlots.WriteMemory);

        private static uint Dispatch(ExecutionFrame* frame, Slot* arguments, int operation)
        {
            CallbackBridge? owner = null;
            try
            {
                if (frame == null || frame->OwnerHandle == 0)
                    return (uint)CallbackResult.Fault;
                object? target = GCHandle.FromIntPtr(frame->OwnerHandle).Target;
                if (target is not WeakReference<CallbackBridge> weak || !weak.TryGetTarget(out owner))
                    return (uint)CallbackResult.Fault;
                owner.EnsureOwner();
                if (!owner._leased || owner._activeFrame != frame || owner._failure is not null)
                    return (uint)CallbackResult.Fault;
                return (uint)owner.Execute(frame, arguments, operation);
            }
            catch (Exception exception)
            {
                if (owner is not null)
                    owner._failure ??= ExceptionDispatchInfo.Capture(exception);
                return (uint)CallbackResult.Fault;
            }
            finally
            {
                GC.KeepAlive(owner);
            }
        }

        private CallbackResult Execute(ExecutionFrame* frame, Slot* arguments, int operation)
        {
            if (arguments != frame->Arguments || frame->ArgumentCount < 0 ||
                (nuint)frame->ArgumentCount > frame->ArgumentCapacity)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            CodeIdentity identity = _resolveIdentity(frame->CurrentLinks);
            _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
            _frontend.CommitKey(new Key(frame->CheckpointPc, frame->Mode, frame->Variant));
            _clock.BeforeCallback(frame, identity.BaseCycles);
            CallbackEffect effect;
            if (operation == CallbackSlots.Invoke)
            {
                if ((uint)frame->HelperId >= (uint)_frontend.Helpers.Count ||
                    frame->ArgumentCount != _frontend.Helpers[frame->HelperId].Arguments.Length)
                    throw new InvalidOperationException(IrErrors.CallbackTiming);
                effect = _frontend.InvokeHelper(frame->HelperId,
                    new ReadOnlySpan<Slot>(arguments, frame->ArgumentCount), out Slot result);
                frame->Result = result;
            }
            else
            {
                bool write = operation == CallbackSlots.WriteMemory;
                int expected = write ? 2 : 1;
                if (frame->ArgumentCount != expected)
                    throw new InvalidOperationException(IrErrors.CallbackTiming);
                Access access = identity.GetAccess(frame->AccessId);
                ulong address = arguments[0].Low;
                Span<byte> storage = stackalloc byte[AllocationConstants.SlotBytes];
                Span<byte> bytes = storage.Slice(0, access.Bytes);
                if (write)
                {
                    if (_memory.TryWrite(access, address, arguments[1], _retire))
                        effect = new CallbackEffect(CallbackResult.Completed);
                    else
                    {
                        MemoryValueCodec.Encode(arguments[1], access, bytes);
                        effect = _frontend.WriteMemorySlow(access, address, bytes);
                    }
                }
                else if (_memory.TryRead(access, address, out Slot value))
                {
                    frame->Result = value;
                    effect = new CallbackEffect(CallbackResult.Completed);
                }
                else
                {
                    effect = _frontend.ReadMemorySlow(access, address, bytes);
                    if (effect.Result == CallbackResult.Completed)
                        frame->Result = MemoryValueCodec.Decode(bytes, access);
                }
            }
            _clock.AfterCallback(frame, effect);
            FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
            ValidateFloatingEnvironment(_target, environment);
            WriteFloatingEnvironment(frame, environment);
            return effect.Result;
        }

        private void EnsureOwner()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
        }

        protected override bool ReleaseHandle()
        {
            NativeMemory.Free((void*)handle);
            handle = 0;
            if (_weakOwner.IsAllocated)
                _weakOwner.Free();
            return true;
        }
    }
}
```

Les lectures lentes ne décodent le résultat qu’après succès. Une faute matérielle reste `CallbackResult.Fault` ; une exception de contrat est conservée séparément puis remontée par `ThrowFailure()` après le retour natif. Aucun verrou, allocation de tableau ou création de délégué n’est ajouté au passage courant ; les délégués de résolution et de retrait sont construits une fois par instance.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Memory.Context.cs`

Le frontend reçoit ce contexte lors de son raccordement. Comme les notifications de mapping et d’invalidation d’ARMeilleure, il transmet au cache les changements de traduction et les écritures avant leur visibilité. Il ne contient aucun lecteur de média, scheduler de machine ou propriétaire de RAM.

Un DMA exécuté par le thread propriétaire appelle `BeforePhysicalWrite()` avant de modifier la vue de fetch cohérente. Un CPU dont le cache d’instructions n’est pas cohérent transmet plutôt le changement de cette vue lorsqu’il devient visible. Une notification après la modification ne suffit pas à protéger un bloc déjà chaîné.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class MemoryContext
    {
        private readonly int _ownerThread;
        private NativeMemoryKernel? _kernel;
        private Action<BlockBinding>? _retire;

        internal MemoryContext(NativeMemoryKernel kernel, Action<BlockBinding> retire)
        {
            ArgumentNullException.ThrowIfNull(kernel);
            ArgumentNullException.ThrowIfNull(retire);
            _ownerThread = Environment.CurrentManagedThreadId;
            _kernel = kernel;
            _retire = retire;
        }

        internal ReadOnlySpan<MemoryLayout> Layouts => Kernel.Layouts;

        internal void Map(ulong space, ulong address, FastPage page)
        {
            NativeMemoryKernel kernel = Kernel;
            kernel.Map(space, address, page, _retire!);
        }

        internal void Unmap(ulong space, ulong address)
        {
            NativeMemoryKernel kernel = Kernel;
            kernel.Unmap(space, address, _retire!);
        }

        internal void BeforePhysicalWrite(Dependency physical)
        {
            NativeMemoryKernel kernel = Kernel;
            kernel.BeforePhysicalWrite(physical, _retire!);
        }

        internal void Detach()
        {
            EnsureOwner();
            _retire = null;
            _kernel = null;
        }

        private NativeMemoryKernel Kernel
        {
            get
            {
                EnsureOwner();
                return _kernel ?? throw new ObjectDisposedException(nameof(MemoryContext));
            }
        }

        private void EnsureOwner()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
        }
    }
}
```

Le détachement rend les anciens contextes inutilisables, même si un consommateur conserve accidentellement leur référence. Il ne libère ni le noyau ni les buffers hôtes : le moteur libère ses tables après la fin des exécutions, et l’appelant reste propriétaire de sa RAM.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs`

La séparation retrait logique/destruction reprend `AddressSpace::InvalidateBasicBlocks` de Dynarmic : les liens entrants sont retirés avant toute réutilisation de leur cible. Ici, les bindings retirés restent aussi accessibles par leur pointeur de liens jusqu’à la fin du passage natif. Un callback qui vient d’invalider son propre bloc peut ainsi terminer l’instruction sans lire un objet déjà détruit.

La liste des destructions différées utilise les champs intrusifs déjà présents dans `BlockBinding`. Aucune liste ni fermeture n’est créée par une invalidation courante. La capacité maximale est une politique fournie par l’appelant ; une installation refusée pour saturation reste temporaire.

```csharp
using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class BindingRegistry : IDisposable
    {
        private readonly object _instance;
        private readonly int _ownerThread;
        private readonly int _maximumBindings;
        private readonly DependencyIndex _index;
        private readonly Action _signalCodeChanged;
        private readonly Dictionary<Key, BlockBinding> _keys = [];
        private readonly Dictionary<nint, BlockBinding> _links = [];
        private BlockBinding? _retired;
        private bool _nativeActive;
        private bool _disposed;
        internal int RequiredHomeBytes { get; private set; }
        internal int RequiredArguments { get; private set; }

        internal BindingRegistry(object instance, int maximumBindings,
            DependencyIndex index, Action signalCodeChanged)
        {
            ArgumentNullException.ThrowIfNull(instance);
            ArgumentNullException.ThrowIfNull(index);
            ArgumentNullException.ThrowIfNull(signalCodeChanged);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBindings);
            if (!index.BelongsTo(instance))
                throw new ArgumentException(IrErrors.Link);
            _instance = instance;
            _ownerThread = Environment.CurrentManagedThreadId;
            _maximumBindings = maximumBindings;
            _index = index;
            _signalCodeChanged = signalCodeChanged;
        }

        internal bool TryGet(Key key, out BlockBinding? binding)
        {
            EnsureOwner();
            return _keys.TryGetValue(key, out binding);
        }

        internal CodeIdentity ResolveIdentity(nint links)
        {
            EnsureOwner();
            if (!_nativeActive || !_links.TryGetValue(links, out BlockBinding? binding))
                throw new InvalidOperationException(IrErrors.Link);
            return binding.Identity;
        }

        // Always consumes code, including refusal and exceptional exits.
        internal bool Install(ulong generation, CodeIdentity identity,
            Native.SharedCodeCache<CodeIdentity>.Lease code, out BlockBinding? binding)
        {
            ArgumentNullException.ThrowIfNull(code);
            BlockBinding? candidate = null;
            bool installed = false;
            bool tracked = false;
            binding = null;
            try
            {
                EnsureOwner();
                ArgumentNullException.ThrowIfNull(identity);
                if (_nativeActive || _keys.ContainsKey(identity.Key) ||
                    _keys.Count >= _maximumBindings)
                    return false;
                _keys.EnsureCapacity(checked(_keys.Count + 1));
                _links.EnsureCapacity(checked(_links.Count + 1));
                candidate = new BlockBinding(_instance, _ownerThread, generation, identity, code);
                _index.Track(candidate);
                tracked = true;
                _keys.Add(candidate.Key, candidate);
                _links.Add(candidate.Links, candidate);
                RequiredHomeBytes = Math.Max(RequiredHomeBytes, identity.RequiredHomeBytes);
                RequiredArguments = Math.Max(RequiredArguments, identity.RequiredArguments);
                binding = candidate;
                installed = true;
                return true;
            }
            finally
            {
                if (!installed)
                {
                    if (candidate is null)
                        code.Dispose();
                    else
                    {
                        try
                        {
                            _keys.Remove(candidate.Key);
                            _links.Remove(candidate.Links);
                            if (tracked)
                                _index.Untrack(candidate);
                        }
                        finally
                        {
                            candidate.Dispose();
                        }
                    }
                }
            }
        }

        internal void LinkMiss(nint sourceLinks, int slot, BlockBinding target)
        {
            EnsureOwner();
            if (_nativeActive || sourceLinks == 0)
                return;
            if (_links.TryGetValue(sourceLinks, out BlockBinding? source) &&
                !source.IsRetired && !target.IsRetired)
                source.LinkTo(slot, target);
        }

        internal void BeginNative()
        {
            EnsureOwner();
            if (_nativeActive)
                throw new InvalidOperationException(IrErrors.Link);
            _nativeActive = true;
        }

        internal void EndNative()
        {
            EnsureOwner();
            if (!_nativeActive)
                throw new InvalidOperationException(IrErrors.Link);
            _nativeActive = false;
            ReleaseRetired();
        }

        internal void Retire(BlockBinding binding)
        {
            EnsureOwner();
            if (!binding.BelongsTo(_instance))
                throw new InvalidOperationException(IrErrors.Link);
            if (binding.AwaitingRelease)
                return;
            binding.Retire();
            _index.Untrack(binding);
            if (_keys.TryGetValue(binding.Key, out BlockBinding? installed) &&
                ReferenceEquals(installed, binding))
                _keys.Remove(binding.Key);
            binding.AwaitingRelease = true;
            binding.RetiredNext = _retired;
            _retired = binding;
            if (_nativeActive)
                _signalCodeChanged();
            else
                ReleaseRetired();
        }

        internal void RetireAll()
        {
            EnsureOwner();
            while (_keys.Count != 0)
            {
                BlockBinding? first = null;
                foreach (BlockBinding binding in _keys.Values)
                {
                    first = binding;
                    break;
                }
                Retire(first!);
            }
        }

        private void ReleaseRetired()
        {
            ExceptionDispatchInfo? error = null;
            while (_retired is BlockBinding binding)
            {
                _retired = binding.RetiredNext;
                binding.RetiredNext = null;
                try
                {
                    _links.Remove(binding.Links);
                    binding.Dispose();
                }
                catch (Exception exception)
                {
                    error ??= ExceptionDispatchInfo.Capture(exception);
                }
            }
            error?.Throw();
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            EnsureOwner();
            if (_nativeActive)
                throw new InvalidOperationException(IrErrors.Link);
            try
            {
                RetireAll();
            }
            finally
            {
                try
                {
                    ReleaseRetired();
                }
                finally
                {
                    _disposed = true;
                }
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Runtime.Policy.cs`

ARMeilleure distingue le code peu exécuté des traductions à optimiser ; son ordonnancement ne définit pas une temporisation matérielle. Les seuils suivants sont donc fournis par l’appelant et validés, sans prétendre être des constantes propres à une puce. Le délai de reprise est exprimé en passages au dispatch, jamais en millisecondes invitées.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct RuntimePolicy(
        uint HotThreshold,
        uint RetryDispatches,
        int MaximumBindings,
        int MaximumPendingCompilations,
        int CodePageShift)
    {
        internal void Validate()
        {
            if (HotThreshold == 0 || RetryDispatches == 0 || MaximumBindings <= 0 ||
                MaximumPendingCompilations <= 0 || (uint)CodePageShift >= MemoryConstants.AddressBits)
                throw new ArgumentOutOfRangeException(nameof(RuntimePolicy));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs`

Le pilote appartient à une instance de puce ; seuls le cache de code et le limiteur de compilation sont empruntés au service commun. Le frontend reste emprunté. La construction échouée exécute le même nettoyage que la destruction normale, y compris si `AttachMemory()` a commencé puis levé une exception.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine : IDisposable
    {
        private readonly object _instance = new();
        private readonly int _ownerThread;
        private readonly Native.Target _target;
        private readonly CodeOptions _options;
        private readonly RuntimePolicy _policy;
        private readonly IFrontend _frontend;
        private readonly Native.SharedCodeCache<Native.Target> _entries;
        private readonly Native.SharedCodeCache<CodeIdentity> _code;
        private readonly Dictionary<Key, uint> _heat = [];
        private readonly FrameMemory _frames = null!;
        private readonly NativeMemoryKernel _memory = null!;
        private readonly DependencyIndex _dependencies = null!;
        private readonly BindingRegistry _bindings = null!;
        private readonly ExecutionClock _clock = null!;
        private readonly CallbackBridge _callbacks = null!;
        private readonly MemoryContext _memoryContext = null!;
        private readonly CompilationQueue _compilations = null!;
        private readonly Action<CompilationWork> _publishCompilation = null!;
        private Native.SharedCodeCache<Native.Target>.Lease? _entry;
        private IDisposable? _compilerOwner;
        private ExecutionFrame* _runningFrame;
        private ulong _generation = 1;
        private bool _attached;
        private bool _running;
        private bool _disposed;
        internal Native.Availability? LastNativeUnavailability { get; private set; }

        internal ExecutionEngine(IFrontend frontend, Native.Target target,
            CodeOptions options, RuntimePolicy policy, ReadOnlySpan<MemoryLayout> memoryLayouts,
            Native.SharedCodeCache<Native.Target> entries,
            Native.SharedCodeCache<CodeIdentity> code, SemaphoreSlim compilerSlots)
        {
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(entries);
            ArgumentNullException.ThrowIfNull(code);
            ArgumentNullException.ThrowIfNull(compilerSlots);
            policy.Validate();
            ValidateExecutionTarget(target);
            if (frontend.StatePointer == 0 || frontend.StateBytes <= 0)
                throw new ArgumentException(IrErrors.State);
            _ownerThread = Environment.CurrentManagedThreadId;
            _frontend = frontend;
            _target = target;
            _options = options;
            _policy = policy;
            _entries = entries;
            _code = code;
            try
            {
                _frames = new FrameMemory();
                _memory = new NativeMemoryKernel(_instance, memoryLayouts,
                    _ownerThread, policy.CodePageShift);
                _dependencies = new DependencyIndex(_instance, _ownerThread,
                    policy.CodePageShift, _memory.ObservationChanged);
                _memory.AttachIndex(_dependencies);
                _bindings = new BindingRegistry(_instance, policy.MaximumBindings,
                    _dependencies, SignalCodeChanged);
                _clock = new ExecutionClock(frontend);
                _callbacks = new CallbackBridge(target, frontend, _memory, _clock,
                    _bindings.ResolveIdentity, _bindings.Retire);
                _memoryContext = new MemoryContext(_memory, _bindings.Retire);
                _compilations = new CompilationQueue(_ownerThread,
                    policy.MaximumPendingCompilations, code, compilerSlots);
                _publishCompilation = PublishCompilation;
                _attached = true;
                frontend.AttachMemory(_memoryContext);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
        }

        internal void AdoptCompilationOwner(IDisposable owner)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(owner);
            if (_running || _compilerOwner is not null)
                throw new InvalidOperationException(IrErrors.Compilation);
            _compilerOwner = owner;
        }

        private void SignalCodeChanged()
        {
            if (_runningFrame != null)
                AddPending(_runningFrame, PendingExit.CodeChanged);
        }

        // The only cross-thread mutation is an atomic request, not a memory mapping.
        internal void RequestInterrupt() => Signal(PendingExit.Interrupt);
        internal void RequestStop() => Signal(PendingExit.Stop);

        private void Signal(PendingExit request)
        {
            bool reference = false;
            try
            {
                _frames.DangerousAddRef(ref reference);
                AddPending((ExecutionFrame*)_frames.DangerousGetHandle(), request);
            }
            finally
            {
                if (reference)
                    _frames.DangerousRelease();
            }
        }
    }
}
```

Les champs d’un constructeur partiellement exécuté sont tolérés uniquement par le nettoyage écrit plus bas. Les méthodes ordinaires ne sont utilisables qu’après construction réussie. `RequestInterrupt()` et `RequestStop()` protègent la frame par un bail `SafeHandle` et ne modifient ni les mappings ni les collections du propriétaire.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs`

La chauffe est comptée au dispatch, sans compteur ajouté à chaque opération native. Les résultats d’un worker sont publiés seulement sur le propriétaire, pour la même génération et avec un ticket encore courant. Une saturation, une capture temporaire ou une instruction non traduite ne désactive pas définitivement son adresse.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        private bool _nativeBlocked;

        private void ObserveForCompilation(Key key)
        {
            if (_nativeBlocked || _compilations.IsPending(key))
                return;
            if (!_heat.TryGetValue(key, out uint remaining))
                remaining = _policy.HotThreshold;
            if (remaining > 1)
            {
                _heat[key] = remaining - 1;
                return;
            }
            _heat[key] = _policy.RetryDispatches;
            if (!_compilations.CanAccept)
                return;
            CaptureResult capture = _frontend.Capture(key);
            capture.Validate();
            if (capture.Status != CaptureStatus.Ready)
                return;
            IrBlock block = capture.Block!;
            ValidateCapture(key, block);
            var identity = new CodeIdentity(_frontend.Contract, _target,
                _options, _memory.Layouts, block);
            DependencyIndex.Ticket ticket = _dependencies.Capture(block.Dependencies);
            bool transferred = false;
            try
            {
                if (_code.TryAcquire(identity, out var cached))
                {
                    _bindings.Install(_generation, identity, cached!, out _);
                    return;
                }
                transferred = _compilations.Request(identity, ticket, _generation);
            }
            finally
            {
                if (!transferred)
                    ticket.Dispose();
            }
        }

        private void ValidateCapture(Key key, IrBlock block)
        {
            Verify(block);
            if (block.Key != key || block.StateBytes != _frontend.StateBytes)
                throw new InvalidOperationException(IrErrors.Capture);
            foreach (Instruction instruction in block.Instructions)
            {
                if (instruction.Op != IrOp.Call)
                    continue;
                CallSite call = block.Calls[instruction.Auxiliary];
                if ((uint)call.Helper >= (uint)_frontend.Helpers.Count)
                    throw new InvalidOperationException(IrErrors.Capture);
                HelperSignature signature = _frontend.Helpers[call.Helper];
                if (call.Arguments.Length != signature.Arguments.Length ||
                    (instruction.Result.IsNone ? (IrType?)null : instruction.Result.Type) != signature.Result)
                    throw new InvalidOperationException(IrErrors.Capture);
                for (int index = 0; index < call.Arguments.Length; index++)
                {
                    if (call.Arguments[index].Type != signature.Arguments[index])
                        throw new InvalidOperationException(IrErrors.Capture);
                }
            }
        }

        private void PublishCompilation(CompilationWork work)
        {
            if (work.Error is Exception exception)
            {
                if (Native.TryClassifyUnavailable(exception, out Native.Availability unavailable))
                {
                    LastNativeUnavailability = unavailable;
                    _nativeBlocked = !unavailable.Retryable;
                    return;
                }
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
            }
            if (work.Cancelled || work.Generation != _generation || !work.Ticket.IsCurrent)
                return;
            if (_bindings.TryGet(work.Identity.Key, out _))
                return;
            // Install consumes the lease even if capacity prevents publication.
            _bindings.Install(_generation, work.Identity, work.TakeCode(), out _);
        }

        internal void InvalidateCode()
        {
            EnsureOwner();
            _generation = checked(_generation + 1);
            _bindings.RetireAll();
            _heat.Clear();
        }

        internal void RetryNativeCompilation()
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            _nativeBlocked = false;
            _entryRetryRemaining = 0;
            LastNativeUnavailability = null;
            _heat.Clear();
        }
    }
}
```

Les champs d’un helper constituent un contrat immuable pendant l’utilisation du moteur. Une modification de disposition de l’état ou des signatures nécessite de recréer le moteur avec le nouveau `FrontendContract` ; `InvalidateCode()` sert à invalider du code dans le contrat courant, pas à réinterpréter silencieusement une structure d’état différente.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs`

Le dispatch de Dynarmic et d’ARMeilleure conserve les transitions rapides entre blocs dans le code natif. Le pilote suivant n’est repris qu’à une sortie de bloc non chaînée, une échéance, une faute ou un changement de code. Il ne fait pas avancer toute la machine après chaque opération IR.

Un bloc trop long pour le reliquat de budget n’est pas exécuté partiellement : une instruction est exécutée par le chemin interprété existant, avec son coût réel. Le résultat peut dépasser le budget demandé du coût d’une instruction indivisible ; aucun cycle déjà consommé n’est tronqué pour produire artificiellement le nombre demandé.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        internal ExecutionResult Run(ulong requestedCycles)
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            if (requestedCycles > long.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(requestedCycles));
            _running = true;
            ulong executed = 0;
            nint missedLinks = 0;
            int missedSlot = 0;
            ExecutionFrame* stable = (ExecutionFrame*)_frames.DangerousGetHandle();
            _clock.Begin(requestedCycles);
            try
            {
                while (executed < requestedCycles)
                {
                    _compilations.Pump(_publishCompilation);
                    PendingExit pending = TakePending(stable);
                    if ((pending & PendingExit.Stop) != 0)
                    {
                        AddPending(stable, pending & ~PendingExit.Stop);
                        return new ExecutionResult(executed, Exit.Stopped);
                    }
                    if ((pending & PendingExit.Interrupt) != 0)
                    {
                        StepResult interrupt = _frontend.HandleInterrupts();
                        executed = _clock.AfterInterpreted(executed, interrupt);
                        if (interrupt.Reason is Exit.Halt or Exit.Stopped or Exit.Fault)
                            return new ExecutionResult(executed, interrupt.Reason);
                        if (executed >= requestedCycles)
                            break;
                    }
                    ulong horizon = _clock.BudgetFor(executed);
                    if (horizon == 0)
                    {
                        _clock.ProcessDueEvents();
                        horizon = _clock.BudgetFor(executed);
                        if (horizon == 0)
                            return new ExecutionResult(executed, Exit.Budget);
                    }
                    Key key = _frontend.GetKey();
                    bool hasBinding = _bindings.TryGet(key, out BlockBinding? binding);
                    if (hasBinding && !_nativeBlocked && AcquireEntry())
                    {
                        if (missedLinks != 0)
                            _bindings.LinkMiss(missedLinks, missedSlot, binding!);
                        ulong before = executed;
                        ExecutionResult result = RunNative(binding!, executed, horizon,
                            out missedLinks, out missedSlot);
                        executed = result.Cycles;
                        switch (result.Reason)
                        {
                            case Exit.Dispatch:
                            case Exit.CodeChanged:
                            case Exit.Interrupt:
                                continue;
                            case Exit.Budget:
                                if (executed >= requestedCycles)
                                    return result;
                                if (executed != before)
                                    continue;
                                break;
                            case Exit.Fault:
                                StepResult fault = _frontend.HandleFault();
                                executed = _clock.AfterInterpreted(executed, fault);
                                if (fault.Reason is Exit.Halt or Exit.Stopped or Exit.Fault)
                                    return new ExecutionResult(executed, fault.Reason);
                                continue;
                            case Exit.Interpret:
                                break;
                            case Exit.Halt:
                                return result;
                            case Exit.Stopped:
                                RemovePending(stable, PendingExit.Stop);
                                return result;
                            default:
                                throw new InvalidOperationException(IrErrors.Type);
                        }
                    }
                    else if (!hasBinding)
                        ObserveForCompilation(key);

                    missedLinks = 0;
                    StepResult step = _frontend.InterpretInstruction();
                    if (step.Cycles == 0 && step.Reason is not (Exit.Halt or Exit.Stopped or Exit.Fault))
                        throw new InvalidOperationException(IrErrors.Progress);
                    executed = _clock.AfterInterpreted(executed, step);
                    if (step.Reason is Exit.Halt or Exit.Stopped or Exit.Fault)
                        return new ExecutionResult(executed, step.Reason);
                }
                return new ExecutionResult(executed, Exit.Budget);
            }
            finally
            {
                _running = false;
                GC.KeepAlive(this);
            }
        }

        private uint _entryRetryRemaining;

        private bool AcquireEntry()
        {
            if (_entryRetryRemaining != 0)
            {
                _entryRetryRemaining--;
                return false;
            }
            if (_entry is not null)
                return true;
            try
            {
                _entry = _entries.Acquire(_target);
                return true;
            }
            catch (Exception exception) when (Native.TryClassifyUnavailable(exception, out _))
            {
                Native.TryClassifyUnavailable(exception, out Native.Availability unavailable);
                LastNativeUnavailability = unavailable;
                _nativeBlocked = !unavailable.Retryable;
                _entryRetryRemaining = _policy.RetryDispatches;
                return false;
            }
        }

        private ExecutionResult RunNative(BlockBinding binding, ulong executed, ulong horizon,
            out nint missedLinks, out int missedSlot)
        {
            missedLinks = 0;
            missedSlot = 0;
            using FrameMemory.Lease lease = _frames.Acquire(
                _bindings.RequiredHomeBytes, _bindings.RequiredArguments);
            ExecutionFrame* frame = lease.Pointer;
            bool memoryReference = false;
            bool callbacksEntered = false;
            bool bindingsEntered = false;
            try
            {
                _memory.DangerousAddRef(ref memoryReference);
                frame->State = (void*)_frontend.StatePointer;
                frame->StateBytes = checked((nuint)_frontend.StateBytes);
                frame->MemorySpaces = _memory.RootTable;
                frame->MemorySpaceCount = checked((nuint)_memory.Layouts.Length);
                frame->Entry = binding.Address;
                frame->CurrentLinks = binding.Links;
                frame->MissLinks = 0;
                frame->MissSlot = 0;
                frame->Pc = binding.Key.Pc;
                frame->Mode = binding.Key.Mode;
                frame->Variant = binding.Key.Variant;
                frame->ExecutedCycles = executed;
                frame->RemainingCycles = checked((long)horizon);
                frame->Reason = Exit.Dispatch;
                FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
                ValidateFloatingEnvironment(_target, environment);
                WriteFloatingEnvironment(frame, environment);
                _callbacks.Enter(frame);
                callbacksEntered = true;
                _bindings.BeginNative();
                bindingsEntered = true;
                _runningFrame = frame;
                var enter = (delegate* unmanaged[Cdecl]<ExecutionFrame*, void>)_entry!.Address;
                enter(frame);
                _callbacks.ThrowFailure();
                _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
                _frontend.CommitKey(new Key(frame->Pc, frame->Mode, frame->Variant));
                _clock.AfterNative(frame);
                missedLinks = frame->MissLinks;
                missedSlot = frame->MissSlot;
                return new ExecutionResult(frame->ExecutedCycles, frame->Reason);
            }
            finally
            {
                _runningFrame = null;
                try
                {
                    if (callbacksEntered)
                        _callbacks.Leave();
                }
                finally
                {
                    try
                    {
                        if (bindingsEntered)
                            _bindings.EndNative();
                    }
                    finally
                    {
                        if (memoryReference)
                            _memory.DangerousRelease();
                        GC.KeepAlive(this);
                    }
                }
            }
        }
    }
}
```

Le contexte flottant invité est importé avant l’avancement final des périphériques. Les cycles des callbacks déjà synchronisés ne sont pas transmis une seconde fois. La demande d’arrêt est distincte d’un arrêt matériel (`Halt`) et n’est pas traduite en opcode invité.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Lifecycle.cs`

La fermeture attend les compilations réellement engagées avant de libérer leurs tickets et leurs pages. Les objets prêtés au moteur ne sont pas détruits. Tous les nettoyages sont tentés, même si le détachement du frontend ou un désenregistrement natif échoue ; la première erreur est ensuite remontée.

```csharp
using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        public void Dispose()
        {
            if (_disposed)
                return;
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            ExceptionDispatchInfo? error = null;
            void Release(Action cleanup)
            {
                try
                {
                    cleanup();
                }
                catch (Exception exception)
                {
                    error ??= ExceptionDispatchInfo.Capture(exception);
                }
            }
            try
            {
                if (_compilations is not null)
                    Release(_compilations.Dispose);
                if (_attached)
                {
                    try
                    {
                        Release(() => _frontend.DetachMemory(_memoryContext));
                    }
                    finally
                    {
                        _attached = false;
                    }
                }
            }
            finally
            {
                try
                {
                    if (_memoryContext is not null)
                        Release(_memoryContext.Detach);
                    if (_bindings is not null)
                        Release(_bindings.Dispose);
                }
                finally
                {
                    try
                    {
                        if (_callbacks is not null)
                            Release(_callbacks.Dispose);
                        if (_entry is not null)
                            Release(_entry.Dispose);
                        _entry = null;
                    }
                    finally
                    {
                        if (_memory is not null)
                            Release(_memory.Dispose);
                        if (_frames is not null)
                            Release(_frames.Dispose);
                        _heat.Clear();
                        _disposed = true;
                        if (_compilerOwner is not null)
                            Release(_compilerOwner.Dispose);
                        _compilerOwner = null;
                    }
                }
            }
            GC.KeepAlive(this);
            error?.Throw();
        }
    }
}
```

L’appelant propriétaire place lui-même `ExecutionEngine.Dispose()` dans son `finally`, après la fin de son thread d’émulation. Ce moteur n’arrête ni ne détruit un thread ou un frontend reçus de l’appelant. Le sémaphore et les caches communs ne sont pas libérés ici : leur propriétaire ferme d’abord toutes les instances qui les utilisent.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Service.cs`

La sélection de backend reprend la responsabilité de `ARMeilleure/Translation/Compiler.cs`. Les trois traducteurs utilisent la même IR, les mêmes passes, la même allocation et la même publication. Les émetteurs restent ceux de `Common/Dynarec`.

La fermeture interdit les nouveaux clients ; le sémaphore n’est libéré qu’après le dernier moteur. Chaque moteur attend ses travaux avant de rendre son bail. Les caches ne gardent aucune page exécutable sans bail de bloc ou de trampoline, conformément à leur retrait au dernier utilisateur.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed class CompilationService : IDisposable
    {
        private readonly object _gate = new();
        private readonly SemaphoreSlim _slots;
        private readonly Native.SharedCodeCache<Native.Target> _entries = new(BuildEntry);
        private readonly Native.SharedCodeCache<CodeIdentity> _code = new(CompileBody);
        private int _clients;
        private bool _closing;

        internal CompilationService(int concurrentCompilations)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(concurrentCompilations);
            _slots = new SemaphoreSlim(concurrentCompilations, concurrentCompilations);
        }

        private static Native.MachineImage CompileBody(CodeIdentity identity)
            => identity.Target.Architecture switch
            {
                Native.Architecture.X86 => new X86BlockCompiler(identity).Compile(),
                Native.Architecture.X64 => new X64BlockCompiler(identity).Compile(),
                Native.Architecture.Arm64 => new Arm64BlockCompiler(identity).Compile(),
                _ => throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi)
            };

        internal ExecutionEngine CreateEngine(IFrontend frontend, Native.Target target,
            CodeOptions options, RuntimePolicy policy, ReadOnlySpan<MemoryLayout> memoryLayouts)
        {
            ClientLease lease = AcquireClient();
            ExecutionEngine? engine = null;
            bool adopted = false;
            try
            {
                engine = new ExecutionEngine(frontend, target, options, policy,
                    memoryLayouts, _entries, _code, _slots);
                engine.AdoptCompilationOwner(lease);
                adopted = true;
                return engine;
            }
            finally
            {
                if (!adopted)
                {
                    try
                    {
                        engine?.Dispose();
                    }
                    finally
                    {
                        lease.Dispose();
                    }
                }
            }
        }

        private ClientLease AcquireClient()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_closing, this);
                var lease = new ClientLease(this);
                _clients = checked(_clients + 1);
                return lease;
            }
        }
        private void ReleaseClient()
        {
            bool close;
            lock (_gate)
            {
                if (_clients <= 0)
                    throw new InvalidOperationException(IrErrors.Compilation);
                _clients--;
                close = _closing && _clients == 0;
            }
            if (close)
                _slots.Dispose();
        }
        public void Dispose()
        {
            bool close;
            lock (_gate)
            {
                if (_closing)
                    return;
                _closing = true;
                close = _clients == 0;
            }
            if (close)
                _slots.Dispose();
        }
        private sealed class ClientLease(CompilationService owner) : IDisposable
        {
            private CompilationService? _owner = owner;
            public void Dispose()
                => Interlocked.Exchange(ref _owner, null)?.ReleaseClient();
        }
    }
}
```

Le service est possédé par l’assembleur qui l’utilise et placé dans son `finally`. Il ne possède aucun thread d’émulation, frontend, dispatcher ou objet graphique. Les machines choisissent leurs paramètres logiciels de compilation ; aucune valeur de fréquence ou de temporisation matérielle n’est définie par ce service.

## 8. Traduction native x64

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Values.cs`

Références : matérialisation des opérandes et emplacements de secours dans ARMeilleure `CodeGen/X86/CodeGenCommon.cs`, `CodeGenContext.cs` et `InstEmit*`, ainsi que les preload/writeback de Flycast. Adaptation aux émetteurs RML : les valeurs déjà allouées sont exploitées directement ; les scratchs ne sont utilisés que pour les constantes, les valeurs évincées ou une contrainte d’alias. Aucun appel à l’interpréteur n’est émis pour ces opérations.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private const X64.Register Context = X64.Register.R15;
        private const X64.Register Homes = X64.Register.R14;
        private const X64.Register AddressScratch = X64.Register.R11;
        private const int VectorScratch = 0;
        private const int SecondVectorScratch = 1;
        private readonly CodeIdentity _identity;
        private readonly IrBlock _block;
        private readonly RegisterPlan _plan;
        private readonly bool _hasCallbacks;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;
        private readonly X64.Emitter _emitter = new();
        private readonly List<Native.Relocation> _fixups = [];

        internal X64BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.X64)
                throw new ArgumentException(Native.AbiErrors.Platform);
            _identity = identity;
            IrBlock block = identity.CreateCompilationBlock();
            _block = identity.Options.Optimize ? Optimize(block) : block;
            _checkpointPc = _block.Key.Pc;
            _plan = new RegisterAllocator(_block, identity.Target).Build();
            _hasCallbacks = _block.Instructions.Any(node => node.IsBarrier);
            _callbackLimits = new uint[_block.Instructions.Length];
            uint limit = _block.Terminal.Cycles;
            for (int position = _block.Instructions.Length - 1; position >= 0; position--)
            {
                _callbackLimits[position] = limit;
                if (_block.Instructions[position].Op == IrOp.Checkpoint)
                    limit = checked((uint)_block.Instructions[position].High);
            }
        }

        private static X64.Width Width(IrType type) => type switch
        {
            IrType.I32 => X64.Width.Dword,
            IrType.I64 => X64.Width.Qword,
            _ => throw new ArgumentException(IrErrors.Type)
        };

        private X64.Register ReadGeneral(Location location, X64.Register scratch)
        {
            X64.Width width = Width(location.Type);
            switch (location.Kind)
            {
                case LocationKind.Register:
                    return (X64.Register)location.Register;
                case LocationKind.Constant:
                    _emitter.MoveImmediate(unchecked((long)location.Low), scratch, width);
                    return scratch;
                case LocationKind.Home:
                    _emitter.Load(Homes, location.HomeOffset, scratch, width);
                    return scratch;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private void WriteGeneral(Location location, X64.Register source)
        {
            switch (location.Kind)
            {
                case LocationKind.Discard:
                    return;
                case LocationKind.Register:
                    X64.Register destination = (X64.Register)location.Register;
                    if (source != destination)
                        _emitter.Move(source, destination, Width(location.Type));
                    return;
                case LocationKind.Home:
                    _emitter.Store(source, Homes, location.HomeOffset, Width(location.Type));
                    return;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private int ReadVector(Location location, int scratch)
        {
            switch (location.Kind)
            {
                case LocationKind.Register:
                    return location.Register;
                case LocationKind.Home:
                    LoadVector(location.Type, Homes, location.HomeOffset, scratch);
                    return scratch;
                case LocationKind.Constant:
                    _emitter.MoveImmediate(unchecked((long)location.Low), AddressScratch, X64.Width.Qword);
                    _emitter.Store(AddressScratch, Context, FrameOffsets.Result, X64.Width.Qword);
                    if (location.Type == IrType.V128)
                    {
                        _emitter.MoveImmediate(unchecked((long)location.High), AddressScratch, X64.Width.Qword);
                        _emitter.Store(AddressScratch, Context,
                            checked(FrameOffsets.Result + sizeof(ulong)), X64.Width.Qword);
                    }
                    LoadVector(location.Type, Context, FrameOffsets.Result, scratch);
                    return scratch;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private void WriteVector(Location location, int source)
        {
            switch (location.Kind)
            {
                case LocationKind.Discard:
                    return;
                case LocationKind.Register:
                    if (source != location.Register)
                        _emitter.MoveVector128(source, location.Register);
                    return;
                case LocationKind.Home:
                    StoreVector(location.Type, source, Homes, location.HomeOffset);
                    return;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private void LoadVector(IrType type, X64.Register @base, int offset, int destination)
        {
            switch (type)
            {
                case IrType.F32: _emitter.LoadSingle(@base, offset, destination); break;
                case IrType.F64: _emitter.LoadDouble(@base, offset, destination); break;
                case IrType.V128: _emitter.LoadVector128(@base, offset, destination); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }

        private void StoreVector(IrType type, int source, X64.Register @base, int offset)
        {
            switch (type)
            {
                case IrType.F32: _emitter.StoreSingle(source, @base, offset); break;
                case IrType.F64: _emitter.StoreDouble(source, @base, offset); break;
                case IrType.V128: _emitter.StoreVector128(source, @base, offset); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }

        private void EmitTransfers(ReadOnlySpan<RegisterTransfer> transfers)
        {
            foreach (RegisterTransfer transfer in transfers)
            {
                Location value = transfer.Location;
                if (transfer.Kind == TransferKind.Save)
                {
                    if (value.IsVector)
                        StoreVector(value.Type, value.Register, Homes, value.HomeOffset);
                    else
                        _emitter.Store((X64.Register)value.Register, Homes, value.HomeOffset, Width(value.Type));
                }
                else
                {
                    if (value.IsVector)
                        LoadVector(value.Type, Homes, value.HomeOffset, value.Register);
                    else
                        _emitter.Load(Homes, value.HomeOffset, (X64.Register)value.Register, Width(value.Type));
                }
            }
        }

        private void EmitCopy(Location source, Location destination)
        {
            if (Integer(source.Type))
                WriteGeneral(destination, ReadGeneral(source, X64.Register.Rax));
            else
                WriteVector(destination, ReadVector(source, VectorScratch));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Integer.cs`

Les opérations ci-dessous produisent les instructions natives via `X64.Emitter`. Les immédiats 64 bits ne sont employés dans une instruction à immédiat signé 32 bits que si l’extension de signe représente exactement la constante. Les multiplications signées et non signées ont les mêmes bits de résultat bas pour l’IR modulo 32/64 bits.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitIntegerBinary(IrOp operation, Location left, Location right, Location result)
        {
            if (left.Kind == LocationKind.Constant && right.Kind != LocationKind.Constant &&
                operation is IrOp.Add or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor)
                (left, right) = (right, left);

            X64.Width width = Width(left.Type);
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            bool immediate = right.Kind == LocationKind.Constant &&
                (width == X64.Width.Dword || unchecked((long)right.Low) is >= int.MinValue and <= int.MaxValue);
            X64.Register b = immediate ? X64.Register.Rcx : ReadGeneral(right, X64.Register.Rcx);
            X64.Register destination = result.Kind == LocationKind.Register
                ? (X64.Register)result.Register : X64.Register.Rax;
            if (!immediate && destination == b && a != b)
                destination = X64.Register.Rax;
            if (destination != a)
                _emitter.Move(a, destination, width);

            if (operation == IrOp.Multiply)
            {
                if (immediate)
                    _emitter.MultiplyImmediate(unchecked((int)right.Low), destination, destination, width);
                else
                    _emitter.MultiplySigned(b, destination, width);
            }
            else
            {
                X64.Arithmetic arithmetic = operation switch
                {
                    IrOp.Add => X64.Arithmetic.Add,
                    IrOp.Subtract => X64.Arithmetic.Subtract,
                    IrOp.And => X64.Arithmetic.And,
                    IrOp.Or => X64.Arithmetic.Or,
                    IrOp.Xor => X64.Arithmetic.Xor,
                    _ => throw new ArgumentException(IrErrors.Operation)
                };
                if (immediate)
                    _emitter.BinaryImmediate(arithmetic, unchecked((int)right.Low), destination, width);
                else
                    _emitter.Binary(arithmetic, b, destination, width);
            }
            WriteGeneral(result, destination);
        }

        private void EmitIntegerUnary(IrOp operation, Location source, Location result)
        {
            X64.Register value = ReadGeneral(source, X64.Register.Rax);
            X64.Register destination = result.Kind == LocationKind.Register
                ? (X64.Register)result.Register : X64.Register.Rax;
            if (value != destination)
                _emitter.Move(value, destination, Width(source.Type));
            _emitter.Unary(operation == IrOp.Not ? X64.Unary.Complement : X64.Unary.Negate,
                destination, Width(source.Type));
            WriteGeneral(result, destination);
        }

        private void EmitIntegerComparison(IrOp operation, Location left, Location right, Location result)
        {
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            X64.Register b = ReadGeneral(right, X64.Register.Rcx);
            _emitter.Binary(X64.Arithmetic.Compare, b, a, Width(left.Type));
            X64.Condition condition = operation switch
            {
                IrOp.Equal => X64.Condition.Zero,
                IrOp.LessSigned => X64.Condition.Less,
                IrOp.LessUnsigned => X64.Condition.Carry,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            _emitter.SetCondition(condition, X64.Register.Rax);
            _emitter.MoveExtend(X64.Register.Rax, X64.Register.Rax,
                X64.Width.Byte, X64.Width.Dword, signed: false);
            WriteGeneral(result, X64.Register.Rax);
        }

        private void EmitIntegerShift(IrOp operation, Location source, Location count, Location result)
        {
            X64.Register value = ReadGeneral(source, X64.Register.Rax);
            X64.Register destination = result.Kind == LocationKind.Register
                ? (X64.Register)result.Register : X64.Register.Rax;
            X64.Shift shift = operation switch
            {
                IrOp.ShiftLeft => X64.Shift.Left,
                IrOp.ShiftRight => X64.Shift.Right,
                IrOp.ShiftArithmetic => X64.Shift.ArithmeticRight,
                IrOp.RotateRight => X64.Shift.RotateRight,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            if (count.Kind != LocationKind.Constant)
            {
                X64.Register countRegister = ReadGeneral(count, X64.Register.Rcx);
                if (countRegister != X64.Register.Rcx)
                    _emitter.Move(countRegister, X64.Register.Rcx, X64.Width.Dword);
            }
            if (value != destination)
                _emitter.Move(value, destination, Width(source.Type));
            if (count.Kind == LocationKind.Constant)
                _emitter.Shift(shift, unchecked((byte)count.Low), destination, Width(source.Type));
            else
                _emitter.ShiftByCl(shift, destination, Width(source.Type));
            WriteGeneral(result, destination);
        }

        private void EmitIntegerConversion(IrOp operation, Location source, Location result)
        {
            X64.Register value = ReadGeneral(source, X64.Register.Rax);
            if (operation == IrOp.SignExtend)
                _emitter.MoveExtend(value, X64.Register.Rax, X64.Width.Dword, X64.Width.Qword, signed: true);
            else
                _emitter.Move(value, X64.Register.Rax, X64.Width.Dword);
            WriteGeneral(result, X64.Register.Rax);
        }

        private void EmitSelect(Location condition, Location taken, Location notTaken, Location result)
        {
            X64.Register flag = ReadGeneral(condition, X64.Register.Rax);
            _emitter.Test(flag, flag, X64.Width.Dword);
            int falseJump = _emitter.ReserveJump(X64.Condition.Zero);
            EmitCopy(taken, result);
            int endJump = _emitter.ReserveJump();
            _emitter.PatchJump(falseJump, _emitter.Position);
            EmitCopy(notTaken, result);
            _emitter.PatchJump(endJump, _emitter.Position);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Vector.cs`

Les opérations flottantes conservent leur ordre et ne sont pas fusionnées automatiquement en FMA. Les opérations vectorielles logiques manipulent les bits sans interpréter les lanes comme des nombres flottants. Les conversions `Bitcast` ne passent pas par une conversion numérique du CLR.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitVectorBinary(IrOp operation, Location left, Location right, Location result)
        {
            int a = ReadVector(left, VectorScratch);
            int b = ReadVector(right, SecondVectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            if (destination == b && a != b)
                destination = VectorScratch;
            if (destination != a)
                _emitter.MoveVector128(a, destination);

            switch (operation)
            {
                case IrOp.VectorAnd: _emitter.AndVector128(b, destination); break;
                case IrOp.VectorOr: _emitter.OrVector128(b, destination); break;
                case IrOp.VectorXor: _emitter.XorVector128(b, destination); break;
                case IrOp.VectorAddF32: _emitter.AddSingle(b, destination, scalar: false); break;
                case IrOp.VectorMultiplyF32: _emitter.MultiplySingle(b, destination, scalar: false); break;
                case IrOp.FloatAdd when left.Type == IrType.F32: _emitter.AddSingle(b, destination); break;
                case IrOp.FloatSubtract when left.Type == IrType.F32: _emitter.SubtractSingle(b, destination); break;
                case IrOp.FloatMultiply when left.Type == IrType.F32: _emitter.MultiplySingle(b, destination); break;
                case IrOp.FloatDivide when left.Type == IrType.F32: _emitter.DivideSingle(b, destination); break;
                case IrOp.FloatAdd: _emitter.AddDouble(b, destination); break;
                case IrOp.FloatSubtract: _emitter.SubtractDouble(b, destination); break;
                case IrOp.FloatMultiply: _emitter.MultiplyDouble(b, destination); break;
                case IrOp.FloatDivide: _emitter.DivideDouble(b, destination); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteVector(result, destination);
        }

        private void EmitFloatSqrt(Location source, Location result)
        {
            int value = ReadVector(source, VectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            if (source.Type == IrType.F32)
                _emitter.SqrtSingle(value, destination);
            else
                _emitter.SqrtDouble(value, destination);
            WriteVector(result, destination);
        }

        private void EmitBitcast(Location source, Location result)
        {
            bool integerSource = Integer(source.Type);
            bool integerResult = Integer(result.Type);
            if (integerSource == integerResult)
            {
                EmitCopy(source, result);
                return;
            }
            if (integerSource)
            {
                X64.Register value = ReadGeneral(source, X64.Register.Rax);
                _emitter.MoveGeneralToScalar(value, VectorScratch, Width(source.Type));
                WriteVector(result, VectorScratch);
            }
            else
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.MoveScalarToGeneral(value, X64.Register.Rax, Width(result.Type));
                WriteGeneral(result, X64.Register.Rax);
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.State.cs`

Le pointeur d’état est chargé après la matérialisation de la valeur à stocker : celle-ci peut elle-même employer le registre scratch d’adresse. Cela évite de perdre la base d’état lors du chargement d’une constante vectorielle.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitStateLoad(int offset, Location result)
        {
            _emitter.Load(Context, FrameOffsets.State, AddressScratch, X64.Width.Qword);
            if (Integer(result.Type))
            {
                _emitter.Load(AddressScratch, offset, X64.Register.Rax, Width(result.Type));
                WriteGeneral(result, X64.Register.Rax);
            }
            else
            {
                LoadVector(result.Type, AddressScratch, offset, VectorScratch);
                WriteVector(result, VectorScratch);
            }
        }

        private void EmitStateStore(int offset, Location source)
        {
            if (Integer(source.Type))
            {
                X64.Register value = ReadGeneral(source, X64.Register.Rax);
                _emitter.Load(Context, FrameOffsets.State, AddressScratch, X64.Width.Qword);
                _emitter.Store(value, AddressScratch, offset, Width(source.Type));
            }
            else
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.Load(Context, FrameOffsets.State, AddressScratch, X64.Width.Qword);
                StoreVector(source.Type, value, AddressScratch, offset);
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Call.Arguments.cs`

La référence ARMeilleure prépare les arguments avant les appels et préserve les valeurs caller-saved vivantes. Adaptation : tous les arguments invités sont rangés dans des slots, puis le callback natif reçoit seulement la frame et le pointeur de slots. Les bits inutilisés d’un argument scalaire sont remis à zéro ; un helper ne reçoit pas des restes d’un précédent argument vectoriel.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitArguments(ReadOnlySpan<Location> arguments)
        {
            for (int index = 0; index < arguments.Length; index++)
                EmitArgument(index, arguments[index]);
            _emitter.StoreImmediate(arguments.Length, Context,
                FrameOffsets.ArgumentCount, X64.Width.Dword);
        }

        private void EmitArgument(int index, Location argument)
        {
            int offset = checked(index * AllocationConstants.SlotBytes);
            if (Integer(argument.Type))
            {
                X64.Register value = ReadGeneral(argument, X64.Register.Rax);
                _emitter.Load(Context, FrameOffsets.Arguments, AddressScratch, X64.Width.Qword);
                _emitter.Store(value, AddressScratch, offset, X64.Width.Qword);
                _emitter.StoreImmediate(0, AddressScratch,
                    checked(offset + sizeof(ulong)), X64.Width.Qword);
                return;
            }

            int vector = ReadVector(argument, VectorScratch);
            _emitter.Load(Context, FrameOffsets.Arguments, AddressScratch, X64.Width.Qword);
            if (argument.Type != IrType.V128)
            {
                _emitter.StoreImmediate(0, AddressScratch, offset, X64.Width.Qword);
                _emitter.StoreImmediate(0, AddressScratch,
                    checked(offset + sizeof(ulong)), X64.Width.Qword);
            }
            StoreVector(argument.Type, vector, AddressScratch, offset);
        }

        private void EmitCallRegisterSaves(ReadOnlySpan<Location> live, bool restore)
        {
            foreach (Location value in live)
            {
                if (!SaveAcrossCallback(_identity.Target.Abi, value))
                    continue;
                if (value.IsVector)
                {
                    if (restore)
                        LoadVector(value.Type, Homes, value.HomeOffset, value.Register);
                    else
                        StoreVector(value.Type, value.Register, Homes, value.HomeOffset);
                }
                else
                {
                    if (restore)
                        _emitter.Load(Homes, value.HomeOffset, (X64.Register)value.Register, Width(value.Type));
                    else
                        _emitter.Store((X64.Register)value.Register, Homes, value.HomeOffset, Width(value.Type));
                }
            }
        }

        private void EmitCallbackValue(Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (Integer(result.Type))
            {
                _emitter.Load(Context, FrameOffsets.Result, X64.Register.Rax, Width(result.Type));
                WriteGeneral(result, X64.Register.Rax);
            }
            else
            {
                LoadVector(result.Type, Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Calls.cs`

L’environnement flottant de l’hôte est rétabli avant l’entrée managée, puis l’environnement invité est rechargé. Les exceptions sont capturées par les thunks, qui renvoient `CallbackResult.Fault` ; elles ne traversent pas la frame native. Une demande différée demeure dans `Pending` et sera traitée à la frontière suivante de l’instruction invitée.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private ulong _checkpointPc;
        private uint _checkpointCycles;
        private bool _canRequestDeferred;

        private void EmitUserCall(Instruction node, InstructionAllocation allocation)
        {
            CallSite call = _block.Calls[node.Auxiliary];
            EmitArguments(allocation.Inputs);
            _emitter.StoreImmediate(call.Helper, Context, FrameOffsets.HelperId, X64.Width.Dword);
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }

        private void EmitNativeCallback(int slot, ReadOnlySpan<Location> acrossCall, uint cycleOffset)
        {
            if ((uint)slot >= CallbackSlots.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            EmitCallRegisterSaves(acrossCall, restore: false);
            StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            _emitter.StoreImmediate(unchecked((int)checked(_checkpointCycles + cycleOffset)), Context,
                FrameOffsets.CallbackCycles, X64.Width.Dword);
            _emitter.StoreImmediate(unchecked((int)_callbackLimits[_instructionIndex]), Context,
                FrameOffsets.CallbackLimit, X64.Width.Dword);
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);

            bool windows = _identity.Target.Convention == Native.CallingConvention.WindowsX64;
            X64.Register first = windows ? X64.Register.Rcx : X64.Register.Rdi;
            X64.Register second = windows ? X64.Register.Rdx : X64.Register.Rsi;
            _emitter.Move(Context, first, X64.Width.Qword);
            _emitter.Load(Context, FrameOffsets.Arguments, second, X64.Width.Qword);
            _emitter.Load(Context, FrameOffsets.HelperTable, AddressScratch, X64.Width.Qword);
            _emitter.CallMemory(AddressScratch, checked(slot * sizeof(ulong)));
            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
            EmitCallRegisterSaves(acrossCall, restore: true);

            _emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Dword);
            int success = _emitter.ReserveJump(X64.Condition.Zero);
            EmitFaultExit();
            _emitter.PatchJump(success, _emitter.Position);
            _canRequestDeferred = true;
        }

        private void StoreFrame64(int offset, ulong value)
        {
            _emitter.MoveImmediate(unchecked((long)value), X64.Register.Rax, X64.Width.Qword);
            _emitter.Store(X64.Register.Rax, Context, offset, X64.Width.Qword);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Control.cs`

Le budget de base est contrôlé à l’entrée du bloc ; les cycles de base et les coûts variables sont comptabilisés une seule fois à sa sortie, ou jusqu’au point atteint en cas de sortie anticipée. Un bus peut faire dépasser l’échéance par le coût atomique de l’instruction : ce dépassement est rendu au pilote, pas tronqué. Si un bloc entier ne tient pas dans le budget restant, le pilote traite le petit reliquat par son chemin interprété existant. Il ne fait pas artificiellement disparaître les cycles restants.

Après un callback susceptible de demander une sortie, le prochain checkpoint est contrôlé avant l’instruction suivante. Les checkpoints sans événement potentiellement différé restent des métadonnées de compilation. Le retour natif saute vers l’épilogue du trampoline au lieu de créer une frame supplémentaire.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitEntryGuard()
        {
            if (_hasCallbacks)
                _emitter.StoreImmediate(0, Context, FrameOffsets.DynamicCycles, X64.Width.Qword);
            EmitPendingExit(_block.Key.Pc, 0);
            _emitter.Load(Context, FrameOffsets.RemainingCycles, X64.Register.Rax, X64.Width.Qword);
            _emitter.MoveImmediate(_block.Terminal.Cycles, X64.Register.Rcx, X64.Width.Qword);
            _emitter.Binary(X64.Arithmetic.Compare, X64.Register.Rcx, X64.Register.Rax, X64.Width.Qword);
            int fits = _emitter.ReserveJump(X64.Condition.GreaterOrEqual);
            StoreKey(_block.Key.Pc);
            StoreReason(Exit.Budget);
            EmitReturn();
            _emitter.PatchJump(fits, _emitter.Position);
        }

        private void EmitCheckpoint(Instruction node)
        {
            uint cycles = checked((uint)node.High);
            if (_canRequestDeferred)
                EmitPendingExit(node.Immediate, cycles);
            _checkpointPc = node.Immediate;
            _checkpointCycles = cycles;
            _canRequestDeferred = false;
        }

        private void EmitCharge(uint cycles)
        {
            if (_hasCallbacks)
            {
                _emitter.Load(Context, FrameOffsets.DynamicCycles, X64.Register.Rcx, X64.Width.Qword);
                if (cycles != 0)
                {
                    _emitter.MoveImmediate(cycles, X64.Register.Rdx, X64.Width.Qword);
                    _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rdx, X64.Register.Rcx, X64.Width.Qword);
                }
            }
            else
            {
                if (cycles == 0) return;
                _emitter.MoveImmediate(cycles, X64.Register.Rcx, X64.Width.Qword);
            }
            EmitChargeRegister();
        }

        private void EmitChargeCallback()
        {
            _emitter.Load(Context, FrameOffsets.CallbackCycles, X64.Register.Rcx, X64.Width.Dword);
            _emitter.Load(Context, FrameOffsets.DynamicCycles, X64.Register.Rdx, X64.Width.Qword);
            _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rdx, X64.Register.Rcx, X64.Width.Qword);
            EmitChargeRegister();
        }

        private void EmitChargeRegister()
        {
            _emitter.BinaryStore(X64.Arithmetic.Subtract, X64.Register.Rcx,
                Context, FrameOffsets.RemainingCycles, X64.Width.Qword);
            _emitter.BinaryStore(X64.Arithmetic.Add, X64.Register.Rcx,
                Context, FrameOffsets.ExecutedCycles, X64.Width.Qword);
        }

        private void StoreKey(ulong pc)
        {
            StoreFrame64(FrameOffsets.Pc, pc);
            StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
            StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
        }

        private void StoreReason(Exit reason)
            => _emitter.StoreImmediate(unchecked((int)reason), Context,
                FrameOffsets.Reason, X64.Width.Dword);

        private void EmitReturn()
        {
            _emitter.Load(Context, FrameOffsets.ReturnAddress, AddressScratch, X64.Width.Qword);
            _emitter.JumpRegister(AddressScratch);
        }

        private void EmitFaultExit()
        {
            StoreKey(_checkpointPc);
            EmitChargeCallback();
            StoreReason(Exit.Fault);
            EmitReturn();
        }

        private int TestPending()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X64.Register.Rax, X64.Width.Dword);
            _emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Dword);
            return _emitter.ReserveJump(X64.Condition.Zero);
        }

        private void EmitPendingReason()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X64.Register.Rax, X64.Width.Dword);
            _emitter.TestImmediate((int)PendingExit.Stop, X64.Register.Rax, X64.Width.Dword);
            int notStopped = _emitter.ReserveJump(X64.Condition.Zero);
            StoreReason(Exit.Stopped);
            int stopEnd = _emitter.ReserveJump();
            _emitter.PatchJump(notStopped, _emitter.Position);
            _emitter.TestImmediate((int)PendingExit.CodeChanged, X64.Register.Rax, X64.Width.Dword);
            int notChanged = _emitter.ReserveJump(X64.Condition.Zero);
            StoreReason(Exit.CodeChanged);
            int changeEnd = _emitter.ReserveJump();
            _emitter.PatchJump(notChanged, _emitter.Position);
            _emitter.TestImmediate((int)PendingExit.Interrupt, X64.Register.Rax, X64.Width.Dword);
            int notInterrupted = _emitter.ReserveJump(X64.Condition.Zero);
            StoreReason(Exit.Interrupt);
            int interruptEnd = _emitter.ReserveJump();
            _emitter.PatchJump(notInterrupted, _emitter.Position);
            StoreReason(Exit.Budget);
            _emitter.PatchJump(stopEnd, _emitter.Position);
            _emitter.PatchJump(changeEnd, _emitter.Position);
            _emitter.PatchJump(interruptEnd, _emitter.Position);
        }

        private void EmitPendingExit(ulong pc, uint cycles)
        {
            int clear = TestPending();
            StoreKey(pc);
            EmitCharge(cycles);
            EmitPendingReason();
            EmitReturn();
            _emitter.PatchJump(clear, _emitter.Position);
        }

        private void EmitPendingAfterTerminal()
        {
            int clear = TestPending();
            EmitPendingReason();
            EmitReturn();
            _emitter.PatchJump(clear, _emitter.Position);
        }
    }
}
```

Le statut du callback reste dans le registre de retour : les registres de retour et scratch ne sont pas alloués à des valeurs vivantes, et les rechargements ci-dessus ne les écrasent pas. Une ancienne copie aller-retour via `Frame.CallbackStatus` a donc été retirée du code proposé.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Links.cs`

Référence : les terminaux `LinkBlock` de Dynarmic, avec l’adaptation aux tables propres à chaque instance décrite plus haut. Une cible absente ou ne correspondant plus à la clé calculée retourne au dispatcher. Un lien valide saute directement au bloc suivant, sans appel managé et sans nouveau prologue.

Les champs `MissLinks` et `MissSlot` identifient la transition à installer après un défaut de lien. Ils ne sont écrits que sur le chemin de défaut, pas sur chaque saut réussi. Le binding source reste possédé jusqu’au retour natif, même s’il a été retiré pendant un callback.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitTerminal()
        {
            Location[] values = _plan.TerminalInputs;
            if (_block.Terminal.Condition.IsNone)
            {
                EmitTerminalPath(values.AsSpan(0, 3), LinkConstants.Taken);
                return;
            }
            X64.Register condition = ReadGeneral(values[0], X64.Register.Rax);
            _emitter.Test(condition, condition, X64.Width.Dword);
            int notTaken = _emitter.ReserveJump(X64.Condition.Zero);
            EmitTerminalPath(values.AsSpan(1, 3), LinkConstants.Taken);
            _emitter.PatchJump(notTaken, _emitter.Position);
            EmitTerminalPath(values.AsSpan(4, 3), LinkConstants.NotTaken);
        }

        private void EmitTerminalPath(ReadOnlySpan<Location> key, int slot)
        {
            StoreKeyValue(FrameOffsets.Pc, key[0]);
            StoreKeyValue(FrameOffsets.Mode, key[1]);
            StoreKeyValue(FrameOffsets.Variant, key[2]);
            EmitCharge(_block.Terminal.Cycles);
            EmitPendingAfterTerminal();
            if (_block.Terminal.Reason != Exit.Dispatch)
            {
                StoreReason(_block.Terminal.Reason);
                EmitReturn();
                return;
            }
            EmitTailLink(slot);
        }

        private void StoreKeyValue(int frameOffset, Location value)
        {
            X64.Register source = ReadGeneral(value, X64.Register.Rax);
            _emitter.Store(source, Context, frameOffset, X64.Width.Qword);
        }

        private void EmitTailLink(int slot)
        {
            if (!_identity.Options.DirectLinking)
            {
                _emitter.StoreImmediate(0, Context, FrameOffsets.MissLinks, X64.Width.Qword);
                StoreReason(Exit.Dispatch);
                EmitReturn();
                return;
            }

            int offset = checked(slot * LinkOffsets.Stride);
            var missing = new List<int>();
            _emitter.Load(Context, FrameOffsets.CurrentLinks, AddressScratch, X64.Width.Qword);
            _emitter.Load(AddressScratch, checked(offset + LinkOffsets.Entry),
                X64.Register.Rax, X64.Width.Qword);
            _emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Qword);
            missing.Add(_emitter.ReserveJump(X64.Condition.Zero));
            CompareLinkField(checked(offset + LinkOffsets.Pc), FrameOffsets.Pc, missing);
            CompareLinkField(checked(offset + LinkOffsets.Mode), FrameOffsets.Mode, missing);
            CompareLinkField(checked(offset + LinkOffsets.Variant), FrameOffsets.Variant, missing);
            _emitter.Load(AddressScratch, checked(offset + LinkOffsets.Links),
                X64.Register.Rcx, X64.Width.Qword);
            _emitter.Store(X64.Register.Rcx, Context, FrameOffsets.CurrentLinks, X64.Width.Qword);
            _emitter.JumpRegister(X64.Register.Rax);

            int missOffset = _emitter.Position;
            foreach (int patch in missing)
                _emitter.PatchJump(patch, missOffset);
            _emitter.Load(Context, FrameOffsets.CurrentLinks, X64.Register.Rcx, X64.Width.Qword);
            _emitter.Store(X64.Register.Rcx, Context, FrameOffsets.MissLinks, X64.Width.Qword);
            _emitter.StoreImmediate(slot, Context, FrameOffsets.MissSlot, X64.Width.Dword);
            StoreReason(Exit.Dispatch);
            EmitReturn();
        }

        private void CompareLinkField(int slotOffset, int frameOffset, List<int> missing)
        {
            _emitter.Load(Context, frameOffset, X64.Register.Rcx, X64.Width.Qword);
            _emitter.BinaryLoad(X64.Arithmetic.Compare, AddressScratch, slotOffset,
                X64.Register.Rcx, X64.Width.Qword);
            missing.Add(_emitter.ReserveJump(X64.Condition.NotZero));
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Memory.Lookup.cs`

Référence : gardes et recherche de page d’`ARMeilleure/Instructions/InstEmitMemoryHelper.cs`. Les niveaux radix suivent le contrat `MemoryLayout` précédent. Le chemin direct ne peut accéder qu’à la RAM déclarée ; un défaut retourne au chemin lent, sans attraper une violation d’accès hôte après coup.

La recherche conserve les registres alloués aux valeurs SSA. Elle utilise seulement RAX, RCX, RDX et R11 ; les valeurs vectorielles préparées avant la recherche restent intactes. À la sortie directe, R11 contient l’adresse hôte exacte, pas l’adresse du descripteur.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitMemoryLookup(Access access, Location address, bool write, List<int> slow)
        {
            if (_canRequestDeferred)
            {
                _emitter.TestMemoryImmediate((int)PendingExit.Deadline, Context,
                    FrameOffsets.Pending, X64.Width.Dword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }
            MemoryLayout layout = FindMemoryLayout(access.Space, out int spaceIndex);
            X64.Register guest = ReadGeneral(address, X64.Register.Rax);
            if (guest != X64.Register.Rax)
                _emitter.Move(guest, X64.Register.Rax, Width(address.Type));

            if (layout.AddressBits < MemoryConstants.AddressBits)
            {
                _emitter.Move(X64.Register.Rax, X64.Register.Rcx, X64.Width.Qword);
                _emitter.Shift(X64.Shift.Right, checked((byte)layout.AddressBits),
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Test(X64.Register.Rcx, X64.Register.Rcx, X64.Width.Qword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }
            if (access.Alignment != 1)
            {
                _emitter.TestImmediate(access.Alignment - 1, X64.Register.Rax, X64.Width.Qword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }

            _emitter.Move(X64.Register.Rax, X64.Register.Rdx, X64.Width.Qword);
            _emitter.BinaryImmediate(X64.Arithmetic.And, checked((int)layout.PageMask),
                X64.Register.Rdx, X64.Width.Qword);
            _emitter.BinaryImmediate(X64.Arithmetic.Compare,
                checked((int)layout.PageBytes - access.Bytes), X64.Register.Rdx, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Above));

            _emitter.Load(Context, FrameOffsets.MemorySpaces, AddressScratch, X64.Width.Qword);
            _emitter.Load(AddressScratch, checked(spaceIndex * sizeof(ulong)),
                AddressScratch, X64.Width.Qword);
            _emitter.Test(AddressScratch, AddressScratch, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Zero));

            if (layout.Flat)
            {
                PageIndex(layout.PageShift);
                _emitter.Shift(X64.Shift.Left, MemoryConstants.DescriptorShift,
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rcx, AddressScratch, X64.Width.Qword);
            }
            else
            {
                for (int level = layout.Levels - 1; level > 0; level--)
                {
                    PageIndex(layout.PageShift + level * MemoryConstants.RadixBits);
                    _emitter.BinaryImmediate(X64.Arithmetic.And, checked((int)MemoryConstants.RadixMask),
                        X64.Register.Rcx, X64.Width.Qword);
                    _emitter.LoadIndexed(AddressScratch, X64.Register.Rcx, MemoryConstants.X64PointerScale,
                        0, AddressScratch, X64.Width.Qword);
                    _emitter.Test(AddressScratch, AddressScratch, X64.Width.Qword);
                    slow.Add(_emitter.ReserveJump(X64.Condition.Zero));
                }
                PageIndex(layout.PageShift);
                _emitter.BinaryImmediate(X64.Arithmetic.And, checked((int)MemoryConstants.RadixMask),
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Shift(X64.Shift.Left, MemoryConstants.DescriptorShift,
                    X64.Register.Rcx, X64.Width.Qword);
                _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rcx, AddressScratch, X64.Width.Qword);
            }

            _emitter.Load(AddressScratch, MemoryConstants.FlagsOffset, X64.Register.Rcx, X64.Width.Dword);
            _emitter.TestImmediate((int)(write ? PageFlags.Write : PageFlags.Read),
                X64.Register.Rcx, X64.Width.Dword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Zero));
            if (write)
            {
                _emitter.TestImmediate((int)PageFlags.Observed, X64.Register.Rcx, X64.Width.Dword);
                slow.Add(_emitter.ReserveJump(X64.Condition.NotZero));
            }
            _emitter.Load(AddressScratch, MemoryConstants.ValidBytesOffset, X64.Register.Rcx, X64.Width.Dword);
            _emitter.BinaryImmediate(X64.Arithmetic.Subtract, access.Bytes, X64.Register.Rcx, X64.Width.Dword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Carry));
            _emitter.Binary(X64.Arithmetic.Compare, X64.Register.Rdx, X64.Register.Rcx, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Carry));
            _emitter.Load(AddressScratch, MemoryConstants.HostOffset, AddressScratch, X64.Width.Qword);
            _emitter.Test(AddressScratch, AddressScratch, X64.Width.Qword);
            slow.Add(_emitter.ReserveJump(X64.Condition.Zero));
            _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rdx, AddressScratch, X64.Width.Qword);
        }

        private void PageIndex(int shift)
        {
            _emitter.Move(X64.Register.Rax, X64.Register.Rcx, X64.Width.Qword);
            _emitter.Shift(X64.Shift.Right, checked((byte)shift), X64.Register.Rcx, X64.Width.Qword);
        }

        private MemoryLayout FindMemoryLayout(ulong space, out int index)
        {
            ReadOnlySpan<MemoryLayout> layouts = _identity.MemoryLayouts;
            for (int candidate = 0; candidate < layouts.Length; candidate++)
            {
                if (layouts[candidate].Space == space)
                {
                    index = candidate;
                    return layouts[candidate];
                }
            }
            throw new ArgumentException(IrErrors.Access);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Memory.Data.cs`

Le contrat d’ordre des octets porte sur la valeur complète du transfert. Pour V128, `Low` contient les 64 bits de poids faible ; un transfert big-endian de 16 octets inverse donc aussi l’ordre des deux moitiés. Un frontend dont l’ISA impose un autre ordre de lanes doit l’exprimer dans sa traduction, sans faire varier silencieusement ce contrat commun.

L’extension signée des lectures courtes intervient après la conversion d’ordre des octets. Les écritures big-endian utilisent des scratchs : elles ne modifient pas le registre SSA de la valeur stockée.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private static X64.Width MemoryWidth(int bytes) => bytes switch
        {
            sizeof(byte) => X64.Width.Byte,
            sizeof(ushort) => X64.Width.Word,
            sizeof(uint) => X64.Width.Dword,
            sizeof(ulong) => X64.Width.Qword,
            _ => throw new ArgumentException(IrErrors.Access)
        };

        private void EmitFastRead(Access access, Location result)
        {
            if (Integer(result.Type))
            {
                ReadMemoryInteger(access);
                WriteGeneral(result, X64.Register.Rax);
            }
            else if (access.Order == ByteOrder.Little)
            {
                LoadVector(result.Type, AddressScratch, 0, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else if (result.Type == IrType.V128)
            {
                _emitter.Load(AddressScratch, 0, X64.Register.Rax, X64.Width.Qword);
                _emitter.Load(AddressScratch, sizeof(ulong), X64.Register.Rcx, X64.Width.Qword);
                _emitter.SwapBytes(X64.Register.Rax, X64.Width.Qword);
                _emitter.SwapBytes(X64.Register.Rcx, X64.Width.Qword);
                _emitter.Store(X64.Register.Rcx, Context, FrameOffsets.Result, X64.Width.Qword);
                _emitter.Store(X64.Register.Rax, Context,
                    checked(FrameOffsets.Result + sizeof(ulong)), X64.Width.Qword);
                _emitter.LoadVector128(Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else
            {
                ReadMemoryInteger(access);
                _emitter.MoveGeneralToScalar(X64.Register.Rax, VectorScratch, MemoryWidth(access.Bytes));
                WriteVector(result, VectorScratch);
            }
        }

        private void ReadMemoryInteger(Access access)
        {
            X64.Width width = MemoryWidth(access.Bytes);
            if (access.Bytes < sizeof(uint))
                _emitter.LoadExtend(AddressScratch, 0, X64.Register.Rax, width, X64.Width.Dword, signed: false);
            else
                _emitter.Load(AddressScratch, 0, X64.Register.Rax, width);
            if (access.Order == ByteOrder.Big)
                SwapMemoryInteger(access.Bytes);
            if (access.SignExtend)
                _emitter.MoveExtend(X64.Register.Rax, X64.Register.Rax,
                    width, X64.Width.Dword, signed: true);
        }

        private void SwapMemoryInteger(int bytes)
        {
            if (bytes == sizeof(ushort))
                _emitter.SwapWordBytes(X64.Register.Rax);
            else if (bytes >= sizeof(uint))
                _emitter.SwapBytes(X64.Register.Rax, MemoryWidth(bytes));
        }

        private void EmitFastWrite(Access access, Location value, int preparedVector)
        {
            if (Integer(value.Type))
            {
                X64.Register source = ReadGeneral(value, X64.Register.Rax);
                if (access.Order == ByteOrder.Big && access.Bytes > sizeof(byte))
                {
                    if (source != X64.Register.Rax)
                        _emitter.Move(source, X64.Register.Rax, Width(value.Type));
                    SwapMemoryInteger(access.Bytes);
                    source = X64.Register.Rax;
                }
                _emitter.Store(source, AddressScratch, 0, MemoryWidth(access.Bytes));
                return;
            }
            if (access.Order == ByteOrder.Little)
            {
                StoreVector(value.Type, preparedVector, AddressScratch, 0);
                return;
            }
            if (value.Type != IrType.V128)
            {
                _emitter.MoveScalarToGeneral(preparedVector, X64.Register.Rax, MemoryWidth(access.Bytes));
                SwapMemoryInteger(access.Bytes);
                _emitter.Store(X64.Register.Rax, AddressScratch, 0, MemoryWidth(access.Bytes));
                return;
            }

            _emitter.StoreVector128(preparedVector, Context, FrameOffsets.Result);
            _emitter.Load(Context, FrameOffsets.Result, X64.Register.Rax, X64.Width.Qword);
            _emitter.Load(Context, checked(FrameOffsets.Result + sizeof(ulong)),
                X64.Register.Rcx, X64.Width.Qword);
            _emitter.SwapBytes(X64.Register.Rax, X64.Width.Qword);
            _emitter.SwapBytes(X64.Register.Rcx, X64.Width.Qword);
            _emitter.Store(X64.Register.Rcx, AddressScratch, 0, X64.Width.Qword);
            _emitter.Store(X64.Register.Rax, AddressScratch, sizeof(ulong), X64.Width.Qword);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Memory.cs`

Les chemins direct et lent rejoignent le même emplacement SSA. Le chemin lent utilise les opérandes d’origine, qui restent valides : la recherche de page ne modifie aucun registre alloué. Une constante vectorielle à stocker est matérialisée avant cette recherche, pour ne pas écraser ensuite le scratch contenant l’adresse hôte.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            int? directEnd = null;
            var slow = new List<int>();
            if (_identity.Options.FastMemory)
            {
                int preparedVector = AllocationConstants.NoRegister;
                if (write && !Integer(allocation.Inputs[1].Type))
                    preparedVector = ReadVector(allocation.Inputs[1], VectorScratch);
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1], preparedVector);
                else
                    EmitFastRead(access, allocation.Result);
                directEnd = _emitter.ReserveJump();
            }

            int slowOffset = _emitter.Position;
            foreach (int patch in slow)
                _emitter.PatchJump(patch, slowOffset);
            EmitArguments(allocation.Inputs);
            _emitter.StoreImmediate(node.Auxiliary, Context, FrameOffsets.AccessId, X64.Width.Dword);
            EmitNativeCallback(write ? CallbackSlots.WriteMemory : CallbackSlots.ReadMemory,
                allocation.AcrossCall, checked((uint)node.Immediate));
            if (!write)
                EmitCallbackValue(allocation.Result);
            if (directEnd is int end)
                _emitter.PatchJump(end, _emitter.Position);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs`

Le switch est exécuté une fois par opération IR pendant la compilation. Le bloc natif résultant contient les opérations émises, les gardes et les appels explicites décrits ci-dessus ; il n’appelle pas ce switch pendant l’émulation. Les corps restent dans la frame créée par le trampoline.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private bool _compiled;

        internal Native.MachineImage Compile()
        {
            ObjectDisposedException.ThrowIf(_compiled, this);
            _compiled = true;
            EmitEntryGuard();
            for (int index = 0; index < _block.Instructions.Length; index++)
            {
                _instructionIndex = index;
                Instruction node = _block.Instructions[index];
                InstructionAllocation allocation = _plan.Instructions[index];
                EmitTransfers(allocation.Before);
                EmitInstruction(node, allocation);
            }
            EmitTerminal();
            byte[] bytes = _emitter.ToArray();
            var unwind = new Native.UnwindDefinition(
                Native.EntryLayout.For(_identity.Target), Native.CodeShape.Body,
                bytes.Length, 0, []);
            return new Native.MachineImage(_identity.Target, bytes, 0, _fixups.ToArray(), unwind);
        }

        private void EmitInstruction(Instruction node, InstructionAllocation allocation)
        {
            Location[] values = allocation.Inputs;
            Location result = allocation.Result;
            switch (node.Op)
            {
                case IrOp.Constant:
                    break;
                case IrOp.Copy:
                    EmitCopy(values[0], result);
                    break;
                case IrOp.LoadState:
                    EmitStateLoad(node.Offset, result);
                    break;
                case IrOp.StoreState:
                    EmitStateStore(node.Offset, values[0]);
                    break;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    EmitIntegerBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.Not:
                case IrOp.Negate:
                    EmitIntegerUnary(node.Op, values[0], result);
                    break;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    EmitIntegerComparison(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    EmitIntegerShift(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    EmitIntegerConversion(node.Op, values[0], result);
                    break;
                case IrOp.Bitcast:
                    EmitBitcast(values[0], result);
                    break;
                case IrOp.Select:
                    EmitSelect(values[0], values[1], values[2], result);
                    break;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                case IrOp.VectorAddF32:
                case IrOp.VectorMultiplyF32:
                    EmitVectorBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.FloatSqrt:
                    EmitFloatSqrt(values[0], result);
                    break;
                case IrOp.ReadMemory:
                case IrOp.WriteMemory:
                    EmitMemory(node, allocation);
                    break;
                case IrOp.Call:
                    EmitUserCall(node, allocation);
                    break;
                case IrOp.Checkpoint:
                    EmitCheckpoint(node);
                    break;
                default:
                    throw new ArgumentException(IrErrors.Operation);
            }
        }
    }
}
```

Cette étape décrit la génération x64 de toutes les opérations de l’IR actuel. Elle n’est pas présentée comme compilée ni exécutée. Le pilote, les thunks et la possession des mappings doivent encore être raccordés dans la suite du document avant de disposer d’un moteur complet.


## 9. Traduction native ARM64

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Values.cs`

La séparation usages/emplacements suit l’allocation déjà calculée, comme Dynarmic `backend/arm64/reg_alloc.cpp`. Les registres X27/X28 sont réservés au trampoline ; X16/X17 et V0/V1 sont des temporaires exclus du pool. Les grands offsets d’état et de spill utilisent une adresse temporaire, sans réduire la taille d’état admissible à l’immédiat d’un LDR.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private const Arm64.Register Context = Arm64.Register.X28;
        private const Arm64.Register Homes = Arm64.Register.X27;
        private const Arm64.Register AddressScratch = Arm64.Register.X16;
        private const Arm64.Register StateScratch = Arm64.Register.X17;
        private const int VectorScratch = 0;
        private const int SecondVectorScratch = 1;
        private readonly CodeIdentity _identity;
        private readonly IrBlock _block;
        private readonly RegisterPlan _plan;
        private readonly Arm64.Emitter _emitter = new();
        private readonly List<Native.Relocation> _fixups = [];
        private readonly bool _hasCallbacks;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;

        internal Arm64BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.Arm64)
                throw new ArgumentException(Native.AbiErrors.Platform);
            _identity = identity;
            IrBlock block = identity.CreateCompilationBlock();
            _block = identity.Options.Optimize ? Optimize(block) : block;
            _plan = new RegisterAllocator(_block, identity.Target).Build();
            _checkpointPc = _block.Key.Pc;
            _hasCallbacks = _block.Instructions.Any(node => node.IsBarrier);
            _callbackLimits = new uint[_block.Instructions.Length];
            uint limit = _block.Terminal.Cycles;
            for (int position = _block.Instructions.Length - 1; position >= 0; position--)
            {
                _callbackLimits[position] = limit;
                if (_block.Instructions[position].Op == IrOp.Checkpoint)
                    limit = checked((uint)_block.Instructions[position].High);
            }
        }

        private static bool Wide(IrType type) => type switch
        {
            IrType.I32 => false,
            IrType.I64 => true,
            _ => throw new ArgumentException(IrErrors.Type)
        };
        private static int Bytes(IrType type) => type switch
        {
            IrType.I32 or IrType.F32 => sizeof(uint),
            IrType.I64 or IrType.F64 => sizeof(ulong),
            IrType.V128 => AllocationConstants.SlotBytes,
            _ => throw new ArgumentException(IrErrors.Type)
        };

        private Arm64.Register MemoryBase(Arm64.Register origin, int offset, int bytes, out int encodedOffset)
        {
            if ((offset >= 0 && offset % bytes == 0 &&
                 offset / bytes <= Arm64.JitEncoding.ScalarMemoryImmediate) ||
                offset is >= Arm64.JitEncoding.SignedMemoryMinimum and <= Arm64.JitEncoding.SignedMemoryMaximum)
            {
                encodedOffset = offset;
                return origin;
            }
            if (origin == AddressScratch)
                throw new ArgumentException(IrErrors.Allocation);
            _emitter.MoveImmediate(unchecked((ulong)(long)offset), AddressScratch);
            _emitter.Add(origin, AddressScratch, AddressScratch);
            encodedOffset = 0;
            return AddressScratch;
        }

        private void LoadGeneral(Arm64.Register origin, int offset, Arm64.Register destination, int bytes)
        {
            Arm64.Register pointer = MemoryBase(origin, offset, bytes, out int displacement);
            _emitter.Load(pointer, displacement, destination, bytes);
        }
        private void StoreGeneral(Arm64.Register source, Arm64.Register origin, int offset, int bytes)
        {
            if (source == AddressScratch)
                throw new ArgumentException(IrErrors.Allocation);
            Arm64.Register pointer = MemoryBase(origin, offset, bytes, out int displacement);
            _emitter.Store(source, pointer, displacement, bytes);
        }
        private void LoadVector(Arm64.Register origin, int offset, int destination, IrType type)
        {
            Arm64.Register pointer = MemoryBase(origin, offset, Bytes(type), out int displacement);
            switch (type)
            {
                case IrType.F32: _emitter.LoadSingle(pointer, displacement, destination); break;
                case IrType.F64: _emitter.LoadDouble(pointer, displacement, destination); break;
                case IrType.V128: _emitter.LoadVector128(pointer, displacement, destination); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }
        private void StoreVector(int source, Arm64.Register origin, int offset, IrType type)
        {
            Arm64.Register pointer = MemoryBase(origin, offset, Bytes(type), out int displacement);
            switch (type)
            {
                case IrType.F32: _emitter.StoreSingle(source, pointer, displacement); break;
                case IrType.F64: _emitter.StoreDouble(source, pointer, displacement); break;
                case IrType.V128: _emitter.StoreVector128(source, pointer, displacement); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }

        private Arm64.Register ReadGeneral(Location location, Arm64.Register scratch)
        {
            bool wide = Wide(location.Type);
            switch (location.Kind)
            {
                case LocationKind.Register: return (Arm64.Register)location.Register;
                case LocationKind.Constant:
                    _emitter.MoveImmediate(wide ? location.Low : unchecked((uint)location.Low), scratch, wide);
                    return scratch;
                case LocationKind.Home:
                    LoadGeneral(Homes, location.HomeOffset, scratch, Bytes(location.Type));
                    return scratch;
                default: throw new ArgumentException(IrErrors.Allocation);
            }
        }
        private void WriteGeneral(Location location, Arm64.Register source)
        {
            if (location.Kind == LocationKind.Register)
            {
                if ((Arm64.Register)location.Register != source)
                    _emitter.Move(source, (Arm64.Register)location.Register, Wide(location.Type));
            }
            else if (location.Kind == LocationKind.Home)
                StoreGeneral(source, Homes, location.HomeOffset, Bytes(location.Type));
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private int ReadVector(Location location, int scratch)
        {
            if (location.Kind == LocationKind.Register)
                return location.Register;
            if (location.Kind == LocationKind.Home)
                LoadVector(Homes, location.HomeOffset, scratch, location.Type);
            else if (location.Kind == LocationKind.Constant)
            {
                _emitter.MoveImmediate(location.Low, Arm64.Register.X0);
                StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.Result, sizeof(ulong));
                _emitter.MoveImmediate(location.High, Arm64.Register.X0);
                StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.Result + sizeof(ulong), sizeof(ulong));
                LoadVector(Context, FrameOffsets.Result, scratch, location.Type);
            }
            else
                throw new ArgumentException(IrErrors.Allocation);
            return scratch;
        }
        private void WriteVector(Location location, int source)
        {
            if (location.Kind == LocationKind.Register)
            {
                if (location.Register != source)
                    _emitter.MoveVector128(source, location.Register);
            }
            else if (location.Kind == LocationKind.Home)
                StoreVector(source, Homes, location.HomeOffset, location.Type);
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private void EmitTransfers(ReadOnlySpan<RegisterTransfer> transfers)
        {
            foreach (RegisterTransfer transfer in transfers)
            {
                Location value = transfer.Location;
                bool restore = transfer.Kind == TransferKind.Reload;
                if (value.IsVector)
                {
                    if (restore) LoadVector(Homes, value.HomeOffset, value.Register, value.Type);
                    else StoreVector(value.Register, Homes, value.HomeOffset, value.Type);
                }
                else
                {
                    if (restore) LoadGeneral(Homes, value.HomeOffset, (Arm64.Register)value.Register, Bytes(value.Type));
                    else StoreGeneral((Arm64.Register)value.Register, Homes, value.HomeOffset, Bytes(value.Type));
                }
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Integer.cs`

Les opérateurs entiers utilisent directement les formes à trois registres du backend ARM64, comme les émissions entières de Dynarmic. Le calcul du plan reste commun ; aucun switch de décodage n’est rappelé pendant l’exécution du bloc.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitIntegerBinary(IrOp operation, Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X2;
            bool wide = Wide(left.Type);
            switch (operation)
            {
                case IrOp.Add: _emitter.Add(a, b, destination, wide); break;
                case IrOp.Subtract: _emitter.Subtract(a, b, destination, wide); break;
                case IrOp.Multiply: _emitter.Multiply(a, b, destination, wide); break;
                case IrOp.And: _emitter.And(a, b, destination, wide); break;
                case IrOp.Or: _emitter.Or(a, b, destination, wide); break;
                case IrOp.Xor: _emitter.Xor(a, b, destination, wide); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteGeneral(result, destination);
        }

        private void EmitIntegerUnary(IrOp operation, Location source, Location result)
        {
            Arm64.Register value = ReadGeneral(source, Arm64.Register.X0);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X1;
            if (operation == IrOp.Not)
                _emitter.Complement(value, destination, Wide(source.Type));
            else if (operation == IrOp.Negate)
                _emitter.Subtract(Arm64.Register.Zero, value, destination, Wide(source.Type));
            else
                throw new ArgumentException(IrErrors.Operation);
            WriteGeneral(result, destination);
        }

        private void EmitIntegerShift(IrOp operation, Location source, Location count, Location result)
        {
            Arm64.Register value = ReadGeneral(source, Arm64.Register.X0);
            Arm64.Register shift = ReadGeneral(count, Arm64.Register.X1);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X2;
            bool wide = Wide(source.Type);
            switch (operation)
            {
                case IrOp.ShiftLeft: _emitter.ShiftLeftVariable(value, shift, destination, wide); break;
                case IrOp.ShiftRight: _emitter.ShiftRightVariable(value, shift, destination, wide); break;
                case IrOp.ShiftArithmetic: _emitter.ShiftArithmeticVariable(value, shift, destination, wide); break;
                case IrOp.RotateRight: _emitter.RotateRightVariable(value, shift, destination, wide); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteGeneral(result, destination);
        }

        private void EmitIntegerComparison(IrOp operation, Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            _emitter.Compare(a, b, Wide(left.Type));
            Arm64.Condition condition = operation switch
            {
                IrOp.Equal => Arm64.Condition.Equal,
                IrOp.LessSigned => Arm64.Condition.Less,
                IrOp.LessUnsigned => Arm64.Condition.NoCarry,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X0;
            _emitter.SetCondition(condition, destination);
            WriteGeneral(result, destination);
        }

        private void EmitSelect(Location condition, Location whenTrue, Location whenFalse, Location result)
        {
            if (!whenTrue.IsVector)
            {
                Arm64.Register guard = ReadGeneral(condition, Arm64.Register.X2);
                Arm64.Register a = ReadGeneral(whenTrue, Arm64.Register.X0);
                Arm64.Register b = ReadGeneral(whenFalse, Arm64.Register.X1);
                _emitter.Compare(guard, Arm64.Register.Zero, wide: false);
                Arm64.Register destination = result.Kind == LocationKind.Register
                    ? (Arm64.Register)result.Register : Arm64.Register.X0;
                _emitter.Select(a, b, destination, Arm64.Condition.NotEqual, Wide(whenTrue.Type));
                WriteGeneral(result, destination);
                return;
            }
            Arm64.Register test = ReadGeneral(condition, Arm64.Register.X0);
            _emitter.Compare(test, Arm64.Register.Zero, wide: false);
            var otherwise = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            _emitter.Jump(otherwise, Arm64.Condition.Equal);
            WriteVector(result, ReadVector(whenTrue, VectorScratch));
            _emitter.Jump(done);
            _emitter.Mark(otherwise);
            WriteVector(result, ReadVector(whenFalse, VectorScratch));
            _emitter.Mark(done);
        }

        private void EmitConversion(IrOp operation, Location source, Location result)
        {
            if (operation == IrOp.Bitcast && source.IsVector == result.IsVector)
            {
                EmitCopy(source, result);
                return;
            }
            if (operation == IrOp.Bitcast && source.IsVector)
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.MoveScalarToGeneral(value, Arm64.Register.X0, Wide(result.Type));
                WriteGeneral(result, Arm64.Register.X0);
                return;
            }
            Arm64.Register input = ReadGeneral(source, Arm64.Register.X0);
            if (operation == IrOp.Bitcast)
            {
                _emitter.MoveGeneralToScalar(input, VectorScratch, result.Type == IrType.F64);
                WriteVector(result, VectorScratch);
                return;
            }
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X1;
            if (operation == IrOp.SignExtend)
            {
                _emitter.ShiftLeft(input, sizeof(uint) * 8, destination, wide: true);
                _emitter.ShiftRight(destination, sizeof(uint) * 8, destination, wide: true, arithmetic: true);
            }
            else if (operation is IrOp.ZeroExtend or IrOp.Truncate)
                _emitter.Move(input, destination, wide: false);
            else
                throw new ArgumentException(IrErrors.Operation);
            WriteGeneral(result, destination);
        }
    }
}
```

Les comparaisons produisent toujours un I32 valant zéro ou un. L’extension signée reconstruit les 32 bits de signe avec les opérations natives ; les bitcasts passent les bits entre registres, sans conversion flottante ni helper.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Vector.cs`

Les opérations utilisent les formes scalar/SIMD déjà présentes dans l’émetteur commun, complétées d’après Oaknut. Les valeurs flottantes constantes restent des bits ; elles ne sont pas recalculées avec l’arrondi de la machine qui compile le bloc. Aucune fusion FMA implicite ne modifie les opérations demandées par le frontend.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitCopy(Location source, Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (source.IsVector)
                WriteVector(result, ReadVector(source, VectorScratch));
            else
                WriteGeneral(result, ReadGeneral(source, Arm64.Register.X0));
        }

        private void EmitVectorBinary(IrOp operation, Location left, Location right, Location result)
        {
            int a = ReadVector(left, VectorScratch);
            int b = ReadVector(right, SecondVectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            switch (operation)
            {
                case IrOp.VectorAnd: _emitter.AndVector128(a, b, destination); break;
                case IrOp.VectorOr: _emitter.OrVector128(a, b, destination); break;
                case IrOp.VectorXor: _emitter.XorVector128(a, b, destination); break;
                case IrOp.VectorAddF32: _emitter.AddPackedSingle(a, b, destination); break;
                case IrOp.VectorMultiplyF32: _emitter.MultiplyPackedSingle(a, b, destination); break;
                case IrOp.FloatAdd when left.Type == IrType.F32: _emitter.AddSingle(a, b, destination); break;
                case IrOp.FloatSubtract when left.Type == IrType.F32: _emitter.SubtractSingle(a, b, destination); break;
                case IrOp.FloatMultiply when left.Type == IrType.F32: _emitter.MultiplySingle(a, b, destination); break;
                case IrOp.FloatDivide when left.Type == IrType.F32: _emitter.DivideSingle(a, b, destination); break;
                case IrOp.FloatAdd: _emitter.AddDouble(a, b, destination); break;
                case IrOp.FloatSubtract: _emitter.SubtractDouble(a, b, destination); break;
                case IrOp.FloatMultiply: _emitter.MultiplyDouble(a, b, destination); break;
                case IrOp.FloatDivide: _emitter.DivideDouble(a, b, destination); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteVector(result, destination);
        }

        private void EmitFloatSqrt(Location source, Location result)
        {
            int value = ReadVector(source, VectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            if (source.Type == IrType.F32)
                _emitter.SqrtSingle(value, destination);
            else
                _emitter.SqrtDouble(value, destination);
            WriteVector(result, destination);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.State.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitStateLoad(int offset, Location result)
        {
            LoadGeneral(Context, FrameOffsets.State, StateScratch, IntPtr.Size);
            if (result.IsVector)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(StateScratch, offset, destination, result.Type);
                WriteVector(result, destination);
            }
            else
            {
                Arm64.Register destination = result.Kind == LocationKind.Register
                    ? (Arm64.Register)result.Register : Arm64.Register.X0;
                LoadGeneral(StateScratch, offset, destination, Bytes(result.Type));
                WriteGeneral(result, destination);
            }
        }

        private void EmitStateStore(int offset, Location source)
        {
            if (source.IsVector)
            {
                int value = ReadVector(source, VectorScratch);
                LoadGeneral(Context, FrameOffsets.State, StateScratch, IntPtr.Size);
                StoreVector(value, StateScratch, offset, source.Type);
            }
            else
            {
                Arm64.Register value = ReadGeneral(source, Arm64.Register.X0);
                LoadGeneral(Context, FrameOffsets.State, StateScratch, IntPtr.Size);
                StoreGeneral(value, StateScratch, offset, Bytes(source.Type));
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Control.cs`

Même contrat de frontières et de cycles que le backend x64. Le code ci-dessous émet les contrôles ; il ne les déporte pas dans un helper managé à chaque instruction. Les checkpoints sans sortie potentielle restent des métadonnées.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private ulong _checkpointPc;
        private uint _checkpointCycles;
        private bool _canRequestDeferred;

        private void StoreFrame64(int offset, ulong value)
        {
            _emitter.MoveImmediate(value, Arm64.Register.X1);
            StoreGeneral(Arm64.Register.X1, Context, offset, sizeof(ulong));
        }
        private void StoreFrame32(int offset, uint value)
        {
            _emitter.MoveImmediate(value, Arm64.Register.X1, wide: false);
            StoreGeneral(Arm64.Register.X1, Context, offset, sizeof(uint));
        }
        private void StoreKey(ulong pc)
        {
            StoreFrame64(FrameOffsets.Pc, pc);
            StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
            StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
        }
        private void StoreReason(Exit reason) => StoreFrame32(FrameOffsets.Reason, (uint)reason);
        private void EmitReturn()
        {
            LoadGeneral(Context, FrameOffsets.ReturnAddress, AddressScratch, IntPtr.Size);
            _emitter.JumpRegister(AddressScratch);
        }
        private void EmitEntryGuard()
        {
            if (_hasCallbacks)
                StoreGeneral(Arm64.Register.Zero, Context, FrameOffsets.DynamicCycles, sizeof(ulong));
            EmitPendingExit(_block.Key.Pc, 0);
            LoadGeneral(Context, FrameOffsets.RemainingCycles, Arm64.Register.X0, sizeof(ulong));
            _emitter.MoveImmediate(_block.Terminal.Cycles, Arm64.Register.X1);
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.X1);
            var fits = _emitter.CreateLabel();
            _emitter.Jump(fits, Arm64.Condition.GreaterOrEqual);
            StoreKey(_block.Key.Pc);
            StoreReason(Exit.Budget);
            EmitReturn();
            _emitter.Mark(fits);
        }
        private void EmitCharge(uint baseCycles)
        {
            _emitter.MoveImmediate(baseCycles, Arm64.Register.X0);
            if (_hasCallbacks)
            {
                LoadGeneral(Context, FrameOffsets.DynamicCycles, Arm64.Register.X1, sizeof(ulong));
                _emitter.Add(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X0);
            }
            EmitChargeRegister();
        }
        private void EmitChargeCallback()
        {
            LoadGeneral(Context, FrameOffsets.CallbackCycles, Arm64.Register.X0, sizeof(uint));
            LoadGeneral(Context, FrameOffsets.DynamicCycles, Arm64.Register.X1, sizeof(ulong));
            _emitter.Add(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X0);
            EmitChargeRegister();
        }
        private void EmitChargeRegister()
        {
            LoadGeneral(Context, FrameOffsets.RemainingCycles, Arm64.Register.X1, sizeof(ulong));
            _emitter.Subtract(Arm64.Register.X1, Arm64.Register.X0, Arm64.Register.X1);
            StoreGeneral(Arm64.Register.X1, Context, FrameOffsets.RemainingCycles, sizeof(ulong));
            LoadGeneral(Context, FrameOffsets.ExecutedCycles, Arm64.Register.X1, sizeof(ulong));
            _emitter.Add(Arm64.Register.X1, Arm64.Register.X0, Arm64.Register.X1);
            StoreGeneral(Arm64.Register.X1, Context, FrameOffsets.ExecutedCycles, sizeof(ulong));
        }
        private void EmitCheckpoint(Instruction node)
        {
            uint cycles = checked((uint)node.High);
            if (_canRequestDeferred)
                EmitPendingExit(node.Immediate, cycles);
            _checkpointPc = node.Immediate;
            _checkpointCycles = cycles;
            _canRequestDeferred = false;
        }
        private void EmitFaultExit()
        {
            StoreKey(_checkpointPc);
            EmitChargeCallback();
            StoreReason(Exit.Fault);
            EmitReturn();
        }
        private Arm64.Emitter.Label JumpIfNoPending()
        {
            LoadGeneral(Context, FrameOffsets.Pending, Arm64.Register.X0, sizeof(uint));
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.Zero, wide: false);
            var clear = _emitter.CreateLabel();
            _emitter.Jump(clear, Arm64.Condition.Equal);
            return clear;
        }
        private void EmitPendingReason()
        {
            LoadGeneral(Context, FrameOffsets.Pending, Arm64.Register.X0, sizeof(uint));
            var done = _emitter.CreateLabel();
            EmitReasonBit(PendingExit.Stop, Exit.Stopped, done);
            EmitReasonBit(PendingExit.CodeChanged, Exit.CodeChanged, done);
            EmitReasonBit(PendingExit.Interrupt, Exit.Interrupt, done);
            StoreReason(Exit.Budget);
            _emitter.Mark(done);
        }
        private void EmitReasonBit(PendingExit bit, Exit reason, Arm64.Emitter.Label done)
        {
            _emitter.MoveImmediate((uint)bit, Arm64.Register.X1, wide: false);
            _emitter.And(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X2, wide: false);
            _emitter.Compare(Arm64.Register.X2, Arm64.Register.Zero, wide: false);
            var absent = _emitter.CreateLabel();
            _emitter.Jump(absent, Arm64.Condition.Equal);
            StoreReason(reason);
            _emitter.Jump(done);
            _emitter.Mark(absent);
        }
        private void EmitPendingExit(ulong pc, uint cycles)
        {
            var clear = JumpIfNoPending();
            StoreKey(pc);
            EmitCharge(cycles);
            EmitPendingReason();
            EmitReturn();
            _emitter.Mark(clear);
        }
        private void EmitPendingAfterTerminal()
        {
            var clear = JumpIfNoPending();
            EmitPendingReason();
            EmitReturn();
            _emitter.Mark(clear);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Calls.cs`

La classification commune des registres préservés distingue D8–D15 des vecteurs V128 complets. Le trampoline sauvegarde déjà les registres non volatils de l’appelant du moteur ; ce fichier ne sauvegarde que les valeurs SSA que l’appel au callback pourrait détruire.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitArguments(ReadOnlySpan<Location> arguments)
        {
            for (int index = 0; index < arguments.Length; index++)
            {
                Location argument = arguments[index];
                int offset = checked(index * AllocationConstants.SlotBytes);
                if (argument.IsVector)
                {
                    int value = ReadVector(argument, VectorScratch);
                    LoadGeneral(Context, FrameOffsets.Arguments, StateScratch, IntPtr.Size);
                    StoreGeneral(Arm64.Register.Zero, StateScratch, offset, sizeof(ulong));
                    StoreGeneral(Arm64.Register.Zero, StateScratch, checked(offset + sizeof(ulong)), sizeof(ulong));
                    StoreVector(value, StateScratch, offset, argument.Type);
                }
                else
                {
                    Arm64.Register value = ReadGeneral(argument, Arm64.Register.X0);
                    LoadGeneral(Context, FrameOffsets.Arguments, StateScratch, IntPtr.Size);
                    StoreGeneral(value, StateScratch, offset, sizeof(ulong));
                    StoreGeneral(Arm64.Register.Zero, StateScratch, checked(offset + sizeof(ulong)), sizeof(ulong));
                }
            }
            StoreFrame32(FrameOffsets.ArgumentCount, checked((uint)arguments.Length));
        }

        private void EmitCallRegisterSaves(ReadOnlySpan<Location> values, bool restore)
        {
            foreach (Location value in values)
            {
                if (!SaveAcrossCallback(_identity.Target.Abi, value))
                    continue;
                if (value.IsVector)
                {
                    if (restore) LoadVector(Homes, value.HomeOffset, value.Register, value.Type);
                    else StoreVector(value.Register, Homes, value.HomeOffset, value.Type);
                }
                else
                {
                    if (restore) LoadGeneral(Homes, value.HomeOffset, (Arm64.Register)value.Register, Bytes(value.Type));
                    else StoreGeneral((Arm64.Register)value.Register, Homes, value.HomeOffset, Bytes(value.Type));
                }
            }
        }

        private void EmitFloatingTransition(bool toHost)
        {
            if (toHost)
            {
                _emitter.ReadFpcr(Arm64.Register.X2);
                StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.GuestFpcr, sizeof(ulong));
                _emitter.ReadFpsr(Arm64.Register.X2);
                StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.GuestFpsr, sizeof(ulong));
            }
            LoadGeneral(Context, toHost ? FrameOffsets.HostFpcr : FrameOffsets.GuestFpcr,
                Arm64.Register.X2, sizeof(ulong));
            _emitter.WriteFpcr(Arm64.Register.X2);
            LoadGeneral(Context, toHost ? FrameOffsets.HostFpsr : FrameOffsets.GuestFpsr,
                Arm64.Register.X2, sizeof(ulong));
            _emitter.WriteFpsr(Arm64.Register.X2);
        }

        private void EmitNativeCallback(int slot, ReadOnlySpan<Location> acrossCall, uint cycleOffset)
        {
            if ((uint)slot >= CallbackSlots.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            EmitCallRegisterSaves(acrossCall, restore: false);
            StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            StoreFrame32(FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
            StoreFrame32(FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
            EmitFloatingTransition(toHost: true);
            _emitter.Move(Context, Arm64.Register.X0);
            LoadGeneral(Context, FrameOffsets.Arguments, Arm64.Register.X1, IntPtr.Size);
            LoadGeneral(Context, FrameOffsets.HelperTable, AddressScratch, IntPtr.Size);
            _emitter.Load(AddressScratch, checked(slot * IntPtr.Size), AddressScratch, IntPtr.Size);
            _emitter.CallRegister(AddressScratch);
            EmitFloatingTransition(toHost: false);
            EmitCallRegisterSaves(acrossCall, restore: true);
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.Zero, wide: false);
            var success = _emitter.CreateLabel();
            _emitter.Jump(success, Arm64.Condition.Equal);
            EmitFaultExit();
            _emitter.Mark(success);
            _canRequestDeferred = true;
        }

        private void EmitCallbackValue(Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (result.IsVector)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(Context, FrameOffsets.Result, destination, result.Type);
                WriteVector(result, destination);
            }
            else
            {
                Arm64.Register destination = result.Kind == LocationKind.Register
                    ? (Arm64.Register)result.Register : Arm64.Register.X0;
                LoadGeneral(Context, FrameOffsets.Result, destination, Bytes(result.Type));
                WriteGeneral(result, destination);
            }
        }

        private void EmitUserCall(Instruction node, InstructionAllocation allocation)
        {
            CallSite call = _block.Calls[node.Auxiliary];
            EmitArguments(allocation.Inputs);
            StoreFrame32(FrameOffsets.HelperId, checked((uint)call.Helper));
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }
    }
}
```

Le statut du thunk reste dans W0 jusqu’à sa comparaison. Les temporaires utilisés pour recharger l’environnement flottant et les spills ne l’écrasent pas. Une faute sort au point atteint ; une écriture réussie qui invalide le code termine l’instruction avant la sortie différée.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Links.cs`

Comme les terminaux `LinkBlock` de Dynarmic, une transition déjà installée effectue un saut natif. L’adaptation conserve les liens dans la table de l’instance, pour ne pas graver un pointeur d’état ou de RAM dans un corps partagé.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitTerminal()
        {
            Location[] values = _plan.TerminalInputs;
            if (_block.Terminal.Condition.IsNone)
            {
                EmitTerminalPath(values.AsSpan(0, 3), LinkConstants.Taken);
                return;
            }
            Arm64.Register condition = ReadGeneral(values[0], Arm64.Register.X0);
            _emitter.Compare(condition, Arm64.Register.Zero, wide: false);
            var notTaken = _emitter.CreateLabel();
            _emitter.Jump(notTaken, Arm64.Condition.Equal);
            EmitTerminalPath(values.AsSpan(1, 3), LinkConstants.Taken);
            _emitter.Mark(notTaken);
            EmitTerminalPath(values.AsSpan(4, 3), LinkConstants.NotTaken);
        }
        private void EmitTerminalPath(ReadOnlySpan<Location> key, int slot)
        {
            StoreKeyValue(FrameOffsets.Pc, key[0]);
            StoreKeyValue(FrameOffsets.Mode, key[1]);
            StoreKeyValue(FrameOffsets.Variant, key[2]);
            EmitCharge(_block.Terminal.Cycles);
            EmitPendingAfterTerminal();
            if (_block.Terminal.Reason != Exit.Dispatch)
            {
                StoreReason(_block.Terminal.Reason);
                EmitReturn();
                return;
            }
            EmitTailLink(slot);
        }
        private void StoreKeyValue(int frameOffset, Location value)
        {
            Arm64.Register source = ReadGeneral(value, Arm64.Register.X0);
            StoreGeneral(source, Context, frameOffset, sizeof(ulong));
        }
        private void EmitTailLink(int slot)
        {
            if (!_identity.Options.DirectLinking)
            {
                StoreReason(Exit.Dispatch);
                EmitReturn();
                return;
            }
            int offset = checked(slot * LinkOffsets.Stride);
            var missing = _emitter.CreateLabel();
            LoadGeneral(Context, FrameOffsets.CurrentLinks, Arm64.Register.X3, IntPtr.Size);
            LoadGeneral(Arm64.Register.X3, checked(offset + LinkOffsets.Entry),
                Arm64.Register.X4, IntPtr.Size);
            _emitter.Compare(Arm64.Register.X4, Arm64.Register.Zero);
            _emitter.Jump(missing, Arm64.Condition.Equal);
            CompareLinkField(offset + LinkOffsets.Pc, FrameOffsets.Pc, missing);
            CompareLinkField(offset + LinkOffsets.Mode, FrameOffsets.Mode, missing);
            CompareLinkField(offset + LinkOffsets.Variant, FrameOffsets.Variant, missing);
            LoadGeneral(Arm64.Register.X3, offset + LinkOffsets.Links,
                Arm64.Register.X0, IntPtr.Size);
            StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.CurrentLinks, IntPtr.Size);
            _emitter.JumpRegister(Arm64.Register.X4);
            _emitter.Mark(missing);
            StoreGeneral(Arm64.Register.X3, Context, FrameOffsets.MissLinks, IntPtr.Size);
            StoreFrame32(FrameOffsets.MissSlot, checked((uint)slot));
            StoreReason(Exit.Dispatch);
            EmitReturn();
        }
        private void CompareLinkField(int linkOffset, int frameOffset, Arm64.Emitter.Label missing)
        {
            LoadGeneral(Arm64.Register.X3, linkOffset, Arm64.Register.X0, sizeof(ulong));
            LoadGeneral(Context, frameOffset, Arm64.Register.X1, sizeof(ulong));
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.X1);
            _emitter.Jump(missing, Arm64.Condition.NotEqual);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Memory.Lookup.cs`

Les gardes suivent le contrat fastmem déjà écrit et les recherches de page d’ARMeilleure. X0 porte l’adresse invitée, X2 son offset de page et X16 le descripteur puis l’adresse hôte. X4/X5 restent réservés au payload d’écriture préparé avant cette recherche.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitMemoryLookup(Access access, Location address, bool write, Arm64.Emitter.Label slow)
        {
            if (_canRequestDeferred)
            {
                LoadGeneral(Context, FrameOffsets.Pending, Arm64.Register.X1, sizeof(uint));
                Mask(Arm64.Register.X1, (uint)PendingExit.Deadline, Arm64.Register.X1);
                BranchZero(Arm64.Register.X1, slow, zero: false);
            }
            MemoryLayout layout = FindMemoryLayout(access.Space, out int spaceIndex);
            Arm64.Register guest = ReadGeneral(address, Arm64.Register.X0);
            if (guest != Arm64.Register.X0)
                _emitter.Move(guest, Arm64.Register.X0);
            if (layout.AddressBits < MemoryConstants.AddressBits)
            {
                _emitter.ShiftRight(Arm64.Register.X0, layout.AddressBits, Arm64.Register.X1);
                BranchZero(Arm64.Register.X1, slow, zero: false);
            }
            if (access.Alignment > 1)
            {
                Mask(Arm64.Register.X0, checked((ulong)access.Alignment - 1), Arm64.Register.X1);
                BranchZero(Arm64.Register.X1, slow, zero: false);
            }
            Mask(Arm64.Register.X0, layout.PageMask, Arm64.Register.X2);
            _emitter.MoveImmediate(checked(layout.PageBytes - (ulong)access.Bytes), Arm64.Register.X3);
            _emitter.Compare(Arm64.Register.X2, Arm64.Register.X3);
            _emitter.Jump(slow, Arm64.Condition.Higher);
            LoadGeneral(Context, FrameOffsets.MemorySpaces, StateScratch, IntPtr.Size);
            LoadGeneral(StateScratch, checked(spaceIndex * IntPtr.Size), AddressScratch, IntPtr.Size);
            BranchZero(AddressScratch, slow, zero: true);
            if (layout.Flat)
            {
                PageIndex(layout.PageShift);
                _emitter.ShiftLeft(Arm64.Register.X1, MemoryConstants.DescriptorShift, Arm64.Register.X1);
                _emitter.Add(AddressScratch, Arm64.Register.X1, AddressScratch);
            }
            else
            {
                for (int level = layout.Levels - 1; level > 0; level--)
                {
                    PageIndex(checked(layout.PageShift + level * MemoryConstants.RadixBits));
                    Mask(Arm64.Register.X1, MemoryConstants.RadixMask, Arm64.Register.X1);
                    _emitter.ShiftLeft(Arm64.Register.X1, System.Numerics.BitOperations.Log2((uint)IntPtr.Size),
                        Arm64.Register.X1);
                    _emitter.Add(AddressScratch, Arm64.Register.X1, AddressScratch);
                    _emitter.Load(AddressScratch, 0, AddressScratch, IntPtr.Size);
                    BranchZero(AddressScratch, slow, zero: true);
                }
                PageIndex(layout.PageShift);
                Mask(Arm64.Register.X1, MemoryConstants.RadixMask, Arm64.Register.X1);
                _emitter.ShiftLeft(Arm64.Register.X1, MemoryConstants.DescriptorShift, Arm64.Register.X1);
                _emitter.Add(AddressScratch, Arm64.Register.X1, AddressScratch);
            }
            _emitter.Load(AddressScratch, MemoryConstants.FlagsOffset, Arm64.Register.X1, sizeof(uint));
            Mask(Arm64.Register.X1, (uint)(write ? PageFlags.Write : PageFlags.Read), Arm64.Register.X3);
            BranchZero(Arm64.Register.X3, slow, zero: true);
            if (write)
            {
                Mask(Arm64.Register.X1, (uint)PageFlags.Observed, Arm64.Register.X3);
                BranchZero(Arm64.Register.X3, slow, zero: false);
            }
            _emitter.Load(AddressScratch, MemoryConstants.ValidBytesOffset, Arm64.Register.X1, sizeof(uint));
            _emitter.MoveImmediate(checked((ulong)access.Bytes), Arm64.Register.X3);
            _emitter.Compare(Arm64.Register.X1, Arm64.Register.X3);
            _emitter.Jump(slow, Arm64.Condition.NoCarry);
            _emitter.Subtract(Arm64.Register.X1, Arm64.Register.X3, Arm64.Register.X1);
            _emitter.Compare(Arm64.Register.X2, Arm64.Register.X1);
            _emitter.Jump(slow, Arm64.Condition.Higher);
            _emitter.Load(AddressScratch, MemoryConstants.HostOffset, AddressScratch, IntPtr.Size);
            BranchZero(AddressScratch, slow, zero: true);
            _emitter.Add(AddressScratch, Arm64.Register.X2, AddressScratch);
        }
        private void Mask(Arm64.Register source, ulong mask, Arm64.Register destination)
        {
            // X3 is never the source of a mask operation in this backend.
            _emitter.MoveImmediate(mask, Arm64.Register.X3);
            _emitter.And(source, Arm64.Register.X3, destination);
        }
        private void BranchZero(Arm64.Register register, Arm64.Emitter.Label target, bool zero)
        {
            _emitter.Compare(register, Arm64.Register.Zero);
            _emitter.Jump(target, zero ? Arm64.Condition.Equal : Arm64.Condition.NotEqual);
        }
        private void PageIndex(int shift)
            => _emitter.ShiftRight(Arm64.Register.X0, shift, Arm64.Register.X1);
        private MemoryLayout FindMemoryLayout(ulong space, out int index)
        {
            ReadOnlySpan<MemoryLayout> layouts = _identity.MemoryLayouts;
            for (int candidate = 0; candidate < layouts.Length; candidate++)
            {
                if (layouts[candidate].Space == space)
                {
                    index = candidate;
                    return layouts[candidate];
                }
            }
            throw new ArgumentException(IrErrors.Access);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Memory.Data.cs`

La conversion big-endian porte sur toute la valeur, y compris les deux moitiés d’un V128. La préparation des écritures précède la recherche de page ; elle peut matérialiser un spill de grand offset sans détruire une adresse hôte déjà calculée. Les registres SSA sources ne sont jamais inversés sur place.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private const Arm64.Register MemoryValue = Arm64.Register.X4;
        private const Arm64.Register MemoryHigh = Arm64.Register.X5;

        private int PrepareMemoryWrite(Access access, Location value)
        {
            if (!value.IsVector)
            {
                Arm64.Register source = ReadGeneral(value, Arm64.Register.X0);
                _emitter.Move(source, MemoryValue, Wide(value.Type));
                if (access.Order == ByteOrder.Big)
                    ReverseMemoryValue(MemoryValue, access.Bytes);
                return AllocationConstants.NoRegister;
            }
            int vector = ReadVector(value, VectorScratch);
            if (access.Order == ByteOrder.Little)
                return vector;
            if (access.Bytes == AllocationConstants.SlotBytes)
            {
                StoreVector(vector, Context, FrameOffsets.Result, IrType.V128);
                LoadGeneral(Context, FrameOffsets.Result, MemoryValue, sizeof(ulong));
                LoadGeneral(Context, FrameOffsets.Result + sizeof(ulong), MemoryHigh, sizeof(ulong));
                _emitter.ReverseBytes(MemoryValue, MemoryValue);
                _emitter.ReverseBytes(MemoryHigh, MemoryHigh);
            }
            else
            {
                _emitter.MoveScalarToGeneral(vector, MemoryValue, access.Bytes == sizeof(ulong));
                ReverseMemoryValue(MemoryValue, access.Bytes);
            }
            return vector;
        }

        private void EmitFastWrite(Access access, Location value, int preparedVector)
        {
            if (value.IsVector && access.Order == ByteOrder.Little)
            {
                switch (value.Type)
                {
                    case IrType.F32: _emitter.StoreSingle(preparedVector, AddressScratch, 0); break;
                    case IrType.F64: _emitter.StoreDouble(preparedVector, AddressScratch, 0); break;
                    case IrType.V128: _emitter.StoreVector128(preparedVector, AddressScratch, 0); break;
                    default: throw new ArgumentException(IrErrors.Type);
                }
            }
            else if (access.Bytes == AllocationConstants.SlotBytes)
            {
                _emitter.Store(MemoryHigh, AddressScratch, 0, sizeof(ulong));
                _emitter.Store(MemoryValue, AddressScratch, sizeof(ulong), sizeof(ulong));
            }
            else
                _emitter.Store(MemoryValue, AddressScratch, 0, access.Bytes);
        }

        private void EmitFastRead(Access access, Location result)
        {
            if (!result.IsVector)
            {
                ReadMemoryInteger(access);
                WriteGeneral(result, Arm64.Register.X0);
            }
            else if (access.Order == ByteOrder.Little)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                switch (result.Type)
                {
                    case IrType.F32: _emitter.LoadSingle(AddressScratch, 0, destination); break;
                    case IrType.F64: _emitter.LoadDouble(AddressScratch, 0, destination); break;
                    case IrType.V128: _emitter.LoadVector128(AddressScratch, 0, destination); break;
                    default: throw new ArgumentException(IrErrors.Type);
                }
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.V128)
            {
                _emitter.Load(AddressScratch, 0, Arm64.Register.X0, sizeof(ulong));
                _emitter.Load(AddressScratch, sizeof(ulong), Arm64.Register.X1, sizeof(ulong));
                _emitter.ReverseBytes(Arm64.Register.X0, Arm64.Register.X0);
                _emitter.ReverseBytes(Arm64.Register.X1, Arm64.Register.X1);
                StoreGeneral(Arm64.Register.X1, Context, FrameOffsets.Result, sizeof(ulong));
                StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.Result + sizeof(ulong), sizeof(ulong));
                LoadVector(Context, FrameOffsets.Result, VectorScratch, IrType.V128);
                WriteVector(result, VectorScratch);
            }
            else
            {
                ReadMemoryInteger(access);
                _emitter.MoveGeneralToScalar(Arm64.Register.X0, VectorScratch, access.Bytes == sizeof(ulong));
                WriteVector(result, VectorScratch);
            }
        }

        private void ReadMemoryInteger(Access access)
        {
            _emitter.Load(AddressScratch, 0, Arm64.Register.X0, access.Bytes);
            if (access.Order == ByteOrder.Big)
                ReverseMemoryValue(Arm64.Register.X0, access.Bytes);
            if (access.SignExtend)
            {
                int shift = checked((sizeof(uint) - access.Bytes) * 8);
                _emitter.ShiftLeft(Arm64.Register.X0, shift, Arm64.Register.X0, wide: false);
                _emitter.ShiftRight(Arm64.Register.X0, shift, Arm64.Register.X0,
                    wide: false, arithmetic: true);
            }
        }

        private void ReverseMemoryValue(Arm64.Register value, int bytes)
        {
            if (bytes == sizeof(byte))
                return;
            if (bytes == sizeof(ushort))
                _emitter.ReverseHalfWords(value, value);
            else if (bytes is sizeof(uint) or sizeof(ulong))
                _emitter.ReverseBytes(value, value, bytes == sizeof(ulong));
            else
                throw new ArgumentException(IrErrors.Access);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Memory.cs`

Les deux chemins rejoignent le même emplacement SSA. Le chemin lent prépare les mêmes slots que x64 et conserve l’identifiant du descripteur original pour retrouver les règles de bus dans le frontend. Une RAM surveillée passe par le noyau commun afin d’invalider les blocs avant l’écriture.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            var slow = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            if (_identity.Options.FastMemory)
            {
                int preparedVector = write
                    ? PrepareMemoryWrite(access, allocation.Inputs[1])
                    : AllocationConstants.NoRegister;
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1], preparedVector);
                else
                    EmitFastRead(access, allocation.Result);
                _emitter.Jump(done);
            }
            _emitter.Mark(slow);
            EmitArguments(allocation.Inputs);
            StoreFrame32(FrameOffsets.AccessId, checked((uint)node.Auxiliary));
            EmitNativeCallback(write ? CallbackSlots.WriteMemory : CallbackSlots.ReadMemory,
                allocation.AcrossCall, checked((uint)node.Immediate));
            if (!write)
                EmitCallbackValue(allocation.Result);
            _emitter.Mark(done);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs`

Le switch est un dispatch de compilation, pas un décodeur interprété appelé depuis les blocs. L’image décrit le corps sans prologue supplémentaire ; sa frame appartient au trampoline ARM64 et ses informations de pile reprennent cette disposition réelle.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private bool _compiled;

        internal Native.MachineImage Compile()
        {
            ObjectDisposedException.ThrowIf(_compiled, this);
            _compiled = true;
            EmitEntryGuard();
            for (int index = 0; index < _block.Instructions.Length; index++)
            {
                _instructionIndex = index;
                Instruction node = _block.Instructions[index];
                InstructionAllocation allocation = _plan.Instructions[index];
                EmitTransfers(allocation.Before);
                EmitInstruction(node, allocation);
            }
            EmitTerminal();
            byte[] bytes = _emitter.ToArray();
            var unwind = new Native.UnwindDefinition(
                Native.EntryLayout.For(_identity.Target), Native.CodeShape.Body,
                bytes.Length, 0, []);
            return new Native.MachineImage(_identity.Target, bytes, 0, _fixups.ToArray(), unwind);
        }

        private void EmitInstruction(Instruction node, InstructionAllocation allocation)
        {
            Location[] values = allocation.Inputs;
            Location result = allocation.Result;
            switch (node.Op)
            {
                case IrOp.Constant:
                    break;
                case IrOp.Copy:
                    EmitCopy(values[0], result);
                    break;
                case IrOp.LoadState:
                    EmitStateLoad(node.Offset, result);
                    break;
                case IrOp.StoreState:
                    EmitStateStore(node.Offset, values[0]);
                    break;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    EmitIntegerBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.Not:
                case IrOp.Negate:
                    EmitIntegerUnary(node.Op, values[0], result);
                    break;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    EmitIntegerComparison(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    EmitIntegerShift(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    EmitConversion(node.Op, values[0], result);
                    break;
                case IrOp.Bitcast:
                    EmitConversion(IrOp.Bitcast, values[0], result);
                    break;
                case IrOp.Select:
                    EmitSelect(values[0], values[1], values[2], result);
                    break;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                case IrOp.VectorAddF32:
                case IrOp.VectorMultiplyF32:
                    EmitVectorBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.FloatSqrt:
                    EmitFloatSqrt(values[0], result);
                    break;
                case IrOp.ReadMemory:
                case IrOp.WriteMemory:
                    EmitMemory(node, allocation);
                    break;
                case IrOp.Call:
                    EmitUserCall(node, allocation);
                    break;
                case IrOp.Checkpoint:
                    EmitCheckpoint(node);
                    break;
                default:
                    throw new ArgumentException(IrErrors.Operation);
            }
        }
    }
}
```

## 10. Traduction native x86

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Values.cs`

Le backend conserve ESI pour le contexte, EDI pour les homes, EBX/EBP pour les valeurs allouées et EAX/ECX/EDX comme temporaires. Un I64 alloué utilise une paire ; un V128 reste en XMM. Les algorithmes multi-mots sont émis en instructions x86, pas exécutés par une méthode d’interpréteur.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private const X86.Register Context = X86.Register.Esi;
        private const X86.Register Homes = X86.Register.Edi;
        private const int VectorScratch = 0;
        private const int SecondVectorScratch = 1;
        private readonly CodeIdentity _identity;
        private readonly IrBlock _block;
        private readonly RegisterPlan _plan;
        private readonly X86.Emitter _emitter = new();
        private readonly List<Native.Relocation> _fixups = [];
        private readonly bool _hasCallbacks;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;

        internal X86BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.X86)
                throw new ArgumentException(Native.AbiErrors.Platform);
            _identity = identity;
            IrBlock block = identity.CreateCompilationBlock();
            _block = identity.Options.Optimize ? Optimize(block) : block;
            _plan = new RegisterAllocator(_block, identity.Target).Build();
            _checkpointPc = _block.Key.Pc;
            _hasCallbacks = _block.Instructions.Any(node => node.IsBarrier);
            _callbackLimits = new uint[_block.Instructions.Length];
            uint limit = _block.Terminal.Cycles;
            for (int position = _block.Instructions.Length - 1; position >= 0; position--)
            {
                _callbackLimits[position] = limit;
                if (_block.Instructions[position].Op == IrOp.Checkpoint)
                    limit = checked((uint)_block.Instructions[position].High);
            }
        }

        private X86.Register ReadWord(Location location, bool high, X86.Register scratch)
        {
            if (location.Type is not (IrType.I32 or IrType.I64) || high && location.Type != IrType.I64)
                throw new ArgumentException(IrErrors.Type);
            switch (location.Kind)
            {
                case LocationKind.Register:
                    return (X86.Register)(high ? location.HighRegister : location.Register);
                case LocationKind.Constant:
                    _emitter.MoveImmediate(unchecked((uint)(high ? location.Low >> 32 : location.Low)), scratch);
                    return scratch;
                case LocationKind.Home:
                    _emitter.Load(Homes, checked(location.HomeOffset + (high ? sizeof(uint) : 0)), scratch);
                    return scratch;
                default: throw new ArgumentException(IrErrors.Allocation);
            }
        }
        private void ReadPair(Location location)
        {
            X86.Register low = ReadWord(location, high: false, X86.Register.Eax);
            if (low != X86.Register.Eax) _emitter.Move(low, X86.Register.Eax);
            X86.Register high = ReadWord(location, high: true, X86.Register.Edx);
            if (high != X86.Register.Edx) _emitter.Move(high, X86.Register.Edx);
        }
        private void WriteWord(Location location, X86.Register source)
        {
            if (location.Kind == LocationKind.Register)
            {
                if ((X86.Register)location.Register != source)
                    _emitter.Move(source, (X86.Register)location.Register);
            }
            else if (location.Kind == LocationKind.Home)
                _emitter.Store(source, Homes, location.HomeOffset);
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private void WritePair(Location location)
        {
            if (location.Kind == LocationKind.Register)
            {
                _emitter.Move(X86.Register.Eax, (X86.Register)location.Register);
                _emitter.Move(X86.Register.Edx, (X86.Register)location.HighRegister);
            }
            else if (location.Kind == LocationKind.Home)
            {
                _emitter.Store(X86.Register.Eax, Homes, location.HomeOffset);
                _emitter.Store(X86.Register.Edx, Homes, checked(location.HomeOffset + sizeof(uint)));
            }
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private void LoadVector(IrType type, X86.Register origin, int offset, int destination)
        {
            switch (type)
            {
                case IrType.F32: _emitter.LoadSingle(origin, offset, destination); break;
                case IrType.F64: _emitter.LoadDouble(origin, offset, destination); break;
                case IrType.V128: _emitter.LoadVector128(origin, offset, destination); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }
        private void StoreVector(IrType type, int source, X86.Register origin, int offset)
        {
            switch (type)
            {
                case IrType.F32: _emitter.StoreSingle(source, origin, offset); break;
                case IrType.F64: _emitter.StoreDouble(source, origin, offset); break;
                case IrType.V128: _emitter.StoreVector128(source, origin, offset); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }
        private void StoreConstantWord(X86.Register origin, int offset, uint value)
        {
            _emitter.MoveImmediate(value, X86.Register.Eax);
            _emitter.Store(X86.Register.Eax, origin, offset);
        }
        private int ReadVector(Location location, int scratch)
        {
            if (location.Kind == LocationKind.Register)
                return location.Register;
            if (location.Kind == LocationKind.Home)
                LoadVector(location.Type, Homes, location.HomeOffset, scratch);
            else if (location.Kind == LocationKind.Constant)
            {
                StoreConstantWord(Context, FrameOffsets.Result, unchecked((uint)location.Low));
                StoreConstantWord(Context, FrameOffsets.Result + sizeof(uint), unchecked((uint)(location.Low >> 32)));
                StoreConstantWord(Context, FrameOffsets.Result + sizeof(ulong), unchecked((uint)location.High));
                StoreConstantWord(Context, FrameOffsets.Result + sizeof(ulong) + sizeof(uint), unchecked((uint)(location.High >> 32)));
                LoadVector(location.Type, Context, FrameOffsets.Result, scratch);
            }
            else throw new ArgumentException(IrErrors.Allocation);
            return scratch;
        }
        private void WriteVector(Location location, int source)
        {
            if (location.Kind == LocationKind.Register)
            {
                if (location.Register != source)
                    _emitter.MoveVector128(source, location.Register);
            }
            else if (location.Kind == LocationKind.Home)
                StoreVector(location.Type, source, Homes, location.HomeOffset);
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private void EmitTransfers(ReadOnlySpan<RegisterTransfer> transfers)
        {
            foreach (RegisterTransfer transfer in transfers)
            {
                Location value = transfer.Location;
                bool restore = transfer.Kind == TransferKind.Reload;
                if (value.IsVector)
                {
                    if (restore) LoadVector(value.Type, Homes, value.HomeOffset, value.Register);
                    else StoreVector(value.Type, value.Register, Homes, value.HomeOffset);
                }
                else
                {
                    if (restore) _emitter.Load(Homes, value.HomeOffset, (X86.Register)value.Register);
                    else _emitter.Store((X86.Register)value.Register, Homes, value.HomeOffset);
                    if (value.Type == IrType.I64)
                    {
                        if (restore) _emitter.Load(Homes, value.HomeOffset + sizeof(uint), (X86.Register)value.HighRegister);
                        else _emitter.Store((X86.Register)value.HighRegister, Homes, value.HomeOffset + sizeof(uint));
                    }
                }
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Integer.cs`

Les chaînes ADD/ADC et SUB/SBB conservent la retenue entre les deux mots ; la matérialisation intermédiaire utilise uniquement MOV. La multiplication garde les 64 bits faibles du produit multi-mots. Ce sont des opérations hôtes émises, pas des appels C# pendant l’émulation.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitBinaryWord(X86.Arithmetic operation, Location right, bool high, X86.Register destination)
        {
            if (right.Kind == LocationKind.Constant)
                _emitter.BinaryImmediate(operation,
                    unchecked((int)(high ? right.Low >> (sizeof(uint) * 8) : right.Low)), destination);
            else if (right.Kind == LocationKind.Home)
                _emitter.BinaryLoad(operation, Homes,
                    checked(right.HomeOffset + (high ? sizeof(uint) : 0)), destination);
            else
                _emitter.Binary(operation,
                    ReadWord(right, high, X86.Register.Ecx), destination);
        }

        private void EmitIntegerBinary(IrOp operation, Location left, Location right, Location result)
        {
            if (operation == IrOp.Multiply)
            {
                EmitMultiply(left, right, result);
                return;
            }
            X86.Arithmetic arithmetic = operation switch
            {
                IrOp.Add => X86.Arithmetic.Add,
                IrOp.Subtract => X86.Arithmetic.Subtract,
                IrOp.And => X86.Arithmetic.And,
                IrOp.Or => X86.Arithmetic.Or,
                IrOp.Xor => X86.Arithmetic.Xor,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            if (left.Type == IrType.I64)
            {
                ReadPair(left);
                EmitBinaryWord(arithmetic, right, high: false, X86.Register.Eax);
                X86.Arithmetic upper = operation switch
                {
                    IrOp.Add => X86.Arithmetic.AddCarry,
                    IrOp.Subtract => X86.Arithmetic.SubtractBorrow,
                    _ => arithmetic
                };
                EmitBinaryWord(upper, right, high: true, X86.Register.Edx);
                WritePair(result);
            }
            else
            {
                X86.Register value = ReadWord(left, high: false, X86.Register.Eax);
                if (value != X86.Register.Eax) _emitter.Move(value, X86.Register.Eax);
                EmitBinaryWord(arithmetic, right, high: false, X86.Register.Eax);
                WriteWord(result, X86.Register.Eax);
            }
        }

        private void EmitMultiply(Location left, Location right, Location result)
        {
            if (left.Type == IrType.I32)
            {
                X86.Register a = ReadWord(left, high: false, X86.Register.Eax);
                if (a != X86.Register.Eax) _emitter.Move(a, X86.Register.Eax);
                X86.Register b = ReadWord(right, high: false, X86.Register.Ecx);
                _emitter.MultiplySigned(b, X86.Register.Eax);
                WriteWord(result, X86.Register.Eax);
                return;
            }
            ReadPair(right);
            _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
            _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
            ReadPair(left);
            _emitter.MultiplySignedMemory(Context, FrameOffsets.Result, X86.Register.Edx);
            _emitter.Move(X86.Register.Eax, X86.Register.Ecx);
            _emitter.MultiplySignedMemory(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Ecx);
            _emitter.Binary(X86.Arithmetic.Add, X86.Register.Ecx, X86.Register.Edx);
            _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(ulong));
            _emitter.MultiplyUnsignedMemory(Context, FrameOffsets.Result);
            _emitter.BinaryLoad(X86.Arithmetic.Add, Context,
                FrameOffsets.Result + sizeof(ulong), X86.Register.Edx);
            WritePair(result);
        }

        private void EmitIntegerUnary(IrOp operation, Location source, Location result)
        {
            if (source.Type == IrType.I64)
            {
                ReadPair(source);
                if (operation == IrOp.Not)
                {
                    _emitter.Complement(X86.Register.Eax);
                    _emitter.Complement(X86.Register.Edx);
                }
                else
                {
                    _emitter.Negate(X86.Register.Eax);
                    _emitter.BinaryImmediate(X86.Arithmetic.AddCarry, 0, X86.Register.Edx);
                    _emitter.Negate(X86.Register.Edx);
                }
                WritePair(result);
                return;
            }
            X86.Register value = ReadWord(source, high: false, X86.Register.Eax);
            if (value != X86.Register.Eax) _emitter.Move(value, X86.Register.Eax);
            if (operation == IrOp.Not) _emitter.Complement(X86.Register.Eax);
            else _emitter.Negate(X86.Register.Eax);
            WriteWord(result, X86.Register.Eax);
        }

        private void EmitBoolean(X86.Condition condition)
        {
            _emitter.SetCondition(condition, X86.Register.Eax);
            _emitter.ZeroExtendByte(X86.Register.Eax, X86.Register.Eax);
        }

        private void EmitIntegerComparison(IrOp operation, Location left, Location right, Location result)
        {
            if (left.Type == IrType.I32)
            {
                X86.Register a = ReadWord(left, high: false, X86.Register.Eax);
                if (a != X86.Register.Eax) _emitter.Move(a, X86.Register.Eax);
                EmitBinaryWord(X86.Arithmetic.Compare, right, high: false, X86.Register.Eax);
                EmitBoolean(operation switch
                {
                    IrOp.Equal => X86.Condition.Zero,
                    IrOp.LessSigned => X86.Condition.Less,
                    IrOp.LessUnsigned => X86.Condition.Carry,
                    _ => throw new ArgumentException(IrErrors.Operation)
                });
                WriteWord(result, X86.Register.Eax);
                return;
            }
            ReadPair(left);
            EmitBinaryWord(X86.Arithmetic.Compare, right, high: true, X86.Register.Edx);
            var yes = _emitter.CreateLabel();
            var no = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            if (operation == IrOp.Equal)
                _emitter.Jump(no, X86.Condition.NotZero);
            else
            {
                _emitter.Jump(yes, operation == IrOp.LessSigned ? X86.Condition.Less : X86.Condition.Carry);
                _emitter.Jump(no, operation == IrOp.LessSigned ? X86.Condition.Greater : X86.Condition.Above);
            }
            EmitBinaryWord(X86.Arithmetic.Compare, right, high: false, X86.Register.Eax);
            _emitter.Jump(yes, operation == IrOp.Equal ? X86.Condition.Zero : X86.Condition.Carry);
            _emitter.Mark(no);
            _emitter.MoveImmediate(0, X86.Register.Eax);
            _emitter.Jump(done);
            _emitter.Mark(yes);
            _emitter.MoveImmediate(1, X86.Register.Eax);
            _emitter.Mark(done);
            WriteWord(result, X86.Register.Eax);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Shifts.cs`

Les doubles décalages reprennent les formes SHLD/SHRD de Xbyak. Les comptes constants sélectionnent leur séquence pendant la compilation ; ils ne provoquent pas un branchement de classification à chaque exécution. Le compte variable est réduit modulo 64 avant de choisir la moitié concernée.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private static X86.Shift ShiftOperation(IrOp operation) => operation switch
        {
            IrOp.ShiftLeft => X86.Shift.Left,
            IrOp.ShiftRight => X86.Shift.Right,
            IrOp.ShiftArithmetic => X86.Shift.ArithmeticRight,
            IrOp.RotateRight => X86.Shift.RotateRight,
            _ => throw new ArgumentException(IrErrors.Operation)
        };

        private void EmitIntegerShift(IrOp operation, Location source, Location count, Location result)
        {
            if (source.Type == IrType.I32)
            {
                X86.Register input = ReadWord(source, high: false, X86.Register.Eax);
                if (input != X86.Register.Eax) _emitter.Move(input, X86.Register.Eax);
                if (count.Kind == LocationKind.Constant)
                {
                    byte immediate = unchecked((byte)(count.Low & (sizeof(uint) * 8 - 1)));
                    if (immediate != 0)
                        _emitter.ShiftImmediate(ShiftOperation(operation), X86.Register.Eax, immediate);
                }
                else
                {
                    X86.Register shift = ReadWord(count, high: false, X86.Register.Ecx);
                    if (shift != X86.Register.Ecx) _emitter.Move(shift, X86.Register.Ecx);
                    _emitter.ShiftCl(ShiftOperation(operation), X86.Register.Eax);
                }
                WriteWord(result, X86.Register.Eax);
                return;
            }
            ReadPair(source);
            if (count.Kind == LocationKind.Constant)
                EmitPairShiftConstant(operation, unchecked((byte)(count.Low & (sizeof(ulong) * 8 - 1))));
            else
            {
                X86.Register shift = ReadWord(count, high: false, X86.Register.Ecx);
                if (shift != X86.Register.Ecx) _emitter.Move(shift, X86.Register.Ecx);
                _emitter.BinaryImmediate(X86.Arithmetic.And, sizeof(ulong) * 8 - 1, X86.Register.Ecx);
                var small = _emitter.CreateLabel();
                var done = _emitter.CreateLabel();
                _emitter.BinaryImmediate(X86.Arithmetic.Compare, sizeof(uint) * 8, X86.Register.Ecx);
                _emitter.Jump(small, X86.Condition.Carry);
                switch (operation)
                {
                    case IrOp.ShiftLeft:
                        _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                        _emitter.MoveImmediate(0, X86.Register.Eax);
                        _emitter.ShiftCl(X86.Shift.Left, X86.Register.Edx);
                        _emitter.Jump(done);
                        break;
                    case IrOp.ShiftRight:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.MoveImmediate(0, X86.Register.Edx);
                        _emitter.ShiftCl(X86.Shift.Right, X86.Register.Eax);
                        _emitter.Jump(done);
                        break;
                    case IrOp.ShiftArithmetic:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.ShiftRight(X86.Register.Edx, sizeof(uint) * 8 - 1, arithmetic: true);
                        _emitter.ShiftCl(X86.Shift.ArithmeticRight, X86.Register.Eax);
                        _emitter.Jump(done);
                        break;
                    case IrOp.RotateRight:
                        _emitter.Exchange(X86.Register.Eax, X86.Register.Edx);
                        break;
                    default: throw new ArgumentException(IrErrors.Operation);
                }
                _emitter.Mark(small);
                EmitPairShiftCl(operation);
                _emitter.Mark(done);
            }
            WritePair(result);
        }

        private void EmitPairShiftCl(IrOp operation)
        {
            switch (operation)
            {
                case IrOp.ShiftLeft:
                    _emitter.DoubleShiftCl(X86.Register.Eax, X86.Register.Edx, right: false);
                    _emitter.ShiftCl(X86.Shift.Left, X86.Register.Eax);
                    break;
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                    _emitter.DoubleShiftCl(X86.Register.Edx, X86.Register.Eax, right: true);
                    _emitter.ShiftCl(operation == IrOp.ShiftArithmetic
                        ? X86.Shift.ArithmeticRight : X86.Shift.Right, X86.Register.Edx);
                    break;
                case IrOp.RotateRight:
                    _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
                    _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
                    _emitter.DoubleShiftCl(X86.Register.Edx, X86.Register.Eax, right: true);
                    _emitter.Load(Context, FrameOffsets.Result, X86.Register.Edx);
                    _emitter.DoubleShiftClMemory(X86.Register.Edx, Context,
                        FrameOffsets.Result + sizeof(uint), right: true);
                    _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                    break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
        }

        private void EmitPairShiftConstant(IrOp operation, byte count)
        {
            if (count == 0)
                return;
            if (count >= sizeof(uint) * 8)
            {
                byte lowCount = checked((byte)(count - sizeof(uint) * 8));
                switch (operation)
                {
                    case IrOp.ShiftLeft:
                        _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                        _emitter.MoveImmediate(0, X86.Register.Eax);
                        if (lowCount != 0) _emitter.ShiftImmediate(X86.Shift.Left, X86.Register.Edx, lowCount);
                        return;
                    case IrOp.ShiftRight:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.MoveImmediate(0, X86.Register.Edx);
                        if (lowCount != 0) _emitter.ShiftImmediate(X86.Shift.Right, X86.Register.Eax, lowCount);
                        return;
                    case IrOp.ShiftArithmetic:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.ShiftRight(X86.Register.Edx, sizeof(uint) * 8 - 1, arithmetic: true);
                        if (lowCount != 0) _emitter.ShiftImmediate(X86.Shift.ArithmeticRight, X86.Register.Eax, lowCount);
                        return;
                    case IrOp.RotateRight:
                        _emitter.Exchange(X86.Register.Eax, X86.Register.Edx);
                        count = lowCount;
                        break;
                    default: throw new ArgumentException(IrErrors.Operation);
                }
                if (count == 0)
                    return;
            }
            switch (operation)
            {
                case IrOp.ShiftLeft:
                    _emitter.DoubleShiftImmediate(X86.Register.Eax, X86.Register.Edx, count, right: false);
                    _emitter.ShiftImmediate(X86.Shift.Left, X86.Register.Eax, count);
                    break;
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                    _emitter.DoubleShiftImmediate(X86.Register.Edx, X86.Register.Eax, count, right: true);
                    _emitter.ShiftImmediate(operation == IrOp.ShiftArithmetic
                        ? X86.Shift.ArithmeticRight : X86.Shift.Right, X86.Register.Edx, count);
                    break;
                case IrOp.RotateRight:
                    _emitter.Move(X86.Register.Eax, X86.Register.Ecx);
                    _emitter.DoubleShiftImmediate(X86.Register.Edx, X86.Register.Eax, count, right: true);
                    _emitter.DoubleShiftImmediate(X86.Register.Ecx, X86.Register.Edx, count, right: true);
                    break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
        }
    }
}
```

Le chemin variable ROR64 emploie la zone de résultat temporaire pour garder le mot source nécessaire au second SHRD. Il ne détruit pas EBX/EBP lorsqu’ils portent des valeurs encore vivantes, et ne modifie pas la disposition de pile décrite par le trampoline.

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Vector.cs`

Les instructions SSE2 restent celles de l’émetteur commun. L’arithmétique scalaire ne passe pas par x87 : elle emploie le MXCSR invité du trampoline. Les bitcasts I64/F64 utilisent le tampon de résultat pour franchir la différence de taille des registres généraux, sans conversion numérique.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitCopy(Location source, Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (source.IsVector)
                WriteVector(result, ReadVector(source, VectorScratch));
            else if (source.Type == IrType.I64)
            {
                ReadPair(source);
                WritePair(result);
            }
            else
                WriteWord(result, ReadWord(source, high: false, X86.Register.Eax));
        }

        private void EmitVectorBinary(IrOp operation, Location left, Location right, Location result)
        {
            int a = ReadVector(left, VectorScratch);
            int b = ReadVector(right, SecondVectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            if (destination == b && a != b)
                destination = VectorScratch;
            if (destination != a)
                _emitter.MoveVector128(a, destination);

            switch (operation)
            {
                case IrOp.VectorAnd: _emitter.AndVector128(b, destination); break;
                case IrOp.VectorOr: _emitter.OrVector128(b, destination); break;
                case IrOp.VectorXor: _emitter.XorVector128(b, destination); break;
                case IrOp.VectorAddF32: _emitter.AddSingle(b, destination, scalar: false); break;
                case IrOp.VectorMultiplyF32: _emitter.MultiplySingle(b, destination, scalar: false); break;
                case IrOp.FloatAdd when left.Type == IrType.F32: _emitter.AddSingle(b, destination); break;
                case IrOp.FloatSubtract when left.Type == IrType.F32: _emitter.SubtractSingle(b, destination); break;
                case IrOp.FloatMultiply when left.Type == IrType.F32: _emitter.MultiplySingle(b, destination); break;
                case IrOp.FloatDivide when left.Type == IrType.F32: _emitter.DivideSingle(b, destination); break;
                case IrOp.FloatAdd: _emitter.AddDouble(b, destination); break;
                case IrOp.FloatSubtract: _emitter.SubtractDouble(b, destination); break;
                case IrOp.FloatMultiply: _emitter.MultiplyDouble(b, destination); break;
                case IrOp.FloatDivide: _emitter.DivideDouble(b, destination); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteVector(result, destination);
        }

        private void EmitFloatSqrt(Location source, Location result)
        {
            int value = ReadVector(source, VectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            if (source.Type == IrType.F32)
                _emitter.SqrtSingle(value, destination);
            else
                _emitter.SqrtDouble(value, destination);
            WriteVector(result, destination);
        }

        private void EmitConversion(IrOp operation, Location source, Location result)
        {
            if (operation == IrOp.Bitcast)
            {
                if (source.IsVector == result.IsVector)
                {
                    EmitCopy(source, result);
                    return;
                }
                if (source.IsVector)
                {
                    int value = ReadVector(source, VectorScratch);
                    if (result.Type == IrType.I32)
                    {
                        _emitter.MoveScalarToGeneral(value, X86.Register.Eax);
                        WriteWord(result, X86.Register.Eax);
                    }
                    else
                    {
                        StoreVector(source.Type, value, Context, FrameOffsets.Result);
                        _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                        _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                        WritePair(result);
                    }
                }
                else
                {
                    if (source.Type == IrType.I32)
                    {
                        X86.Register value = ReadWord(source, high: false, X86.Register.Eax);
                        _emitter.MoveGeneralToScalar(value, VectorScratch);
                    }
                    else
                    {
                        ReadPair(source);
                        _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
                        _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
                        LoadVector(result.Type, Context, FrameOffsets.Result, VectorScratch);
                    }
                    WriteVector(result, VectorScratch);
                }
                return;
            }
            X86.Register low = ReadWord(source, high: false, X86.Register.Eax);
            if (low != X86.Register.Eax) _emitter.Move(low, X86.Register.Eax);
            if (operation == IrOp.Truncate)
                WriteWord(result, X86.Register.Eax);
            else
            {
                if (operation == IrOp.SignExtend)
                {
                    _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                    _emitter.ShiftRight(X86.Register.Edx, sizeof(uint) * 8 - 1, arithmetic: true);
                }
                else if (operation == IrOp.ZeroExtend)
                    _emitter.MoveImmediate(0, X86.Register.Edx);
                else
                    throw new ArgumentException(IrErrors.Operation);
                WritePair(result);
            }
        }

        private void EmitSelect(Location condition, Location whenTrue, Location whenFalse, Location result)
        {
            X86.Register test = ReadWord(condition, high: false, X86.Register.Eax);
            _emitter.Test(test, test);
            var otherwise = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            _emitter.Jump(otherwise, X86.Condition.Zero);
            EmitCopy(whenTrue, result);
            _emitter.Jump(done);
            _emitter.Mark(otherwise);
            EmitCopy(whenFalse, result);
            _emitter.Mark(done);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.State.cs`

La base d’état est chargée après la matérialisation d’une valeur à écrire. Elle ne partage donc pas un temporaire dont la préparation d’une constante aurait encore besoin.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitStateLoad(int offset, Location result)
        {
            _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
            if (result.IsVector)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(result.Type, X86.Register.Ecx, offset, destination);
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.I64)
            {
                _emitter.Load(X86.Register.Ecx, offset, X86.Register.Eax);
                _emitter.Load(X86.Register.Ecx, checked(offset + sizeof(uint)), X86.Register.Edx);
                WritePair(result);
            }
            else
            {
                X86.Register destination = result.Kind == LocationKind.Register
                    ? (X86.Register)result.Register : X86.Register.Eax;
                _emitter.Load(X86.Register.Ecx, offset, destination);
                WriteWord(result, destination);
            }
        }
        private void EmitStateStore(int offset, Location source)
        {
            if (source.IsVector)
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
                StoreVector(source.Type, value, X86.Register.Ecx, offset);
            }
            else if (source.Type == IrType.I64)
            {
                ReadPair(source);
                _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
                _emitter.Store(X86.Register.Eax, X86.Register.Ecx, offset);
                _emitter.Store(X86.Register.Edx, X86.Register.Ecx, checked(offset + sizeof(uint)));
            }
            else
            {
                X86.Register value = ReadWord(source, high: false, X86.Register.Eax);
                _emitter.Load(Context, FrameOffsets.State, X86.Register.Ecx);
                _emitter.Store(value, X86.Register.Ecx, offset);
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Control.cs`

La taille du processus ne réduit pas les compteurs invités à 32 bits. Les cycles exécutés, restants et variables sont traités par paires avec retenue/emprunt ; seul le coût de base d’un bloc est un uint, conformément à l’IR commune.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private ulong _checkpointPc;
        private uint _checkpointCycles;
        private bool _canRequestDeferred;

        private void StoreFrame64(int offset, ulong value)
        {
            StoreConstantWord(Context, offset, unchecked((uint)value));
            StoreConstantWord(Context, checked(offset + sizeof(uint)), unchecked((uint)(value >> (sizeof(uint) * 8))));
        }
        private void StoreKey(ulong pc)
        {
            StoreFrame64(FrameOffsets.Pc, pc);
            StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
            StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
        }
        private void StoreReason(Exit reason)
            => StoreConstantWord(Context, FrameOffsets.Reason, (uint)reason);
        private void EmitReturn()
        {
            _emitter.Load(Context, FrameOffsets.ReturnAddress, X86.Register.Ecx);
            _emitter.JumpRegister(X86.Register.Ecx);
        }
        private void EmitEntryGuard()
        {
            if (_hasCallbacks)
                StoreFrame64(FrameOffsets.DynamicCycles, 0);
            EmitPendingExit(_block.Key.Pc, 0);
            _emitter.Load(Context, FrameOffsets.RemainingCycles + sizeof(uint), X86.Register.Edx);
            _emitter.Test(X86.Register.Edx, X86.Register.Edx);
            var insufficient = _emitter.CreateLabel();
            var fits = _emitter.CreateLabel();
            _emitter.Jump(insufficient, X86.Condition.Sign);
            _emitter.Jump(fits, X86.Condition.NotZero);
            _emitter.Load(Context, FrameOffsets.RemainingCycles, X86.Register.Eax);
            _emitter.BinaryImmediate(X86.Arithmetic.Compare, unchecked((int)_block.Terminal.Cycles), X86.Register.Eax);
            _emitter.Jump(fits, X86.Condition.NoCarry);
            _emitter.Mark(insufficient);
            StoreKey(_block.Key.Pc);
            StoreReason(Exit.Budget);
            EmitReturn();
            _emitter.Mark(fits);
        }
        private void EmitCharge(uint baseCycles)
        {
            _emitter.MoveImmediate(baseCycles, X86.Register.Eax);
            _emitter.MoveImmediate(0, X86.Register.Edx);
            if (_hasCallbacks)
                AddDynamicCycles();
            EmitChargePair();
        }
        private void AddDynamicCycles()
        {
            _emitter.BinaryLoad(X86.Arithmetic.Add, Context, FrameOffsets.DynamicCycles, X86.Register.Eax);
            _emitter.BinaryLoad(X86.Arithmetic.AddCarry, Context,
                FrameOffsets.DynamicCycles + sizeof(uint), X86.Register.Edx);
        }
        private void EmitChargeCallback()
        {
            _emitter.Load(Context, FrameOffsets.CallbackCycles, X86.Register.Eax);
            _emitter.MoveImmediate(0, X86.Register.Edx);
            AddDynamicCycles();
            EmitChargePair();
        }
        private void EmitChargePair()
        {
            _emitter.BinaryStore(X86.Arithmetic.Subtract, X86.Register.Eax, Context, FrameOffsets.RemainingCycles);
            _emitter.BinaryStore(X86.Arithmetic.SubtractBorrow, X86.Register.Edx,
                Context, FrameOffsets.RemainingCycles + sizeof(uint));
            _emitter.BinaryStore(X86.Arithmetic.Add, X86.Register.Eax, Context, FrameOffsets.ExecutedCycles);
            _emitter.BinaryStore(X86.Arithmetic.AddCarry, X86.Register.Edx,
                Context, FrameOffsets.ExecutedCycles + sizeof(uint));
        }
        private void EmitCheckpoint(Instruction node)
        {
            uint cycles = checked((uint)node.High);
            if (_canRequestDeferred)
                EmitPendingExit(node.Immediate, cycles);
            _checkpointPc = node.Immediate;
            _checkpointCycles = cycles;
            _canRequestDeferred = false;
        }
        private void EmitFaultExit()
        {
            StoreKey(_checkpointPc);
            EmitChargeCallback();
            StoreReason(Exit.Fault);
            EmitReturn();
        }
        private X86.Emitter.Label JumpIfNoPending()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X86.Register.Ecx);
            _emitter.Test(X86.Register.Ecx, X86.Register.Ecx);
            var clear = _emitter.CreateLabel();
            _emitter.Jump(clear, X86.Condition.Zero);
            return clear;
        }
        private void EmitReasonBit(PendingExit bit, Exit reason, X86.Emitter.Label done)
        {
            _emitter.Move(X86.Register.Ecx, X86.Register.Edx);
            _emitter.BinaryImmediate(X86.Arithmetic.And, unchecked((int)bit), X86.Register.Edx);
            var absent = _emitter.CreateLabel();
            _emitter.Jump(absent, X86.Condition.Zero);
            StoreReason(reason);
            _emitter.Jump(done);
            _emitter.Mark(absent);
        }
        private void EmitPendingReason()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X86.Register.Ecx);
            var done = _emitter.CreateLabel();
            EmitReasonBit(PendingExit.Stop, Exit.Stopped, done);
            EmitReasonBit(PendingExit.CodeChanged, Exit.CodeChanged, done);
            EmitReasonBit(PendingExit.Interrupt, Exit.Interrupt, done);
            StoreReason(Exit.Budget);
            _emitter.Mark(done);
        }
        private void EmitPendingExit(ulong pc, uint cycles)
        {
            var clear = JumpIfNoPending();
            StoreKey(pc);
            EmitCharge(cycles);
            EmitPendingReason();
            EmitReturn();
            _emitter.Mark(clear);
        }
        private void EmitPendingAfterTerminal()
        {
            var clear = JumpIfNoPending();
            EmitPendingReason();
            EmitReturn();
            _emitter.Mark(clear);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Calls.cs`

La zone de deux arguments Cdecl a été réservée par `EntryLayout` ; les callbacks n’empilent pas une nouvelle frame de moteur et ne déplacent pas ESP. Les métadonnées de pile restent donc celles du trampoline. Les registres XMM volatils vivants sont sauvegardés dans leurs homes.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitArguments(ReadOnlySpan<Location> arguments)
        {
            for (int index = 0; index < arguments.Length; index++)
            {
                Location argument = arguments[index];
                int offset = checked(index * AllocationConstants.SlotBytes);
                int used;
                if (argument.IsVector)
                {
                    int value = ReadVector(argument, VectorScratch);
                    _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Ecx);
                    StoreVector(argument.Type, value, X86.Register.Ecx, offset);
                    used = argument.Type switch
                    {
                        IrType.F32 => sizeof(uint),
                        IrType.F64 => sizeof(ulong),
                        IrType.V128 => AllocationConstants.SlotBytes,
                        _ => throw new ArgumentException(IrErrors.Type)
                    };
                }
                else if (argument.Type == IrType.I64)
                {
                    ReadPair(argument);
                    _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Ecx);
                    _emitter.Store(X86.Register.Eax, X86.Register.Ecx, offset);
                    _emitter.Store(X86.Register.Edx, X86.Register.Ecx, offset + sizeof(uint));
                    used = sizeof(ulong);
                }
                else
                {
                    X86.Register value = ReadWord(argument, high: false, X86.Register.Eax);
                    _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Ecx);
                    _emitter.Store(value, X86.Register.Ecx, offset);
                    used = sizeof(uint);
                }
                for (int padding = used; padding < AllocationConstants.SlotBytes; padding += sizeof(uint))
                    StoreConstantWord(X86.Register.Ecx, checked(offset + padding), 0);
            }
            StoreConstantWord(Context, FrameOffsets.ArgumentCount, checked((uint)arguments.Length));
        }

        private void EmitCallRegisterSaves(ReadOnlySpan<Location> values, bool restore)
        {
            foreach (Location value in values)
            {
                if (!SaveAcrossCallback(_identity.Target.Abi, value))
                    continue;
                if (value.IsVector)
                {
                    if (restore) LoadVector(value.Type, Homes, value.HomeOffset, value.Register);
                    else StoreVector(value.Type, value.Register, Homes, value.HomeOffset);
                }
                else
                {
                    if (restore) _emitter.Load(Homes, value.HomeOffset, (X86.Register)value.Register);
                    else _emitter.Store((X86.Register)value.Register, Homes, value.HomeOffset);
                    if (value.Type == IrType.I64)
                    {
                        if (restore) _emitter.Load(Homes, value.HomeOffset + sizeof(uint), (X86.Register)value.HighRegister);
                        else _emitter.Store((X86.Register)value.HighRegister, Homes, value.HomeOffset + sizeof(uint));
                    }
                }
            }
        }

        private void EmitNativeCallback(int slot, ReadOnlySpan<Location> acrossCall, uint cycleOffset)
        {
            if ((uint)slot >= CallbackSlots.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            EmitCallRegisterSaves(acrossCall, restore: false);
            StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            StoreConstantWord(Context, FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
            StoreConstantWord(Context, FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
            _emitter.Store(Context, X86.Register.Esp, 0);
            _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Eax);
            _emitter.Store(X86.Register.Eax, X86.Register.Esp, IntPtr.Size);
            _emitter.Load(Context, FrameOffsets.HelperTable, X86.Register.Ecx);
            _emitter.Load(X86.Register.Ecx, checked(slot * IntPtr.Size), X86.Register.Ecx);
            _emitter.CallRegister(X86.Register.Ecx);
            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
            EmitCallRegisterSaves(acrossCall, restore: true);
            _emitter.Test(X86.Register.Eax, X86.Register.Eax);
            var success = _emitter.CreateLabel();
            _emitter.Jump(success, X86.Condition.Zero);
            EmitFaultExit();
            _emitter.Mark(success);
            _canRequestDeferred = true;
        }

        private void EmitCallbackValue(Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (result.IsVector)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(result.Type, Context, FrameOffsets.Result, destination);
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.I64)
            {
                _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                WritePair(result);
            }
            else
            {
                _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                WriteWord(result, X86.Register.Eax);
            }
        }
        private void EmitUserCall(Instruction node, InstructionAllocation allocation)
        {
            CallSite call = _block.Calls[node.Auxiliary];
            EmitArguments(allocation.Inputs);
            StoreConstantWord(Context, FrameOffsets.HelperId, checked((uint)call.Helper));
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Links.cs`

Les clés ne sont pas tronquées au format des pointeurs hôtes : PC, mode et variante sont comparés sur leurs deux mots. Seuls les pointeurs d’entrée et de table de liens utilisent la taille native du processus x86.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitTerminal()
        {
            Location[] values = _plan.TerminalInputs;
            if (_block.Terminal.Condition.IsNone)
            {
                EmitTerminalPath(values.AsSpan(0, 3), LinkConstants.Taken);
                return;
            }
            X86.Register test = ReadWord(values[0], high: false, X86.Register.Eax);
            _emitter.Test(test, test);
            var notTaken = _emitter.CreateLabel();
            _emitter.Jump(notTaken, X86.Condition.Zero);
            EmitTerminalPath(values.AsSpan(1, 3), LinkConstants.Taken);
            _emitter.Mark(notTaken);
            EmitTerminalPath(values.AsSpan(4, 3), LinkConstants.NotTaken);
        }
        private void EmitTerminalPath(ReadOnlySpan<Location> key, int slot)
        {
            StoreKeyValue(FrameOffsets.Pc, key[0]);
            StoreKeyValue(FrameOffsets.Mode, key[1]);
            StoreKeyValue(FrameOffsets.Variant, key[2]);
            EmitCharge(_block.Terminal.Cycles);
            EmitPendingAfterTerminal();
            if (_block.Terminal.Reason != Exit.Dispatch)
            {
                StoreReason(_block.Terminal.Reason);
                EmitReturn();
                return;
            }
            EmitTailLink(slot);
        }
        private void StoreKeyValue(int frameOffset, Location value)
        {
            ReadPair(value);
            _emitter.Store(X86.Register.Eax, Context, frameOffset);
            _emitter.Store(X86.Register.Edx, Context, frameOffset + sizeof(uint));
        }
        private void EmitTailLink(int slot)
        {
            if (!_identity.Options.DirectLinking)
            {
                StoreReason(Exit.Dispatch);
                EmitReturn();
                return;
            }
            int offset = checked(slot * LinkOffsets.Stride);
            var missing = _emitter.CreateLabel();
            _emitter.Load(Context, FrameOffsets.CurrentLinks, X86.Register.Ecx);
            _emitter.Load(X86.Register.Ecx, offset + LinkOffsets.Entry, X86.Register.Eax);
            _emitter.Test(X86.Register.Eax, X86.Register.Eax);
            _emitter.Jump(missing, X86.Condition.Zero);
            CompareLinkField(offset + LinkOffsets.Pc, FrameOffsets.Pc, missing);
            CompareLinkField(offset + LinkOffsets.Mode, FrameOffsets.Mode, missing);
            CompareLinkField(offset + LinkOffsets.Variant, FrameOffsets.Variant, missing);
            _emitter.Load(X86.Register.Ecx, offset + LinkOffsets.Links, X86.Register.Edx);
            _emitter.Load(X86.Register.Ecx, offset + LinkOffsets.Entry, X86.Register.Eax);
            _emitter.Store(X86.Register.Edx, Context, FrameOffsets.CurrentLinks);
            _emitter.JumpRegister(X86.Register.Eax);
            _emitter.Mark(missing);
            _emitter.Store(X86.Register.Ecx, Context, FrameOffsets.MissLinks);
            StoreConstantWord(Context, FrameOffsets.MissSlot, checked((uint)slot));
            StoreReason(Exit.Dispatch);
            EmitReturn();
        }
        private void CompareLinkField(int linkOffset, int frameOffset, X86.Emitter.Label missing)
        {
            for (int word = 0; word < sizeof(ulong) / sizeof(uint); word++)
            {
                int displacement = word * sizeof(uint);
                _emitter.Load(X86.Register.Ecx, linkOffset + displacement, X86.Register.Eax);
                _emitter.BinaryLoad(X86.Arithmetic.Compare, Context,
                    frameOffset + displacement, X86.Register.Eax);
                _emitter.Jump(missing, X86.Condition.NotZero);
            }
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Memory.Lookup.cs`

La structure radix reprend les groupes de neuf bits du noyau commun. Le calcul d’un index situé au-delà du bit 31 lit le mot haut de l’adresse invitée ; il ne réutilise pas un pointeur natif tronqué comme index. ECX conserve la racine courante, EAX l’index et EDX le temporaire de calcul.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitMemoryLookup(Access access, Location address, bool write, X86.Emitter.Label slow)
        {
            if (_canRequestDeferred)
            {
                _emitter.Load(Context, FrameOffsets.Pending, X86.Register.Edx);
                _emitter.BinaryImmediate(X86.Arithmetic.And, (int)PendingExit.Deadline, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
            }
            MemoryLayout layout = FindMemoryLayout(access.Space, out int spaceIndex);
            CheckAddressWidth(address, layout.AddressBits, slow);
            LoadAddressLow(address);
            _emitter.Move(X86.Register.Eax, X86.Register.Edx);
            if (access.Alignment > 1)
            {
                _emitter.BinaryImmediate(X86.Arithmetic.And, access.Alignment - 1, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
                _emitter.Move(X86.Register.Eax, X86.Register.Edx);
            }
            _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)layout.PageMask), X86.Register.Edx);
            _emitter.BinaryImmediate(X86.Arithmetic.Compare,
                checked((int)layout.PageBytes - access.Bytes), X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.Above);
            _emitter.Load(Context, FrameOffsets.MemorySpaces, X86.Register.Ecx);
            _emitter.Load(X86.Register.Ecx, checked(spaceIndex * IntPtr.Size), X86.Register.Ecx);
            JumpIfNull(X86.Register.Ecx, slow);
            if (layout.Flat)
            {
                PageIndex(address, layout.PageShift);
                _emitter.ShiftLeft(X86.Register.Eax, MemoryConstants.DescriptorShift);
                _emitter.Binary(X86.Arithmetic.Add, X86.Register.Eax, X86.Register.Ecx);
            }
            else
            {
                for (int level = layout.Levels - 1; level > 0; level--)
                {
                    PageIndex(address, checked(layout.PageShift + level * MemoryConstants.RadixBits));
                    _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)MemoryConstants.RadixMask), X86.Register.Eax);
                    _emitter.LoadIndexed(X86.Register.Ecx, X86.Register.Eax, IntPtr.Size, 0, X86.Register.Ecx);
                    JumpIfNull(X86.Register.Ecx, slow);
                }
                PageIndex(address, layout.PageShift);
                _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)MemoryConstants.RadixMask), X86.Register.Eax);
                _emitter.ShiftLeft(X86.Register.Eax, MemoryConstants.DescriptorShift);
                _emitter.Binary(X86.Arithmetic.Add, X86.Register.Eax, X86.Register.Ecx);
            }
            _emitter.Load(X86.Register.Ecx, MemoryConstants.FlagsOffset, X86.Register.Edx);
            if (write)
            {
                _emitter.BinaryImmediate(X86.Arithmetic.And, (int)(PageFlags.Write | PageFlags.Observed), X86.Register.Edx);
                _emitter.BinaryImmediate(X86.Arithmetic.Compare, (int)PageFlags.Write, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
            }
            else
            {
                _emitter.BinaryImmediate(X86.Arithmetic.And, (int)PageFlags.Read, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.Zero);
            }
            LoadAddressLow(address);
            _emitter.BinaryImmediate(X86.Arithmetic.And, checked((int)layout.PageMask), X86.Register.Eax);
            _emitter.Load(X86.Register.Ecx, MemoryConstants.ValidBytesOffset, X86.Register.Edx);
            _emitter.BinaryImmediate(X86.Arithmetic.Subtract, access.Bytes, X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.Carry);
            _emitter.Binary(X86.Arithmetic.Compare, X86.Register.Eax, X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.Carry);
            _emitter.Load(X86.Register.Ecx, MemoryConstants.HostOffset, X86.Register.Ecx);
            JumpIfNull(X86.Register.Ecx, slow);
            _emitter.Binary(X86.Arithmetic.Add, X86.Register.Eax, X86.Register.Ecx);
        }
        private void LoadAddressLow(Location address)
        {
            X86.Register low = ReadWord(address, high: false, X86.Register.Eax);
            if (low != X86.Register.Eax) _emitter.Move(low, X86.Register.Eax);
        }
        private void LoadAddressHigh(Location address, X86.Register destination)
        {
            if (address.Type == IrType.I32)
                _emitter.MoveImmediate(0, destination);
            else
            {
                X86.Register high = ReadWord(address, high: true, destination);
                if (high != destination) _emitter.Move(high, destination);
            }
        }
        private void CheckAddressWidth(Location address, int bits, X86.Emitter.Label slow)
        {
            if (bits >= MemoryConstants.AddressBits)
                return;
            if (bits >= sizeof(uint) * 8)
            {
                LoadAddressHigh(address, X86.Register.Edx);
                int shift = bits - sizeof(uint) * 8;
                if (shift != 0) _emitter.ShiftRight(X86.Register.Edx, checked((byte)shift));
            }
            else
            {
                LoadAddressHigh(address, X86.Register.Edx);
                _emitter.Test(X86.Register.Edx, X86.Register.Edx);
                _emitter.Jump(slow, X86.Condition.NotZero);
                LoadAddressLow(address);
                _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                _emitter.ShiftRight(X86.Register.Edx, checked((byte)bits));
            }
            _emitter.Test(X86.Register.Edx, X86.Register.Edx);
            _emitter.Jump(slow, X86.Condition.NotZero);
        }
        private void PageIndex(Location address, int shift)
        {
            if (shift >= sizeof(uint) * 8)
            {
                LoadAddressHigh(address, X86.Register.Eax);
                int remaining = shift - sizeof(uint) * 8;
                if (remaining != 0) _emitter.ShiftRight(X86.Register.Eax, checked((byte)remaining));
            }
            else
            {
                LoadAddressLow(address);
                if (shift != 0)
                {
                    LoadAddressHigh(address, X86.Register.Edx);
                    _emitter.DoubleShiftImmediate(X86.Register.Edx, X86.Register.Eax, checked((byte)shift), right: true);
                }
            }
        }
        private void JumpIfNull(X86.Register register, X86.Emitter.Label slow)
        {
            _emitter.Test(register, register);
            _emitter.Jump(slow, X86.Condition.Zero);
        }
        private MemoryLayout FindMemoryLayout(ulong space, out int index)
        {
            ReadOnlySpan<MemoryLayout> layouts = _identity.MemoryLayouts;
            for (int candidate = 0; candidate < layouts.Length; candidate++)
            {
                if (layouts[candidate].Space == space)
                {
                    index = candidate;
                    return layouts[candidate];
                }
            }
            throw new ArgumentException(IrErrors.Access);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Memory.Data.cs`

ECX contient l’adresse RAM validée. Les lectures des homes et des constantes n’utilisent pas ECX comme temporaire ; le payload peut donc être matérialisé après la recherche sans perdre cette adresse. Les inversions utilisent des copies dans EAX/EDX, jamais les registres SSA sources.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void ReverseMemoryWord(int bytes)
        {
            if (bytes == sizeof(byte))
                return;
            _emitter.SwapBytes(X86.Register.Eax);
            if (bytes == sizeof(ushort))
                _emitter.ShiftRight(X86.Register.Eax, (sizeof(uint) - sizeof(ushort)) * 8);
            else if (bytes != sizeof(uint))
                throw new ArgumentException(IrErrors.Access);
        }
        private void ReverseMemoryPair()
        {
            _emitter.SwapBytes(X86.Register.Eax);
            _emitter.SwapBytes(X86.Register.Edx);
            _emitter.Exchange(X86.Register.Eax, X86.Register.Edx);
        }
        private void ReadMemoryWord(Access access)
        {
            _emitter.LoadUnsigned(X86.Register.Ecx, 0, X86.Register.Eax, access.Bytes);
            if (access.Order == ByteOrder.Big)
                ReverseMemoryWord(access.Bytes);
            if (access.SignExtend)
            {
                byte shift = checked((byte)((sizeof(uint) - access.Bytes) * 8));
                _emitter.ShiftLeft(X86.Register.Eax, shift);
                _emitter.ShiftRight(X86.Register.Eax, shift, arithmetic: true);
            }
        }
        private void ReadMemoryPair(Access access)
        {
            _emitter.Load(X86.Register.Ecx, 0, X86.Register.Eax);
            _emitter.Load(X86.Register.Ecx, sizeof(uint), X86.Register.Edx);
            if (access.Order == ByteOrder.Big)
                ReverseMemoryPair();
        }
        private void EmitFastRead(Access access, Location result)
        {
            if (!result.IsVector)
            {
                if (result.Type == IrType.I64)
                {
                    ReadMemoryPair(access);
                    WritePair(result);
                }
                else
                {
                    ReadMemoryWord(access);
                    WriteWord(result, X86.Register.Eax);
                }
                return;
            }
            if (access.Order == ByteOrder.Little)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(result.Type, X86.Register.Ecx, 0, destination);
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.F32)
            {
                ReadMemoryWord(access);
                _emitter.MoveGeneralToScalar(X86.Register.Eax, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else if (result.Type == IrType.F64)
            {
                ReadMemoryPair(access);
                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
                _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
                LoadVector(IrType.F64, Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
            else
            {
                for (int word = 0; word < AllocationConstants.SlotBytes / sizeof(uint); word++)
                {
                    _emitter.Load(X86.Register.Ecx, word * sizeof(uint), X86.Register.Eax);
                    _emitter.SwapBytes(X86.Register.Eax);
                    _emitter.Store(X86.Register.Eax, Context,
                        FrameOffsets.Result + AllocationConstants.SlotBytes - (word + 1) * sizeof(uint));
                }
                LoadVector(IrType.V128, Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
        }
        private void EmitFastWrite(Access access, Location value)
        {
            if (value.IsVector && access.Order == ByteOrder.Little)
            {
                int vector = ReadVector(value, VectorScratch);
                StoreVector(value.Type, vector, X86.Register.Ecx, 0);
                return;
            }
            if (value.Type == IrType.V128)
            {
                int vector = ReadVector(value, VectorScratch);
                StoreVector(IrType.V128, vector, Context, FrameOffsets.Result);
                for (int word = 0; word < AllocationConstants.SlotBytes / sizeof(uint); word++)
                {
                    _emitter.Load(Context,
                        FrameOffsets.Result + AllocationConstants.SlotBytes - (word + 1) * sizeof(uint), X86.Register.Eax);
                    _emitter.SwapBytes(X86.Register.Eax);
                    _emitter.Store(X86.Register.Eax, X86.Register.Ecx, word * sizeof(uint));
                }
                return;
            }
            if (value.Type is IrType.I64 or IrType.F64)
            {
                if (value.IsVector)
                {
                    int vector = ReadVector(value, VectorScratch);
                    StoreVector(IrType.F64, vector, Context, FrameOffsets.Result);
                    _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                    _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                }
                else
                    ReadPair(value);
                if (access.Order == ByteOrder.Big)
                    ReverseMemoryPair();
                _emitter.Store(X86.Register.Eax, X86.Register.Ecx, 0);
                _emitter.Store(X86.Register.Edx, X86.Register.Ecx, sizeof(uint));
                return;
            }
            if (value.IsVector)
                _emitter.MoveScalarToGeneral(ReadVector(value, VectorScratch), X86.Register.Eax);
            else
            {
                X86.Register source = ReadWord(value, high: false, X86.Register.Eax);
                if (source != X86.Register.Eax) _emitter.Move(source, X86.Register.Eax);
            }
            if (access.Order == ByteOrder.Big)
                ReverseMemoryWord(access.Bytes);
            _emitter.StoreSized(X86.Register.Eax, X86.Register.Ecx, 0, access.Bytes);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Memory.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            var slow = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            if (_identity.Options.FastMemory)
            {
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1]);
                else
                    EmitFastRead(access, allocation.Result);
                _emitter.Jump(done);
            }
            _emitter.Mark(slow);
            EmitArguments(allocation.Inputs);
            StoreConstantWord(Context, FrameOffsets.AccessId, checked((uint)node.Auxiliary));
            EmitNativeCallback(write ? CallbackSlots.WriteMemory : CallbackSlots.ReadMemory,
                allocation.AcrossCall, checked((uint)node.Immediate));
            if (!write)
                EmitCallbackValue(allocation.Result);
            _emitter.Mark(done);
        }
    }
}
```

### Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs`

Chaque opération IR déclarée reçoit une traduction native ci-dessus. Ce switch s’exécute pendant la compilation ; les blocs résultants n’appellent pas un décodeur managé pour leurs opérations arithmétiques.

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private bool _compiled;

        internal Native.MachineImage Compile()
        {
            ObjectDisposedException.ThrowIf(_compiled, this);
            _compiled = true;
            EmitEntryGuard();
            for (int index = 0; index < _block.Instructions.Length; index++)
            {
                _instructionIndex = index;
                Instruction node = _block.Instructions[index];
                InstructionAllocation allocation = _plan.Instructions[index];
                EmitTransfers(allocation.Before);
                EmitInstruction(node, allocation);
            }
            EmitTerminal();
            byte[] bytes = _emitter.ToArray();
            var unwind = new Native.UnwindDefinition(
                Native.EntryLayout.For(_identity.Target), Native.CodeShape.Body,
                bytes.Length, 0, []);
            return new Native.MachineImage(_identity.Target, bytes, 0, _fixups.ToArray(), unwind);
        }

        private void EmitInstruction(Instruction node, InstructionAllocation allocation)
        {
            Location[] values = allocation.Inputs;
            Location result = allocation.Result;
            switch (node.Op)
            {
                case IrOp.Constant:
                    break;
                case IrOp.Copy:
                    EmitCopy(values[0], result);
                    break;
                case IrOp.LoadState:
                    EmitStateLoad(node.Offset, result);
                    break;
                case IrOp.StoreState:
                    EmitStateStore(node.Offset, values[0]);
                    break;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    EmitIntegerBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.Not:
                case IrOp.Negate:
                    EmitIntegerUnary(node.Op, values[0], result);
                    break;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    EmitIntegerComparison(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    EmitIntegerShift(node.Op, values[0], values[1], result);
                    break;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    EmitConversion(node.Op, values[0], result);
                    break;
                case IrOp.Bitcast:
                    EmitConversion(IrOp.Bitcast, values[0], result);
                    break;
                case IrOp.Select:
                    EmitSelect(values[0], values[1], values[2], result);
                    break;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                case IrOp.VectorAddF32:
                case IrOp.VectorMultiplyF32:
                    EmitVectorBinary(node.Op, values[0], values[1], result);
                    break;
                case IrOp.FloatSqrt:
                    EmitFloatSqrt(values[0], result);
                    break;
                case IrOp.ReadMemory:
                case IrOp.WriteMemory:
                    EmitMemory(node, allocation);
                    break;
                case IrOp.Call:
                    EmitUserCall(node, allocation);
                    break;
                case IrOp.Checkpoint:
                    EmitCheckpoint(node);
                    break;
                default:
                    throw new ArgumentException(IrErrors.Operation);
            }
        }
    }
}
```

## 11. Inventaire d’application du document

Cet inventaire suit l’ordre des contenus ci-dessus. Il ne prescrit aucune application pendant la rédaction. Les sections « Créer » et « Remplacer » fournissent le contenu du fichier ; les sections « Modifier » délimitent le passage complet à remplacer ou l’import à ajouter. Les fichiers existants non cités restent inchangés.

| Ordre | Action | Fichier |
|---:|---|---|
| 1 | Remplacer | `Models/Native.Abi.cs` |
| 2 | Remplacer | `Enums/Native.CallingConvention.cs` |
| 3 | Remplacer | `Services/Native.Platform.cs` |
| 4 | Créer | `Platforms/MacOS/MacOS.X64.Abi.cs` |
| 5 | Créer | `Platforms/MacOS/MacOS.Arm64.Abi.cs` |
| 6 | Créer | `Constants/Native.Code.Mapping.Constants.cs` |
| 7 | Créer | `Services/Native.Code.Mapping.cs` |
| 8 | Créer | `Platforms/Windows/Windows.Code.Mapping.cs` |
| 9 | Créer | `Platforms/Linux/Linux.Code.Mapping.cs` |
| 10 | Créer | `Platforms/MacOS/MacOS.Code.Mapping.cs` |
| 11 | Créer | `Platforms/MacOS/Native/Native.Jit.Mapping.h` |
| 12 | Créer | `Platforms/MacOS/Native/Native.Jit.Mapping.c` |
| 13 | Créer | `Services/Native.Region.Allocator.cs` |
| 14 | Créer | `Services/Native.Code.Pool.cs` |
| 15 | Remplacer | `Services/Native.ExecutableMemory.cs` |
| 16 | Créer | `X64/Constants/X64.CodeBuffer.Constants.cs` |
| 17 | Modifier | `X64/Services/X64.CodeBuffer.cs` |
| 18 | Supprimer | `Platforms/Windows/Windows.ExecutableMemory.cs` |
| 19 | Supprimer | `Platforms/Linux/Linux.ExecutableMemory.cs` |
| 20 | Créer | `Services/Native.Pending.Releases.cs` |
| 21 | Créer | `Contracts/Native.Relocation.cs` |
| 22 | Créer | `Services/Native.Relocations.cs` |
| 23 | Créer | `X64/Services/X64.Emitter.Relocations.cs` |
| 24 | Créer | `X86/Services/X86.Emitter.Relocations.cs` |
| 25 | Créer | `Arm64/Services/Arm64.Emitter.Relocations.cs` |
| 26 | Créer | `Models/Native.Entry.Layout.cs` |
| 27 | Créer | `Contracts/Native.Machine.Image.cs` |
| 28 | Créer | `Services/Native.Windows.Unwind.Encoding.cs` |
| 29 | Créer | `Services/Native.Windows.Arm64.Unwind.Encoding.cs` |
| 30 | Créer | `Services/Native.Dwarf.Unwind.Encoding.cs` |
| 31 | Créer | `Services/Native.Dwarf.Unwind.Actions.cs` |
| 32 | Créer | `Contracts/Native.Unavailable.cs` |
| 33 | Créer | `Services/Native.Availability.cs` |
| 34 | Remplacer | `Platforms/Windows/Windows.Unwind.cs` |
| 35 | Créer | `Services/Native.Dwarf.Registration.cs` |
| 36 | Créer | `Services/Native.Code.Owner.cs` |
| 37 | Créer | `Services/Native.Floating.Probe.cs` |
| 38 | Créer | `Platforms/MacOS/Native/Native.Jit.Mapping.targets` |
| 39 | Modifier | `src/RetroMediaLab.Chips/RetroMediaLab.Chips.csproj` |
| 40 | Créer | `Contracts/Jit.IR.Contracts.cs` |
| 41 | Créer | `Services/Jit.IR.Builder.cs` |
| 42 | Créer | `Services/Jit.IR.Verification.cs` |
| 43 | Créer | `Constants/Jit.IR.Diagnostics.cs` |
| 44 | Créer | `Services/Jit.IR.Dead.Code.cs` |
| 45 | Créer | `Services/Jit.IR.Identity.cs` |
| 46 | Créer | `Services/Jit.IR.Constant.Folding.cs` |
| 47 | Créer | `Services/Jit.IR.Optimization.cs` |
| 48 | Créer | `Services/Jit.IR.State.Forwarding.cs` |
| 49 | Créer | `Contracts/Jit.Allocation.Contracts.cs` |
| 50 | Créer | `Services/Jit.Liveness.cs` |
| 51 | Créer | `Constants/Jit.Register.Pools.cs` |
| 52 | Créer | `Services/Jit.Register.Allocator.cs` |
| 53 | Créer | `Services/Jit.Register.Reservation.cs` |
| 54 | Créer | `Arm64/Constants/Arm64.Jit.Encoding.cs` |
| 55 | Créer | `Arm64/Services/Arm64.Emitter.Jit.cs` |
| 56 | Créer | `X86/Enums/X86.Shift.cs` |
| 57 | Créer | `X86/Constants/X86.Jit.Encoding.cs` |
| 58 | Créer | `X86/Services/X86.Emitter.Jit.cs` |
| 59 | Créer | `Contracts/Jit.Execution.Frame.cs` |
| 60 | Créer | `X86/Constants/X86.Instruction.Encoding.Constants.cs` |
| 61 | Créer | `X86/Constants/X86.Simd.Encoding.Constants.cs` |
| 62 | Créer | `X64/Services/X64.Emitter.Simd.Common.cs` |
| 63 | Créer | `X64/Services/X64.Emitter.Byte.Order.cs` |
| 64 | Créer | `X86/Services/X86.Emitter.Simd.Common.cs` |
| 65 | Créer | `Constants/Native.Floating.Constants.cs` |
| 66 | Créer | `X64/Services/X64.Emitter.Floating.State.cs` |
| 67 | Créer | `X86/Services/X86.Emitter.Floating.State.cs` |
| 68 | Créer | `Services/Jit.Entry.X64.cs` |
| 69 | Créer | `Services/Jit.Entry.X86.cs` |
| 70 | Créer | `Arm64/Constants/Arm64.Frame.Encoding.Constants.cs` |
| 71 | Créer | `Arm64/Services/Arm64.Emitter.Frame.cs` |
| 72 | Créer | `Services/Jit.Entry.Arm64.cs` |
| 73 | Créer | `Arm64/Constants/Arm64.Simd.Common.Constants.cs` |
| 74 | Créer | `Arm64/Services/Arm64.Emitter.Simd.Common.cs` |
| 75 | Créer | `Services/Jit.Entry.cs` |
| 76 | Créer | `Services/Jit.Frame.Memory.cs` |
| 77 | Créer | `Constants/Jit.Memory.Constants.cs` |
| 78 | Créer | `Contracts/Jit.Memory.Layout.cs` |
| 79 | Créer | `Contracts/Jit.Code.Identity.cs` |
| 80 | Créer | `Services/Native.Shared.Code.Cache.cs` |
| 81 | Créer | `Contracts/Jit.Block.Links.cs` |
| 82 | Créer | `Services/Jit.Link.Memory.cs` |
| 83 | Créer | `Services/Jit.Block.Binding.cs` |
| 84 | Créer | `Services/Jit.Dependency.Index.cs` |
| 85 | Créer | `Services/Jit.Dependency.Ticket.cs` |
| 86 | Créer | `Services/Jit.Dependency.Invalidation.cs` |
| 87 | Créer | `Constants/Jit.Callback.Constants.cs` |
| 88 | Créer | `Contracts/Jit.Callback.Effect.cs` |
| 89 | Créer | `Services/Jit.Callback.Convention.cs` |
| 90 | Créer | `Services/Jit.Native.Page.Table.cs` |
| 91 | Créer | `Services/Jit.Native.Page.Table.Mapping.cs` |
| 92 | Créer | `Services/Jit.Native.Memory.Kernel.cs` |
| 93 | Créer | `Services/Jit.Native.Memory.Aliases.cs` |
| 94 | Créer | `Services/Jit.Native.Memory.Mapping.cs` |
| 95 | Créer | `Services/Jit.Memory.Value.Codec.cs` |
| 96 | Créer | `Services/Jit.Native.Memory.Access.cs` |
| 97 | Créer | `Contracts/Jit.Frontend.cs` |
| 98 | Créer | `Services/Jit.Compilation.Work.cs` |
| 99 | Créer | `Services/Jit.Compilation.Queue.cs` |
| 100 | Créer | `Services/Jit.Compilation.Queue.Lifecycle.cs` |
| 101 | Créer | `Services/Jit.Floating.Environment.cs` |
| 102 | Créer | `Services/Jit.Pending.Signals.cs` |
| 103 | Créer | `Services/Jit.Execution.Clock.cs` |
| 104 | Créer | `Services/Jit.Callback.Bridge.cs` |
| 105 | Créer | `Services/Jit.Memory.Context.cs` |
| 106 | Créer | `Services/Jit.Binding.Registry.cs` |
| 107 | Créer | `Contracts/Jit.Runtime.Policy.cs` |
| 108 | Créer | `Services/Jit.Execution.Engine.cs` |
| 109 | Créer | `Services/Jit.Execution.Compilation.cs` |
| 110 | Créer | `Services/Jit.Execution.Run.cs` |
| 111 | Créer | `Services/Jit.Execution.Lifecycle.cs` |
| 112 | Créer | `Services/Jit.Compilation.Service.cs` |
| 113 | Créer | `Services/Compilation/X64/Jit.X64.Values.cs` |
| 114 | Créer | `Services/Compilation/X64/Jit.X64.Integer.cs` |
| 115 | Créer | `Services/Compilation/X64/Jit.X64.Vector.cs` |
| 116 | Créer | `Services/Compilation/X64/Jit.X64.State.cs` |
| 117 | Créer | `Services/Compilation/X64/Jit.X64.Call.Arguments.cs` |
| 118 | Créer | `Services/Compilation/X64/Jit.X64.Calls.cs` |
| 119 | Créer | `Services/Compilation/X64/Jit.X64.Control.cs` |
| 120 | Créer | `Services/Compilation/X64/Jit.X64.Links.cs` |
| 121 | Créer | `Services/Compilation/X64/Jit.X64.Memory.Lookup.cs` |
| 122 | Créer | `Services/Compilation/X64/Jit.X64.Memory.Data.cs` |
| 123 | Créer | `Services/Compilation/X64/Jit.X64.Memory.cs` |
| 124 | Créer | `Services/Compilation/X64/Jit.X64.Compiler.cs` |
| 125 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Values.cs` |
| 126 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Integer.cs` |
| 127 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Vector.cs` |
| 128 | Créer | `Services/Compilation/Arm64/Jit.Arm64.State.cs` |
| 129 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Control.cs` |
| 130 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Calls.cs` |
| 131 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Links.cs` |
| 132 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Memory.Lookup.cs` |
| 133 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Memory.Data.cs` |
| 134 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Memory.cs` |
| 135 | Créer | `Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` |
| 136 | Créer | `Services/Compilation/X86/Jit.X86.Values.cs` |
| 137 | Créer | `Services/Compilation/X86/Jit.X86.Integer.cs` |
| 138 | Créer | `Services/Compilation/X86/Jit.X86.Shifts.cs` |
| 139 | Créer | `Services/Compilation/X86/Jit.X86.Vector.cs` |
| 140 | Créer | `Services/Compilation/X86/Jit.X86.State.cs` |
| 141 | Créer | `Services/Compilation/X86/Jit.X86.Control.cs` |
| 142 | Créer | `Services/Compilation/X86/Jit.X86.Calls.cs` |
| 143 | Créer | `Services/Compilation/X86/Jit.X86.Links.cs` |
| 144 | Créer | `Services/Compilation/X86/Jit.X86.Memory.Lookup.cs` |
| 145 | Créer | `Services/Compilation/X86/Jit.X86.Memory.Data.cs` |
| 146 | Créer | `Services/Compilation/X86/Jit.X86.Memory.cs` |
| 147 | Créer | `Services/Compilation/X86/Jit.X86.Compiler.cs` |

Les chemins abrégés commencent dans `src/RetroMediaLab.Chips/Common/Dynarec/`. Les chemins extérieurs à cette base sont écrits intégralement. Les deux anciennes sous-classes mémoire Windows/Linux sont les seules suppressions proposées. Aucun alias de type ou second émetteur n’est ajouté.

## 12. Bilan de rédaction et limites de validation

La proposition contient désormais la plateforme et les ABI, les mappings et la publication, l’IR et ses passes, la vivacité et l’allocation, les trampolines, les caches et liens propres aux instances, le noyau fastmem, les captures asynchrones, le pilote et les trois backends natifs. `CompilationService.CompileBody()` sélectionne effectivement ces backends ; le pilote appelle effectivement leurs images via le trampoline. Il n’y a ni `DynamicMethod`, ni retour au décodeur de l’interpréteur pour les opérateurs natifs traduits.

La relecture a notamment conduit aux corrections suivantes, intégrées dans les blocs concernés :

- Description Windows x64 de la frame réellement émise, sans faux registre de frame RBP.
- Conservation de la mémoire et des métadonnées tant que leur retrait n’a pas réussi.
- Séparation entre faute immédiate et invalidation différée après achèvement de l’instruction.
- Conservation des bindings retirés jusqu’au retour natif, y compris pour la résolution du callback courant.
- Comptabilité des cycles variables et de l’avancement matériel déjà effectué, sans double avancement.
- Réévaluation des échéances et passage au chemin lent des accès suivants lorsque nécessaire.
- Préservation d’une interruption arrivée en même temps qu’une demande d’arrêt.
- Déductions de capacités natives depuis le processus et le masque MXCSR réel ; absence de DAZ supposé.
- Protection des ressources des callbacks, fermeture des files et attente de leurs travaux.
- Mise en cache du délégué de publication au lieu de sa reconstruction au dispatch.
- Traitement explicite des adresses et compteurs 64 bits sur le backend x86.
- Inversion de la valeur entière, y compris des deux moitiés d’un V128 big-endian.
- Unification de l’ancienne API mémoire avec les arènes, et suppression de l’écriture directe dans sa vue RX par `X64.CodeBuffer.Create()`.

Ces points décrivent une relecture du code proposé et de ses consommateurs, **pas des résultats d’exécution**. Les références sont identifiées dans les sections concernées ; les adaptations à C#, aux contrats RML et aux formats système sont explicites. Le document n’est pas un portage intégral 1:1 de Ryubing, Dynarmic ou des autres émulateurs.

### Plateformes décrites

| Processus hôte | Windows | Linux | macOS |
|---|---|---|---|
| x86 32 bits | Backend et ABI écrits | Backend et ABI écrits ; disponibilité d’un runtime compatible non affirmée | Non applicable aux macOS modernes |
| x86-64 | Backend et ABI écrits | Backend et ABI écrits | Backend, ABI et pont natif écrits |
| ARM64 | Backend et ABI écrits | Backend et ABI écrits | Backend, ABI et pont natif écrits |

Le code est compilé pour l’architecture du processus qui l’héberge ; il ne réutilise pas les offsets CLR x64 pour exécuter une image ARM64. Les droits de génération de code restent soumis à la politique du système et du processus hôte, notamment à sa signature sous macOS. Une indisponibilité reconnue ne devient pas une instruction matérielle inventée.

### Portée du commun

« Réutilisable par une puce » signifie qu’un frontend traduit son ISA et fournit ses règles observables. Le commun ne devine ni ses opcodes, ni ses fréquences, ni son bus, ni ses particularités flottantes. Les primitives IR sont celles définies intégralement dans ce document ; un comportement invité différent doit être abaissé explicitement ou passer par un helper de sémantique approprié. Aucune machine complète n’est ajoutée à Chips.

Les frontends spécifiques des CPU existants ne sont pas remplacés dans ce document consacré au commun. Leurs consommateurs actuels de mémoire native sont conservés et raccordés au même pool. L’utilisation du nouveau compilateur par une puce passe par `IFrontend` et `CompilationService.CreateEngine()` ; l’existence du service ne constitue pas à elle seule une modification du moteur sélectionné par cette puce.

Les blocs natifs écrits ici ne créent pas d’objets managés pendant leurs instructions arithmétiques. Les compilations, installations, changements de mapping et agrandissements de tampons sont des chemins froids distincts. Les callbacks du frontend restent sous sa responsabilité. **Aucune allocation ni performance réelle n’a été mesurée pour cette révision.**

### Instruction utilisateur respectée pendant cette rédaction

Pendant la phase de rédaction, aucun fichier proposé n’avait été extrait dans `src`, aucune compilation, aucun projet de tests, aucun test fonctionnel, aucun benchmark et aucune campagne FPS n’avaient été exécutés. Seul ce Markdown avait été créé et modifié. L’application ultérieure autorisée et ses compilations sont consignées en section 13.

La rédaction et la boucle de corrections par relecture sont terminées pour cette proposition. Cela ne permet pas de certifier un code « parfait », compilable ou fonctionnel sur les différentes plateformes sans l’appliquer et le valider. La demande de perfection reste conservée dans le plan, sans cocher une certification qui n’a pas eu lieu. Aucune modification de production ni validation supplémentaire n’est engagée sans nouvelles instructions.

## 13. Application autorisée au worktree

La demande utilisateur suivante autorise maintenant l’application du code proposé. L’interdiction précédente de modifier la production concernait la rédaction du document. Aucun benchmark ni campagne FPS n’est ajouté à cette application.

- [x] Appliquer les passages de fichiers dans leur ordre documentaire.
  - [x] A001 — Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Abi.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A002 — Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Enums/Native.CallingConvention.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A003 — Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Platform.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A004 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.X64.Abi.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A005 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.Arm64.Abi.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A006 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Code.Mapping.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A007 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Mapping.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A008 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.Code.Mapping.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A009 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.Code.Mapping.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A010 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/MacOS.Code.Mapping.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A011 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.h` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A012 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.c` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A013 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Region.Allocator.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A014 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Pool.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A015 — Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.ExecutableMemory.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A016 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Constants/X64.CodeBuffer.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A017 — Modifier `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.CodeBuffer.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A018 — Supprimer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.ExecutableMemory.cs` : supprimer le fichier devenu inutile.
  - [x] A019 — Supprimer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Linux/Linux.ExecutableMemory.cs` : supprimer le fichier devenu inutile.
  - [x] A020 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Pending.Releases.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A021 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Relocation.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A022 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Relocations.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A023 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Relocations.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A024 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Relocations.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A025 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Relocations.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A026 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Entry.Layout.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A027 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Machine.Image.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A028 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Windows.Unwind.Encoding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A029 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Windows.Arm64.Unwind.Encoding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A030 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Dwarf.Unwind.Encoding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A031 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Dwarf.Unwind.Actions.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A032 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Native.Unavailable.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A033 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Availability.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A034 — Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/Windows/Windows.Unwind.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A035 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Dwarf.Registration.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A036 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Owner.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A037 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Floating.Probe.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A038 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Platforms/MacOS/Native/Native.Jit.Mapping.targets` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A039 — Modifier `src/RetroMediaLab.Chips/RetroMediaLab.Chips.csproj` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A040 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A041 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A042 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A043 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.IR.Diagnostics.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A044 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Dead.Code.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A045 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Identity.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A046 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Constant.Folding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A047 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Optimization.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A048 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.State.Forwarding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A049 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Allocation.Contracts.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A050 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Liveness.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A051 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Register.Pools.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A052 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A053 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Reservation.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A054 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Jit.Encoding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A055 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Jit.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A056 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Enums/X86.Shift.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A057 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Jit.Encoding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A058 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Jit.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A059 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Execution.Frame.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A060 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Instruction.Encoding.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A061 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Constants/X86.Simd.Encoding.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A062 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Simd.Common.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A063 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Byte.Order.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A064 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Simd.Common.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A065 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Floating.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A066 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Floating.State.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A067 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Floating.State.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A068 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.X64.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A069 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.X86.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A070 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Frame.Encoding.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A071 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Frame.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A072 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.Arm64.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A073 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Constants/Arm64.Simd.Common.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A074 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Simd.Common.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A075 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Entry.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A076 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A077 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Memory.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A078 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Memory.Layout.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A079 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A080 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A081 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Block.Links.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A082 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Link.Memory.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A083 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A084 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Dependency.Index.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A085 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Dependency.Ticket.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A086 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Dependency.Invalidation.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A087 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Callback.Constants.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A088 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Callback.Effect.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A089 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Convention.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A090 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Page.Table.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A091 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Page.Table.Mapping.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A092 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Kernel.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A093 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Aliases.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A094 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Mapping.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A095 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Memory.Value.Codec.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A096 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Access.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A097 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A098 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Work.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A099 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A100 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A101 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Floating.Environment.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A102 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Pending.Signals.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A103 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Clock.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A104 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A105 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Memory.Context.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A106 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A107 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Runtime.Policy.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A108 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A109 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A110 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A111 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Lifecycle.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A112 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Service.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A113 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Values.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A114 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Integer.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A115 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Vector.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A116 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.State.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A117 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Call.Arguments.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A118 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Calls.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A119 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Control.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A120 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Links.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A121 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Memory.Lookup.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A122 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Memory.Data.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A123 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Memory.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A124 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A125 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Values.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A126 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Integer.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A127 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Vector.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A128 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.State.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A129 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Control.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A130 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Calls.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A131 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Links.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A132 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Memory.Lookup.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A133 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Memory.Data.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A134 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Memory.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A135 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A136 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Values.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A137 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Integer.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A138 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Shifts.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A139 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Vector.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A140 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.State.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A141 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Control.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A142 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Calls.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A143 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Links.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A144 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Memory.Lookup.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A145 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Memory.Data.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A146 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Memory.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
  - [x] A147 — Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs` : écrire le contenu ou le remplacement complet de la section correspondante.
- [x] Corriger et vérifier l’intégration ciblée.
  - [x] Modifier ce document et les seuls fichiers concernés pour corriger les défauts de compilation rencontrés, avec leurs causes.
    - [x] Corriger `Services/Jit.Callback.Bridge.cs` et son bloc documentaire : lire `Slot.Low` au lieu du membre inexistant `Slot.Lo`.
  - [x] Modifier ce document avec les résultats de compilation Chips Debug et Release, le contrôle du diff et les limites de validation.

### Résultats de l’application — 18 décembre 2026

- 138 fichiers créés, cinq fichiers remplacés, deux fichiers modifiés et deux anciennes sous-classes mémoire supprimées, conformément aux sections du document.
- Correction de compilation : `Jit.Callback.Bridge.cs` lisait `Slot.Lo`, membre inexistant ; le code et son bloc documentaire lisent désormais `Slot.Low`.
- `dotnet build src/RetroMediaLab.Chips/RetroMediaLab.Chips.csproj -c Debug --no-restore -v minimal` : réussite, zéro erreur, zéro avertissement.
- Même compilation avec `-c Release` : réussite, zéro erreur, zéro avertissement.
- Contrôle des 147 actions : aucun écart entre les contenus documentés corrigés et les fichiers appliqués ; les deux suppressions sont effectives.
- `git diff --check` : aucun défaut signalé.

Les assemblies sont conservées dans `src/RetroMediaLab.Chips/bin/Debug/net10.0/retromedialab.chips.dll` et `src/RetroMediaLab.Chips/bin/Release/net10.0/retromedialab.chips.dll`.

Ces compilations Windows ne prouvent ni l’exécution des blocs générés, ni leur équivalence fonctionnelle, ni leurs performances, ni le déploiement du pont natif macOS. Aucun test fonctionnel, benchmark, campagne FPS, modification de frontend CPU ou commit n’a été ajouté à cette application du document.
