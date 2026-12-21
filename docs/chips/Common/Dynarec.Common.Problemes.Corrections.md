# Dynarec commun — récupération de capacité

## Pourquoi une saturation du cache arrête-t-elle l’exécution native ?

Le passage Debug dynarec du BBC Model A, commit `3f5bed545`, franchit la chauffe puis échoue pendant la mesure avec `The native execution capacity is insufficient`. La trace aboutit à CodeArena.Allocate, appelé par PublishImage pendant NativeRuntime.Install.

CodeArena.Allocate parcourt les plages libres et déclenche Capacity si aucune plage ne contient l’image alignée. ArenaOwner.Allocate collecte déjà les allocations retirées avant d’allouer. Le défaut n’est donc pas l’absence de collecte de code déjà retiré.

NativeRuntime.Install ne retire aucun binding sur cet échec et ne retente pas la publication après récupération. SharedCodeCache conserve une image tant qu’un binding la référence. Le frontend 6502 possède une limite de 16 384 bindings pour une arène de 16 Mio ; cette limite en nombre ne garantit pas une occupation maximale en octets, car la taille des images varie.

**Responsabilité générique constatée : le runtime ne traite pas la pression de capacité en retirant ses bindings récupérables avant de propager Capacity.** L’arène applique sa limite ; le frontend fournit sa capacité. Augmenter arbitrairement les 16 Mio ou baisser arbitrairement les 16 384 bindings ne constitue pas un traitement de cette pression.

La trace ne donne ni l’occupation exacte, ni le nombre de bindings, ni la fragmentation au moment de l’échec. Ces valeurs ne sont pas inventées ici. Aucun profilage supplémentaire effectué.

### Correction appliquée

Retirer un binding de ce runtime à la fois, seulement lors d’un échec Capacity et hors exécution native, puis retenter la publication. Conserver la traduction et l’image compilée entre les tentatives. Chaque tentative échouée retire effectivement un binding ; lorsque ce runtime n’en possède plus, propager l’erreur au lieu d’attendre ou de boucler indéfiniment.

Le retrait réutilise Remove : révocation de la table d’adresses, suppression des index et libération de la référence à l’image partagée. Les autres instances gardent leurs propres références. La libération native différée reste assurée par CodeArena. Aucune hausse de capacité, aucune modification du chemin des instructions, aucun verrou supplémentaire par instruction.

Cette récupération locale ne garantit pas de résoudre une image plus grande que l’arène, une fragmentation persistante ou une occupation entièrement retenue par d’autres propriétaires. Dans ces cas, l’erreur reste explicite. **Correction appliquée ; compilation et FPS non relancés.**

### Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Méthode ajoutée dans BindingDomain, avant Remove. Code complet :
```csharp
        internal bool TryRetireForCapacity()
        {
            EnsureOwner();
            ulong pc;
            using (Dictionary<ulong, Binding>.KeyCollection.Enumerator iterator = _bindings.Keys.GetEnumerator())
            {
                if (!iterator.MoveNext()) return false;
                pc = iterator.Current;
            }
            Remove(pc);
            return true;
        }
```

L’énumérateur est fermé avant la suppression. Ce choix retire un binding disponible ; il ne prétend pas implémenter une politique LRU. Le domaine reste utilisable après le retrait et les domaines vides ne sont pas détruits au milieu d’Install.

### Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Execution.cs`

Dans Install, code remplacé :
```csharp
                return _backend.Publish(_arena!, compiled.Image, compiled.SpillBytes, _services);
```

Par :
```csharp
                return PublishWithCapacityRecovery(compiled);
```

