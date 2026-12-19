# Dynarec common — problèmes et corrections

**État courant : corrections Common intégrées au document Execution.Corrections sur demande utilisateur ; détails et validations de la combinaison en fin de document. Les anciennes sections retracent les propositions et prototypes antérieurs.**

Périmètre : `src/RetroMediaLab.Chips/Common/Dynarec/`, code courant fondé sur `36107b1f96a804a04350301fc8e2940cd5003b0f`. Audit statique des chemins utilisés par le 6502. Aucune nouvelle mesure, compilation ou modification de production pendant cet audit.

Le frontend 6502 est audité séparément dans [MOS 6502](../CPU/MOS/Mos6502/Mos6502.Dynarec.Problemes.Corrections.md). Les défauts ci-dessous appartiennent au socle partagé et peuvent toucher d’autres frontends ; leur occurrence effective sur chaque machine n’a pas été mesurée.

## 1. Cache saturé : compilations encore préparées malgré le refus d’installation

**Défaut de pilotage établi dans le code.** `Services/Jit.Binding.Registry.cs`, `Install()`, refuse la publication quand `_keys.Count >= _maximumBindings` :

```csharp
if (_nativeActive || _keys.ContainsKey(identity.Key) ||
    _keys.Count >= _maximumBindings)
    return false;
```

Ce registre ne possède pas de remplacement automatique des entrées froides à saturation. En parallèle, `Services/Jit.Execution.Compilation.cs`, `ObserveForCompilation()`, ne consulte pas cette capacité avant Capture, Verify, création de CodeIdentity et demande de compilation. Pour une clé nouvelle devenue chaude, il peut continuer à fabriquer le bloc, chercher ou compiler son code, puis échouer à l’installer.

Le compteur de chaleur est remis à RetryDispatches avant cette tentative. Une nouvelle série de passages peut donc recommencer le travail. Le parcours de publication consomme/libère bien la lease lors du refus ; ce contrôle de durée de vie n’empêche pas le travail perdu. Les clés arrivées après saturation restent interprétées tant que la capacité n’est pas libérée.

**Impact :** captures et allocations d’IR répétées, recherches de cache et compilations potentiellement répétées pendant l’émulation, malgré un résultat natif inutilisable. Le frontend 6502 fixe MaximumBindings à 16 384 ; il n’est pas établi que ce seuil a été atteint dans les passages Elite enregistrés.

**Correction à préparer :** coordonner admission et capacité avant la capture ; représenter le refus de capacité distinctement d’un doublon ; définir un remplacement des entrées froides avec les retraits/invalidation de liens existants et la libération différée pendant l’exécution native. Un simple arrêt des compilations lorsque le cache est plein évite du travail perdu mais ne résout pas la conservation indéfinie du premier ensemble de blocs.

Fichiers concernés : `Jit.Execution.Compilation.cs`, `Jit.Binding.Registry.cs`, politique de cache et file de publication. Préserver les leases, les liens entrants et la règle de non-libération de code encore utilisé.

## 2. Suivi de chaleur non borné par la politique de cache

**Croissance non bornée par MaximumBindings établie.** `Jit.Execution.Engine.cs` déclare `_heat` comme Dictionary<Key,uint>. `ObserveForCompilation()` y ajoute les clés visitées ; aucune limite de capacité ni éviction de cette table n’est appliquée. Les nettoyages identifiés se produisent à l’invalidation, au retry global et à la fermeture, pas à l’installation d’un bloc ou à l’atteinte du nombre maximal de bindings.

Il ne s’agit pas d’une fuite d’objet après fermeture : c’est une rétention potentiellement importante pendant une session visitant beaucoup de clés. Les clés par phase et PC du 6502 amplifient la population possible. Aucun volume alloué précis n’est revendiqué sans mesure.

**Correction à préparer :** borner cette table et coordonner ses entrées avec les bindings et demandes en attente ; conserver une information de refroidissement contrôlée pour les refus afin de ne pas recompiler en boucle. Supprimer simplement une entrée après installation, sans traiter la saturation et le retour aux clés retirées, ne suffit pas.

## 3. Identité et copies complètes avant de découvrir un code déjà disponible

**Travail à froid et lors des reprises de compilation établi.** `ObserveForCompilation()` appelle Capture et Verify, crée CodeIdentity, puis seulement `_code.TryAcquire(identity, ...)`. Le constructeur de `Contracts/Jit.Code.Identity.cs` clone le bloc, le vérifie, copie les layouts et calcule une empreinte sur instructions, types, accès, dépendances, snapshot et arguments des appels. `CreateCompilationBlock()` reclone ensuite le bloc pour compiler. Le constructeur d’IrBlock copie notamment GuestSnapshot.

La clé complète est incorporée au hash et à l’égalité. Cela est légitime pour un bloc contenant des adresses/checkpoints fixes ; en revanche, le contrat ne permet pas à un frontend de partager automatiquement un kernel identique spécialisé uniquement par son état d’exécution. Le frontend 6502 inclut un snapshot de sa table immuable de décodage dans les blocs de phase.

**Correction à préparer :** séparer données IR immuables partageables, identité sémantique du code et binding d’exécution lorsque leurs contrats l’autorisent ; éviter les clones/vérifications redondants après validation de l’immutabilité. Ne pas retirer globalement Key ou GuestSnapshot du hash : cela pourrait faire réutiliser un code incorrect pour d’autres frontends.

## 4. Callback générique : coût important répété par les frontends bavards

**Chemin chaud établi, pas suppression aveugle des contrôles.** Dans `Services/Compilation/X64/Jit.X64.Calls.cs`, EmitNativeCallback : sauvegarde les registres vivants, prépare arguments/checkpoint/cycles, effectue StoreMxcsr/LoadMxcsr pour le passage invité/hôte, appelle la table puis restaure l’environnement et les registres.

`Services/Jit.Callback.Bridge.cs`, Dispatch/Execute : résout GCHandle et WeakReference, vérifie propriétaire/frame, résout l’identité, synchronise le point d’instruction, valide helper et arguments, passe par l’interface du frontend, tient les cycles à jour et actualise l’environnement flottant. `Services/Jit.Execution.Clock.cs`, RefreshHorizon, redemande le budget du frontend après chaque helper.

Ce coût est certain ; sa part dans les FPS ne l’est pas. Le 6502 l’encaisse plusieurs fois par phase. Les helpers n’exposent pas de contrat fin permettant ici de conserver seulement les champs CPU réellement nécessaires à chaque appel.

**Correction à préparer :** réduire les callbacks à la source, puis spécialiser les signatures et effets des helpers. Pour les blocs exclusivement entiers, rendre la gestion de l’environnement flottant conditionnelle à un contrat démontré, en préservant les attentes des callbacks gérés et des autres frontends. Les protections de thread, d’exception, de durée de vie et d’ABI ne doivent pas simplement être supprimées.

## 5. Acquisition du frame et références de durée de vie à chaque rentrée native

**Surcoût commun établi.** `Services/Jit.Execution.Run.cs`, RunNative, acquiert une lease FrameMemory, ajoute une référence SafeHandle mémoire, entre dans le pont callbacks et le registre de bindings, configure le frame puis exécute le point d’entrée. `Services/Jit.Frame.Memory.cs` utilise un verrou dans Acquire, GetPointer et End ; le pont ajoute sa propre référence de durée de vie.

La lease est un **ref struct** : elle n’ajoute pas un objet managé à chaque acquisition. Affirmer une allocation de Lease par entrée serait faux. Les buffers sont réutilisés et ne sont agrandis que lorsque la capacité demandée augmente.

**Correction à examiner :** étendre la portée de l’acquisition au pilote Run si ses invariants de réentrance, d’invalidation, de transfert et de fermeture le permettent, plutôt qu’à chaque retour de lien manquant. Le gain est à mesurer ; les protections de ressources doivent être maintenues. La première priorité reste de limiter ces rentrées et la granularité excessive du frontend.

## 6. Optimisations IR interrompues par les effets de bord conservateurs

`Contracts/Jit.IR.Contracts.cs` classe Call, ReadMemory, WriteMemory, If et EndIf comme barrières. `Services/Jit.IR.State.Forwarding.cs` efface également son suivi aux checkpoints et guards. C’est une protection fonctionnelle cohérente en l’absence de description plus fine des effets, mais des micro-blocs riches en helpers perdent rapidement les possibilités de propagation de registres/état.

**Correction à préparer :** décrire les effets des appels et accès pour lever seulement les barrières prouvées inutiles ; optimiser sur des blocs suffisamment longs. Enlever arbitrairement IsBarrier ou ignorer les alias de mémoire serait une régression de fidélité.

## 7. Points contrôlés qui ne sont pas déclarés défectueux

- Les trois backends possèdent les sorties de liens Taken/NotTaken ; le frontend 6502 ne les expose pas pour ses choix internes. La correction de ce point appartient au frontend.
- FrameMemory.Lease n’est pas un objet alloué sur le tas à chaque entrée.
- Le 6502 compile des opérations génériques de phase, et relit les opcodes invités à l’exécution. L’absence de dépendance vers des pages de programme dans ce chemin ne prouve donc pas, à elle seule, une invalidation SMC incorrecte.
- Les MXCSR et contrôles de propriété ont un rôle ; leur coût répété ne justifie pas leur suppression sans contrat adapté.

## Priorités et état

1. Corriger l’admission/publication à saturation et borner le suivi de chaleur.
2. Réduire les clonages et identités redondantes en conservant la sécurité du partage.
3. Raffiner les effets des helpers et le passage natif/géré.
4. Examiner la portée des acquisitions et références de ressources.

État lors de l’audit initial : changements identifiés et proposés, non appliqués. Leur application est décrite ci-dessous. Aucun nouveau résultat chiffré, profilage ou validation de toutes les architectures n’est présenté comme effectué. La correction BBC déjà appliquée est indépendante de cet audit du socle.

## 8. Saturation de l’arène native pendant le contrôle machine

Défaut reproduit après les premières corrections : l’arène exécutable de 16 Mio est pleine avant que le registre n’atteigne nécessairement MaximumBindings. Le nombre de bindings n’est donc pas une mesure suffisante de la capacité en octets. L’erreur d’allocation est classée comme indisponibilité temporaire par le chemin normal de publication, mais les mêmes erreurs encore en attente sont agrégées et relancées par `CompilationQueue.Dispose()`.

La comparaison des 32 frames avant/après était identique (contextes, vidéo et PCM). Le passage temporel s’est terminé par une exception à la fermeture ; aucune conclusion de performance validée n’en est tirée. L’utilisateur interdit désormais tout nouveau relevé FPS.

Correction : signaler explicitement la taille native demandée lors de la saturation, retirer les bindings par le mécanisme sûr existant jusqu’à disposer d’une plage contiguë suffisante, et bloquer la préparation de nouvelles compilations tant que cette capacité n’est pas disponible. Une indisponibilité native temporaire déjà prévue par le moteur ne doit pas devenir une erreur inattendue à la fermeture. Ne pas augmenter arbitrairement l’arène.

## Propositions de corrections — retirées des sources

- **Bindings :** remplacement FIFO borné, sans nouvelle écriture dans les liens natifs à chaud. Le retrait existant détache les liens entrants/sortants et conserve la libération différée pendant une exécution active. Ce n’est pas un LRU mesuré : aucune prétention de classement exact des blocs froids.
- **Admission et chaleur :** contrôle avant capture ; dictionnaire et file FIFO de chaleur bornés par MaximumBindings, vidés ensemble lors de l’invalidation, du retry et de la fermeture.
- **IR :** conservation de la copie privée lors de la création de CodeIdentity ; les trois compilateurs lisent cette copie et leurs passes restent en copy-on-write. Le clone supplémentaire d’entrée de compilation est supprimé. Key et GuestSnapshot restent dans l’identité.
- **Helpers :** effets Read/Write explicites, conservateurs par défaut, présents dans les signatures, l’identité et les réécritures. ForwardState conserve les valeurs autour des helpers non écrivants, mais préserve les stores observés par les helpers lecteurs. PrepareHelper conserve par défaut SetInstructionPoint.
- **Flottants :** option explicite ManageFloatingEnvironment, active par défaut. Sa désactivation est refusée pour un bloc flottant/vectoriel ou observant les flags flottants. Les callbacks du chemin entier ne recopient plus l’environnement invité ; l’environnement hôte est toujours restauré avant l’appel géré. Les trois émetteurs sont adaptés ; exécution validée ici uniquement sur Windows x64.
- **Frame :** une lease par Run, agrandissement sous cette lease uniquement entre deux entrées natives ; pointeur du frame stable, SafeHandle et protections de propriété conservés.
- **Arène pleine :** CapacityException transporte la taille demandée ; RegionAllocator vérifie une plage contiguë. Le propriétaire retire des bindings jusqu’à pouvoir réessayer, sans agrandir arbitrairement l’arène. Tant qu’une autre instance occupe encore l’espace nécessaire, l’admission ne recapture pas inutilement le bloc. La fermeture ne relance plus une indisponibilité native déjà traitée comme telle par le moteur.

### Vérifications fonctionnelles

Tests permanents : `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs` et tests 6502 associés. Le test d’arène utilise temporairement 64 Kio, compile/exécute 512 destinations, constate effectivement les refus de capacité puis vérifie la poursuite et le retrait ; il restaure la capacité après libération des propriétaires. Il est isolé des autres tests pour ne pas modifier leur arène en parallèle.

Le projet Chips.Tests complet reste bloqué par ses anciens tests SH-2 inchangés (SH2.Compilation et Sh2NativeDispatch absents). Les nouveaux fichiers permanents sont exécutés avec un projet de sélection temporaire, sans modifier ou désactiver les anciens tests. Dernier état : **101/101 en Release** ; les premières 88 validations ont également réussi en Debug et DebugOptimized. La matrice finale sera consignée après son exécution.

Les identités de kernels paramétrés par PC, les contrats d’effets mémoire plus fins et les gains exacts restent distincts de ces corrections appliquées. Aucun gain de performances n’est déduit des seuls tests fonctionnels.

## Statut documentaire après clarification utilisateur

Les modifications directes de cette intervention sont retirées des sources. Le code ci-dessous est une **proposition**, pas une correction livrée ni une optimisation validée. Les tests et mesures précédents portent sur des binaires expérimentaux conservés. Le raccordement BBC préexistant est conservé. La version sans partage des kernels a régressé à 38,757 FPS Release ; elle ne doit pas être retenue comme optimisation réussie. Le prototype avec partage explicite du PC reste à mesurer et son test de partage entre deux PC reste à compléter.

### `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs
@@ -7,22 +7,24 @@
 
     internal readonly record struct CodeOptions(
         bool Optimize, bool FastMemory, bool DirectLinking,
-        bool ForwardGuestState = true);
+        bool ForwardGuestState = true, bool GuestFloatingEnvironment = true, bool ParameterizedPc = false, bool TrackHelperStateWrites = false);
 
     internal sealed class CodeIdentity : IEquatable<CodeIdentity>
     {
         private readonly IrBlock _block;
+        private readonly Key _bindingKey;
         private readonly MemoryLayout[] _memoryLayouts;
         private readonly int _hash;
         internal FrontendContract Frontend { get; }
         internal Native.Target Target { get; }
         internal CodeOptions Options { get; }
-        internal Key Key => _block.Key;
+        internal Key Key => _bindingKey;
         internal uint BaseCycles => _block.Terminal.Cycles;
         internal int RequiredHomeBytes => checked(_block.Types.Length * AllocationConstants.SlotBytes);
         internal int RequiredArguments => Math.Max(RegisterPools.MemoryHelperArguments,
             _block.Calls.Length == 0 ? 0 : _block.Calls.Max(call => call.Arguments.Length));
         internal Access GetAccess(int index) => _block.Accesses[index];
+        internal ReadOnlySpan<Dependency> CapturedDependencies => _block.Dependencies;
         internal Dependency[] CopyDependencies() => (Dependency[])_block.Dependencies.Clone();
         internal ReadOnlySpan<MemoryLayout> MemoryLayouts => _memoryLayouts;
 
@@ -33,8 +35,14 @@
             Target = target;
             Options = options;
             _memoryLayouts = memoryLayouts.ToArray();
-            _block = Clone(block);
+            _bindingKey = block.Key;
+            _block = Clone(block, options.ParameterizedPc);
             Verify(_block);
+            if (!options.GuestFloatingEnvironment &&
+                (_block.FloatingStatusObservable ||
+                 _block.Types.Any(type => type is not (IrType.I32 or IrType.I64)) ||
+                 _block.Instructions.Any(node => node.Op is IrOp.ClearFloatingStatus or IrOp.ReadFloatingStatus)))
+                throw new ArgumentException(IrErrors.Type);
             foreach (MemoryLayout layout in _memoryLayouts) layout.Validate();
             if (_memoryLayouts.Select(layout => layout.Space).Distinct().Count() != _memoryLayouts.Length)
                 throw new ArgumentException(IrErrors.Access);
@@ -60,13 +68,16 @@
             foreach (CallSite call in _block.Calls)
             {
                 hash.Add(call.Helper);
+                hash.Add(call.StateEffects);
                 hash.Add(call.Arguments.Length);
                 foreach (Value argument in call.Arguments) hash.Add(argument);
             }
             _hash = hash.ToHashCode();
         }
 
-        internal IrBlock CreateCompilationBlock() => Clone(_block);
+        // This snapshot is privately owned. Compiler passes must use copy-on-write;
+        // no frontend retains its arrays. Keep Key and GuestSnapshot in identity.
+        internal IrBlock ReadCompilationBlock() => _block;
 
         public bool Equals(CodeIdentity? other)
         {
@@ -88,7 +99,7 @@
             {
                 CallSite left = _block.Calls[index];
                 CallSite right = other._block.Calls[index];
-                if (left.Helper != right.Helper || !left.Arguments.SequenceEqual(right.Arguments))
+                if (left.Helper != right.Helper || left.StateEffects != right.StateEffects || !left.Arguments.SequenceEqual(right.Arguments))
                     return false;
             }
             return true;
@@ -97,9 +108,24 @@
         public override bool Equals(object? other) => other is CodeIdentity identity && Equals(identity);
         public override int GetHashCode() => _hash;
 
-        private static IrBlock Clone(IrBlock block)
-            => new(block.Key, block.StateBytes, block.Instructions, block.Types,
+        private static IrBlock Clone(IrBlock block, bool parameterizedPc)
+        {
+            Instruction[] instructions = block.Instructions;
+            Key codeKey = block.Key;
+            if (parameterizedPc)
+            {
+                // Explicit frontend contract: all other PC uses are runtime state
+                // loads. Only one entry checkpoint may be made relative to the binding.
+                Instruction[] checkpoints = instructions.Where(node => node.Op == IrOp.Checkpoint).ToArray();
+                if (checkpoints.Length != 1 || checkpoints[0].Immediate != block.Key.Pc || checkpoints[0].High != 0)
+                    throw new ArgumentException(IrErrors.Capture);
+                instructions = instructions.Select(node => node.Op == IrOp.Checkpoint
+                    ? node with { Immediate = 0 } : node).ToArray();
+                codeKey = codeKey with { Pc = 0 };
+            }
+            return new(codeKey, block.StateBytes, instructions, block.Types,
                 block.Accesses, block.Calls, block.Dependencies,
                 block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);
+        }
     }
 }
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct FrontendContract(
        Guid Id, ulong Revision, ulong StateLayout, ulong HelperLayout);

    internal readonly record struct CodeOptions(
        bool Optimize, bool FastMemory, bool DirectLinking,
        bool ForwardGuestState = true, bool GuestFloatingEnvironment = true, bool ParameterizedPc = false, bool TrackHelperStateWrites = false);

    internal sealed class CodeIdentity : IEquatable<CodeIdentity>
    {
        private readonly IrBlock _block;
        private readonly Key _bindingKey;
        private readonly MemoryLayout[] _memoryLayouts;
        private readonly int _hash;
        internal FrontendContract Frontend { get; }
        internal Native.Target Target { get; }
        internal CodeOptions Options { get; }
        internal Key Key => _bindingKey;
        internal uint BaseCycles => _block.Terminal.Cycles;
        internal int RequiredHomeBytes => checked(_block.Types.Length * AllocationConstants.SlotBytes);
        internal int RequiredArguments => Math.Max(RegisterPools.MemoryHelperArguments,
            _block.Calls.Length == 0 ? 0 : _block.Calls.Max(call => call.Arguments.Length));
        internal Access GetAccess(int index) => _block.Accesses[index];
        internal ReadOnlySpan<Dependency> CapturedDependencies => _block.Dependencies;
        internal Dependency[] CopyDependencies() => (Dependency[])_block.Dependencies.Clone();
        internal ReadOnlySpan<MemoryLayout> MemoryLayouts => _memoryLayouts;

        internal CodeIdentity(FrontendContract frontend, Native.Target target,
            CodeOptions options, ReadOnlySpan<MemoryLayout> memoryLayouts, IrBlock block)
        {
            Frontend = frontend;
            Target = target;
            Options = options;
            _memoryLayouts = memoryLayouts.ToArray();
            _bindingKey = block.Key;
            _block = Clone(block, options.ParameterizedPc);
            Verify(_block);
            if (!options.GuestFloatingEnvironment &&
                (_block.FloatingStatusObservable ||
                 _block.Types.Any(type => type is not (IrType.I32 or IrType.I64)) ||
                 _block.Instructions.Any(node => node.Op is IrOp.ClearFloatingStatus or IrOp.ReadFloatingStatus)))
                throw new ArgumentException(IrErrors.Type);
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
                hash.Add(call.StateEffects);
                hash.Add(call.Arguments.Length);
                foreach (Value argument in call.Arguments) hash.Add(argument);
            }
            _hash = hash.ToHashCode();
        }

        // This snapshot is privately owned. Compiler passes must use copy-on-write;
        // no frontend retains its arrays. Keep Key and GuestSnapshot in identity.
        internal IrBlock ReadCompilationBlock() => _block;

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
                if (left.Helper != right.Helper || left.StateEffects != right.StateEffects || !left.Arguments.SequenceEqual(right.Arguments))
                    return false;
            }
            return true;
        }

        public override bool Equals(object? other) => other is CodeIdentity identity && Equals(identity);
        public override int GetHashCode() => _hash;

        private static IrBlock Clone(IrBlock block, bool parameterizedPc)
        {
            Instruction[] instructions = block.Instructions;
            Key codeKey = block.Key;
            if (parameterizedPc)
            {
                // Explicit frontend contract: all other PC uses are runtime state
                // loads. Only one entry checkpoint may be made relative to the binding.
                Instruction[] checkpoints = instructions.Where(node => node.Op == IrOp.Checkpoint).ToArray();
                if (checkpoints.Length != 1 || checkpoints[0].Immediate != block.Key.Pc || checkpoints[0].High != 0)
                    throw new ArgumentException(IrErrors.Capture);
                instructions = instructions.Select(node => node.Op == IrOp.Checkpoint
                    ? node with { Immediate = 0 } : node).ToArray();
                codeKey = codeKey with { Pc = 0 };
            }
            return new(codeKey, block.StateBytes, instructions, block.Types,
                block.Accesses, block.Calls, block.Dependencies,
                block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs
@@ -17,8 +17,10 @@
     {
         private readonly IrType[] _arguments;
         internal IrType? Result { get; }
+        internal HelperStateEffects StateEffects { get; }
         internal ReadOnlySpan<IrType> Arguments => _arguments;
-        internal HelperSignature(IrType? result, ReadOnlySpan<IrType> arguments)
+        internal HelperSignature(IrType? result, ReadOnlySpan<IrType> arguments,
+            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
         {
             if (result is IrType type && !Enum.IsDefined(type))
                 throw new ArgumentException(IrErrors.Type);
@@ -27,6 +29,9 @@
                 if (!Enum.IsDefined(argument))
                     throw new ArgumentException(IrErrors.Type);
             }
+            if ((stateEffects & ~HelperStateEffects.ReadWrite) != 0)
+                throw new ArgumentException(IrErrors.Type);
+            StateEffects = stateEffects;
             Result = result;
             _arguments = arguments.ToArray();
         }
@@ -44,12 +49,19 @@
     internal interface IFrontend
     {
         FrontendContract Contract { get; }
+        // False only for frontends using integer IR exclusively and callbacks
+        // which do not change the host floating-point control environment.
+        bool UsesGuestFloatingEnvironment => true;
         nint StatePointer { get; }
         int StateBytes { get; }
         IReadOnlyList<HelperSignature> Helpers { get; }
         Key GetKey();
         void CommitKey(Key key);
         void SetInstructionPoint(Key instruction);
+        void PrepareHelper(int helper, Key instruction) => SetInstructionPoint(instruction);
+        // Opt-in frontends guarantee that writable helpers export canonical state.
+        // Legacy frontends retain their full synchronization through this default.
+        void PrepareHelper(int helper, Key instruction, bool stateDirty) => PrepareHelper(helper, instruction);
         CaptureResult Capture(Key key);
         StepResult InterpretInstruction();
         StepResult HandleFault();
```

Nouveau fichier proposé complet :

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
        internal HelperStateEffects StateEffects { get; }
        internal ReadOnlySpan<IrType> Arguments => _arguments;
        internal HelperSignature(IrType? result, ReadOnlySpan<IrType> arguments,
            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
        {
            if (result is IrType type && !Enum.IsDefined(type))
                throw new ArgumentException(IrErrors.Type);
            foreach (IrType argument in arguments)
            {
                if (!Enum.IsDefined(argument))
                    throw new ArgumentException(IrErrors.Type);
            }
            if ((stateEffects & ~HelperStateEffects.ReadWrite) != 0)
                throw new ArgumentException(IrErrors.Type);
            StateEffects = stateEffects;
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
        // False only for frontends using integer IR exclusively and callbacks
        // which do not change the host floating-point control environment.
        bool UsesGuestFloatingEnvironment => true;
        nint StatePointer { get; }
        int StateBytes { get; }
        IReadOnlyList<HelperSignature> Helpers { get; }
        Key GetKey();
        void CommitKey(Key key);
        void SetInstructionPoint(Key instruction);
        void PrepareHelper(int helper, Key instruction) => SetInstructionPoint(instruction);
        // Opt-in frontends guarantee that writable helpers export canonical state.
        // Legacy frontends retain their full synchronization through this default.
        void PrepareHelper(int helper, Key instruction, bool stateDirty) => PrepareHelper(helper, instruction);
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs
@@ -53,15 +53,29 @@
         internal bool IsBarrier => Op is IrOp.ReadMemory or IrOp.WriteMemory or IrOp.Call or IrOp.If or IrOp.EndIf;
     }
 
+    [Flags]
+    internal enum HelperStateEffects : byte
+    {
+        None = 0,
+        Read = 1,
+        Write = 2,
+        ReadWrite = Read | Write
+    }
+
     internal sealed class CallSite
     {
         private readonly Value[] _arguments;
         internal int Helper { get; }
+        internal HelperStateEffects StateEffects { get; }
         internal ReadOnlySpan<Value> Arguments => _arguments;
-        internal CallSite(int helper, ReadOnlySpan<Value> arguments)
+        internal CallSite(int helper, ReadOnlySpan<Value> arguments,
+            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
         {
             ArgumentOutOfRangeException.ThrowIfNegative(helper);
+            if ((stateEffects & ~HelperStateEffects.ReadWrite) != 0)
+                throw new ArgumentException(IrErrors.Type);
             Helper = helper;
+            StateEffects = stateEffects;
             _arguments = arguments.ToArray();
         }
     }
@@ -88,7 +102,7 @@
             Instructions = (Instruction[])instructions.Clone();
             Types = (IrType[])types.Clone();
             Accesses = (Access[])accesses.Clone();
-            Calls = calls.Select(c => new CallSite(c.Helper, c.Arguments)).ToArray();
+            Calls = calls.Select(c => new CallSite(c.Helper, c.Arguments, c.StateEffects)).ToArray();
             FloatingStatusObservable = floatingStatusObservable;
             Dependencies = (Dependency[])dependencies.Clone();
             GuestSnapshot = guestSnapshot.ToArray();
```

Nouveau fichier proposé complet :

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
        ReadMemory, WriteMemory, Call, Checkpoint, Guard, DivideSigned32, DivideUnsigned32, If, EndIf, ClearFloatingStatus, ReadFloatingStatus, FloatFusedMultiplyAdd, SignedIntegerToFloat, FloatToSignedIntegerInRange, CountLeadingZeros32, DivideWideWordUnsignedLow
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
            or IrOp.WriteMemory or IrOp.Call or IrOp.Checkpoint or IrOp.Guard or IrOp.If or IrOp.EndIf or IrOp.ClearFloatingStatus or IrOp.ReadFloatingStatus;
        internal Value GuardVariant => new(Auxiliary, IrType.I64);
        internal bool IsBarrier => Op is IrOp.ReadMemory or IrOp.WriteMemory or IrOp.Call or IrOp.If or IrOp.EndIf;
    }

    [Flags]
    internal enum HelperStateEffects : byte
    {
        None = 0,
        Read = 1,
        Write = 2,
        ReadWrite = Read | Write
    }

    internal sealed class CallSite
    {
        private readonly Value[] _arguments;
        internal int Helper { get; }
        internal HelperStateEffects StateEffects { get; }
        internal ReadOnlySpan<Value> Arguments => _arguments;
        internal CallSite(int helper, ReadOnlySpan<Value> arguments,
            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(helper);
            if ((stateEffects & ~HelperStateEffects.ReadWrite) != 0)
                throw new ArgumentException(IrErrors.Type);
            Helper = helper;
            StateEffects = stateEffects;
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
            Calls = calls.Select(c => new CallSite(c.Helper, c.Arguments, c.StateEffects)).ToArray();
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Calls.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Calls.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Calls.cs
@@ -49,7 +49,7 @@
 
         private void EmitFloatingTransition(bool toHost)
         {
-            if (toHost)
+            if (toHost && _identity.Options.GuestFloatingEnvironment)
             {
                 _emitter.ReadFpcr(Arm64.Register.X2);
                 StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.GuestFpcr, sizeof(ulong));
@@ -69,16 +69,24 @@
             if ((uint)slot >= CallbackSlots.Count)
                 throw new ArgumentOutOfRangeException(nameof(slot));
             EmitCallRegisterSaves(acrossCall, restore: false);
-            StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
+            if (_identity.Options.ParameterizedPc)
+            {
+                LoadGeneral(Context, FrameOffsets.Pc, Arm64.Register.X2, sizeof(ulong));
+                StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.CheckpointPc, sizeof(ulong));
+            }
+            else
+                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
             StoreFrame32(FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
             StoreFrame32(FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
-            EmitFloatingTransition(toHost: true);
+            if (_identity.Options.GuestFloatingEnvironment)
+                EmitFloatingTransition(toHost: true);
             _emitter.Move(Context, Arm64.Register.X0);
             LoadGeneral(Context, FrameOffsets.Arguments, Arm64.Register.X1, IntPtr.Size);
             LoadGeneral(Context, FrameOffsets.HelperTable, AddressScratch, IntPtr.Size);
             _emitter.Load(AddressScratch, checked(slot * IntPtr.Size), AddressScratch, IntPtr.Size);
             _emitter.CallRegister(AddressScratch);
-            EmitFloatingTransition(toHost: false);
+            if (_identity.Options.GuestFloatingEnvironment)
+                EmitFloatingTransition(toHost: false);
             EmitCallRegisterSaves(acrossCall, restore: true);
             _emitter.Compare(Arm64.Register.X0, Arm64.Register.Zero, wide: false);
             var success = _emitter.CreateLabel();
@@ -110,6 +118,9 @@
         private void EmitUserCall(Instruction node, InstructionAllocation allocation)
         {
             CallSite call = _block.Calls[node.Auxiliary];
+            if (_identity.Options.TrackHelperStateWrites)
+                StoreFrame32(FrameOffsets.AccessId, (uint)(_helperStateDirty[_instructionIndex]
+                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean));
             EmitArguments(allocation.Inputs);
             StoreFrame32(FrameOffsets.HelperId, checked((uint)call.Helper));
             EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
```

Nouveau fichier proposé complet :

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
            if (toHost && _identity.Options.GuestFloatingEnvironment)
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
            if (_identity.Options.ParameterizedPc)
            {
                LoadGeneral(Context, FrameOffsets.Pc, Arm64.Register.X2, sizeof(ulong));
                StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.CheckpointPc, sizeof(ulong));
            }
            else
                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            StoreFrame32(FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
            StoreFrame32(FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
            if (_identity.Options.GuestFloatingEnvironment)
                EmitFloatingTransition(toHost: true);
            _emitter.Move(Context, Arm64.Register.X0);
            LoadGeneral(Context, FrameOffsets.Arguments, Arm64.Register.X1, IntPtr.Size);
            LoadGeneral(Context, FrameOffsets.HelperTable, AddressScratch, IntPtr.Size);
            _emitter.Load(AddressScratch, checked(slot * IntPtr.Size), AddressScratch, IntPtr.Size);
            _emitter.CallRegister(AddressScratch);
            if (_identity.Options.GuestFloatingEnvironment)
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
            if (_identity.Options.TrackHelperStateWrites)
                StoreFrame32(FrameOffsets.AccessId, (uint)(_helperStateDirty[_instructionIndex]
                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean));
            EmitArguments(allocation.Inputs);
            StoreFrame32(FrameOffsets.HelperId, checked((uint)call.Helper));
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Control.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Control.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Control.cs
@@ -19,7 +19,8 @@
         }
         private void StoreKey(ulong pc)
         {
-            StoreFrame64(FrameOffsets.Pc, pc);
+            if (!_identity.Options.ParameterizedPc)
+                StoreFrame64(FrameOffsets.Pc, pc);
             StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
             StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
         }
```

Nouveau fichier proposé complet :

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
            if (!_identity.Options.ParameterizedPc)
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Values.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Values.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Values.cs
@@ -15,6 +15,7 @@
         private readonly Arm64.Emitter _emitter = new();
         private readonly List<Native.Relocation> _fixups = [];
         private readonly bool _hasCallbacks;
+        private readonly bool[] _helperStateDirty;
         private readonly uint[] _callbackLimits;
         private int _instructionIndex;
 
@@ -24,11 +25,13 @@
             if (identity.Target.Architecture != Native.Architecture.Arm64)
                 throw new ArgumentException(Native.AbiErrors.Platform);
             _identity = identity;
-            IrBlock block = identity.CreateCompilationBlock();
+            IrBlock block = identity.ReadCompilationBlock();
             _block = identity.Options.Optimize
                 ? Optimize(block, identity.Options.ForwardGuestState)
                 : block;
             _plan = new RegisterAllocator(_block, identity.Target).Build();
+            _helperStateDirty = identity.Options.TrackHelperStateWrites
+                ? HelperStateSynchronization.Analyze(_block) : [];
             _checkpointPc = _block.Key.Pc;
             _hasCallbacks = _block.Instructions.Any(node => node.IsBarrier);
             _callbackLimits = new uint[_block.Instructions.Length];
```

Nouveau fichier proposé complet :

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
        private readonly bool[] _helperStateDirty;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;

        internal Arm64BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.Arm64)
                throw new ArgumentException(Native.AbiErrors.Platform);
            _identity = identity;
            IrBlock block = identity.ReadCompilationBlock();
            _block = identity.Options.Optimize
                ? Optimize(block, identity.Options.ForwardGuestState)
                : block;
            _plan = new RegisterAllocator(_block, identity.Target).Build();
            _helperStateDirty = identity.Options.TrackHelperStateWrites
                ? HelperStateSynchronization.Analyze(_block) : [];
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Calls.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Calls.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Calls.cs
@@ -11,6 +11,10 @@
         private void EmitUserCall(Instruction node, InstructionAllocation allocation)
         {
             CallSite call = _block.Calls[node.Auxiliary];
+            if (_identity.Options.TrackHelperStateWrites)
+                _emitter.StoreImmediate(_helperStateDirty[_instructionIndex]
+                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean,
+                    Context, FrameOffsets.AccessId, X64.Width.Dword);
             EmitArguments(allocation.Inputs);
             _emitter.StoreImmediate(call.Helper, Context, FrameOffsets.HelperId, X64.Width.Dword);
             EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
@@ -22,13 +26,22 @@
             if ((uint)slot >= CallbackSlots.Count)
                 throw new ArgumentOutOfRangeException(nameof(slot));
             EmitCallRegisterSaves(acrossCall, restore: false);
-            StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
+            if (_identity.Options.ParameterizedPc)
+            {
+                _emitter.Load(Context, FrameOffsets.Pc, AddressScratch, X64.Width.Qword);
+                _emitter.Store(AddressScratch, Context, FrameOffsets.CheckpointPc, X64.Width.Qword);
+            }
+            else
+                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
             _emitter.StoreImmediate(unchecked((int)checked(_checkpointCycles + cycleOffset)), Context,
                 FrameOffsets.CallbackCycles, X64.Width.Dword);
             _emitter.StoreImmediate(unchecked((int)_callbackLimits[_instructionIndex]), Context,
                 FrameOffsets.CallbackLimit, X64.Width.Dword);
-            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
-            _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
+            if (_identity.Options.GuestFloatingEnvironment)
+            {
+                _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
+                _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
+            }
 
             bool windows = _identity.Target.Convention == Native.CallingConvention.WindowsX64;
             X64.Register first = windows ? X64.Register.Rcx : X64.Register.Rdi;
@@ -37,7 +50,8 @@
             _emitter.Load(Context, FrameOffsets.Arguments, second, X64.Width.Qword);
             _emitter.Load(Context, FrameOffsets.HelperTable, AddressScratch, X64.Width.Qword);
             _emitter.CallMemory(AddressScratch, checked(slot * sizeof(ulong)));
-            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
+            if (_identity.Options.GuestFloatingEnvironment)
+                _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
             EmitCallRegisterSaves(acrossCall, restore: true);
 
             _emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Dword);
```

Nouveau fichier proposé complet :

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
            if (_identity.Options.TrackHelperStateWrites)
                _emitter.StoreImmediate(_helperStateDirty[_instructionIndex]
                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean,
                    Context, FrameOffsets.AccessId, X64.Width.Dword);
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
            if (_identity.Options.ParameterizedPc)
            {
                _emitter.Load(Context, FrameOffsets.Pc, AddressScratch, X64.Width.Qword);
                _emitter.Store(AddressScratch, Context, FrameOffsets.CheckpointPc, X64.Width.Qword);
            }
            else
                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            _emitter.StoreImmediate(unchecked((int)checked(_checkpointCycles + cycleOffset)), Context,
                FrameOffsets.CallbackCycles, X64.Width.Dword);
            _emitter.StoreImmediate(unchecked((int)_callbackLimits[_instructionIndex]), Context,
                FrameOffsets.CallbackLimit, X64.Width.Dword);
            if (_identity.Options.GuestFloatingEnvironment)
            {
                _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
                _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
            }

            bool windows = _identity.Target.Convention == Native.CallingConvention.WindowsX64;
            X64.Register first = windows ? X64.Register.Rcx : X64.Register.Rdi;
            X64.Register second = windows ? X64.Register.Rdx : X64.Register.Rsi;
            _emitter.Move(Context, first, X64.Width.Qword);
            _emitter.Load(Context, FrameOffsets.Arguments, second, X64.Width.Qword);
            _emitter.Load(Context, FrameOffsets.HelperTable, AddressScratch, X64.Width.Qword);
            _emitter.CallMemory(AddressScratch, checked(slot * sizeof(ulong)));
            if (_identity.Options.GuestFloatingEnvironment)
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Control.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Control.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Control.cs
@@ -66,7 +66,8 @@
 
         private void StoreKey(ulong pc)
         {
-            StoreFrame64(FrameOffsets.Pc, pc);
+            if (!_identity.Options.ParameterizedPc)
+                StoreFrame64(FrameOffsets.Pc, pc);
             StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
             StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
         }
```

Nouveau fichier proposé complet :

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
            if (!_identity.Options.ParameterizedPc)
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Values.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Values.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Values.cs
@@ -13,6 +13,7 @@
         private readonly IrBlock _block;
         private readonly RegisterPlan _plan;
         private readonly bool _hasCallbacks;
+        private readonly bool[] _helperStateDirty;
         private readonly uint[] _callbackLimits;
         private int _instructionIndex;
         private readonly X64.Emitter _emitter = new();
@@ -24,10 +25,12 @@
             if (identity.Target.Architecture != Native.Architecture.X64)
                 throw new ArgumentException(Native.AbiErrors.Platform);
             _identity = identity;
-            IrBlock block = identity.CreateCompilationBlock();
+            IrBlock block = identity.ReadCompilationBlock();
             _block = identity.Options.Optimize
                 ? Optimize(block, identity.Options.ForwardGuestState)
                 : block;
+            _helperStateDirty = identity.Options.TrackHelperStateWrites
+                ? HelperStateSynchronization.Analyze(_block) : [];
             _checkpointPc = _block.Key.Pc;
             _plan = new RegisterAllocator(_block, identity.Target).Build();
             _hasCallbacks = _block.Instructions.Any(node => node.IsBarrier);
```

Nouveau fichier proposé complet :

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
        private readonly bool[] _helperStateDirty;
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
            IrBlock block = identity.ReadCompilationBlock();
            _block = identity.Options.Optimize
                ? Optimize(block, identity.Options.ForwardGuestState)
                : block;
            _helperStateDirty = identity.Options.TrackHelperStateWrites
                ? HelperStateSynchronization.Analyze(_block) : [];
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Calls.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Calls.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Calls.cs
@@ -73,18 +73,30 @@
             if ((uint)slot >= CallbackSlots.Count)
                 throw new ArgumentOutOfRangeException(nameof(slot));
             EmitCallRegisterSaves(acrossCall, restore: false);
-            StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
+            if (_identity.Options.ParameterizedPc)
+            {
+                _emitter.Load(Context, FrameOffsets.Pc, X86.Register.Eax);
+                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.CheckpointPc);
+                _emitter.Load(Context, FrameOffsets.Pc + sizeof(uint), X86.Register.Eax);
+                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.CheckpointPc + sizeof(uint));
+            }
+            else
+                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
             StoreConstantWord(Context, FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
             StoreConstantWord(Context, FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
-            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
-            _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
+            if (_identity.Options.GuestFloatingEnvironment)
+            {
+                _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
+                _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
+            }
             _emitter.Store(Context, X86.Register.Esp, 0);
             _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Eax);
             _emitter.Store(X86.Register.Eax, X86.Register.Esp, IntPtr.Size);
             _emitter.Load(Context, FrameOffsets.HelperTable, X86.Register.Ecx);
             _emitter.Load(X86.Register.Ecx, checked(slot * IntPtr.Size), X86.Register.Ecx);
             _emitter.CallRegister(X86.Register.Ecx);
-            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
+            if (_identity.Options.GuestFloatingEnvironment)
+                _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
             EmitCallRegisterSaves(acrossCall, restore: true);
             _emitter.Test(X86.Register.Eax, X86.Register.Eax);
             var success = _emitter.CreateLabel();
@@ -119,6 +131,9 @@
         private void EmitUserCall(Instruction node, InstructionAllocation allocation)
         {
             CallSite call = _block.Calls[node.Auxiliary];
+            if (_identity.Options.TrackHelperStateWrites)
+                StoreConstantWord(Context, FrameOffsets.AccessId, (uint)(_helperStateDirty[_instructionIndex]
+                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean));
             EmitArguments(allocation.Inputs);
             StoreConstantWord(Context, FrameOffsets.HelperId, checked((uint)call.Helper));
             EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
```

Nouveau fichier proposé complet :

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
            if (_identity.Options.ParameterizedPc)
            {
                _emitter.Load(Context, FrameOffsets.Pc, X86.Register.Eax);
                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.CheckpointPc);
                _emitter.Load(Context, FrameOffsets.Pc + sizeof(uint), X86.Register.Eax);
                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.CheckpointPc + sizeof(uint));
            }
            else
                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            StoreConstantWord(Context, FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
            StoreConstantWord(Context, FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
            if (_identity.Options.GuestFloatingEnvironment)
            {
                _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
                _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
            }
            _emitter.Store(Context, X86.Register.Esp, 0);
            _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Eax);
            _emitter.Store(X86.Register.Eax, X86.Register.Esp, IntPtr.Size);
            _emitter.Load(Context, FrameOffsets.HelperTable, X86.Register.Ecx);
            _emitter.Load(X86.Register.Ecx, checked(slot * IntPtr.Size), X86.Register.Ecx);
            _emitter.CallRegister(X86.Register.Ecx);
            if (_identity.Options.GuestFloatingEnvironment)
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
            if (_identity.Options.TrackHelperStateWrites)
                StoreConstantWord(Context, FrameOffsets.AccessId, (uint)(_helperStateDirty[_instructionIndex]
                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean));
            EmitArguments(allocation.Inputs);
            StoreConstantWord(Context, FrameOffsets.HelperId, checked((uint)call.Helper));
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Control.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Control.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Control.cs
@@ -14,7 +14,8 @@
         }
         private void StoreKey(ulong pc)
         {
-            StoreFrame64(FrameOffsets.Pc, pc);
+            if (!_identity.Options.ParameterizedPc)
+                StoreFrame64(FrameOffsets.Pc, pc);
             StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
             StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
         }
```

Nouveau fichier proposé complet :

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
            if (!_identity.Options.ParameterizedPc)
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Values.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Values.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Values.cs
@@ -13,6 +13,7 @@
         private readonly X86.Emitter _emitter = new();
         private readonly List<Native.Relocation> _fixups = [];
         private readonly bool _hasCallbacks;
+        private readonly bool[] _helperStateDirty;
         private readonly uint[] _callbackLimits;
         private int _instructionIndex;
 
@@ -22,11 +23,13 @@
             if (identity.Target.Architecture != Native.Architecture.X86)
                 throw new ArgumentException(Native.AbiErrors.Platform);
             _identity = identity;
-            IrBlock block = identity.CreateCompilationBlock();
+            IrBlock block = identity.ReadCompilationBlock();
             _block = identity.Options.Optimize
                 ? Optimize(block, identity.Options.ForwardGuestState)
                 : block;
             _plan = new RegisterAllocator(_block, identity.Target).Build();
+            _helperStateDirty = identity.Options.TrackHelperStateWrites
+                ? HelperStateSynchronization.Analyze(_block) : [];
             _checkpointPc = _block.Key.Pc;
             _hasCallbacks = _block.Instructions.Any(node => node.IsBarrier);
             _callbackLimits = new uint[_block.Instructions.Length];
```

Nouveau fichier proposé complet :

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
        private readonly bool[] _helperStateDirty;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;

        internal X86BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.X86)
                throw new ArgumentException(Native.AbiErrors.Platform);
            _identity = identity;
            IrBlock block = identity.ReadCompilationBlock();
            _block = identity.Options.Optimize
                ? Optimize(block, identity.Options.ForwardGuestState)
                : block;
            _plan = new RegisterAllocator(_block, identity.Target).Build();
            _helperStateDirty = identity.Options.TrackHelperStateWrites
                ? HelperStateSynchronization.Analyze(_block) : [];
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs
@@ -28,16 +28,19 @@
         private readonly int _maximumBindings;
         private readonly DependencyIndex _index;
         private readonly Action _signalCodeChanged;
+        private readonly Action? _releaseIdle;
         private readonly Dictionary<Key, BlockBinding> _keys = [];
         private readonly Dictionary<nint, BlockBinding> _links = [];
         private BlockBinding? _retired;
+        private BlockBinding? _oldest;
+        private BlockBinding? _newest;
         private bool _nativeActive;
         private bool _disposed;
         internal int RequiredHomeBytes { get; private set; }
         internal int RequiredArguments { get; private set; }
 
         internal BindingRegistry(object instance, int maximumBindings,
-            DependencyIndex index, Action signalCodeChanged)
+            DependencyIndex index, Action signalCodeChanged, Action? releaseIdle = null)
         {
             ArgumentNullException.ThrowIfNull(instance);
             ArgumentNullException.ThrowIfNull(index);
@@ -50,12 +53,36 @@
             _maximumBindings = maximumBindings;
             _index = index;
             _signalCodeChanged = signalCodeChanged;
+            _releaseIdle = releaseIdle;
         }
 
         internal bool TryGet(Key key, out BlockBinding? binding)
         {
             EnsureOwner();
             return _keys.TryGetValue(key, out binding);
+        }
+
+        internal bool CanInstall(Key key)
+        {
+            EnsureOwner();
+            return !_nativeActive && !_keys.ContainsKey(key);
+        }
+
+        internal bool ReclaimCapacity(int bytes)
+        {
+            EnsureOwner();
+            if (_nativeActive)
+                return false;
+            if (!Native.CodePool.HasCapacity(bytes))
+                _releaseIdle?.Invoke();
+            while (!Native.CodePool.HasCapacity(bytes))
+            {
+                if (_oldest is null)
+                    return false;
+                Retire(_oldest);
+                _releaseIdle?.Invoke();
+            }
+            return true;
         }
 
         internal CodeIdentity ResolveIdentity(nint links)
@@ -79,9 +106,12 @@
             {
                 EnsureOwner();
                 ArgumentNullException.ThrowIfNull(identity);
-                if (_nativeActive || _keys.ContainsKey(identity.Key) ||
-                    _keys.Count >= _maximumBindings)
+                if (!CanInstall(identity.Key))
                     return false;
+                // FIFO replacement is outside native execution: no bookkeeping on
+                // chained hot-path entries, and all incoming links retire normally.
+                if (_keys.Count >= _maximumBindings)
+                    Retire(_oldest!);
                 _keys.EnsureCapacity(checked(_keys.Count + 1));
                 _links.EnsureCapacity(checked(_links.Count + 1));
                 candidate = new BlockBinding(_instance, _ownerThread, generation, identity, code);
@@ -91,6 +121,12 @@
                 _links.Add(candidate.Links, candidate);
                 RequiredHomeBytes = Math.Max(RequiredHomeBytes, identity.RequiredHomeBytes);
                 RequiredArguments = Math.Max(RequiredArguments, identity.RequiredArguments);
+                candidate.CachePrevious = _newest;
+                if (_newest is not null)
+                    _newest.CacheNext = candidate;
+                else
+                    _oldest = candidate;
+                _newest = candidate;
                 binding = candidate;
                 installed = true;
                 Installations++;
@@ -120,14 +156,26 @@
             }
         }
 
+        internal BlockBinding? FindLinkSource(nint sourceLinks)
+        {
+            EnsureOwner();
+            return sourceLinks != 0 &&
+                _links.TryGetValue(sourceLinks, out BlockBinding? source) && !source.IsRetired
+                ? source : null;
+        }
+
         internal void LinkMiss(nint sourceLinks, int slot, BlockBinding target)
         {
-            EnsureOwner();
-            if (_nativeActive || sourceLinks == 0)
-                return;
-            if (_links.TryGetValue(sourceLinks, out BlockBinding? source) &&
-                !source.IsRetired && !target.IsRetired)
-                source.LinkTo(slot, target);
+            BlockBinding? source = FindLinkSource(sourceLinks);
+            if (source is not null)
+                LinkMiss(source, slot, target);
+        }
+
+        internal void LinkMiss(BlockBinding source, int slot, BlockBinding target)
+        {
+            EnsureOwner();
+            if (!_nativeActive && !source.IsRetired && !target.IsRetired)
+                source.LinkPolymorphic(slot, target);
         }
 
         internal void BeginNative()
@@ -159,7 +207,19 @@
             _index.Untrack(binding);
             if (_keys.TryGetValue(binding.Key, out BlockBinding? installed) &&
                 ReferenceEquals(installed, binding))
+            {
                 _keys.Remove(binding.Key);
+                if (binding.CachePrevious is { } previous)
+                    previous.CacheNext = binding.CacheNext;
+                else
+                    _oldest = binding.CacheNext;
+                if (binding.CacheNext is { } next)
+                    next.CachePrevious = binding.CachePrevious;
+                else
+                    _newest = binding.CachePrevious;
+                binding.CachePrevious = null;
+                binding.CacheNext = null;
+            }
             binding.AwaitingRelease = true;
             binding.RetiredNext = _retired;
             _retired = binding;
```

Nouveau fichier proposé complet :

```csharp
using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class BindingRegistry : IDisposable
    {
        internal void ValidateOwnershipTransfer()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_nativeActive) throw new InvalidOperationException(IrErrors.Link);
        }
        internal void TransferOwner(int thread)
        {
            foreach (BlockBinding binding in _keys.Values) binding.TransferOwner(thread);
            for (BlockBinding? binding = _retired; binding is not null; binding = binding.RetiredNext)
                binding.TransferOwner(thread);
            _ownerThread = thread;
        }

        internal long Installations { get; private set; }
        internal long Retirements { get; private set; }
        internal int Count => _keys.Count;

        private readonly object _instance;
        private int _ownerThread;
        private readonly int _maximumBindings;
        private readonly DependencyIndex _index;
        private readonly Action _signalCodeChanged;
        private readonly Action? _releaseIdle;
        private readonly Dictionary<Key, BlockBinding> _keys = [];
        private readonly Dictionary<nint, BlockBinding> _links = [];
        private BlockBinding? _retired;
        private BlockBinding? _oldest;
        private BlockBinding? _newest;
        private bool _nativeActive;
        private bool _disposed;
        internal int RequiredHomeBytes { get; private set; }
        internal int RequiredArguments { get; private set; }

        internal BindingRegistry(object instance, int maximumBindings,
            DependencyIndex index, Action signalCodeChanged, Action? releaseIdle = null)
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
            _releaseIdle = releaseIdle;
        }

        internal bool TryGet(Key key, out BlockBinding? binding)
        {
            EnsureOwner();
            return _keys.TryGetValue(key, out binding);
        }

        internal bool CanInstall(Key key)
        {
            EnsureOwner();
            return !_nativeActive && !_keys.ContainsKey(key);
        }

        internal bool ReclaimCapacity(int bytes)
        {
            EnsureOwner();
            if (_nativeActive)
                return false;
            if (!Native.CodePool.HasCapacity(bytes))
                _releaseIdle?.Invoke();
            while (!Native.CodePool.HasCapacity(bytes))
            {
                if (_oldest is null)
                    return false;
                Retire(_oldest);
                _releaseIdle?.Invoke();
            }
            return true;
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
                if (!CanInstall(identity.Key))
                    return false;
                // FIFO replacement is outside native execution: no bookkeeping on
                // chained hot-path entries, and all incoming links retire normally.
                if (_keys.Count >= _maximumBindings)
                    Retire(_oldest!);
                _keys.EnsureCapacity(checked(_keys.Count + 1));
                _links.EnsureCapacity(checked(_links.Count + 1));
                candidate = new BlockBinding(_instance, _ownerThread, generation, identity, code);
                _index.Track(candidate);
                tracked = true;
                _keys.Add(candidate.Key, candidate);
                _links.Add(candidate.Links, candidate);
                RequiredHomeBytes = Math.Max(RequiredHomeBytes, identity.RequiredHomeBytes);
                RequiredArguments = Math.Max(RequiredArguments, identity.RequiredArguments);
                candidate.CachePrevious = _newest;
                if (_newest is not null)
                    _newest.CacheNext = candidate;
                else
                    _oldest = candidate;
                _newest = candidate;
                binding = candidate;
                installed = true;
                Installations++;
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

        internal BlockBinding? FindLinkSource(nint sourceLinks)
        {
            EnsureOwner();
            return sourceLinks != 0 &&
                _links.TryGetValue(sourceLinks, out BlockBinding? source) && !source.IsRetired
                ? source : null;
        }

        internal void LinkMiss(nint sourceLinks, int slot, BlockBinding target)
        {
            BlockBinding? source = FindLinkSource(sourceLinks);
            if (source is not null)
                LinkMiss(source, slot, target);
        }

        internal void LinkMiss(BlockBinding source, int slot, BlockBinding target)
        {
            EnsureOwner();
            if (!_nativeActive && !source.IsRetired && !target.IsRetired)
                source.LinkPolymorphic(slot, target);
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
            Retirements++;
            binding.Retire();
            _index.Untrack(binding);
            if (_keys.TryGetValue(binding.Key, out BlockBinding? installed) &&
                ReferenceEquals(installed, binding))
            {
                _keys.Remove(binding.Key);
                if (binding.CachePrevious is { } previous)
                    previous.CacheNext = binding.CacheNext;
                else
                    _oldest = binding.CacheNext;
                if (binding.CacheNext is { } next)
                    next.CachePrevious = binding.CachePrevious;
                else
                    _newest = binding.CachePrevious;
                binding.CachePrevious = null;
                binding.CacheNext = null;
            }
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs
@@ -8,19 +8,23 @@
 
         private readonly record struct Incoming(BlockBinding Source, int Slot);
         private readonly object _instance;
+        private readonly Key _key;
         private int _ownerThread;
         private readonly LinkMemory _links;
         private readonly Native.SharedCodeCache<CodeIdentity>.Lease _code;
-        private readonly BlockBinding?[] _targets = new BlockBinding?[LinkConstants.Count];
+        private readonly BlockBinding?[] _targets = new BlockBinding?[LinkConstants.StorageCount];
         private readonly HashSet<Incoming> _incoming = [];
+        private readonly int[] _nextWay = new int[LinkConstants.Count];
         private bool _retired;
         private bool _disposed;
 
         internal CodeIdentity Identity { get; }
-        internal Key Key => Identity.Key;
+        internal Key Key => _key;
         internal ulong Generation { get; }
         internal Dependency[] Dependencies { get; }
         internal BlockBinding? RetiredNext { get; set; }
+        internal BlockBinding? CachePrevious { get; set; }
+        internal BlockBinding? CacheNext { get; set; }
         internal bool AwaitingRelease { get; set; }
         internal bool IsRetired => _retired;
         internal bool BelongsTo(object instance) => ReferenceEquals(_instance, instance);
@@ -46,8 +50,11 @@
             _instance = instance;
             _ownerThread = ownerThread;
             Generation = generation;
-            Identity = identity;
-            Dependencies = identity.CopyDependencies();
+            _key = identity.Key;
+            Identity = code.Key;
+            if (!Identity.Equals(identity))
+                throw new ArgumentException(IrErrors.Link);
+            Dependencies = Identity.CopyDependencies();
             _links = new LinkMemory();
             _code = code;
         }
@@ -80,6 +87,28 @@
             }
         }
 
+        internal void LinkPolymorphic(int slot, BlockBinding target)
+        {
+            EnsureOwner();
+            if ((uint)slot >= LinkConstants.Count)
+                throw new ArgumentOutOfRangeException(nameof(slot));
+            int empty = -1;
+            for (int way = 0; way < LinkConstants.Ways; way++)
+            {
+                int index = slot + way * LinkConstants.Count;
+                if (ReferenceEquals(_targets[index], target))
+                    return;
+                if (_targets[index] is null && empty < 0)
+                    empty = index;
+            }
+            if (empty < 0)
+            {
+                empty = slot + _nextWay[slot] * LinkConstants.Count;
+                _nextWay[slot] = (_nextWay[slot] + 1) % LinkConstants.Ways;
+            }
+            LinkTo(empty, target);
+        }
+
         internal void Unlink(int slot)
         {
             EnsureOwner();
@@ -107,7 +136,7 @@
                 }
                 first.Source.Unlink(first.Slot);
             }
-            for (int slot = 0; slot < LinkConstants.Count; slot++)
+            for (int slot = 0; slot < LinkConstants.StorageCount; slot++)
                 Unlink(slot);
         }
 
@@ -120,7 +149,7 @@
 
         private static void CheckSlot(int slot)
         {
-            if ((uint)slot >= LinkConstants.Count)
+            if ((uint)slot >= LinkConstants.StorageCount)
                 throw new ArgumentOutOfRangeException(nameof(slot));
         }
 
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class BlockBinding : IDisposable
    {
        internal void TransferOwner(int thread) => _ownerThread = thread;

        private readonly record struct Incoming(BlockBinding Source, int Slot);
        private readonly object _instance;
        private readonly Key _key;
        private int _ownerThread;
        private readonly LinkMemory _links;
        private readonly Native.SharedCodeCache<CodeIdentity>.Lease _code;
        private readonly BlockBinding?[] _targets = new BlockBinding?[LinkConstants.StorageCount];
        private readonly HashSet<Incoming> _incoming = [];
        private readonly int[] _nextWay = new int[LinkConstants.Count];
        private bool _retired;
        private bool _disposed;

        internal CodeIdentity Identity { get; }
        internal Key Key => _key;
        internal ulong Generation { get; }
        internal Dependency[] Dependencies { get; }
        internal BlockBinding? RetiredNext { get; set; }
        internal BlockBinding? CachePrevious { get; set; }
        internal BlockBinding? CacheNext { get; set; }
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
            _key = identity.Key;
            Identity = code.Key;
            if (!Identity.Equals(identity))
                throw new ArgumentException(IrErrors.Link);
            Dependencies = Identity.CopyDependencies();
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

        internal void LinkPolymorphic(int slot, BlockBinding target)
        {
            EnsureOwner();
            if ((uint)slot >= LinkConstants.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            int empty = -1;
            for (int way = 0; way < LinkConstants.Ways; way++)
            {
                int index = slot + way * LinkConstants.Count;
                if (ReferenceEquals(_targets[index], target))
                    return;
                if (_targets[index] is null && empty < 0)
                    empty = index;
            }
            if (empty < 0)
            {
                empty = slot + _nextWay[slot] * LinkConstants.Count;
                _nextWay[slot] = (_nextWay[slot] + 1) % LinkConstants.Ways;
            }
            LinkTo(empty, target);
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
            for (int slot = 0; slot < LinkConstants.StorageCount; slot++)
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
            if ((uint)slot >= LinkConstants.StorageCount)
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs
@@ -8,6 +8,9 @@
 {
     internal sealed unsafe class CallbackBridge : SafeHandle
     {
+#if RML_DYNAREC_DIAGNOSTICS
+        private long _diagnosticCallbacks, _diagnosticCallbackTicks;
+#endif
         private int _ownerThread;
         private readonly Native.Target _target;
         private readonly IFrontend _frontend;
@@ -18,6 +21,8 @@
         private GCHandle _weakOwner;
         private ExecutionFrame* _activeFrame;
         private bool _leased;
+        private nint _identityLinks;
+        private CodeIdentity? _identity;
         private ExceptionDispatchInfo? _failure;
 
         internal CallbackBridge(Native.Target target, IFrontend frontend,
@@ -44,7 +49,7 @@
                     checked((nuint)(CallbackSlots.Count * IntPtr.Size))));
                 if (handle == 0)
                     throw new OutOfMemoryException();
-                _weakOwner = GCHandle.Alloc(new WeakReference<CallbackBridge>(this));
+                _weakOwner = GCHandle.Alloc(this, GCHandleType.Weak);
                 nint* table = (nint*)handle;
                 table[CallbackSlots.Invoke] =
                     (nint)(delegate* unmanaged[Cdecl]<ExecutionFrame*, Slot*, uint>)&Invoke;
@@ -93,6 +98,8 @@
                 return;
             ExecutionFrame* frame = _activeFrame;
             _activeFrame = null;
+            _identityLinks = 0;
+            _identity = null;
             _leased = false;
             frame->OwnerHandle = 0;
             frame->HelperTable = 0;
@@ -100,6 +107,13 @@
             DangerousRelease();
         }
 
+        internal void ResetIdentity()
+        {
+            EnsureOwner();
+            _identityLinks = 0;
+            _identity = null;
+        }
+
         internal void ThrowFailure()
         {
             EnsureOwner();
@@ -125,8 +139,8 @@
             {
                 if (frame == null || frame->OwnerHandle == 0)
                     return (uint)CallbackResult.Fault;
-                object? target = GCHandle.FromIntPtr(frame->OwnerHandle).Target;
-                if (target is not WeakReference<CallbackBridge> weak || !weak.TryGetTarget(out owner))
+                owner = GCHandle.FromIntPtr(frame->OwnerHandle).Target as CallbackBridge;
+                if (owner is null)
                     return (uint)CallbackResult.Fault;
                 owner.EnsureOwner();
                 if (!owner._leased || owner._activeFrame != frame || owner._failure is not null)
@@ -147,12 +161,42 @@
 
         private CallbackResult Execute(ExecutionFrame* frame, Slot* arguments, int operation)
         {
+#if RML_DYNAREC_DIAGNOSTICS
+            long diagnosticStart = System.Diagnostics.Stopwatch.GetTimestamp();
+            _diagnosticCallbacks++;
+            try
+            {
+#endif
             if (arguments != frame->Arguments || frame->ArgumentCount < 0 ||
                 (nuint)frame->ArgumentCount > frame->ArgumentCapacity)
                 throw new InvalidOperationException(IrErrors.CallbackTiming);
-            CodeIdentity identity = _resolveIdentity(frame->CurrentLinks);
-            _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
-            _frontend.SetInstructionPoint(new Key(frame->CheckpointPc, frame->Mode, frame->Variant));
+            if (_identity is null || _identityLinks != frame->CurrentLinks)
+            {
+                _identity = _resolveIdentity(frame->CurrentLinks);
+                _identityLinks = frame->CurrentLinks;
+            }
+            CodeIdentity identity = _identity;
+            if (identity.Options.GuestFloatingEnvironment)
+                _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
+            if (operation != CallbackSlots.Invoke ||
+                (uint)frame->HelperId >= (uint)_frontend.Helpers.Count ||
+                _frontend.Helpers[frame->HelperId].StateEffects != HelperStateEffects.None)
+            {
+                var instruction = new Key(frame->CheckpointPc, frame->Mode, frame->Variant);
+                if (operation == CallbackSlots.Invoke)
+                {
+                    bool dirty = true;
+                    if (identity.Options.TrackHelperStateWrites)
+                    {
+                        if (frame->AccessId is not (HelperStateSynchronization.Clean or HelperStateSynchronization.Dirty))
+                            throw new InvalidOperationException(IrErrors.CallbackTiming);
+                        dirty = frame->AccessId == HelperStateSynchronization.Dirty;
+                    }
+                    _frontend.PrepareHelper(frame->HelperId, instruction, dirty);
+                }
+                else
+                    _frontend.SetInstructionPoint(instruction);
+            }
             _clock.BeforeCallback(frame, identity.BaseCycles);
             CallbackEffect effect;
             if (operation == CallbackSlots.Invoke)
@@ -197,10 +241,17 @@
                 }
             }
             _clock.AfterCallback(frame, effect);
-            FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
-            ValidateFloatingEnvironment(_target, environment);
-            WriteFloatingEnvironment(frame, environment);
+            if (identity.Options.GuestFloatingEnvironment)
+            {
+                FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
+                ValidateFloatingEnvironment(_target, environment);
+                WriteFloatingEnvironment(frame, environment);
+            }
             return effect.Result;
+#if RML_DYNAREC_DIAGNOSTICS
+            }
+            finally { _diagnosticCallbackTicks += System.Diagnostics.Stopwatch.GetTimestamp() - diagnosticStart; }
+#endif
         }
 
         private void EnsureOwner()
```

Nouveau fichier proposé complet :

```csharp
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class CallbackBridge : SafeHandle
    {
#if RML_DYNAREC_DIAGNOSTICS
        private long _diagnosticCallbacks, _diagnosticCallbackTicks;
#endif
        private int _ownerThread;
        private readonly Native.Target _target;
        private readonly IFrontend _frontend;
        private readonly NativeMemoryKernel _memory;
        private readonly ExecutionClock _clock;
        private readonly Func<nint, CodeIdentity> _resolveIdentity;
        private readonly Action<BlockBinding> _retire;
        private GCHandle _weakOwner;
        private ExecutionFrame* _activeFrame;
        private bool _leased;
        private nint _identityLinks;
        private CodeIdentity? _identity;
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
                _weakOwner = GCHandle.Alloc(this, GCHandleType.Weak);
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
            _identityLinks = 0;
            _identity = null;
            _leased = false;
            frame->OwnerHandle = 0;
            frame->HelperTable = 0;
            frame->HelperCount = 0;
            DangerousRelease();
        }

        internal void ResetIdentity()
        {
            EnsureOwner();
            _identityLinks = 0;
            _identity = null;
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
                owner = GCHandle.FromIntPtr(frame->OwnerHandle).Target as CallbackBridge;
                if (owner is null)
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
#if RML_DYNAREC_DIAGNOSTICS
            long diagnosticStart = System.Diagnostics.Stopwatch.GetTimestamp();
            _diagnosticCallbacks++;
            try
            {
#endif
            if (arguments != frame->Arguments || frame->ArgumentCount < 0 ||
                (nuint)frame->ArgumentCount > frame->ArgumentCapacity)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            if (_identity is null || _identityLinks != frame->CurrentLinks)
            {
                _identity = _resolveIdentity(frame->CurrentLinks);
                _identityLinks = frame->CurrentLinks;
            }
            CodeIdentity identity = _identity;
            if (identity.Options.GuestFloatingEnvironment)
                _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
            if (operation != CallbackSlots.Invoke ||
                (uint)frame->HelperId >= (uint)_frontend.Helpers.Count ||
                _frontend.Helpers[frame->HelperId].StateEffects != HelperStateEffects.None)
            {
                var instruction = new Key(frame->CheckpointPc, frame->Mode, frame->Variant);
                if (operation == CallbackSlots.Invoke)
                {
                    bool dirty = true;
                    if (identity.Options.TrackHelperStateWrites)
                    {
                        if (frame->AccessId is not (HelperStateSynchronization.Clean or HelperStateSynchronization.Dirty))
                            throw new InvalidOperationException(IrErrors.CallbackTiming);
                        dirty = frame->AccessId == HelperStateSynchronization.Dirty;
                    }
                    _frontend.PrepareHelper(frame->HelperId, instruction, dirty);
                }
                else
                    _frontend.SetInstructionPoint(instruction);
            }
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
            if (identity.Options.GuestFloatingEnvironment)
            {
                FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
                ValidateFloatingEnvironment(_target, environment);
                WriteFloatingEnvironment(frame, environment);
            }
            return effect.Result;
#if RML_DYNAREC_DIAGNOSTICS
            }
            finally { _diagnosticCallbackTicks += System.Diagnostics.Stopwatch.GetTimestamp() - diagnosticStart; }
#endif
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

        internal void ValidateOwnershipTransfer()
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (_leased || _activeFrame != null)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
        }
        internal void TransferOwner(int thread) => _ownerThread = thread;

    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs
@@ -11,16 +11,12 @@
             ArgumentNullException.ThrowIfNull(install);
             if (_pumping)
                 throw new InvalidOperationException(IrErrors.Compilation);
+            if (_ready.IsEmpty)
+                return;
             _pumping = true;
-            _ready.Clear();
             try
             {
-                foreach (CompilationWork work in _pending.Values)
-                {
-                    if (work.Completion.IsCompleted)
-                        _ready.Add(work);
-                }
-                foreach (CompilationWork work in _ready)
+                while (_ready.TryDequeue(out CompilationWork? work))
                 {
                     _pending.Remove(work.Identity.Key);
                     try
@@ -36,7 +32,6 @@
             }
             finally
             {
-                _ready.Clear();
                 _pumping = false;
             }
         }
@@ -65,7 +60,10 @@
                     try
                     {
                         work.Completion.GetAwaiter().GetResult();
-                        if (work.Error is not null)
+                        // Native resource unavailability is handled as a retryable
+                        // compilation outcome by Pump; closing must use the same rule.
+                        if (work.Error is not null &&
+                            !Native.TryClassifyUnavailable(work.Error, out _))
                             Remember(ref errors, work.Error);
                     }
                     catch (Exception exception)
```

Nouveau fichier proposé complet :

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
            if (_ready.IsEmpty)
                return;
            _pumping = true;
            try
            {
                while (_ready.TryDequeue(out CompilationWork? work))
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
                        // Native resource unavailability is handled as a retryable
                        // compilation outcome by Pump; closing must use the same rule.
                        if (work.Error is not null &&
                            !Native.TryClassifyUnavailable(work.Error, out _))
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs
@@ -5,13 +5,25 @@
     internal sealed unsafe partial class ExecutionEngine
     {
         private bool _nativeBlocked;
+        private int _requiredNativeCapacity;
 
         private void ObserveForCompilation(Key key)
         {
-            if (_nativeBlocked || _compilations.IsPending(key))
+            if (_nativeBlocked || _compilations.IsPending(key) || !_bindings.CanInstall(key))
                 return;
+            if (_requiredNativeCapacity != 0)
+            {
+                if (!_bindings.ReclaimCapacity(_requiredNativeCapacity))
+                    return;
+                _requiredNativeCapacity = 0;
+            }
             if (!_heat.TryGetValue(key, out uint remaining))
+            {
+                if (_heat.Count >= _policy.MaximumBindings)
+                    _heat.Remove(_heatOrder.Dequeue());
+                _heatOrder.Enqueue(key);
                 remaining = _policy.HotThreshold;
+            }
             if (remaining > 1)
             {
                 _heat[key] = remaining - 1;
@@ -24,18 +36,19 @@
             capture.Validate();
             if (capture.Status != CaptureStatus.Ready)
                 return;
-            IrBlock block = capture.Block!;
-            ValidateCapture(key, block);
             var identity = new CodeIdentity(_frontend.Contract, _target,
-                _options, _memory.Layouts, block);
-            DependencyIndex.Ticket ticket = _dependencies.Capture(block.Dependencies);
+                _options, _memory.Layouts, capture.Block!);
+            ValidateCapture(key, identity);
+            DependencyIndex.Ticket ticket = _dependencies.Capture(identity.CapturedDependencies);
             bool transferred = false;
             try
             {
                 if (_code.TryAcquire(identity, out var cached))
                 {
                     if (_bindings.Install(_generation, identity, cached!, out var installed))
+                    {
                         ObserveInstallation(installed!);
+                    }
                     return;
                 }
                 transferred = _compilations.Request(identity, ticket, _generation);
@@ -47,10 +60,10 @@
             }
         }
 
-        private void ValidateCapture(Key key, IrBlock block)
+        private void ValidateCapture(Key key, CodeIdentity identity)
         {
-            Verify(block);
-            if (block.Key != key || block.StateBytes != _frontend.StateBytes)
+            IrBlock block = identity.ReadCompilationBlock();
+            if (identity.Key != key || block.StateBytes != _frontend.StateBytes)
                 throw new InvalidOperationException(IrErrors.Capture);
             foreach (Instruction instruction in block.Instructions)
             {
@@ -60,7 +73,8 @@
                 if ((uint)call.Helper >= (uint)_frontend.Helpers.Count)
                     throw new InvalidOperationException(IrErrors.Capture);
                 HelperSignature signature = _frontend.Helpers[call.Helper];
-                if (call.Arguments.Length != signature.Arguments.Length ||
+                if (call.StateEffects != signature.StateEffects ||
+                    call.Arguments.Length != signature.Arguments.Length ||
                     (instruction.Result.IsNone ? (IrType?)null : instruction.Result.Type) != signature.Result)
                     throw new InvalidOperationException(IrErrors.Capture);
                 for (int index = 0; index < call.Arguments.Length; index++)
@@ -82,6 +96,12 @@
                 {
                     LastNativeUnavailability = unavailable;
                     _nativeBlocked = !unavailable.Retryable;
+                    if (exception is Native.CodePool.CapacityException capacity)
+                    {
+                        _requiredNativeCapacity = Math.Max(_requiredNativeCapacity, capacity.RequestedBytes);
+                        if (_bindings.ReclaimCapacity(_requiredNativeCapacity))
+                            _requiredNativeCapacity = 0;
+                    }
                     return;
                 }
                 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
@@ -90,9 +110,11 @@
                 return;
             if (_bindings.TryGet(work.Identity.Key, out _))
                 return;
-            // Install consumes the lease even if capacity prevents publication.
+            // Install consumes the lease and retires the oldest binding at capacity.
             if (_bindings.Install(_generation, work.Identity, work.TakeCode(), out var installed))
+            {
                 ObserveInstallation(installed!);
+            }
         }
 
         internal void InvalidateCode()
@@ -101,6 +123,7 @@
             _generation = checked(_generation + 1);
             _bindings.RetireAll();
             _heat.Clear();
+            _heatOrder.Clear();
         }
 
         internal void RetryNativeCompilation()
@@ -110,8 +133,10 @@
                 throw new InvalidOperationException(IrErrors.FrameBusy);
             _nativeBlocked = false;
             _entryRetryRemaining = 0;
+            _requiredNativeCapacity = 0;
             LastNativeUnavailability = null;
             _heat.Clear();
+            _heatOrder.Clear();
         }
     }
 }
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        private bool _nativeBlocked;
        private int _requiredNativeCapacity;

        private void ObserveForCompilation(Key key)
        {
            if (_nativeBlocked || _compilations.IsPending(key) || !_bindings.CanInstall(key))
                return;
            if (_requiredNativeCapacity != 0)
            {
                if (!_bindings.ReclaimCapacity(_requiredNativeCapacity))
                    return;
                _requiredNativeCapacity = 0;
            }
            if (!_heat.TryGetValue(key, out uint remaining))
            {
                if (_heat.Count >= _policy.MaximumBindings)
                    _heat.Remove(_heatOrder.Dequeue());
                _heatOrder.Enqueue(key);
                remaining = _policy.HotThreshold;
            }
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
            var identity = new CodeIdentity(_frontend.Contract, _target,
                _options, _memory.Layouts, capture.Block!);
            ValidateCapture(key, identity);
            DependencyIndex.Ticket ticket = _dependencies.Capture(identity.CapturedDependencies);
            bool transferred = false;
            try
            {
                if (_code.TryAcquire(identity, out var cached))
                {
                    if (_bindings.Install(_generation, identity, cached!, out var installed))
                    {
                        ObserveInstallation(installed!);
                    }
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

        private void ValidateCapture(Key key, CodeIdentity identity)
        {
            IrBlock block = identity.ReadCompilationBlock();
            if (identity.Key != key || block.StateBytes != _frontend.StateBytes)
                throw new InvalidOperationException(IrErrors.Capture);
            foreach (Instruction instruction in block.Instructions)
            {
                if (instruction.Op != IrOp.Call)
                    continue;
                CallSite call = block.Calls[instruction.Auxiliary];
                if ((uint)call.Helper >= (uint)_frontend.Helpers.Count)
                    throw new InvalidOperationException(IrErrors.Capture);
                HelperSignature signature = _frontend.Helpers[call.Helper];
                if (call.StateEffects != signature.StateEffects ||
                    call.Arguments.Length != signature.Arguments.Length ||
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
            if (_timing is { } timing && work.MeasureAcquisition
                && work.ProfilingEpoch == _timingEpoch)
                timing.Compilation += work.AcquisitionTicks;
            if (work.Error is Exception exception)
            {
                if (Native.TryClassifyUnavailable(exception, out Native.Availability unavailable))
                {
                    LastNativeUnavailability = unavailable;
                    _nativeBlocked = !unavailable.Retryable;
                    if (exception is Native.CodePool.CapacityException capacity)
                    {
                        _requiredNativeCapacity = Math.Max(_requiredNativeCapacity, capacity.RequestedBytes);
                        if (_bindings.ReclaimCapacity(_requiredNativeCapacity))
                            _requiredNativeCapacity = 0;
                    }
                    return;
                }
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
            }
            if (work.Cancelled || work.Generation != _generation || !work.Ticket.IsCurrent)
                return;
            if (_bindings.TryGet(work.Identity.Key, out _))
                return;
            // Install consumes the lease and retires the oldest binding at capacity.
            if (_bindings.Install(_generation, work.Identity, work.TakeCode(), out var installed))
            {
                ObserveInstallation(installed!);
            }
        }

        internal void InvalidateCode()
        {
            EnsureOwner();
            _generation = checked(_generation + 1);
            _bindings.RetireAll();
            _heat.Clear();
            _heatOrder.Clear();
        }

        internal void RetryNativeCompilation()
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            _nativeBlocked = false;
            _entryRetryRemaining = 0;
            _requiredNativeCapacity = 0;
            LastNativeUnavailability = null;
            _heat.Clear();
            _heatOrder.Clear();
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs
@@ -13,6 +13,7 @@
         private readonly Native.SharedCodeCache<Native.Target> _entries;
         private readonly Native.SharedCodeCache<CodeIdentity> _code;
         private readonly Dictionary<Key, uint> _heat = [];
+        private readonly Queue<Key> _heatOrder = new();
         private readonly FrameMemory _frames = null!;
         private readonly NativeMemoryKernel _memory = null!;
         private readonly DependencyIndex _dependencies = null!;
@@ -47,7 +48,10 @@
             _ownerThread = Environment.CurrentManagedThreadId;
             _frontend = frontend;
             _target = target;
-            _options = options;
+            _options = options with
+            {
+                GuestFloatingEnvironment = frontend.UsesGuestFloatingEnvironment
+            };
             _policy = policy;
             _entries = entries;
             _code = code;
@@ -60,7 +64,7 @@
                     policy.CodePageShift, _memory.ObservationChanged);
                 _memory.AttachIndex(_dependencies);
                 _bindings = new BindingRegistry(_instance, policy.MaximumBindings,
-                    _dependencies, SignalCodeChanged);
+                    _dependencies, SignalCodeChanged, _code.TrimIdle);
                 _clock = new ExecutionClock(frontend);
                 _callbacks = new CallbackBridge(target, frontend, _memory, _clock,
                     _bindings.ResolveIdentity, _bindings.Retire);
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine : IDisposable
    {
        private readonly object _instance = new();
        private int _ownerThread;
        private readonly Native.Target _target;
        private readonly CodeOptions _options;
        private readonly RuntimePolicy _policy;
        private readonly IFrontend _frontend;
        private readonly Native.SharedCodeCache<Native.Target> _entries;
        private readonly Native.SharedCodeCache<CodeIdentity> _code;
        private readonly Dictionary<Key, uint> _heat = [];
        private readonly Queue<Key> _heatOrder = new();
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
            _options = options with
            {
                GuestFloatingEnvironment = frontend.UsesGuestFloatingEnvironment
            };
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
                    _dependencies, SignalCodeChanged, _code.TrimIdle);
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Lifecycle.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Lifecycle.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Lifecycle.cs
@@ -68,6 +68,7 @@
                         if (_frames is not null)
                             Release(_frames.Dispose);
                         _heat.Clear();
+                        _heatOrder.Clear();
                         _disposed = true;
                         if (_compilerOwner is not null)
                             Release(_compilerOwner.Dispose);
```

Nouveau fichier proposé complet :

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
                        _heatOrder.Clear();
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs
@@ -16,7 +16,8 @@
             var timing = _timing;
             long runStart = timing is null ? 0 : Stopwatch.GetTimestamp();
             ulong executed = 0;
-            nint missedLinks = 0;
+            BlockBinding? missedSource = null;
+            var session = new NativeSession(this);
             int missedSlot = 0;
             ExecutionFrame* stable = (ExecutionFrame*)_frames.DangerousGetHandle();
             _clock.Begin(requestedCycles);
@@ -52,11 +53,11 @@
                     bool hasBinding = _bindings.TryGet(key, out BlockBinding? binding);
                     if (hasBinding && !_nativeBlocked && AcquireEntry())
                     {
-                        if (missedLinks != 0)
-                            _bindings.LinkMiss(missedLinks, missedSlot, binding!);
+                        if (missedSource is not null)
+                            _bindings.LinkMiss(missedSource, missedSlot, binding!);
                         ulong before = executed;
                         ExecutionResult result = RunNative(binding!, executed, horizon,
-                            out missedLinks, out missedSlot);
+                            ref session, out missedSource, out missedSlot);
                         executed = result.Cycles;
                         switch (result.Reason)
                         {
@@ -93,7 +94,7 @@
                     else if (!hasBinding)
                         ObserveForCompilation(key);
 
-                    missedLinks = 0;
+                    missedSource = null;
                     StepResult step = _frontend.InterpretInstruction();
                     if (step.Cycles == 0 && step.Reason is not (Exit.Halt or Exit.Stopped or Exit.Fault)
                         && (step.Reason != Exit.Dispatch || _frontend.GetKey() == key))
@@ -108,10 +109,14 @@
             }
             finally
             {
-                if (timing is not null)
-                    timing.Total += Stopwatch.GetTimestamp() - runStart;
-                _running = false;
-                GC.KeepAlive(this);
+                try { session.Dispose(); }
+                finally
+                {
+                    if (timing is not null)
+                        timing.Total += Stopwatch.GetTimestamp() - runStart;
+                    _running = false;
+                    GC.KeepAlive(this);
+                }
             }
         }
 
@@ -136,25 +141,72 @@
                 Native.TryClassifyUnavailable(exception, out Native.Availability unavailable);
                 LastNativeUnavailability = unavailable;
                 _nativeBlocked = !unavailable.Retryable;
+                if (exception is Native.CodePool.CapacityException capacity)
+                {
+                    _requiredNativeCapacity = Math.Max(_requiredNativeCapacity, capacity.RequestedBytes);
+                    if (_bindings.ReclaimCapacity(_requiredNativeCapacity))
+                        _requiredNativeCapacity = 0;
+                }
                 _entryRetryRemaining = _policy.RetryDispatches;
                 return false;
             }
         }
 
+        // A Run owns the stable frame and callback table until it returns.
+        // Compilation can publish larger blocks between native chains, never during them.
+        private ref struct NativeSession(ExecutionEngine engine)
+        {
+            private FrameMemory.Lease _lease;
+            private ExecutionFrame* _frame;
+            private bool _memoryReference;
+            private bool _callbacksEntered;
+
+            internal ExecutionFrame* GetFrame()
+            {
+                int homes = engine._bindings.RequiredHomeBytes;
+                int arguments = engine._bindings.RequiredArguments;
+                if (_frame == null)
+                {
+                    _lease = engine._frames.Acquire(homes, arguments);
+                    _frame = _lease.Pointer;
+                    engine._memory.DangerousAddRef(ref _memoryReference);
+                    engine._callbacks.Enter(_frame);
+                    _callbacksEntered = true;
+                }
+                else if ((nuint)homes > _frame->HomeBytes ||
+                    (nuint)arguments > _frame->ArgumentCapacity)
+                {
+                    _lease.EnsureCapacity(homes, arguments);
+                }
+                return _frame;
+            }
+
+            public void Dispose()
+            {
+                try
+                {
+                    if (_callbacksEntered) engine._callbacks.Leave();
+                }
+                finally
+                {
+                    try
+                    {
+                        if (_memoryReference) engine._memory.DangerousRelease();
+                    }
+                    finally { _lease.Dispose(); }
+                }
+            }
+        }
+
         private ExecutionResult RunNative(BlockBinding binding, ulong executed, ulong horizon,
-            out nint missedLinks, out int missedSlot)
-        {
-            missedLinks = 0;
+            ref NativeSession session, out BlockBinding? missedSource, out int missedSlot)
+        {
+            missedSource = null;
             missedSlot = 0;
-            using FrameMemory.Lease lease = _frames.Acquire(
-                _bindings.RequiredHomeBytes, _bindings.RequiredArguments);
-            ExecutionFrame* frame = lease.Pointer;
-            bool memoryReference = false;
-            bool callbacksEntered = false;
+            ExecutionFrame* frame = session.GetFrame();
             bool bindingsEntered = false;
             try
             {
-                _memory.DangerousAddRef(ref memoryReference);
                 frame->State = (void*)_frontend.StatePointer;
                 frame->StateBytes = checked((nuint)_frontend.StateBytes);
                 frame->MemorySpaces = _memory.RootTable;
@@ -169,11 +221,13 @@
                 frame->ExecutedCycles = executed;
                 frame->RemainingCycles = checked((long)horizon);
                 frame->Reason = Exit.Dispatch;
-                FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
-                ValidateFloatingEnvironment(_target, environment);
-                WriteFloatingEnvironment(frame, environment);
-                _callbacks.Enter(frame);
-                callbacksEntered = true;
+                frame->SkipGuestFloatingEnvironment = _options.GuestFloatingEnvironment ? 0UL : 1UL;
+                if (_options.GuestFloatingEnvironment)
+                {
+                    FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
+                    ValidateFloatingEnvironment(_target, environment);
+                    WriteFloatingEnvironment(frame, environment);
+                }
                 _bindings.BeginNative();
                 bindingsEntered = true;
                 _runningFrame = frame;
@@ -191,35 +245,20 @@
                         timing.Execution += Stopwatch.GetTimestamp() - executionStart;
                 }
                 _callbacks.ThrowFailure();
-                _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
+                if (_options.GuestFloatingEnvironment)
+                    _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
                 _frontend.CommitKey(new Key(frame->Pc, frame->Mode, frame->Variant));
                 _clock.AfterNative(frame);
-                missedLinks = frame->MissLinks;
+                missedSource = frame->MissLinks != 0 ? _bindings.FindLinkSource(frame->MissLinks) : null;
                 missedSlot = frame->MissSlot;
                 return new ExecutionResult(frame->ExecutedCycles, frame->Reason);
             }
             finally
             {
                 _runningFrame = null;
-                try
-                {
-                    if (callbacksEntered)
-                        _callbacks.Leave();
-                }
-                finally
-                {
-                    try
-                    {
-                        if (bindingsEntered)
-                            _bindings.EndNative();
-                    }
-                    finally
-                    {
-                        if (memoryReference)
-                            _memory.DangerousRelease();
-                        GC.KeepAlive(this);
-                    }
-                }
+                _callbacks.ResetIdentity();
+                if (bindingsEntered)
+                    _bindings.EndNative();
             }
         }
     }
```

Nouveau fichier proposé complet :

```csharp
using System.Diagnostics;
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
            var timing = _timing;
            long runStart = timing is null ? 0 : Stopwatch.GetTimestamp();
            ulong executed = 0;
            BlockBinding? missedSource = null;
            var session = new NativeSession(this);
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
                        if (missedSource is not null)
                            _bindings.LinkMiss(missedSource, missedSlot, binding!);
                        ulong before = executed;
                        ExecutionResult result = RunNative(binding!, executed, horizon,
                            ref session, out missedSource, out missedSlot);
                        executed = result.Cycles;
                        switch (result.Reason)
                        {
                            case Exit.Dispatch:
                            case Exit.CodeChanged:
                                continue;
                            case Exit.Interrupt:
                                // A native Guard may request this exit without a callback signal.
                                AddPending(stable, PendingExit.Interrupt);
                                continue;
                            case Exit.Budget:
                                if (executed >= requestedCycles)
                                    return result;
                                if (executed != before || _clock.BudgetFor(executed) == 0)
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

                    missedSource = null;
                    StepResult step = _frontend.InterpretInstruction();
                    if (step.Cycles == 0 && step.Reason is not (Exit.Halt or Exit.Stopped or Exit.Fault)
                        && (step.Reason != Exit.Dispatch || _frontend.GetKey() == key))
                    {
                        throw new InvalidOperationException(IrErrors.Progress);
                    }
                    executed = _clock.AfterInterpreted(executed, step);
                    if (step.Reason is Exit.Halt or Exit.Stopped or Exit.Fault)
                        return new ExecutionResult(executed, step.Reason);
                }
                return new ExecutionResult(executed, Exit.Budget);
            }
            finally
            {
                try { session.Dispose(); }
                finally
                {
                    if (timing is not null)
                        timing.Total += Stopwatch.GetTimestamp() - runStart;
                    _running = false;
                    GC.KeepAlive(this);
                }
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
                if (exception is Native.CodePool.CapacityException capacity)
                {
                    _requiredNativeCapacity = Math.Max(_requiredNativeCapacity, capacity.RequestedBytes);
                    if (_bindings.ReclaimCapacity(_requiredNativeCapacity))
                        _requiredNativeCapacity = 0;
                }
                _entryRetryRemaining = _policy.RetryDispatches;
                return false;
            }
        }

        // A Run owns the stable frame and callback table until it returns.
        // Compilation can publish larger blocks between native chains, never during them.
        private ref struct NativeSession(ExecutionEngine engine)
        {
            private FrameMemory.Lease _lease;
            private ExecutionFrame* _frame;
            private bool _memoryReference;
            private bool _callbacksEntered;

            internal ExecutionFrame* GetFrame()
            {
                int homes = engine._bindings.RequiredHomeBytes;
                int arguments = engine._bindings.RequiredArguments;
                if (_frame == null)
                {
                    _lease = engine._frames.Acquire(homes, arguments);
                    _frame = _lease.Pointer;
                    engine._memory.DangerousAddRef(ref _memoryReference);
                    engine._callbacks.Enter(_frame);
                    _callbacksEntered = true;
                }
                else if ((nuint)homes > _frame->HomeBytes ||
                    (nuint)arguments > _frame->ArgumentCapacity)
                {
                    _lease.EnsureCapacity(homes, arguments);
                }
                return _frame;
            }

            public void Dispose()
            {
                try
                {
                    if (_callbacksEntered) engine._callbacks.Leave();
                }
                finally
                {
                    try
                    {
                        if (_memoryReference) engine._memory.DangerousRelease();
                    }
                    finally { _lease.Dispose(); }
                }
            }
        }

        private ExecutionResult RunNative(BlockBinding binding, ulong executed, ulong horizon,
            ref NativeSession session, out BlockBinding? missedSource, out int missedSlot)
        {
            missedSource = null;
            missedSlot = 0;
            ExecutionFrame* frame = session.GetFrame();
            bool bindingsEntered = false;
            try
            {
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
                frame->SkipGuestFloatingEnvironment = _options.GuestFloatingEnvironment ? 0UL : 1UL;
                if (_options.GuestFloatingEnvironment)
                {
                    FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
                    ValidateFloatingEnvironment(_target, environment);
                    WriteFloatingEnvironment(frame, environment);
                }
                _bindings.BeginNative();
                bindingsEntered = true;
                _runningFrame = frame;
                var enter = (delegate* unmanaged[Cdecl]<ExecutionFrame*, void>)_entry!.Address;
                var timing = _timing;
                long executionStart = timing is null ? 0 : Stopwatch.GetTimestamp();
                _diagnosticEntries++;
                try
                {
                    enter(frame);
                }
                finally
                {
                    if (timing is not null)
                        timing.Execution += Stopwatch.GetTimestamp() - executionStart;
                }
                _callbacks.ThrowFailure();
                if (_options.GuestFloatingEnvironment)
                    _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
                _frontend.CommitKey(new Key(frame->Pc, frame->Mode, frame->Variant));
                _clock.AfterNative(frame);
                missedSource = frame->MissLinks != 0 ? _bindings.FindLinkSource(frame->MissLinks) : null;
                missedSlot = frame->MissSlot;
                return new ExecutionResult(frame->ExecutedCycles, frame->Reason);
            }
            finally
            {
                _runningFrame = null;
                _callbacks.ResetIdentity();
                if (bindingsEntered)
                    _bindings.EndNative();
            }
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs
@@ -57,6 +57,31 @@
                 if (reference)
                     DangerousRelease();
                 throw;
+            }
+        }
+
+        private void EnsureCapacity(ulong epoch, int homeBytes, int argumentCount)
+        {
+            ArgumentOutOfRangeException.ThrowIfNegative(homeBytes);
+            ArgumentOutOfRangeException.ThrowIfNegative(argumentCount);
+            lock (_gate)
+            {
+                if (!_executing || _epoch != epoch)
+                    throw new ObjectDisposedException(nameof(Lease));
+                ExecutionFrame* frame = (ExecutionFrame*)DangerousGetHandle();
+                try
+                {
+                    Grow(ref _homes, ref _homeBytes, checked((nuint)homeBytes));
+                    Grow(ref _arguments, ref _argumentBytes,
+                        checked((nuint)argumentCount * AllocationConstants.SlotBytes));
+                }
+                finally
+                {
+                    frame->Homes = _homes;
+                    frame->HomeBytes = _homeBytes;
+                    frame->Arguments = _arguments;
+                    frame->ArgumentCapacity = _argumentBytes / AllocationConstants.SlotBytes;
+                }
             }
         }
 
@@ -125,6 +150,10 @@
             }
             internal ExecutionFrame* Pointer
                 => (_owner ?? throw new ObjectDisposedException(nameof(Lease))).GetPointer(_epoch);
+            internal void EnsureCapacity(int homeBytes, int argumentCount)
+                => (_owner ?? throw new ObjectDisposedException(nameof(Lease)))
+                    .EnsureCapacity(_epoch, homeBytes, argumentCount);
+
             public void Dispose()
             {
                 FrameMemory? owner = _owner;
```

Nouveau fichier proposé complet :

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

        private void EnsureCapacity(ulong epoch, int homeBytes, int argumentCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(homeBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(argumentCount);
            lock (_gate)
            {
                if (!_executing || _epoch != epoch)
                    throw new ObjectDisposedException(nameof(Lease));
                ExecutionFrame* frame = (ExecutionFrame*)DangerousGetHandle();
                try
                {
                    Grow(ref _homes, ref _homeBytes, checked((nuint)homeBytes));
                    Grow(ref _arguments, ref _argumentBytes,
                        checked((nuint)argumentCount * AllocationConstants.SlotBytes));
                }
                finally
                {
                    frame->Homes = _homes;
                    frame->HomeBytes = _homeBytes;
                    frame->Arguments = _arguments;
                    frame->ArgumentCapacity = _argumentBytes / AllocationConstants.SlotBytes;
                }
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
            internal void EnsureCapacity(int homeBytes, int argumentCount)
                => (_owner ?? throw new ObjectDisposedException(nameof(Lease)))
                    .EnsureCapacity(_epoch, homeBytes, argumentCount);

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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs
@@ -97,12 +97,13 @@
                 Immediate: cyclesBeforeAccess, Auxiliary: index));
         }
 
-        internal Value Call(int helper, IrType? resultType, ReadOnlySpan<Value> arguments, uint cyclesBeforeCall = 0)
+        internal Value Call(int helper, IrType? resultType, ReadOnlySpan<Value> arguments, uint cyclesBeforeCall = 0,
+            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
         {
             ObjectDisposedException.ThrowIf(_finished, this);
             Value result = resultType is IrType type ? Define(type) : Value.None;
             int index = _calls.Count;
-            _calls.Add(new CallSite(helper, arguments));
+            _calls.Add(new CallSite(helper, arguments, stateEffects));
             _instructions.Add(new(IrOp.Call, result, Value.None, Value.None, Value.None,
                 Immediate: cyclesBeforeCall, Auxiliary: index));
             return result;
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class Builder(Key key, int stateBytes, bool floatingStatusObservable = true)
    {
        internal void ClearFloatingStatus()
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.ClearFloatingStatus, Value.None, Value.None, Value.None, Value.None));
        }

        internal Value ReadFloatingStatus()
        {
            floatingStatusObservable = true;
            Value result = Define(IrType.I32);
            _instructions.Add(new(IrOp.ReadFloatingStatus, result, Value.None, Value.None, Value.None));
            return result;
        }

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

        internal Value Call(int helper, IrType? resultType, ReadOnlySpan<Value> arguments, uint cyclesBeforeCall = 0,
            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            Value result = resultType is IrType type ? Define(type) : Value.None;
            int index = _calls.Count;
            _calls.Add(new CallSite(helper, arguments, stateEffects));
            _instructions.Add(new(IrOp.Call, result, Value.None, Value.None, Value.None,
                Immediate: cyclesBeforeCall, Auxiliary: index));
            return result;
        }

        internal void Guard(Value condition, Destination destination, Exit reason, uint cyclesBefore)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            if (condition.Type != IrType.I32 || condition.IsNone ||
                destination.Pc.Type != IrType.I64 || destination.Pc.IsNone ||
                destination.Mode.Type != IrType.I64 || destination.Mode.IsNone ||
                destination.Variant.Type != IrType.I64 || destination.Variant.IsNone ||
                !Enum.IsDefined(reason))
                throw new ArgumentException(IrErrors.Type);
            _instructions.Add(new Instruction(IrOp.Guard, Value.None,
                condition, destination.Pc, destination.Mode,
                Immediate: cyclesBefore, High: (uint)reason, Auxiliary: destination.Variant.Id));
        }

        internal void Checkpoint(ulong guestPc, uint cyclesBefore)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.Checkpoint, Value.None, Value.None, Value.None, Value.None,
                guestPc, cyclesBefore));
        }

        internal void BeginIf(Value condition)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.If, Value.None, condition, Value.None, Value.None));
        }

        internal void EndIf()
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.EndIf, Value.None, Value.None, Value.None, Value.None));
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
        internal Value FusedMultiplyAdd(Value accumulator, Value left, Value right)
        {
            Value result = Define(accumulator.Type);
            _instructions.Add(new(IrOp.FloatFusedMultiplyAdd, result, accumulator, left, right));
            return result;
        }
        internal Value SignedIntegerToFloat(Value source, IrType resultType)
        {
            if (source.Type != IrType.I32 || resultType is not (IrType.F32 or IrType.F64))
                throw new ArgumentException(IrErrors.Type);
            return Unary(IrOp.SignedIntegerToFloat, source, resultType);
        }

        internal Value TruncateFloatToSignedInteger(Value source)
        {
            if (source.Type is not (IrType.F32 or IrType.F64))
                throw new ArgumentException(IrErrors.Type);
            bool wide = source.Type == IrType.F64;
            IrType integerType = wide ? IrType.I64 : IrType.I32;
            Value bits = Unary(IrOp.Bitcast, source, integerType);
            Value magnitude = Binary(IrOp.And, bits,
                Constant(integerType, wide ? 0x7FFFFFFFFFFFFFFFUL : 0x7FFFFFFFUL), integerType);
            Value limit = Constant(integerType, wide ? 0x41E0000000000000UL : 0x4F000000UL);
            Value safe = Binary(IrOp.LessUnsigned, magnitude, limit, IrType.I32);
            Value operand = Choose(safe, source, Constant(source.Type, 0));
            Value converted = Unary(IrOp.FloatToSignedIntegerInRange, operand, IrType.I32);
            return Choose(safe, converted, Constant(unchecked((uint)int.MinValue)));
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Identity.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Identity.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Identity.cs
@@ -45,7 +45,7 @@
                     changed |= old != arguments[index];
                 }
                 node = node with { Auxiliary = calls.Count };
-                calls.Add(new CallSite(oldCall.Helper, arguments));
+                calls.Add(new CallSite(oldCall.Helper, arguments, oldCall.StateEffects));
             }
 
             changed |= node.A != original.A || node.B != original.B || node.C != original.C;
```

Nouveau fichier proposé complet :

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

            if (node.Op == IrOp.Guard)
            {
                Value variant = Resolve(original.GuardVariant);
                changed |= variant != original.GuardVariant;
                node = node with { Auxiliary = variant.Id };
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
                calls.Add(new CallSite(oldCall.Helper, arguments, oldCall.StateEffects));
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.State.Forwarding.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.State.Forwarding.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.State.Forwarding.cs
@@ -17,6 +17,21 @@
         for (int index = 0; index < block.Instructions.Length; index++)
         {
             Instruction node = block.Instructions[index];
+            if (node.Op == IrOp.Call)
+            {
+                HelperStateEffects effects = block.Calls[node.Auxiliary].StateEffects;
+                if ((effects & HelperStateEffects.Write) == 0)
+                {
+                    // A read-only helper observes stores but cannot invalidate values.
+                    // A state-independent helper neither observes nor changes them.
+                    if ((effects & HelperStateEffects.Read) != 0)
+                    {
+                        for (int slot = 0; slot < values.Count; slot++)
+                            values[slot] = values[slot] with { StoreIndex = -1 };
+                    }
+                    continue;
+                }
+            }
             if (node.IsBarrier || node.Op is IrOp.Checkpoint or IrOp.Guard)
             {
                 values.Clear();
```

Nouveau fichier proposé complet :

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
            if (node.Op == IrOp.Call)
            {
                HelperStateEffects effects = block.Calls[node.Auxiliary].StateEffects;
                if ((effects & HelperStateEffects.Write) == 0)
                {
                    // A read-only helper observes stores but cannot invalidate values.
                    // A state-independent helper neither observes nor changes them.
                    if ((effects & HelperStateEffects.Read) != 0)
                    {
                        for (int slot = 0; slot < values.Count; slot++)
                            values[slot] = values[slot] with { StoreIndex = -1 };
                    }
                    continue;
                }
            }
            if (node.IsBarrier || node.Op is IrOp.Checkpoint or IrOp.Guard)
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Pool.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Pool.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Code.Pool.cs
@@ -8,6 +8,22 @@
         private static CodeMapping? _mapping;
         private static RegionAllocator? _allocator;
         private static int _active;
+
+        internal sealed class CapacityException(int requestedBytes)
+            : OutOfMemoryException(MappingErrors.Full)
+        {
+            internal int RequestedBytes { get; } = requestedBytes;
+        }
+
+        internal static bool HasCapacity(int bytes)
+        {
+            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
+            int aligned = checked((bytes + MappingConstants.CodeAlignment - 1)
+                & -MappingConstants.CodeAlignment);
+            PendingReleases.Drain();
+            lock (Gate)
+                return _allocator?.CanAllocate(aligned) ?? aligned <= _capacity;
+        }
 
         internal static void Configure(int capacity)
         {
@@ -40,7 +56,7 @@
                 if (offset < 0)
                 {
                     if (_active == 0) CloseMapping();
-                    throw new OutOfMemoryException(MappingErrors.Full);
+                    throw new CapacityException(aligned);
                 }
                 try
                 {
```

Nouveau fichier proposé complet :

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

        internal sealed class CapacityException(int requestedBytes)
            : OutOfMemoryException(MappingErrors.Full)
        {
            internal int RequestedBytes { get; } = requestedBytes;
        }

        internal static bool HasCapacity(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            int aligned = checked((bytes + MappingConstants.CodeAlignment - 1)
                & -MappingConstants.CodeAlignment);
            PendingReleases.Drain();
            lock (Gate)
                return _allocator?.CanAllocate(aligned) ?? aligned <= _capacity;
        }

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
                    throw new CapacityException(aligned);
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

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Region.Allocator.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Region.Allocator.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Region.Allocator.cs
@@ -16,6 +16,15 @@
             ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
             _capacity = capacity;
             _blocks.Add(new(0, capacity));
+        }
+
+        internal bool CanAllocate(int bytes)
+        {
+            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
+            foreach (FreeBlock block in _blocks)
+                if (block.Size >= bytes)
+                    return true;
+            return false;
         }
 
         internal int Allocate(int bytes)
```

Nouveau fichier proposé complet :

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

        internal bool CanAllocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            foreach (FreeBlock block in _blocks)
                if (block.Size >= bytes)
                    return true;
            return false;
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

### Test permanent proposé : `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs`

Fichier à créer :

```csharp
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.Tests.Common.Dynarec;

[CollectionDefinition("NativeCodeCapacity", DisableParallelization = true)]
public sealed class NativeCodeCapacityCollection { }

[Collection("NativeCodeCapacity")]
public sealed unsafe class CacheCorrectionsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AliasMappingChangeInvalidatesTheOldPhysicalTicket(bool unmap)
    {
        object instance = new();
        int owner = Environment.CurrentManagedThreadId;
        void* bytes = NativeMemory.AllocZeroed(4096);
        try
        {
            using var memory = new J.NativeMemoryKernel(instance,
                [new J.MemoryLayout(1, 16, 12, true)], owner, 12);
            var index = new J.DependencyIndex(instance, owner, 12, memory.ObservationChanged);
            memory.AttachIndex(index);
            var page = new J.FastPage
            {
                Host = (nint)bytes, Flags = J.PageFlags.Read, ValidBytes = 4096,
                PhysicalSpace = 2, PhysicalAddress = 0x8000
            };
            memory.Map(1, 0x1000, page, _ => { });
            using var old = index.Capture([new J.Dependency(2, 0x8000, 1)]);
            using var other = index.Capture([new J.Dependency(2, 0xA000, 1)]);
            Assert.True(old.IsCurrent);
            if (unmap)
                memory.Unmap(1, 0x1000, _ => { });
            else
            {
                page.PhysicalAddress = 0x9000;
                memory.Map(1, 0x1000, page, _ => { });
            }
            Assert.False(old.IsCurrent);
            Assert.True(other.IsCurrent);
        }
        finally { NativeMemory.Free(bytes); }
    }

    [Fact]
    public void TrimmingIdleCodePreservesActiveLeases()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            new(true, true, true), new(1, 1, 2, 1, 12), []);
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        var cache = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        var binding = Install(engine, frontend, 0);
        J.CodeIdentity identity = binding.Identity;
        Assert.True(cache.TryAcquire(identity, out var active));
        using (active!)
        {
            nint address = active!.Address;
            bindings.Retire(binding);
            cache.TrimIdle();
            Assert.Equal(address, active.Address);
        }
        Assert.True(cache.TryAcquire(identity, out var retained));
        retained!.Dispose();
        cache.TrimIdle();
        Assert.False(cache.TryAcquire(identity, out _));
    }

    [Fact]
    public void FullRegistryReplacesOldBindingAndDetachesItsIncomingLinks()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            new(true, true, true), new(1, 1, 2, 1, 12), []);
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        var first = Install(engine, frontend, 0);
        var second = Install(engine, frontend, 1);
        bindings.LinkMiss(second.Links, 0, first);
        Assert.NotEqual(0, Marshal.ReadIntPtr(second.Links, J.LinkOffsets.Entry));
        Install(engine, frontend, 2);
        Assert.True(first.IsRetired);
        Assert.Equal(0, Marshal.ReadIntPtr(second.Links, J.LinkOffsets.Entry));
        Assert.False(bindings.TryGet(new(0, 0, 0), out _));
        Assert.True(bindings.TryGet(new(1, 0, 0), out _));
        Assert.True(bindings.TryGet(new(2, 0, 0), out _));
        Assert.Equal(2, bindings.Count);
        // Re-linking proves the source is still valid after target retirement.
        bindings.LinkMiss(second.Links, 0, second);
        Assert.Equal(3, bindings.Installations);
        Assert.Equal(1, bindings.Retirements);
    }

    [Fact]
    public void UnsupportedKeysKeepHeatAndReplacementQueueBounded()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            new(true, true, true), new(1, 1, 4, 1, 12), []);
        Assert.Equal(100UL, engine.Run(100).Cycles);
        Assert.Equal(4, Field<Dictionary<J.Key, uint>>(engine, "_heat").Count);
        Assert.Equal(4, Field<Queue<J.Key>>(engine, "_heatOrder").Count);
        engine.InvalidateCode();
        Assert.Empty(Field<Dictionary<J.Key, uint>>(engine, "_heat"));
        Assert.Empty(Field<Queue<J.Key>>(engine, "_heatOrder"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void NonWritingHelperPreservesKnownStateLoads(int effectBits)
    {
        var effects = (J.HelperStateEffects)effectBits;
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        var first = builder.LoadState(0, J.IrType.I32);
        builder.Call(0, null, [], stateEffects: effects);
        var second = builder.LoadState(0, J.IrType.I32);
        var next = new J.Destination(builder.Unary(J.IrOp.ZeroExtend, second, J.IrType.I64),
            builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var forwarded = J.ForwardState(block);
        Assert.Contains(forwarded.Instructions, node => node.Op == J.IrOp.Copy && node.A == first);
    }

    [Fact]
    public void ReadOnlyHelperKeepsTheStoreItObserves()
    {
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        builder.StoreState(0, builder.Constant(1u));
        builder.Call(0, null, [], stateEffects: J.HelperStateEffects.Read);
        builder.StoreState(0, builder.Constant(2u));
        var next = new J.Destination(builder.Constant(0UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        Assert.Equal(2, J.ForwardState(block).Instructions.Count(node => node.Op == J.IrOp.StoreState));
    }

    [Fact]
    public void RunLeaseKeepsItsFrameWhenPublishedCodeNeedsLargerBuffers()
    {
        using var memory = new J.FrameMemory();
        using var lease = memory.Acquire(16, 1);
        var frame = lease.Pointer;
        lease.EnsureCapacity(1024, 8);
        Assert.True(frame == lease.Pointer);
        Assert.True(frame->HomeBytes >= 1024);
        Assert.True(frame->ArgumentCapacity >= 8);
        frame->Arguments[7].Low = 123;
        Assert.Equal(123UL, lease.Pointer->Arguments[7].Low);
        Assert.Throws<InvalidOperationException>(() => { using var busy = memory.Acquire(0, 0); });
    }

    [Fact]
    public void CapacityProbeAccountsForContiguousSpaceAndCoalescedReleases()
    {
        var allocator = new Native.RegionAllocator(64);
        int first = allocator.Allocate(16);
        int middle = allocator.Allocate(32);
        allocator.Allocate(16);
        Assert.False(allocator.CanAllocate(1));
        allocator.Free(first, 16);
        Assert.False(allocator.CanAllocate(32));
        allocator.Free(middle, 32);
        Assert.True(allocator.CanAllocate(48));
        Assert.False(allocator.CanAllocate(49));
    }

    [Fact]
    public void ClosingCompletedQueueDoesNotRethrowRetryableArenaPressure()
    {
        object instance = new();
        var index = new J.DependencyIndex(instance, Environment.CurrentManagedThreadId, 12, (_, _) => { });
        using var slots = new SemaphoreSlim(1);
        var cache = new Native.SharedCodeCache<J.CodeIdentity>(_ => throw new Native.CodePool.CapacityException(32));
        using var queue = new J.CompilationQueue(Environment.CurrentManagedThreadId, 1, cache, slots);
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        var next = new J.Destination(builder.Constant(0UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(new Frontend().Contract, Native.Platform.Current, new(true, true, true), [], block);
        var ticket = index.Capture([]);
        bool transferred = false;
        try
        {
            transferred = queue.Request(identity, ticket, 1);
            Assert.True(transferred);
            var work = Assert.Single(Field<Dictionary<J.Key, J.CompilationWork>>(queue, "_pending")).Value;
            Assert.True(SpinWait.SpinUntil(() => work.Completion.IsCompleted, TimeSpan.FromSeconds(10)));
            Assert.IsType<Native.CodePool.CapacityException>(work.Error);
            queue.Dispose();
        }
        finally
        {
            if (!transferred) ticket.Dispose();
        }
    }

    [Fact]
    public void FullExecutableArenaReclaimsBindingsAndContinuesWithoutLosingKeys()
    {
        Native.CodePool.Configure(64 * 1024);
        try
        {
            var frontend = new Frontend { CapturesCode = true };
            using var service = new J.CompilationService(1);
            using var engine = service.CreateEngine(frontend, Native.Platform.Current,
                new(true, true, true), new(1, 1, 1024, 1, 12), []);
            int pressureEvents = 0;
            var observe = engine.GetType().GetMethod("ObserveForCompilation", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var queue = Field<J.CompilationQueue>(engine, "_compilations");
            for (int pc = 0; pc < 512; pc++)
            {
                observe.Invoke(engine, [frontend.GetKey()]);
                foreach (var work in Field<Dictionary<J.Key, J.CompilationWork>>(queue, "_pending").Values)
                {
                    Assert.True(SpinWait.SpinUntil(() => work.Completion.IsCompleted, TimeSpan.FromSeconds(10)));
                    if (work.Error is Native.CodePool.CapacityException) pressureEvents++;
                }
                Assert.Equal(1UL, engine.Run(1).Cycles);
                Assert.Equal((ulong)pc + 1, frontend.GetKey().Pc);
            }
            Assert.True(pressureEvents > 0);
            Assert.True(engine.GetDiagnostics().Retirements > 0);
            Assert.True(engine.GetDiagnostics().Entries > 0);
        }
        finally
        {
            Native.CodePool.Configure(Native.MappingConstants.DefaultArenaBytes);
        }
    }

    [Fact]
    public void ParameterizedKernelSharesCodeButKeepsEachBindingsActualPc()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        var options = new J.CodeOptions(true, true, true, GuestFloatingEnvironment: false, ParameterizedPc: true);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            options, new(1, 1, 4, 1, 12), []);
        J.CodeIdentity Identity(ulong pc)
        {
            var builder = new J.Builder(new(pc, 0, 0), sizeof(uint), false);
            builder.Checkpoint(pc, 0);
            var value = builder.Binary(J.IrOp.Add, builder.LoadState(0, J.IrType.I32), builder.Constant(1u), J.IrType.I32);
            builder.StoreState(0, value);
            var next = new J.Destination(builder.Unary(J.IrOp.ZeroExtend, value, J.IrType.I64),
                builder.Constant(0UL), builder.Constant(0UL));
            var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
            return new(frontend.Contract, Native.Platform.Current, options, [], block);
        }
        var first = Identity(0);
        var second = Identity(100);
        Assert.Equal(first, second);
        Assert.NotEqual(first.Key, second.Key);
        var cache = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        var firstCode = cache.Acquire(first);
        nint firstAddress = firstCode.Address;
        Assert.True(bindings.Install(1, first, firstCode, out var firstBinding));
        var secondCode = cache.Acquire(second);
        nint secondAddress = secondCode.Address;
        Assert.True(bindings.Install(1, second, secondCode, out var secondBinding));
        Assert.Same(firstBinding!.Identity, secondBinding!.Identity);
        Assert.NotEqual(firstBinding.Key, secondBinding.Key);
        Assert.Equal(firstAddress, secondAddress);
        Assert.Equal(1UL, engine.Run(1).Cycles);
        Assert.Equal(1UL, frontend.GetKey().Pc);
        frontend.CommitKey(new(100, 0, 0));
        Assert.Equal(1UL, engine.Run(1).Cycles);
        Assert.Equal(101UL, frontend.GetKey().Pc);
        Assert.Equal(2, engine.GetDiagnostics().Entries);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 2)]
    [InlineData(2, 0)]
    public void ValuesCrossingCallsPreferRegistersPreservedByTheSelectedAbi(int targetIndex, int requiredSaves)
    {
        Native.Target target = targetIndex switch
        {
            0 => new(Native.Architecture.X64, Native.CallingConvention.WindowsX64, Native.HostFeatures.Sse2),
            1 => new(Native.Architecture.X64, Native.CallingConvention.LinuxX64SystemV, Native.HostFeatures.Sse2),
            _ => new(Native.Architecture.Arm64, Native.CallingConvention.WindowsArm64, Native.HostFeatures.Neon)
        };
        var builder = new J.Builder(new(0, 0, 0), 5 * sizeof(uint), false);
        builder.Checkpoint(0, 0);
        var values = Enumerable.Range(0, 5).Select(index => builder.LoadState(index * sizeof(uint), J.IrType.I32)).ToArray();
        builder.Call(0, null, []);
        var sum = values[0];
        for (int index = 1; index < values.Length; index++)
            sum = builder.Binary(J.IrOp.Add, sum, values[index], J.IrType.I32);
        var next = new J.Destination(builder.Unary(J.IrOp.ZeroExtend, sum, J.IrType.I64),
            builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var plan = new J.RegisterAllocator(block, target).Build();
        int call = Array.FindIndex(block.Instructions, node => node.Op == J.IrOp.Call);
        Assert.Equal(5, plan.Instructions[call].AcrossCall.Length);
        Assert.Equal(requiredSaves, plan.Instructions[call].AcrossCall.Count(value => J.SaveAcrossCallback(target.Abi, value)));
    }

    [Fact]
    public void StateSynchronizationStaysDirtyUntilAnUnconditionalWritableHelper()
    {
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        builder.Call(0, null, []);
        builder.Call(0, null, []);
        builder.StoreState(0, builder.Constant(1u));
        builder.Call(0, null, [], stateEffects: J.HelperStateEffects.Read);
        builder.Call(0, null, []);
        builder.Call(0, null, []);
        var next = new J.Destination(builder.Constant(0UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var dirty = J.HelperStateSynchronization.Analyze(block);
        Assert.Equal(new[] { true, false, true, true, false },
            block.Instructions.Select((node, index) => (node, index)).Where(item => item.node.Op == J.IrOp.Call)
                .Select(item => dirty[item.index]));
    }

    [Fact]
    public void NativeCallbacksReceiveTheCompiledStateSynchronizationMarkers()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        var options = new J.CodeOptions(true, true, true, TrackHelperStateWrites: true);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            options, new(1, 1, 4, 1, 12), []);
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        builder.Call(0, null, []);
        builder.Call(0, null, []);
        var next = new J.Destination(builder.Constant(1UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(frontend.Contract, Native.Platform.Current, options, [], block);
        var code = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        Assert.True(Field<J.BindingRegistry>(engine, "_bindings").Install(1, identity, code.Acquire(identity), out _));
        Assert.Equal(1UL, engine.Run(1).Cycles);
        Assert.Equal(new[] { true, false }, frontend.HelperStateChanges);
        Assert.Equal(1, engine.GetDiagnostics().Entries);
    }

    private static J.BlockBinding Install(J.ExecutionEngine engine, Frontend frontend, ulong pc)
    {
        var key = new J.Key(pc, 0, 0);
        var builder = new J.Builder(key, sizeof(uint), false);
        builder.Checkpoint(pc, 0);
        var next = new J.Destination(builder.Constant(pc + 1), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(frontend.Contract, Native.Platform.Current,
            Field<J.CodeOptions>(engine, "_options"), [], block);
        var code = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        Assert.True(bindings.Install(1, identity, code.Acquire(identity), out var binding));
        return binding!;
    }

    private static T Field<T>(object instance, string name)
        => (T)instance.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(instance)!;

    private sealed class Frontend : J.IFrontend
    {
        private readonly uint[] _state = GC.AllocateArray<uint>(1, pinned: true);
        internal bool CapturesCode { get; init; }
        public J.FrontendContract Contract => new(new Guid("ac8c0ea6-97a3-4f20-a2ce-d1d17c37c345"), 1, 1, 1);
        public nint StatePointer => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_state));
        public int StateBytes => sizeof(uint);
        private static readonly J.HelperSignature[] Signatures = [new(null, [])];
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        internal List<bool> HelperStateChanges { get; } = [];
        public void PrepareHelper(int helper, J.Key instruction, bool stateDirty)
            => HelperStateChanges.Add(stateDirty);
        public J.Key GetKey() => new(_state[0], 0, 0);
        public void CommitKey(J.Key key) => _state[0] = checked((uint)key.Pc);
        public void SetInstructionPoint(J.Key key) { }
        public J.CaptureResult Capture(J.Key key)
        {
            if (!CapturesCode) return new(J.CaptureStatus.Unsupported, null);
            var builder = new J.Builder(key, sizeof(uint), false);
            builder.Checkpoint(key.Pc, 0);
            var next = new J.Destination(builder.Constant(key.Pc + 1), builder.Constant(0UL), builder.Constant(0UL));
            return new(J.CaptureStatus.Ready,
                builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []));
        }
        public J.StepResult InterpretInstruction() { _state[0]++; return new(1, J.Exit.Dispatch, false); }
        public J.StepResult HandleFault() => throw new InvalidOperationException();
        public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, false);
        public ulong CyclesUntilEvent => ulong.MaxValue;
        public void AdvanceCycles(ulong cycles) { }
        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
            { result = default; return new(J.CallbackResult.Completed); }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes) => throw new InvalidOperationException();
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes) => throw new InvalidOperationException();
        public void AttachMemory(J.MemoryContext context) { }
        public void DetachMemory(J.MemoryContext context) { }
    }
}
```

## Réduction supplémentaire du coût des callbacks — proposition

Le pont proposé ci-dessus conserve l’identité résolue tant que CurrentLinks ne change pas, puis l’efface avant la fin de la lease native. Les retraits actifs libèrent le code seulement après Leave/EndNative : aucune identité ne survit à la durée où son pointeur pourrait être réutilisé. Cela évite de refaire une recherche de registre pour chaque helper du même bloc. Le GCHandle est directement faible vers le pont, sans enveloppe WeakReference supplémentaire ; les protections SafeHandle, thread propriétaire et frame actif restent présentes.

Cette proposition doit être confrontée aux tests et aux FPS du prototype ; elle n’est pas appliquée au code de production.

## Allocateur commun : registres ignorants du coût des appels

**Constat dans le moteur, indépendant du 6502.** `RegisterAllocator.Reserve()` choisit le premier registre libre de son pool. Il n’utilise pas l’ABI pour décider où placer une valeur qui reste vivante à travers un appel natif. `SaveAcrossCallback()` sait ensuite quels registres sauvegarder, mais il est trop tard pour éviter ces placements.

Exemples dans les pools actuels : en Windows x64, R8/R9/R10 sont proposés avant R12/R13 ; en System V, RSI/RDI sont volatils ; en ARM64, X9–X15 sont proposés avant X19–X26. Des valeurs persistantes peuvent donc nécessiter des écritures/lectures mémoire autour des callbacks alors qu’un registre préservé est encore libre. Cela ne démontre pas à lui seul la part de ce coût dans les FPS.

Référence locale consultée : DuckStation, commit `30b867eaa9855b270af64e9a08cff2b463a51b1e`, `src/core/cpu_recompiler_x64.cpp` (initialisation HR_CALLEE_SAVED et distinction IsCallerSavedRegister), `cpu_recompiler.cpp` (GetFreeHostReg/AllocateHostReg et promotion vers HR_CALLEE_SAVED). Le mécanisme retenu pour RML est l’usage explicite de la convention d’appel dans le choix d’allocation, adapté à sa liveness SSA ; ce n’est pas un portage 1:1 de l’allocateur DuckStation.

Correction proposée : précalculer la prochaine instruction susceptible d’appeler le natif, préférer les registres préservés pour une valeur qui traverse cet appel, réserver en priorité les volatils aux valeurs courtes et conserver une seconde passe si le pool préféré est plein. La largeur réellement préservée des vecteurs est respectée ; un V128 ARM64 n’est pas considéré préservé par la seule garantie de 64 bits. Aucun contrôle ABI ni sauvegarde nécessaire n’est supprimé.

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs
@@ -7,6 +7,7 @@
         private readonly IrBlock _block;
         private readonly Native.Target _target;
         private readonly LiveValue?[] _live;
+        private readonly int[] _nextNativeCall;
         private readonly Location?[] _locations;
         private readonly bool[] _homeValid;
         private readonly int[] _general;
@@ -24,6 +25,15 @@
             _block = block;
             _target = target;
             _live = AnalyzeLiveness(block);
+            _nextNativeCall = new int[block.Instructions.Length + 1];
+            int nextCall = int.MaxValue;
+            _nextNativeCall[^1] = nextCall;
+            for (int position = block.Instructions.Length - 1; position >= 0; position--)
+            {
+                if (block.Instructions[position].Op is IrOp.Call or IrOp.ReadMemory or IrOp.WriteMemory)
+                    nextCall = position;
+                _nextNativeCall[position] = nextCall;
+            }
             _locations = new Location?[block.Types.Length];
             _homeValid = new bool[block.Types.Length];
             _general = RegisterPools.General(target.Architecture);
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class RegisterAllocator
    {
        private readonly IrBlock _block;
        private readonly Native.Target _target;
        private readonly LiveValue?[] _live;
        private readonly int[] _nextNativeCall;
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
            _nextNativeCall = new int[block.Instructions.Length + 1];
            int nextCall = int.MaxValue;
            _nextNativeCall[^1] = nextCall;
            for (int position = block.Instructions.Length - 1; position >= 0; position--)
            {
                if (block.Instructions[position].Op is IrOp.Call or IrOp.ReadMemory or IrOp.WriteMemory)
                    nextCall = position;
                _nextNativeCall[position] = nextCall;
            }
            _locations = new Location?[block.Types.Length];
            _homeValid = new bool[block.Types.Length];
            _general = RegisterPools.General(target.Architecture);
            _vectors = RegisterPools.Vectors(target.Architecture,
                NeedsFmaScratch(block) ? RegisterPools.FmaScratchCount : RegisterPools.VectorScratchCount);
            Array.Fill(_generalOwners, AllocationConstants.NoRegister);
            Array.Fill(_vectorOwners, AllocationConstants.NoRegister);
        }

        internal RegisterPlan Build()
        {
            ObjectDisposedException.ThrowIf(_built, this);
            _built = true;
            var allocations = new InstructionAllocation[_block.Instructions.Length];
            int maxArguments = RegisterPools.MemoryHelperArguments;
            Span<Value> scratch = stackalloc Value[IrConstants.MaximumInlineOperands];
            for (int position = 0; position < allocations.Length; position++)
            {
                Instruction node = _block.Instructions[position];
                ReadOnlySpan<Value> inputs = Inputs(_block, node, scratch);
                ExpireBefore(position);
                _protected.Clear();
                _before.Clear();
                if (node.Op is IrOp.If or IrOp.EndIf)
                {
                    // Both paths meet with identical homes, never path-specific registers.
                    while (_active.Count != 0)
                        Evict(_active[^1]);
                }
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
        private static bool NeedsFmaScratch(IrBlock block)
        {
            foreach (Instruction instruction in block.Instructions)
                if (instruction.Op == IrOp.FloatFusedMultiplyAdd) return true;
            return false;
        }
    }
}
```

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Reservation.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Reservation.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Reservation.cs
@@ -48,15 +48,32 @@
 
             int first = AllocationConstants.NoRegister;
             int second = AllocationConstants.NoRegister;
-            foreach (int register in pool)
+            // Reserve caller-saved registers for short-lived values. Values that
+            // cross an actual native callback prefer the ABI's preserved registers.
+            int callPosition = Live(value.Id).Definition == position ? position + 1 : position;
+            bool crossesCall = _nextNativeCall[callPosition] < Live(value.Id).LastUse;
+            for (int pass = 0; pass < 2; pass++)
             {
-                if (owners[register] != AllocationConstants.NoRegister)
-                    continue;
-                if (first == AllocationConstants.NoRegister)
-                    first = register;
-                else
-                    second = register;
-                if (required == 1 || second != AllocationConstants.NoRegister)
+                bool preferPreserved = pass == 0 ? crossesCall : !crossesCall;
+                foreach (int register in pool)
+                {
+                    if (owners[register] != AllocationConstants.NoRegister)
+                        continue;
+                    bool preserved = vector
+                        ? ((_target.Abi.PreservedVectors >> register) & 1UL) != 0 &&
+                            _target.Abi.PreservedVectorBits >= Bytes(value.Type) * 8
+                        : ((_target.Abi.PreservedRegisters >> register) & 1UL) != 0;
+                    if (preserved != preferPreserved)
+                        continue;
+                    if (first == AllocationConstants.NoRegister)
+                        first = register;
+                    else
+                        second = register;
+                    if (required == 1 || second != AllocationConstants.NoRegister)
+                        break;
+                }
+                if (first != AllocationConstants.NoRegister &&
+                    (required == 1 || second != AllocationConstants.NoRegister))
                     break;
             }
 
```

Nouveau fichier proposé complet :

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
            // Reserve caller-saved registers for short-lived values. Values that
            // cross an actual native callback prefer the ABI's preserved registers.
            int callPosition = Live(value.Id).Definition == position ? position + 1 : position;
            bool crossesCall = _nextNativeCall[callPosition] < Live(value.Id).LastUse;
            for (int pass = 0; pass < 2; pass++)
            {
                bool preferPreserved = pass == 0 ? crossesCall : !crossesCall;
                foreach (int register in pool)
                {
                    if (owners[register] != AllocationConstants.NoRegister)
                        continue;
                    bool preserved = vector
                        ? ((_target.Abi.PreservedVectors >> register) & 1UL) != 0 &&
                            _target.Abi.PreservedVectorBits >= Bytes(value.Type) * 8
                        : ((_target.Abi.PreservedRegisters >> register) & 1UL) != 0;
                    if (preserved != preferPreserved)
                        continue;
                    if (first == AllocationConstants.NoRegister)
                        first = register;
                    else
                        second = register;
                    if (required == 1 || second != AllocationConstants.NoRegister)
                        break;
                }
                if (first != AllocationConstants.NoRegister &&
                    (required == 1 || second != AllocationConstants.NoRegister))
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


## Résultats provisoires et priorité suivante

Le dernier prototype Release atteint **63,978 FPS**, contre **49,440 FPS** pour le raccordement conservé (+29,40 % observés). Les étapes précédentes donnaient 38,757 FPS sans partage des kernels, 55,720 FPS avec partage, puis 60,574 FPS avec le pont callbacks révisé. Ces valeurs ne démontrent pas que le coût du moteur est résolu.

La fenêtre finale comporte 10 830 bindings pour seulement 610 kernels partagés, sans retrait : la duplication du code et la saturation ne dominent plus ce passage. L’allocateur proposé tient compte de l’ABI ; ses tests vérifient les sauvegardes nécessaires sans prétendre exécuter ARM64. **105/105 tests ciblés Release** réussis sur le prototype. Les mesures détaillées, identifiants des binaires et limites sont dans le [document BBC](../../project/emulations/Acorn/BBC.Micro.ModelA.Corrections.md#fps-des-prototypes-documentés--release).

L’utilisateur demande désormais de concentrer la recherche sur le dynarec commun, sans étendre les mesures Debug/DebugOptimized. La suite s’appuie sur un profilage de la phase chaude : distinguer émission native, pont, horloge commune et callbacks avant de proposer un autre changement. Les échantillons du profileur ne seront pas présentés comme des nombres exacts d’appels.

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Helper.State.Synchronization.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Helper.State.Synchronization.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Helper.State.Synchronization.cs
@@ -0,0 +1,46 @@
+namespace RetroMediaLab.Chips.Common.Dynarec;
+
+internal static partial class Jit
+{
+    internal static class HelperStateSynchronization
+    {
+        internal const int Clean = 0;
+        internal const int Dirty = 1;
+
+        internal static bool[] Analyze(IrBlock block)
+        {
+            var dirtyAtCall = new bool[block.Instructions.Length];
+            bool dirty = true; // Entry may arrive from another native block.
+            int conditionalDepth = 0;
+            for (int position = 0; position < block.Instructions.Length; position++)
+            {
+                Instruction node = block.Instructions[position];
+                switch (node.Op)
+                {
+                    case IrOp.StoreState:
+                    case IrOp.ReadMemory:
+                    case IrOp.WriteMemory:
+                        dirty = true;
+                        break;
+                    case IrOp.If:
+                        conditionalDepth++;
+                        dirty = true;
+                        break;
+                    case IrOp.EndIf:
+                        conditionalDepth--;
+                        dirty = true;
+                        break;
+                    case IrOp.Call:
+                        dirtyAtCall[position] = dirty;
+                        // A read-only helper may import only the fields it reads.
+                        // Only an unconditional writable/exporting helper consumes dirt.
+                        if (conditionalDepth == 0 &&
+                            (block.Calls[node.Auxiliary].StateEffects & HelperStateEffects.Write) != 0)
+                            dirty = false;
+                        break;
+                }
+            }
+            return dirtyAtCall;
+        }
+    }
+}
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class HelperStateSynchronization
    {
        internal const int Clean = 0;
        internal const int Dirty = 1;

        internal static bool[] Analyze(IrBlock block)
        {
            var dirtyAtCall = new bool[block.Instructions.Length];
            bool dirty = true; // Entry may arrive from another native block.
            int conditionalDepth = 0;
            for (int position = 0; position < block.Instructions.Length; position++)
            {
                Instruction node = block.Instructions[position];
                switch (node.Op)
                {
                    case IrOp.StoreState:
                    case IrOp.ReadMemory:
                    case IrOp.WriteMemory:
                        dirty = true;
                        break;
                    case IrOp.If:
                        conditionalDepth++;
                        dirty = true;
                        break;
                    case IrOp.EndIf:
                        conditionalDepth--;
                        dirty = true;
                        break;
                    case IrOp.Call:
                        dirtyAtCall[position] = dirty;
                        // A read-only helper may import only the fields it reads.
                        // Only an unconditional writable/exporting helper consumes dirt.
                        if (conditionalDepth == 0 &&
                            (block.Calls[node.Auxiliary].StateEffects & HelperStateEffects.Write) != 0)
                            dirty = false;
                        break;
                }
            }
            return dirtyAtCall;
        }
    }
}
```


## Synchronisations sans écriture d’état — contrat proposé

Le moteur propose un indicateur Dirty/Clean calculé **après optimisation** sur l’IR émis, indépendamment des opcodes invités. Il reste Dirty au premier appel, après une écriture d’état, après une mémoire potentiellement lente et aux jonctions conditionnelles. Un helper en lecture seule ne le consomme pas. Seul un helper écrivain inconditionnel peut le remettre à Clean, lorsque le frontend opt-in garantit l’export de son état canonique. Le marqueur est transporté dans AccessId uniquement pour Invoke ; les accès mémoire conservent leur interprétation habituelle de ce champ.

Les frontends existants gardent la synchronisation complète par défaut. Le raccordement 6502 proposé utilise cette information pour éviter un Import complet quand aucune écriture native ne l’impose ; ses exports et les garanties des récepteurs de bus sont conservés. Le code ci-dessus reste proposé, pas appliqué. Un gain n’est revendiqué qu’après sa mesure.

### Invariants requis par TrackHelperStateWrites

L’opt-in exige que l’état natif et la représentation managée soient cohérents après un helper écrivain **et après les effets d’horloge et d’environnement appliqués par le pont**. Les callbacks de budget doivent rester sans mutation des registres invités. Le 6502 proposé satisfait ce contrat parce que ses cycles de bus sont déjà engagés et que AdvanceCycles refuse toute avance non nulle ; les autres frontends gardent le comportement initial tant qu’ils ne garantissent pas explicitement cet invariant. Le contrat ne permet pas de supprimer les synchronisations d’un frontend inconnu.

## Limites du profilage recueilli

- EventPipe, profil `dotnet-sampled-thread-time`, 15 s après la chauffe : le temps d’attente des autres threads domine l’agrégation globale. Sur le thread d’émulation, la majeure partie est attribuée à l’appel natif dans ExecutionEngine.Run ; cela ne localise pas une instruction du noyau émis.
- AMD uProf 6.0.1520, TBP 1 ms et pile FPO, 15 s après la chauffe : l’agent CLR installé et enregistré est activé uniquement dans le processus du prototype. CallbackBridge::Invoke apparaît dans les fonctions nommées (0,144 s échantillonnée dans ce relevé), mais les kernels anonymes de l’arène native ne sont pas correctement attribués. Le rapport ne couvre donc pas assez le code émis pour en déduire une répartition complète du coût CPU.

Ces données ne prouvent ni un nombre d’appels ni un pourcentage fiable du coût total par fonction. Aucun nouveau gain n’est attribué à ces profils. La visibilité des kernels natifs dans le profileur est une limite diagnostique du socle ; il ne faut pas la transformer en accusation contre la machine ou en correction d’algorithme non démontrée.


## Essai de trampoline entier distinct — non retenu

L’essai supprimait le chargement de l’environnement flottant invité à l’entrée et la restauration hôte répétée avant chaque callback entier, avec une identité de trampoline distincte. Les tests fonctionnels réussissaient (108 cas, dont la distinction entier/flottant et l’arrondi invité), mais le passage donné à 70,899 FPS est inférieur aux 77,912 FPS de StateSync. Aucun bénéfice n’est donc démontré ; cet essai est retiré des remplacements proposés.

La variante retenue conserve l’entrée antérieure et sa restauration hôte avant les callbacks. Le DLL et le patch de l’essai sont conservés pour une éventuelle comparaison alternée ultérieure. Le résultat isolé ne démontre pas à lui seul la cause de la baisse, compte tenu de la charge hôte non maîtrisée.

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs
@@ -2,22 +2,41 @@
 
 internal static partial class Native
 {
-    internal sealed class SharedCodeCache<TKey> where TKey : notnull
+    internal sealed class SharedCodeCache<TKey> : IDisposable where TKey : notnull
     {
         private readonly object _gate = new();
         private readonly Dictionary<TKey, CacheEntry> _entries = [];
         private readonly Func<TKey, MachineImage> _compile;
-
-        internal SharedCodeCache(Func<TKey, MachineImage> compile)
+        private readonly LinkedList<CacheEntry> _idle = new();
+        private readonly int _maximumIdleEntries;
+        private readonly long _maximumIdleBytes;
+        private long _idleBytes;
+        private readonly Dictionary<TKey, MachineImage> _images = [];
+        private readonly Queue<TKey> _imageOrder = [];
+        private long _imageBytes;
+#if RML_DYNAREC_DIAGNOSTICS
+        private long _diagnosticCompilationAttempts, _diagnosticSuccessfulCompilations, _diagnosticRecompilations, _diagnosticImageReuses, _diagnosticPublicationFailures;
+        private readonly System.Collections.Concurrent.ConcurrentDictionary<TKey, int> _diagnosticBuilds = new();
+#endif
+        private bool _disposed;
+
+        internal SharedCodeCache(Func<TKey, MachineImage> compile,
+            int maximumIdleEntries = 0, long maximumIdleBytes = 0)
         {
             ArgumentNullException.ThrowIfNull(compile);
+            ArgumentOutOfRangeException.ThrowIfNegative(maximumIdleEntries);
+            ArgumentOutOfRangeException.ThrowIfNegative(maximumIdleBytes);
             _compile = compile;
-        }
-
-        internal sealed class CacheEntry(TKey key, CodeOwner code)
+            _maximumIdleEntries = maximumIdleEntries;
+            _maximumIdleBytes = maximumIdleBytes;
+        }
+
+        internal sealed class CacheEntry(TKey key, CodeOwner code, int codeBytes)
         {
             internal readonly TKey Key = key;
             internal readonly CodeOwner Code = code;
+            internal readonly int CodeBytes = codeBytes;
+            internal LinkedListNode<CacheEntry>? IdleNode;
             internal int Users;
         }
 
@@ -25,9 +44,11 @@
         {
             lock (_gate)
             {
+                ObjectDisposedException.ThrowIf(_disposed, this);
                 if (_entries.TryGetValue(key, out CacheEntry? entry))
                 {
                     lease = AddUser(entry);
+                    RemoveIdle(entry);
                     return true;
                 }
                 lease = null;
@@ -40,16 +61,51 @@
             if (TryAcquire(key, out Lease? existing))
                 return existing!;
 
-            CodeOwner? candidate = CodeOwner.Publish(_compile(key));
+            MachineImage? image;
+            lock (_gate)
+            {
+                ObjectDisposedException.ThrowIf(_disposed, this);
+                _images.TryGetValue(key, out image);
+            }
+            if (image is null)
+            {
+#if RML_DYNAREC_DIAGNOSTICS
+                Interlocked.Increment(ref _diagnosticCompilationAttempts);
+#endif
+                image = _compile(key);
+#if RML_DYNAREC_DIAGNOSTICS
+                Interlocked.Increment(ref _diagnosticSuccessfulCompilations);
+                if (_diagnosticBuilds.AddOrUpdate(key, 1, static (_, previous) => previous + 1) > 1)
+                    Interlocked.Increment(ref _diagnosticRecompilations);
+#endif
+                RememberImage(key, image);
+            }
+#if RML_DYNAREC_DIAGNOSTICS
+            else Interlocked.Increment(ref _diagnosticImageReuses);
+#endif
+            CodeOwner? candidate;
+            try { candidate = CodeOwner.Publish(image); }
+            catch
+            {
+#if RML_DYNAREC_DIAGNOSTICS
+                Interlocked.Increment(ref _diagnosticPublicationFailures);
+#endif
+                throw;
+            }
             Lease? failedLease = null;
             try
             {
-                var entry = new CacheEntry(key, candidate);
+                var entry = new CacheEntry(key, candidate, image.Bytes.Length);
                 lock (_gate)
                 {
+                    ObjectDisposedException.ThrowIf(_disposed, this);
                     // Another worker may have finished the same immutable identity.
                     if (_entries.TryGetValue(key, out CacheEntry? winner))
-                        return AddUser(winner);
+                    {
+                        Lease winnerLease = AddUser(winner);
+                        RemoveIdle(winner);
+                        return winnerLease;
+                    }
 
                     Lease lease = AddUser(entry);
                     try
@@ -72,6 +128,29 @@
             }
         }
 
+        private void RememberImage(TKey key, MachineImage image)
+        {
+            if (_maximumIdleEntries == 0 || image.Bytes.Length > _maximumIdleBytes)
+                return;
+            lock (_gate)
+            {
+                ObjectDisposedException.ThrowIf(_disposed, this);
+                if (_images.ContainsKey(key)) return;
+                _images.EnsureCapacity(checked(_images.Count + 1));
+                _imageOrder.EnsureCapacity(checked(_imageOrder.Count + 1));
+                _images.Add(key, image);
+                _imageOrder.Enqueue(key);
+                _imageBytes = checked(_imageBytes + image.Bytes.Length);
+                while (_images.Count > _maximumIdleEntries || _imageBytes > _maximumIdleBytes)
+                {
+                    TKey oldest = _imageOrder.Dequeue();
+                    MachineImage removed = _images[oldest];
+                    _images.Remove(oldest);
+                    _imageBytes -= removed.Bytes.Length;
+                }
+            }
+        }
+
         private Lease AddUser(CacheEntry entry)
         {
             entry.Users = checked(entry.Users + 1);
@@ -86,23 +165,98 @@
             }
         }
 
+        private void RemoveIdle(CacheEntry entry)
+        {
+            if (entry.IdleNode is not { } node)
+                return;
+            _idle.Remove(node);
+            entry.IdleNode = null;
+            _idleBytes -= entry.CodeBytes;
+        }
+
         private void Release(CacheEntry entry)
         {
-            bool last;
+            List<CodeOwner>? releases = null;
             lock (_gate)
             {
                 if (entry.Users <= 0)
                     throw new InvalidOperationException(MappingErrors.Allocation);
-                entry.Users--;
-                last = entry.Users == 0;
-                if (last && _entries.TryGetValue(entry.Key, out CacheEntry? installed) &&
-                    ReferenceEquals(installed, entry))
+                if (--entry.Users != 0)
+                    return;
+
+                if (!_entries.TryGetValue(entry.Key, out CacheEntry? installed) ||
+                    !ReferenceEquals(installed, entry))
+                {
+                    (releases ??= []).Add(entry.Code);
+                }
+                else if (_disposed || _maximumIdleEntries == 0 ||
+                    entry.CodeBytes > _maximumIdleBytes)
                 {
                     _entries.Remove(entry.Key);
-                }
-            }
-            if (last)
-                entry.Code.Dispose();
+                    (releases ??= []).Add(entry.Code);
+                }
+                else
+                {
+                    entry.IdleNode = _idle.AddLast(entry);
+                    _idleBytes += entry.CodeBytes;
+                    while (_idle.Count > _maximumIdleEntries || _idleBytes > _maximumIdleBytes)
+                    {
+                        CacheEntry oldest = _idle.First!.Value;
+                        RemoveIdle(oldest);
+                        _entries.Remove(oldest.Key);
+                        (releases ??= []).Add(oldest.Code);
+                    }
+                }
+            }
+            ReleaseAll(releases);
+        }
+
+        internal void TrimIdle()
+        {
+            List<CodeOwner>? releases = null;
+            lock (_gate)
+            {
+                ObjectDisposedException.ThrowIf(_disposed, this);
+                while (_idle.First is { } node)
+                {
+                    CacheEntry entry = node.Value;
+                    RemoveIdle(entry);
+                    _entries.Remove(entry.Key);
+                    (releases ??= []).Add(entry.Code);
+                }
+            }
+            ReleaseAll(releases);
+        }
+
+        public void Dispose()
+        {
+            List<CodeOwner>? releases = null;
+            lock (_gate)
+            {
+                if (_disposed)
+                    return;
+                _disposed = true;
+                _images.Clear();
+                _imageOrder.Clear();
+                _imageBytes = 0;
+                while (_idle.First is { } node)
+                {
+                    CacheEntry entry = node.Value;
+                    RemoveIdle(entry);
+                    _entries.Remove(entry.Key);
+                    (releases ??= []).Add(entry.Code);
+                }
+                // A live lease remains valid and releases its code normally.
+            }
+            ReleaseAll(releases);
+        }
+
+        private static void ReleaseAll(List<CodeOwner>? releases)
+        {
+            if (releases is null)
+                return;
+            foreach (CodeOwner code in releases)
+                code.Dispose();
         }
 
         internal sealed class Lease : IDisposable
@@ -115,6 +269,9 @@
                 _cache = cache;
                 _entry = entry;
             }
+
+            internal TKey Key => (Volatile.Read(ref _entry)
+                ?? throw new ObjectDisposedException(nameof(Lease))).Key;
 
             internal nint Address
             {
```

Nouveau fichier proposé complet :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal sealed class SharedCodeCache<TKey> : IDisposable where TKey : notnull
    {
        private readonly object _gate = new();
        private readonly Dictionary<TKey, CacheEntry> _entries = [];
        private readonly Func<TKey, MachineImage> _compile;
        private readonly LinkedList<CacheEntry> _idle = new();
        private readonly int _maximumIdleEntries;
        private readonly long _maximumIdleBytes;
        private long _idleBytes;
#if RML_DYNAREC_DIAGNOSTICS
        private long _diagnosticCompilationAttempts, _diagnosticSuccessfulCompilations, _diagnosticRecompilations, _diagnosticPublicationFailures;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<TKey, int> _diagnosticBuilds = new();
#endif
        private bool _disposed;

        internal SharedCodeCache(Func<TKey, MachineImage> compile,
            int maximumIdleEntries = 0, long maximumIdleBytes = 0)
        {
            ArgumentNullException.ThrowIfNull(compile);
            ArgumentOutOfRangeException.ThrowIfNegative(maximumIdleEntries);
            ArgumentOutOfRangeException.ThrowIfNegative(maximumIdleBytes);
            _compile = compile;
            _maximumIdleEntries = maximumIdleEntries;
            _maximumIdleBytes = maximumIdleBytes;
        }

        internal sealed class CacheEntry(TKey key, CodeOwner code, int codeBytes)
        {
            internal readonly TKey Key = key;
            internal readonly CodeOwner Code = code;
            internal readonly int CodeBytes = codeBytes;
            internal LinkedListNode<CacheEntry>? IdleNode;
            internal int Users;
        }

        internal bool TryAcquire(TKey key, out Lease? lease)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_entries.TryGetValue(key, out CacheEntry? entry))
                {
                    lease = AddUser(entry);
                    RemoveIdle(entry);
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

#if RML_DYNAREC_DIAGNOSTICS
            Interlocked.Increment(ref _diagnosticCompilationAttempts);
#endif
            MachineImage image = _compile(key);
#if RML_DYNAREC_DIAGNOSTICS
            Interlocked.Increment(ref _diagnosticSuccessfulCompilations);
            if (_diagnosticBuilds.AddOrUpdate(key, 1, static (_, previous) => previous + 1) > 1)
                Interlocked.Increment(ref _diagnosticRecompilations);
            CodeOwner? candidate;
            try { candidate = CodeOwner.Publish(image); }
            catch
            {
                Interlocked.Increment(ref _diagnosticPublicationFailures);
                throw;
            }
#else
            CodeOwner? candidate = CodeOwner.Publish(image);
#endif
            Lease? failedLease = null;
            try
            {
                var entry = new CacheEntry(key, candidate, image.Bytes.Length);
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    // Another worker may have finished the same immutable identity.
                    if (_entries.TryGetValue(key, out CacheEntry? winner))
                    {
                        Lease winnerLease = AddUser(winner);
                        RemoveIdle(winner);
                        return winnerLease;
                    }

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

        private void RemoveIdle(CacheEntry entry)
        {
            if (entry.IdleNode is not { } node)
                return;
            _idle.Remove(node);
            entry.IdleNode = null;
            _idleBytes -= entry.CodeBytes;
        }

        private void Release(CacheEntry entry)
        {
            List<CodeOwner>? releases = null;
            lock (_gate)
            {
                if (entry.Users <= 0)
                    throw new InvalidOperationException(MappingErrors.Allocation);
                if (--entry.Users != 0)
                    return;

                if (!_entries.TryGetValue(entry.Key, out CacheEntry? installed) ||
                    !ReferenceEquals(installed, entry))
                {
                    (releases ??= []).Add(entry.Code);
                }
                else if (_disposed || _maximumIdleEntries == 0 ||
                    entry.CodeBytes > _maximumIdleBytes)
                {
                    _entries.Remove(entry.Key);
                    (releases ??= []).Add(entry.Code);
                }
                else
                {
                    entry.IdleNode = _idle.AddLast(entry);
                    _idleBytes += entry.CodeBytes;
                    while (_idle.Count > _maximumIdleEntries || _idleBytes > _maximumIdleBytes)
                    {
                        CacheEntry oldest = _idle.First!.Value;
                        RemoveIdle(oldest);
                        _entries.Remove(oldest.Key);
                        (releases ??= []).Add(oldest.Code);
                    }
                }
            }
            ReleaseAll(releases);
        }

        internal void TrimIdle()
        {
            List<CodeOwner>? releases = null;
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                while (_idle.First is { } node)
                {
                    CacheEntry entry = node.Value;
                    RemoveIdle(entry);
                    _entries.Remove(entry.Key);
                    (releases ??= []).Add(entry.Code);
                }
            }
            ReleaseAll(releases);
        }

        public void Dispose()
        {
            List<CodeOwner>? releases = null;
            lock (_gate)
            {
                if (_disposed)
                    return;
                _disposed = true;
                while (_idle.First is { } node)
                {
                    CacheEntry entry = node.Value;
                    RemoveIdle(entry);
                    _entries.Remove(entry.Key);
                    (releases ??= []).Add(entry.Code);
                }
                // A live lease remains valid and releases its code normally.
            }
            ReleaseAll(releases);
        }

        private static void ReleaseAll(List<CodeOwner>? releases)
        {
            if (releases is null)
                return;
            foreach (CodeOwner code in releases)
                code.Dispose();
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

            internal TKey Key => (Volatile.Read(ref _entry)
                ?? throw new ObjectDisposedException(nameof(Lease))).Key;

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


## Identité IR canonique partagée — proposition

Le partage de MachineImage ne suffisait pas : BlockBinding conservait l’identité candidate fabriquée pour chaque PC, avec ses tableaux IR et snapshot privés, même quand SharedCodeCache avait trouvé un kernel identique. Native.SharedCodeCache.Lease expose maintenant sa clé canonique immuable ; le binding retient cette identité et stocke séparément sa clé physique. Il valide l’égalité avant de l’accepter. La clé physique continue de gouverner les recherches, les liens et le PC du frame.

Cela supprime la rétention d’une copie IR complète pour chaque binding partageant le même kernel. Les captures/candidats temporaires à froid restent présents ; leur suppression demanderait un contrat supplémentaire et n’est pas annoncée ici. La durée de vie du code reste celle des leases, libérées au dernier utilisateur. Le test existant à deux PC vérifie à la fois l’identité objet partagée, les clés distinctes et l’exécution correcte.

## Remappage d’un alias : dépendances physiques non invalidées

**Défaut fonctionnel établi par lecture, pas par un nouveau test.** `Services/Jit.Native.Memory.Mapping.cs` invalide seulement `(space, address, PageBytes)` dans Map et Unmap. Pourtant `NativeMemoryKernel.AliasPages()` et l’observation des pages suivent `FastPage.PhysicalSpace/PhysicalAddress`. Si une fenêtre virtuelle A pointe sur une plage physique B différente, changer ou retirer A ne touche pas les stamps/dépendances B des compilations déjà capturées. Un bloc compilé à partir de B peut rester publié alors que la fenêtre A pointe désormais ailleurs.

Correction minimale proposée : conserver l’invalidation logique existante et invalider également l’ancienne plage physique lorsque son origine diffère de la fenêtre logique. Cela invalide aussi les tickets de compilation en attente avant publication. Le mécanisme existant retire les liens et protège le code natif actif ; il ne faut pas libérer directement une page en cours d’exécution.

Cette correction est conservatrice : d’autres alias du même stockage peuvent être invalidés alors que leurs données n’ont pas changé. Elle reste sur le chemin froid de remappage et évite une nouvelle architecture de dépendances. Son coût n’a pas été mesuré. Aucune compilation ni exécution après la demande d’arrêt des tests.

### `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Mapping.cs`

Remplacement courant ; différences avec le commit de référence :

```diff
--- Reference/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Mapping.cs
+++ Applique/src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Mapping.cs
@@ -27,6 +27,12 @@
                 alias = new Alias(value, (nint)descriptor, pages);
                 RegisterAlias(alias);
                 index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
+                if (old is not null &&
+                    (old.Value.PhysicalSpace != space || old.Value.PhysicalAddress != address))
+                {
+                    index.BeforeWrite(new Dependency(old.Value.PhysicalSpace,
+                        old.Value.PhysicalAddress, old.Value.ValidBytes), onRetired);
+                }
                 if (alias.Observed != 0)
                     value.Flags |= PageFlags.Observed;
                 table.PublishPage(address, value);
@@ -76,6 +82,11 @@
             try
             {
                 index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
+                if (alias.Value.PhysicalSpace != space || alias.Value.PhysicalAddress != address)
+                {
+                    index.BeforeWrite(new Dependency(alias.Value.PhysicalSpace,
+                        alias.Value.PhysicalAddress, alias.Value.ValidBytes), onRetired);
+                }
                 _mappings.Remove(key);
                 UnregisterAlias(alias);
                 table.UnmapPage(address);
```

Nouveau fichier proposé complet :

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
                if (old is not null &&
                    (old.Value.PhysicalSpace != space || old.Value.PhysicalAddress != address))
                {
                    index.BeforeWrite(new Dependency(old.Value.PhysicalSpace,
                        old.Value.PhysicalAddress, old.Value.ValidBytes), onRetired);
                }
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
                if (alias.Value.PhysicalSpace != space || alias.Value.PhysicalAddress != address)
                {
                    index.BeforeWrite(new Dependency(alias.Value.PhysicalSpace,
                        alias.Value.PhysicalAddress, alias.Value.ValidBytes), onRetired);
                }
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

## Dernier résultat déjà terminé avant l’arrêt des essais

Le prototype de partage de l’identité IR a terminé à **81.129 FPS Release** ; 655 objets CodeIdentity distincts par référence pour 11160 bindings, avec 0 retrait pendant la fenêtre. La réduction de rétention des identités est constatée ; aucun volume d’octets économisés n’est inventé. SHA-256 du DLL testé : `930EB981B122D76435A6ECDAFB2963495C4BCCA97985971127C86E1AFF5932D5`. Les résultats temporels restent soumis à la charge hôte autorisée et ne remplacent pas une comparaison alternée maîtrisée.

L’arrêt demandé des tests est respecté : les nouveaux constats documentaires qui suivent ce prototype ne sont pas déclarés compilés, testés ou mesurés.

## Complément statique — capture et dépendances d’une même copie

`ObserveForCompilation()` vérifie le bloc du frontend, puis `CodeIdentity` le copie et vérifie de nouveau cette copie. La première vérification est redondante. Le ticket de dépendances doit être construit à partir de la copie privée effectivement compilée, plutôt que de reprendre le tableau du frontend après la copie. Les propositions complètes ci-dessus sont actualisées en conséquence. `ValidateCapture()` compare `identity.Key` : le PC du bloc privé peut être normalisé par l’option `ParameterizedPc`, tandis que la clé du binding reste réelle. La vérification IR dans le constructeur de CodeIdentity et les contrôles du contrat frontend restent actifs.

Cette correction concerne l’acquisition des blocs, pas leur exécution à chaud. Aucun gain chiffré ni incident de concurrence observé n’est affirmé. Proposition non compilée et non testée, conformément à l’arrêt des essais.

### Parcours mémoire natifs examinés

Les trois fichiers `Jit.X64.Memory.Lookup.cs`, `Jit.X86.Memory.Lookup.cs` et `Jit.Arm64.Memory.Lookup.cs` ont été confrontés à `Jit.Register.Pools.cs` et aux réservations des backends. Leurs registres temporaires ne figurent pas dans les pools allouables. Aucun écrasement de registre alloué n’est établi sur ces parcours ; aucune modification de ces fichiers n’est proposée sur ce motif. Cela ne constitue pas une validation d’exécution x86 ou ARM64.

## Synthèse de l’audit statique — corrections à réaliser

Les fichiers complets et leurs différences proposés dans ce document restent des **propositions**, distinctes du code de production. Les références de mesures antérieures désignent leurs prototypes respectifs ; elles ne valident pas les ajouts documentaires ultérieurs.

| Priorité | Correction | Fichiers principaux | Nature et limite |
|---|---|---|---|
| 1 | Invalider les dépendances physiques de l’ancien mapping lors d’un remappage ou retrait d’alias. | `Jit.Native.Memory.Mapping.cs` | Cohérence du code compilé ; proposition statique récente, non exécutée. |
| 1 | Gérer la saturation des bindings et de l’arène sans recapturer continuellement ni faire échouer la fermeture pour la même indisponibilité récupérable. | `Jit.Binding.Registry.cs`, `Native.Code.Pool.cs`, `Native.Region.Allocator.cs`, `Jit.Execution.Compilation.cs`, `Jit.Compilation.Queue.Lifecycle.cs` | Admission, retrait, détachement des liens et libération différée ; ne pas libérer du code encore actif. |
| 2 | Borner le suivi de chaleur à la politique du cache. | `Jit.Execution.Engine.cs`, `Jit.Execution.Compilation.cs`, `Jit.Execution.Lifecycle.cs` | Croissance de la collection, sans écriture de suivi sur chaque lien natif. |
| 2 | Séparer explicitement le PC d’exécution de l’identité des kernels paramétrables. | `Jit.Code.Identity.cs`, contrôles des trois backends, `Jit.Callback.Bridge.cs` | Option réservée aux frontends satisfaisant le contrat ; pas de suppression globale du PC ni des snapshots invités. |
| 2 | Partager l’identité IR canonique et éviter les copies de compilation inutiles. | `Native.Shared.Code.Cache.cs`, `Jit.Block.Binding.cs`, `Jit.Code.Identity.cs`, `Jit.*.Values.cs` | Réduction de rétention ; la création temporaire d’une identité avant recherche reste présente. |
| 2 | Valider et capturer les dépendances depuis la même copie privée. | `Jit.Execution.Compilation.cs`, `Jit.Code.Identity.cs` | Suppression d’une vérification redondante à l’acquisition ; gain non mesuré. |
| 3 | Réduire les résolutions et indirections du pont de callbacks. | `Jit.Callback.Bridge.cs` | Handle faible direct, identité conservée seulement pendant son entrée native valide. |
| 3 | Déclarer les effets des helpers et exploiter ces effets dans la propagation d’état. | `Jit.Frontend.cs`, `Jit.IR.Contracts.cs`, `Jit.IR.Builder.cs`, `Jit.IR.Identity.cs`, `Jit.IR.State.Forwarding.cs` | Conserver les stores observés par les helpers lecteurs ; défaut conservateur pour les autres frontends. |
| 3 | Éviter les imports d’état identiques entre helpers quand le frontend garantit la cohérence. | `Jit.Helper.State.Synchronization.cs`, pont et appels des trois backends | Opt-in ; les effets de l’horloge et des callbacks font partie du contrat, pas seulement les StoreState. |
| 3 | Choisir les registres en tenant compte des appels et de l’ABI. | `Jit.Register.Allocator.cs`, `Jit.Register.Reservation.cs` | Éviter des sauvegardes inutiles ; respecter la largeur effectivement préservée des vecteurs. |
| 3 | Conserver une lease du frame sur Run et adapter les capacités entre les entrées natives. | `Jit.Execution.Run.cs`, `Jit.Frame.Memory.cs` | Réduire le travail de durée de vie sans supprimer les protections des autres ressources. |
| 3 | Éviter les échanges flottants gérés inutiles pour un frontend strictement entier. | `Jit.Code.Identity.cs`, pont et appels natifs | Opt-in validé statiquement ; le trampoline distinct expérimenté reste exclu des propositions retenues. |

### Contrôles de cohérence sans correction supplémentaire établie

L’examen de `Jit.Execution.Run.cs`, `Jit.Execution.Clock.cs`, `Jit.Pending.Signals.cs`, de la publication des compilations, des tickets et de la durée de vie du cache n’établit pas ici une nouvelle correction à ajouter aux propositions existantes. Les demandes Stop/Interrupt ne doivent pas être supprimées pour réduire les contrôles. Les erreurs des callbacks doivent continuer à franchir la frontière native par le mécanisme de retour et de capture prévu, pas par une exception traversant le code natif.

Les barrières IR autour des effets de bord, les vérifications de portée des valeurs conditionnelles, les accès observés et les échéances ne sont pas déclarés inutiles. Les parcours mémoire examinés ne justifient pas de retirer leurs contrôles de droits, de limites ou d’invalidation.

### Travail structurel encore nécessaire au frontend

Le Common ne peut pas fusionner des phases de bus en instructions dont il ne reçoit ni les opcodes invités ni un contrat de lecture de compilation. Le frontend 6502 fournit actuellement des kernels de phases. Les corrections de granularité, de capture sans effets de bord, de fenêtres rapides et de sorties conditionnelles sont décrites dans le document 6502 ; elles concernent bien le dynarec, pas une justification pour changer les temporisations BBC. Leurs remplacements complets ne sont pas tous fournis : cette partie reste à concevoir à partir des contrats existants et des références, et ne doit pas être présentée comme déjà corrigée.

### Limites

Cet inventaire regroupe les défauts et coûts établis sur les chemins examinés. Il ne prouve pas l’absence de tout autre défaut sur l’ensemble des instructions et des plateformes. Aucun nouveau test, benchmark, profilage ou build n’a été lancé pendant cette reprise statique. Les propositions d’invalidation des alias et de capture privée restent à valider ultérieurement. Aucun changement de production n’est ajouté par cet audit.

## Comparaison au document utilisateur Execution.Corrections

Document reçu : `Chips.Common.Dynarec.Execution.Corrections.md`, base `36107b1f96a804a04350301fc8e2940cd5003b0f`. Demande : appliquer ses corrections puis une mesure Debug dynarec, avant de décider des propositions précédentes.

Points communs : bail du frame conservé sur Run, réduction des indirections du handle faible, éviction FIFO des bindings, suivi de chaleur borné et suppression des échanges flottants inutiles pour les frontends entiers.

Ajouts spécifiques du document reçu : notifications de fin de compilation par ConcurrentQueue au lieu du balayage des tâches ; session conservant également les références mémoire et callbacks ; conservation de l’objet source des liens manquants ; chaînage polymorphe à quatre destinations pour les sorties variables ; cache partagé de code inactif borné ; adaptation des trampolines flottants et déclaration explicite des quinze frontends entiers.

Différences : LinkedList pour le FIFO, remise à zéro du suivi de chaleur à sa limite, conservation bornée du code inactif. Les propositions antérieures de PC paramétrable, d’identité IR canonique, d’allocation de registres selon l’ABI, d’effets de helpers, de synchronisation d’état et d’invalidation des alias ne sont pas ajoutées à ce lot. Leurs mesures ne représentent donc pas la version appliquée ici. Les remplacements et le test demandés seront consignés séparément ci-dessous.

### Application effective du document reçu

Les 26 fichiers Common sont identiques aux remplacements complets du document utilisateur ; les 15 frontends indiqués déclarent désormais la variante entière. Diff contrôlé sans erreur d’espacement. Compilation Debug du banc BBC, Chips, SDK et AcornEmu réussie sans erreur ni avertissement. Les autres configurations et plateformes ne sont pas déclarées validées dans cette passe, limitée au Debug dynarec demandé.

SHA-256 Chips Debug : `E42295AD2822CA24C2B85650CF88FF0F9BE48F9CB9799C8BB3F62D91DE0DC9A8`. Les propositions complètes plus haut restent celles de l’audit précédent ; elles ne doivent pas être confondues avec le code du document utilisateur appliqué dans ce lot.

Mesure d’intégration Debug BBC Elite terminée sans exception : 10.759 FPS, contre 8.200 avec le raccordement RunWhile seul (+31.22 % observés). Les conditions et limites sont détaillées dans le document BBC ; ce résultat ne valide pas les propositions antérieures non intégrées.

## Intégration autorisée des corrections Common

Les propositions Common sont fusionnées avec le code du document utilisateur déjà appliqué. La session native conservant frame, mémoire et callbacks durant Run, la file ConcurrentQueue, les voies polymorphes, le cache inactif borné et les trampolines entiers sont préservés. Le FIFO utilise désormais les liens intrusifs des bindings, sans allocation de nœud supplémentaire.

Les autres apports sont : admission avant capture, chaleur bornée avec file de remplacement, identité IR canonique, copie privée réutilisée par compilation et validation, effets des helpers, propagation d’état, allocation tenant compte des ABI, identité de callback mémorisée, gestion de pression de l’arène et invalidation physique des anciens alias.

Adaptations de combinaison : le nom GuestFloatingEnvironment est conservé ; le cache de callback est vidé à chaque fin de chaîne avant libération des liens ; TrimIdle libère seulement le code sans lease active lorsque l’arène manque de place, avant puis après les retraits de bindings. Ces adaptations n’ajoutent aucun contrôle au chaînage natif entre blocs.

Les options ParameterizedPc et TrackHelperStateWrites sont disponibles et testées dans Common, mais restent désactivées par défaut. Aucun frontend CPU n’est modifié dans ce lot ; notamment le raccordement des kernels paramétrés et des effets détaillés au 6502 n’est pas appliqué. Les résultats des prototypes antérieurs qui incluaient ces modifications du frontend ne sont pas directement comparables à cette combinaison.

Compilation Debug Chips, SDK, AcornEmu et banc BBC : 0 erreur, 0 avertissement. **18/18 tests Common réussis en Debug** : éviction et liens entrants, chaleur bornée, effets et synchronisations des helpers, croissance du frame, pression réelle d’une arène de 64 Kio, partage de kernels entre deux PC, politique d’allocation selon trois ABI, invalidation de tickets physiques après remappage/retrait d’alias, conservation des leases actives pendant TrimIdle. Les tests de politique ARM64 ne constituent pas une exécution ARM64.

Les tests permanents sont dans `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.Cache.Corrections.Tests.cs`. Ils sont exécutés avec le projet de sélection Common existant dans artifacts ; aucune dépendance vers des ROM ou DLL externes n’est requise par leur code. Le projet Chips.Tests complet n’est pas déclaré validé : ses références SH-2 obsolètes précédemment signalées restent hors de ce lot.

Les blocs complets des fichiers Common ci-dessus sont maintenant alignés sur le code combiné effectivement appliqué. La comparaison machine sur 32 frames (16 en RealTime, 16 en Direct) est identique à la référence conservée : contextes complets, empreintes vidéo et PCM, état de frontière d’instruction. Cela ne transforme pas le premier écart FPS défavorable en optimisation réussie.

### Confirmation Debug avec les deux builds conservés

Ordre A/B/B/A ; A = document utilisateur + raccordement RunWhile préexistant, B = A + corrections Common. Même état Elite, 10 s de chauffe et 30 s de mesure par passage ; aucune compilation du projet entre les passages de confirmation. Les compilations dynarec continuent pendant les fenêtres : il ne s’agit pas d’un benchmark intrinsèque de kernels déjà tous compilés.

| Version | Passage 1 | Passage 2 | Minimum | Moyenne / médiane | Maximum |
|---|---:|---:|---:|---:|---:|
| A — document utilisateur | 10.759 | 10.473 | 10.473 | 10.616 | 10.759 |
| B — avec ajouts Common | 9.271 | 9.863 | 9.271 | 9.567 | 9.863 |

Valeurs en FPS. Écart observé : **-9.88 %**. Les deux passages B restent inférieurs aux deux A ; la charge hôte n’est pas maîtrisée et les premiers passages sont séparés par le travail de validation. Cela confirme une différence sur ces relevés sans isoler chaque correction. **Aucun gain de performance validé pour cette combinaison.**

Aucun retrait de binding dans les deux passages A ; 399 et 294 dans B. Les kernels de B plafonnent ici à 7047 avec pression native, contre 7162/7163 dans A sans retrait. L’allocateur de registres modifie le code émis et peut modifier sa taille ; ni sa responsabilité précise ni son surcoût ne sont démontrés par ces seuls chiffres. Le partage de kernels paramétrés par PC reste désactivé sur le frontend 6502 conservé ; ces résultats ne sont donc pas ceux des prototypes antérieurs avec ce raccordement.

Les ajouts demandés sont présents dans le worktree et fonctionnellement vérifiés sur les cas couverts, mais leur acceptation comme optimisation reste ouverte compte tenu de cette régression. Aucun autre composant modifié pour la compenser ; aucune augmentation de capacité de l’arène. Tous les processus de validation sont terminés, sans exception de fermeture. Les deux builds restent disponibles pour isoler la cause. Aucun commit.

Résumé : `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/Bbc.Micro.ModelA.Common.Debug.Performance.Comparison.json`.

## Diagnostic instrumenté des instructions et callbacks

Build conditionnel RML_DYNAREC_DIAGNOSTICS, isolé des FPS de référence. Sur la fenêtre : 3,696,121 instructions entièrement natives terminées / 686,362 entrées natives = **5.385 instructions/entrée**. Une instruction passant par InterpretInstruction cesse d’être comptée comme entièrement native. La frontière de fenêtre peut couper une instruction.

**1.754 instructions par bloc capturé** : moyenne pondérée par les captures, pas par l’exécution des blocs. 9149 tentatives de compilation, 5984 compilations réussies, dont 2735 répétitions d’une même identité immuable (**45.71 %**). La différence tentatives/réussites inclut les échecs de publication/allocation ; elle ne doit pas être appelée recompilation réussie. Divergences d’opcode : **0**.

Callbacks C# : 40,022,898, soit **10.828 par instruction entièrement native terminée**. Ce ratio inclut les callbacks des séquences natives partielles dans le numérateur ; il ne signifie pas que chaque instruction possède exactement ce nombre d’appels.

| Temps propriétaire du moteur | Secondes | Part du total moteur |
|---|---:|---:|
| Total moteur | 29.991 | 100 % |
| Appel natif, callbacks compris | 27.069 | 90.26 % |
| Corps gérés des callbacks | 23.388 | 77.98 % |
| Résidu natif et transitions CLR | 3.681 | 12.27 % |
| Moteur hors appel natif | 2.922 | 9.74 % |

Le résidu n’est pas le temps CPU pur des instructions générées : il inclut les transitions CLR. Les 9.727 s d’acquisition de compilation sont mesurées sur les workers et peuvent se chevaucher ; elles ne s’ajoutent pas au total propriétaire. Les compteurs et chronomètres sont absents des builds ordinaires. Ce passage instrumenté ne remplace pas une mesure FPS sans instrumentation.

Référence supplémentaire examinée : beebjit `jit_optimizer_optimize_pre_rewrite`, `jit_optimizer_optimize_post_rewrite` et `jit_optimizer_merge_countdowns` : conservation des registres, élimination de sauvegardes inutiles et regroupement des décomptes. RML reste différent : les transferts de bus canoniques et les échéances sont encore conservés par cycle. Les coûts ci-dessus imposent de réduire les échanges gérés effectivement inutiles avant d’annoncer un bénéfice du seul regroupement de code.

## Cache d’images machine — essai retiré

L’essai conservant MachineImage après retrait des pages exécutables a passé ses validations, mais n’a pas montré de gain FPS : **9,956 FPS Debug**, contre 10,930 pour la variante sans cet essai. Son code et son test spécifique sont retirés de la proposition et des sources. Le build et le résultat restent conservés pour référence. Cette comparaison ne prouve pas une cause isolée de régression ; elle ne permet pas de retenir l’essai comme optimisation.


## Mesure du frontend 6502 avec lectures directes

Le moteur commun n'est pas modifié dans cette étape : le frontend utilise les accès FastMemory existants et les signatures `HelperStateEffects.None` déjà disponibles. Les règles BBC et le séquenceur restent dans leurs projets respectifs.

Premier chemin direct (immédiat, zéro-page, absolu, implicite/accumulateur) : **14,276 FPS Debug sans instrumentation**, contre **11,311 FPS** au relevé précédent (+26,21 % observés).

Passage diagnostic séparé : 5 040 125 instructions natives terminées, 33 520 060 callbacks, soit **6,6506 callbacks/instruction** ; 64 600 entrées natives (78,02 instructions/entrée). Le relevé antérieur était de 10,828 callbacks/instruction sur le chemin par phases. Ces deux relevés couvrent la même scène pendant 30 secondes réelles, avec une progression invitée différente selon le débit.

Le corps des callbacks représente 22,065 s sur 29,929 s mesurées dans le moteur (73,72 %). Le coût reste majoritaire. Le résiduel d'appel natif comprend les transitions CLR et ne constitue pas un temps CPU natif pur. 11 348 émissions, 9 379 recompilations, 2 221 publications refusées : la pression du cache n'est pas résolue.

SHA Chips non instrumenté : `FDCCEEC780AC8C38FD00B4B5E0093DC740D7AE3D6A21FCBDEBAF309E376DA6D3`. SHA diagnostic : `9F465A57BB9D334264860A69B87B00A7AF559D0D57626F3D82B528DBAACB1278`. Les binaires restent dans Reference/Debug/InstructionBlocksDirectReads et InstructionBlocksDirectReadsDiagnostics du BBC Micro Model A.

## Dreamcast — ClearFloatingStatus refuse avant compilation

Le passage natif Mortal Kombat Gold echoue dans Jit.Verify : IR operation has an invalid result. Le switch de verification exige Result.IsNone pour ClearFloatingStatus mais le precontrole effectOnly ne la classait pas parmi les effets sans resultat. Cette contradiction rend toute utilisation de cette operation impossible. Correction du seul predicat, sans retrait de controle ni modification du backend.

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs.

Avant :
```csharp
bool effectOnly = node.Op is IrOp.StoreState or IrOp.WriteMemory or IrOp.Checkpoint or IrOp.Guard or IrOp.If or IrOp.EndIf;
```
Apres :
```csharp
bool effectOnly = node.Op is IrOp.StoreState or IrOp.WriteMemory or IrOp.Checkpoint or IrOp.Guard or IrOp.If or IrOp.EndIf or IrOp.ClearFloatingStatus;
```

Suite Dreamcast : le rejet structurel ClearFloatingStatus est corrige et les blocs SH4 passent cette verification. Le jeu natif reste non valide (divergence de cle, images corrompues/noires dans les essais), detail dans docs/project/emulations/Sega/Dreamcast/Dreamcast.Corrections.md. Les essais de pont SH4 ont ete retires ; aucune cause generale du moteur commun n est declaree demontree sans comparaison de la premiere divergence. Aucun FPS invalide n est conserve comme reference.

## Test permanent du contrat ClearFloatingStatus — execution bloquee

Ajout dans `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Jit.IR.Verification.Tests.cs` : FloatingStatusClearCanPrecedeAStatusRead construit un bloc ClearFloatingStatus, ReadFloatingStatus puis StoreState et appelle la verification. Aucun fichier externe, aucun transport ni ressource native n est requis par ce test.

Commande tentee :
```powershell
dotnet test tests/RetroMediaLab.Chips.Tests/RetroMediaLab.Chips.Tests.csproj -c Release -r win-x64 --filter 'FullyQualifiedName~IrVerificationTests' -v quiet
```

La compilation du projet echoue avant execution du test : CS0234 dans Sh2InlineIdleTests.cs, Sh2LiveNativeContextTests.cs, Sh2NativeCachedReadTests.cs, Sh2X64BlockTests.cs et Shared/X64UnwindTests.cs (namespace CPU.Hitachi.SH2.Compilation absent), puis CS0246/CS0103 dans Sh2Tests.cs (Sh2NativeDispatch absent). Ces references sont deja presentes dans HEAD 36107b1f9 ; aucune de ces declarations n a ete modifiee dans le present lot. Les configurations Debug et DebugOptimized ne sont pas relancees vers le meme blocage de compilation.

Le test permanent est ecrit mais non execute. Aucun test SH2 n est exclu ou desactive pour obtenir artificiellement un succes, et aucun succes de tests n est revendique. Les trois builds du banc Dreamcast compilent ; cela ne valide pas son rendu natif, qui reste en echec.

## Reprise Dreamcast par comparaison differentielle

Les divergences localisees suivantes relevent du frontend SH4, sans nouvelle modification du moteur commun : prefixes des cycles et reliquat predebite lors de CodeChanged, permutation FR/XF, PC de RTE preserve avant UpdateInterrupts, frontiere d un branchement statique sans SHIL et cle FPSCR au changement de mode. Detail avant/apres et tableau six passages dans docs/project/emulations/Sega/Dreamcast/Dreamcast.Corrections.md. Comparateur : 128 blocs et 39 instructions froides concordants avant la derniere correction de cle ; les passages continus suivants atteignent la scene de jeu correcte. L erreur FD/BL Release non reproduite dans le dernier run reste documentee comme reserve. Le test unitaire ClearFloatingStatus demeure non execute en raison des references SH2 historiques du projet de tests ; aucune assertion n est desactivee.

## Profilage Debug du 19/12/2026 — pression de cache observee sur Master 512

Banc existant BBC Master 512, DOS Plus ; builds identifies par SHA Chips A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1. Les passages donnent 21,836 FPS interpreteur et 2,156 FPS dynarec sous instrumentation. CPU processus dynarec : 45,859 s pour 30,153 s murales et 65 images. Ces chiffres ne remplacent pas la reference FPS.

Les piles gerees du thread d emulation dynarec montrent :

| Poste | Part des echantillons | Nature |
|---|---:|---|
| Monitor.Enter_Slowpath | 30,03 % | Exclusif ; peut contenir de l attente |
| BindingRegistry.ReclaimCapacity | 21,88 % | Inclusif |
| SharedCodeCache.TrimIdle | 13,09 % | Inclusif |
| PendingReleases.Drain | 8,25 % | Inclusif |
| Windows.Unwind.Unregister | 5,41 % | Exclusif |
| Array.Clone | 2,81 % | Exclusif |

Les parts inclusives se recouvrent. Plusieurs autres threads portent des piles RML pendant la fenetre ; le cout CPU total du processus depasse une seconde CPU par seconde murale. Les echantillons ne permettent pas de compter exactement les compilations, evictions ou appels.

Confrontation au code courant : Services/Jit.Binding.Registry.cs appelle le rappel de liberation si le pool manque de capacite, puis le rappelle apres chaque entree retiree tant que la capacite manque. Services/Native.Shared.Code.Cache.cs vide toutes ses entrees inactives dans TrimIdle, puis appelle ReleaseAll hors du verrou de dictionnaire. Le chemin de liberation rejoint CodeOwner et la suppression de table d unwind Windows. La presence de ces fonctions est mesuree ; leur causalite complete et l origine exacte de chaque attente restent a etablir.

Pistes pour un chantier ulterieur : relever octets demandes et recuperes, nombre de retraits et recompilations ; etudier une recuperation proportionnee au besoin et le nombre de passages dans la collecte ; examiner la concurrence avec les compilations. Conserver la mutualisation entre instances et la liberation sure des pages sans proprietaire. Aucune augmentation arbitraire de capacite ni modification du moteur dans cette campagne.

Details et preuves : docs/project/emulations/Acorn/BBC Master 512/BBC.Master.512.Surcouts.md ; Profiling/Surcouts/Dynarec/Piles.MainThread.json et Profile.Summary.json dans le dossier machine.

### Verification des attentes CLR sur le B+

Trace CLR Contentions 0x4000, 20 secondes dans chaque passage existant. Interpreteur : aucun evenement de contention. Dynarec : 27 Contentions/Stop sur tous les threads, dont 15 sur le thread d emulation 52696, totalisant 0,4018 ms sur ce thread. Les durées sont celles annoncees par les evenements CLR.

La presence de Monitor.Enter_Slowpath dans les piles ne suffit donc pas a quantifier du temps bloque. Les acquisitions non contestees, les chemins lents du runtime et le biais d echantillonnage doivent etre distingues. Le relevé du B+ ne permet pas de conclure a l absence de contention sur Master Turbo ou Master 512, qui sont des executions distinctes.

Traces et details : Profiling/Surcouts/Interpreter/Contention.nettrace, Dynarec/Contention.nettrace et leurs Contention.Summary.json.

### Master Turbo : origine des piles Monitor lentes

Sur les 2 959 echantillons du thread dans Monitor.Enter_Slowpath, 56,94 % passent par FrameMemory.Acquire, 33,42 % par FrameMemory.End et 6,22 % par FrameMemory.GetPointer ; 2,67 % passent par SharedCodeCache.TryAcquire. Ces proportions portent sur les seuls echantillons Monitor, pas sur tout le temps CPU.

Services/Jit.Frame.Memory.cs verrouille _gate dans Acquire, GetPointer, End et EnsureCapacity. ExecutionEngine possede sa propre instance FrameMemory. Les piles montrent des sessions successives depuis PortableFrontend.RunOnePhase ; elles ne prouvent pas qu un verrou de frame est partage entre les deux moteurs ni que 19,82 % du temps est bloque. Piste : mesurer le cout des acquisitions repetées et etudier la duree de la session/lease, en conservant protection SafeHandle, epoch et proprietaire d execution. Aucune suppression de verrou ni correction dans cette campagne.

Piles detaillees : Profiling/Surcouts/Dynarec/Contention.Piles.json du Master Turbo.

## B1 — Récupération proportionnée du cache natif (19 décembre 2026)
La récupération utilise désormais `CodePool.HasCapacity(requestedBytes)`, qui vérifie une région contiguë après alignement et collecte des libérations en attente. Le cache retire les entrées inactives les plus anciennes jusqu’à satisfaction du besoin. Chaque `CodeOwner` est libéré hors du verrou du dictionnaire. Le callback historique et `TrimIdle()` restent disponibles. Les leases actives, les tables unwind et le retry de publication en cas de concurrence restent inchangés.

### Code appliqué

`src/RetroMediaLab.Chips/Common/Dynarec/Services/Native.Shared.Code.Cache.cs` : méthode ajoutée, sans remplacement de `TrimIdle`.

```csharp
internal void TrimIdleForCapacity(int requestedBytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedBytes);
            while (!CodePool.HasCapacity(requestedBytes))
            {
                CodeOwner release;
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    if (_idle.First is not { } node)
                        return;
                    CacheEntry entry = node.Value;
                    RemoveIdle(entry);
                    _entries.Remove(entry.Key);
                    release = entry.Code;
                }

                // Releasing can unregister unwind metadata and take the pool lock.
                // Never perform this operation with the dictionary lock held.
                release.Dispose();
            }
        }
```

`src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs` — avant :

```csharp
internal bool ReclaimCapacity(int bytes)
        {
            EnsureOwner();
            if (_nativeActive)
                return false;
            if (!Native.CodePool.HasCapacity(bytes))
                _releaseIdle?.Invoke();
            while (!Native.CodePool.HasCapacity(bytes))
            {
                if (_oldest is null)
                    return false;
                Retire(_oldest);
                _releaseIdle?.Invoke();
            }
            return true;
        }
```

Après :

```csharp
private void ReleaseIdleForCapacity(int bytes)
        {
            if (_releaseIdleForCapacity is not null)
                _releaseIdleForCapacity(bytes);
            else
                _releaseIdle?.Invoke();
        }

internal bool ReclaimCapacity(int bytes)
        {
            EnsureOwner();
            if (_nativeActive)
                return false;
            if (Native.CodePool.HasCapacity(bytes))
                return true;

            ReleaseIdleForCapacity(bytes);
            while (!Native.CodePool.HasCapacity(bytes))
            {
                if (_oldest is null)
                    return false;
                Retire(_oldest);
                ReleaseIdleForCapacity(bytes);
            }
            return true;
        }
```

Le constructeur conserve `Action? releaseIdle = null` et ajoute `Action<int>? releaseIdleForCapacity = null`, mémorisé dans `_releaseIdleForCapacity`. `Jit.Execution.Engine.cs` passe désormais `releaseIdleForCapacity: _code.TrimIdleForCapacity`.

### Validation fonctionnelle

Le projet ciblé préexistant compile les vrais fichiers permanents `Jit.Cache.Corrections.Tests.cs` et `Mos.6502.Dynarec.Corrections.Tests.cs`, contre les DLL courantes. Résultats : **26/26 cache et 807/807 6502 en Debug et Release**. Les huit nouveaux cas couvrent récupération minimale, absence de besoin, fragmentation, conservation du code utilisé par une autre instance, compatibilité/priorité des callbacks, refus pendant une entrée native et reprise d’une désinscription unwind Windows ayant échoué. Les pages ne sont pas réutilisées avant la réussite de cette désinscription.

### Mesure intrinsèque

Comparaison A/B/B/A, processus .NET distincts, Debug et Release, tiering et ReadyToRun désactivés uniquement dans ces processus. Référence : DLL Chips juste avant B1, travail basé sur `757c535b0`, incluant les corrections A précédentes. Après : même base avec les trois fichiers B1 modifiés. Le benchmark réutilise le projet ciblé et les compilateurs natifs communs.

Arène contrôlée de 9 pages de 4 096 octets : un bloc reste détenu, huit deviennent inactifs. Chaque bloc réserve réellement **3 904 octets**, données unwind et alignement inclus. Une tentative de publication supplémentaire échoue réellement avant chaque récupération. Demandes : 1, 4 ou 8 réservations contiguës. Deux essais de chauffe puis 12 essais mesurés par cas et passage ; les tableaux regroupent les deux passages de chaque version, soit 24 observations. Remplissage, réflexion, assertions et empreintes sont hors chronométrage. La récupération utilise le vrai `BindingRegistry.ReclaimCapacity` et le callback de sa version. La réacquisition vise la clé récente 8.

| Configuration | Besoin en blocs | Récupération avant → après (µs, médiane) | Écart | Réacquisition avant → après (µs, médiane) | Entrées retirées avant → après |
|---|---:|---:|---:|---:|---:|
| Debug | 1 | 61.600 → 11.000 | -82.14 % | 51.200 → 0.600 | 8 → 1 |
| Debug | 4 | 61.800 → 37.700 | -39.00 % | 42.700 → 0.650 | 8 → 4 |
| Debug | 8 | 61.150 → 61.900 | +1.23 % | 41.550 → 42.550 | 8 → 8 |
| Release | 1 | 72.100 → 9.250 | -87.17 % | 36.850 → 0.300 | 8 → 1 |
| Release | 4 | 73.350 → 29.900 | -59.24 % | 21.300 → 0.200 | 8 → 4 |
| Release | 8 | 66.850 → 59.650 | -10.77 % | 19.450 → 16.550 | 8 → 8 |

Dispersion de récupération, minimum / moyenne / maximum en µs :

| Configuration | Besoin | Avant | Après |
|---|---:|---:|---:|
| Debug | 1 | 61.000 / 63.642 / 82.800 | 10.500 / 11.704 / 19.100 |
| Debug | 4 | 61.000 / 66.737 / 79.700 | 32.600 / 39.250 / 62.500 |
| Debug | 8 | 60.600 / 61.192 / 62.400 | 61.300 / 62.704 / 71.400 |
| Release | 1 | 57.500 / 77.925 / 131.800 | 8.800 / 10.121 / 20.800 |
| Release | 4 | 57.800 / 73.179 / 110.200 | 29.500 / 30.738 / 41.400 |
| Release | 8 | 57.500 / 73.838 / 113.300 | 57.500 / 62.867 / 85.400 |

La récupération libère **31 232 octets avant**, contre **3 904 / 15 616 / 31 232 octets après**, selon le besoin. Allocation mesurée pendant `ReclaimCapacity` : **176 → 0 octet**. Ces scénarios ne retirent aucune liaison de moteur (`Retirements = 0`, `Count = 0`) : ils isolent la récupération des entrées déjà inactives. Chaque essai contient une publication refusée avant la récupération. Le comptage local de la factory confirme **une émission et recompilation de la clé récente avant**, contre **zéro après** pour les besoins 1 et 4 ; le besoin 8 impose cette recompilation dans les deux versions.

La réacquisition alloue encore sa lease : **80 octets après** pour les entrées conservées, contre **28 128 octets Debug / 28 016 Release** quand elle doit réémettre et republier le bloc. Il ne s’agit pas d’un chemin de réacquisition sans allocation.

Les besoins partiels évitent bien une purge disproportionnée. Le besoin total Debug est légèrement plus lent (+1,23 % à la médiane de récupération) ; les résultats de purge complète varient entre passages et ne justifient pas de promettre une accélération universelle. Le nombre exact d’appels à `PendingReleases.Drain` n’est pas instrumenté ici : aucun nombre d’appels n’est déduit des échantillons de profilage. Les essais ne prouvent pas encore le gain FPS Master 512/Saturn/BBC, ni un comportement de performance identique sous forte concurrence de compilation.

SHA-256 des DLL réellement exécutées :

- Debug Before : `5F1B22506435D61771EA35FADFEFCA1666F6CA334CF72D92DBAFCA50833BD1CC`.
- Debug After : `B0C0E96F18C5E8B8ED0EF81150A330C542B1E0A6CFEDDE0B1769D4CFA580A46A`.
- Release Before : `DCA95AAB9261EB1162E80D9425EFAE95C05DF19E8C7C9211F44E21217F6B6052`.
- Release After : `ABF154F626B7158D2C77DC9EEA6E6C1143B403767496FC74F621253A69118AF5`.

## B2 — Pointeur frame acquis sous le verrou existant (19 décembre 2026)

`NativeSession.GetFrame` recevait un lease par `Acquire`, puis appelait `Lease.Pointer`, qui reprenait le même verrou. L’overload fourni remet le pointeur pendant la première acquisition. Le `SafeHandle`, son AddRef, le lease, l’epoch, `EnsureCapacity`, `End`, les callbacks et le transfert de propriétaire restent conservés. Le pointeur n’est utilisé que pendant le lease.

### Code appliqué

`src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Frame.Memory.cs` — avant :

```csharp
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
```

Après :

```csharp
internal Lease Acquire(int homeBytes, int argumentCount)
            => Acquire(homeBytes, argumentCount, out _);

        internal Lease Acquire(int homeBytes, int argumentCount,
            out ExecutionFrame* pointer)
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
                    pointer = frame;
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
```

`src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` — avant :

```csharp
internal ExecutionFrame* GetFrame()
            {
                int homes = engine._bindings.RequiredHomeBytes;
                int arguments = engine._bindings.RequiredArguments;
                if (_frame == null)
                {
                    _lease = engine._frames.Acquire(homes, arguments);
                    _frame = _lease.Pointer;
                    engine._memory.DangerousAddRef(ref _memoryReference);
                    engine._callbacks.Enter(_frame);
                    _callbacksEntered = true;
                }
                else if ((nuint)homes > _frame->HomeBytes ||
                    (nuint)arguments > _frame->ArgumentCapacity)
                {
                    _lease.EnsureCapacity(homes, arguments);
                }
                return _frame;
            }
```

Après :

```csharp
internal ExecutionFrame* GetFrame()
            {
                int homes = engine._bindings.RequiredHomeBytes;
                int arguments = engine._bindings.RequiredArguments;
                if (_frame == null)
                {
                    _lease = engine._frames.Acquire(homes, arguments, out _frame);
                    engine._memory.DangerousAddRef(ref _memoryReference);
                    engine._callbacks.Enter(_frame);
                    _callbacksEntered = true;
                }
                else if ((nuint)homes > _frame->HomeBytes ||
                    (nuint)arguments > _frame->ArgumentCapacity)
                {
                    _lease.EnsureCapacity(homes, arguments);
                }
                return _frame;
            }
```

### Tests et mesures

**836/836 tests ciblés en Debug et Release** : 29 cas du fichier cache/corrections commun et 807 cas 6502. Les trois nouveaux cas vérifient identité entre pointeur acquis et `Lease.Pointer`, extension des buffers, refus de double acquisition, fermeture différée du SafeHandle pendant un lease, refus après fermeture et paramètres négatifs sans prise de lease. Les tests existants de frame et d’exécution native restent réussis. Aucun nouveau mécanisme de durée de vie n’est ajouté.

Comparaison A/B/B/A contre les DLL juste avant B2 (B1 inclus), deux processus par version/configuration. Chaque passage chauffe 100 000 acquisitions puis mesure cinq lots de 1 000 000 cycles acquisition/pointeur/fin. Buffers stabilisés à 64 octets homes et huit arguments. Le corps avant appelle réellement `Acquire` puis `Pointer` ; le corps après appelle l’overload avec `out pointer`. La sélection par réflexion est faite une fois hors mesure ; aucune invocation réfléchie dans la boucle. Tiering et ReadyToRun désactivés uniquement dans les processus de mesure.

| Configuration | Avant (ns, médiane) | Après (ns, médiane) | Écart | Allocation par lot |
|---|---:|---:|---:|---:|
| Debug | 70.692 | 51.015 | -27.83 % | 0 octet |
| Release | 33.136 | 26.766 | -19.22 % | 0 octet |

Minimum / moyenne / maximum des dix lots par version :

| Configuration | Avant (ns) | Après (ns) |
|---|---:|---:|
| Debug | 66.897 / 74.793 / 97.469 | 49.772 / 51.410 / 54.026 |
| Release | 32.023 / 33.283 / 35.207 | 24.934 / 29.929 / 38.323 |

Le gain intrinsèque est mesuré dans les deux configurations ; la dispersion Release après reste visible. Aucun résultat FPS ni baisse du nombre de sessions par image n’est déduit de cette mesure : la granularité du frontend ne change pas. Les comparaisons machine Master Turbo/Atom/SG-1000 restent à effectuer.

SHA-256 des DLL exécutées :

- Debug Before : `B0C0E96F18C5E8B8ED0EF81150A330C542B1E0A6CFEDDE0B1769D4CFA580A46A`.
- Debug After : `359049AB042F07546DAEB4FC7782A1C755836CA0D5F8926D9024285AF7D9D93A`.
- Release Before : `ABF154F626B7158D2C77DC9EEA6E6C1143B403767496FC74F621253A69118AF5`.
- Release After : `3B80AE03B0214564EAEDFE3A194B3672AF9793130398773C165B469A6E643834`.

## B3 — Laisser la tête non terminée au prochain Pump (19 décembre 2026)

Un worker peut mettre un `CompilationWork` dans `_ready` avant que sa Task soit marquée terminée. Le propriétaire inspecte désormais la tête, et la laisse en place si `Completion.IsCompleted` est faux. Il ne supprime pas alors son entrée `_pending`, son ticket ou sa génération. Le prochain passage dépile seulement les Tasks achevées ; `GetResult` conserve la propagation des erreurs. `Dispose` garde son attente volontaire de fermeture. Les workers, tickets, générations et frontières de publication native ne changent pas.

### Code appliqué

`src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.Lifecycle.cs` — avant :

```csharp
internal void Pump(Action<CompilationWork> install)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(install);
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            if (_ready.IsEmpty)
                return;
            _pumping = true;
            try
            {
                while (_ready.TryDequeue(out CompilationWork? work))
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
                _pumping = false;
            }
        }
```

Après :

```csharp
internal void Pump(Action<CompilationWork> install)
        {
            EnsureOwner();
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(install);
            if (_pumping)
                throw new InvalidOperationException(IrErrors.Compilation);
            if (_pending.Count == 0 || _ready.IsEmpty)
                return;
            _pumping = true;
            try
            {
                while (_ready.TryPeek(out CompilationWork? next))
                {
                    if (!next.Completion.IsCompleted)
                        break;
                    if (!_ready.TryDequeue(out CompilationWork? work))
                        break;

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
                _pumping = false;
            }
        }
```

### Validation

**839/839 cas ciblés en Debug et Release** : 32 cas cache/corrections commun et 807 cas 6502. Les trois nouveaux cas injectent précisément la fenêtre de publication avant achèvement : première Task non terminée en tête, seconde Task déjà terminée derrière. `Pump` revient en laissant les deux travaux et leurs tickets intacts ; après achèvement, il publie une fois dans l’ordre FIFO. Les variantes Task en erreur et annulée vérifient la propagation de l’exception, la libération du ticket et la publication du travail suivant au prochain passage. La capacité de file est pleine avant traitement et disponible après.

Un timer de garde de cinq secondes rendrait une régression bloquante observable par un échec plutôt que par une suspension indéfinie du test. Il est désarmé et ses callbacks sont attendus dans `finally`. Ce timer n’est pas une mesure de performance et ne représente pas la durée réelle de la fenêtre worker. Les validations préexistantes de compilation asynchrone sous pression et de fermeture restent réussies.

Aucun gain FPS, temps d’attente cumulé ni taux d’occurrence en jeu n’est annoncé : ils ne sont pas mesurés par ces tests fonctionnels. L’observation historique de piles Monitor ne permet pas de déduire ce nombre d’attentes. Ce changement corrige cette possibilité de blocage ponctuel, sans prétendre expliquer à lui seul le ralentissement général.