Deux méthodes ajoutées dans NativeRuntime, code complet :
```csharp
        private PublishedImage PublishWithCapacityRecovery(CompiledRegionImage compiled)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            while (true)
            {
                try
                {
                    return _backend.Publish(arena, compiled.Image, compiled.SpillBytes, _services);
                }
                catch (DynarecException error) when (error.Code == ErrorCode.Capacity)
                {
                    if (!TryRetireForCapacity()) throw;
                }
            }
        }

        private bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            foreach (BindingDomain domain in _domains.Values)
                if (domain.TryRetireForCapacity()) return true;
            return false;
        }
```

Seule la publication est retentée : une erreur Capacity provenant d’une compilation IR n’est pas transformée en évictions inutiles. Le code est compilé une seule fois dans la factory existante de SharedCodeCache.Acquire, qui exécute cette factory hors de son verrou. Les exceptions de retrait et de nettoyage restent propagées.

Aucun fichier créé ou supprimé. La correction est appliquée conformément au code ci-dessus ; son fonctionnement et son effet sur les FPS restent à valider.

## Les acquisitions partielles de Publish sont-elles nettoyées ?

Vérification statique des trois backends : X64Backend.Publish, X86Backend.Publish et Arm64Backend.Publish délèguent à PublishImage dans `Runtime/Dynarec.Cache.cs`.

- L’échec observé vient de owner.Allocate, avant l’acquisition des leases de services et des registrations unwind. L’allocation Capacity ne consomme aucune nouvelle plage dans CodeArena.Allocate.
- Après allocation réussie, tout le reste est dans un try/catch qui appelle allocation.Retire en cas d’échec.
- Le lease de services est libéré localement si son transfert par AttachResource échoue. Après transfert, l’allocation en devient propriétaire.
- La registration unwind est également libérée localement si son attachement échoue. WindowsUnwind.RegisterX64 et WindowsArmUnwind.Registration nettoient leurs acquisitions sur exception ; DwarfUnwind.Registration libère son tampon si sa construction n’aboutit pas.
- CodeAllocation.Retire conserve les ressources jusqu’à ce que DrainRetired puisse les libérer. Cette collecte ne rend les plages réutilisables que lorsque l’arène n’a aucune session native active et que TryReleaseResources a terminé.

**Le chemin de nettoyage est présent. La libération n’est pas nécessairement immédiate.** Une exception de nettoyage est propagée ; les ressources non libérées restent dans la liste des retraités, sans réutilisation prématurée de leurs adresses. La récupération proposée ne doit pas intercepter une erreur de nettoyage comme une simple saturation Capacity.

## Remove peut-il être appelé depuis la factory de SharedCodeCache.Acquire ?

Oui, aux conditions déjà imposées par la proposition :

1. NativeRuntime.Install et PublishWithCapacityRecovery vérifient que l’instance n’est pas en exécution native. Le retrait est effectué sur son thread propriétaire.
2. SharedCodeCache.Acquire appelle factory() après avoir quitté lock(Gate). Le retrait peut donc libérer un CodeLease, dont SharedCodeCache.Release prend ce verrou, sans le conserver autour de la factory.
3. BindingDomain.Remove révoque la table d’adresses avant de libérer le lease du code. Son énumérateur de sélection est fermé avant cette suppression.
4. La dernière référence retire l’image ; les autres instances qui partagent cette image conservent leurs références. CodeArena protège les exécutions natives encore actives contre une réutilisation de leur mémoire.
5. Le retrait ne supprime pas le domaine ni ne modifie _domains. La référence domain conservée par Run reste donc utilisable après Install.

Cette vérification établit la compatibilité des appels et de leur ordre dans les sources, pas une validation d’exécution de la proposition.

## Le premier binding disponible constitue-t-il une bonne politique d’éviction ?

Ce choix permet une récupération locale simple, mais n’identifie ni le binding le plus ancien ni le moins utilisé. Il peut retirer du code fréquemment exécuté et provoquer sa recompilation. Aucun gain de FPS ni taux de recompilation n’est annoncé. Une politique de remplacement plus fine demanderait des données de réutilisation ; elle n’est pas ajoutée sans justification au chemin d’exécution.
