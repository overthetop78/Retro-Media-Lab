# Dynarec commun — diagnostic et corrections proposées

Base : `ec1e268673091814619503a2e60a67b7f975710d`. **Corrections appliquées dans le worktree sur demande utilisateur** : moteur commun, contrats et six consommateurs d’échéance constante. La liste d’application en fin de document indique les unités réalisées. Aucun test, build, profilage ou benchmark lancé ; fidélité, ABI et performances non validées. Aucun gain chiffré annoncé.

Les sections d’analyse et les extraits avant/après conservent le raisonnement et le code des remplacements. Leurs mentions historiques « proposé/non appliqué » décrivent la phase documentaire ; le présent statut d’application les actualise.

## Travail documentaire

- [x] Documenter les problèmes et propositions du moteur commun
  - [x] Modifier ce document : vérifier le retrait d’une liaison en exécution, fournir la méthode complète et décrire les suppressions de travail redondant sans retirer les garanties de durée de vie ou d’interruption.

## Le moteur commun explique-t-il directement la baisse de l’interpréteur BBC ?

Aucune preuve ne l’établit. Le chemin interpréteur ne crée pas de frontend natif et n’exécute pas `ExecutionEngine`. Une différence de FPS isolée, avec une charge hôte non maîtrisée, ne permet pas de désigner une méthode commune. Les diagnostics machine/6502 et les chiffres MAJ 1 restent dans [le document de la machine](../../../project/emulations/Acorn/BBC%20Micro%20Model%20A/BBC.Micro.ModelA.Corrections.md).

## Solution proposer par ChatGPT

### Peut-on retirer seulement la liaison native courante sans libérer son code pendant son exécution ?

Oui, le mécanisme nécessaire existe : `BindingRegistry.Retire` détache la clé et les liens, range la liaison dans `_retired`, puis signale `CodeChanged` si `_nativeActive` est vrai. La libération des leases et de la mémoire des liens intervient dans `ReleaseRetired`, appelé par `EndNative`. `FindLinkSource` consulte les liens de cette instance et ignore une liaison déjà retirée.

La proposition ajoute une opération ciblée à `ExecutionEngine`. Elle ne change ni les capacités du pool, ni les ABI, ni les émetteurs, ni les snapshots ou tickets des autres liaisons. Une compilation encore en attente reste soumise à sa génération et à son ticket habituels ; le frontend marque l’instruction incompatible avant le retrait, et la correction de capture empêche son inclusion dans de nouveaux blocs de lectures directes.

Fichier à modifier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Compilation.cs`. Ajouter la méthode suivante dans `ExecutionEngine`, immédiatement avant `InvalidateCode`. Rien à supprimer dans `InvalidateCode`, nécessaire pour les vrais changements globaux.

```csharp
internal void RetireCurrentNativeBinding()
{
    EnsureOwner();

    if (_runningFrame == null)
        throw new InvalidOperationException(IrErrors.Link);

    BlockBinding? binding =
        _bindings.FindLinkSource(_runningFrame->CurrentLinks);

    if (binding is not null)
        _bindings.Retire(binding);
}
```

L’appel 6502 et la correction de capture sont définis dans le document machine ; ils n’appartiennent pas au code commun. Les valeurs 62 409 et 50 335 citées par la proposition concernent d’anciens passages DebugOptimized/Release, pas MAJ 1 : elles ne constituent pas une mesure de cette solution. Aucune causalité chiffrée n’est attribuée à la baisse Debug de −4,63 %.

## Pourquoi le drapeau d’échéance est-il réécrit atomiquement à chaque callback ?

`RefreshHorizon` effectue actuellement un `Interlocked.Or` ou `Interlocked.And` après chaque callback, même si Deadline a déjà la valeur demandée. La proposition vérifie d’abord ce bit par lecture volatile et conserve l’opération atomique pour les transitions effectives, afin de préserver les autres bits.

Le **remplacement complet unique** de `RefreshHorizon` se trouve désormais au **point 2.4** ci-dessous. Il intègre ce garde et le contrat d’échéance constante. La précédente version limitée au garde atomique est retirée de ce document pour éviter son application après la version cumulative. Ajouter `using System.Threading;` dans `Jit.Execution.Clock.cs` si absent. Cette proposition n’est pas appliquée ni mesurée.

## Pourquoi prendre le verrou global des libérations quand la file est vide ?

`CodePool.HasCapacity` et `Allocate` passent par `PendingReleases.Drain`. Celui-ci prend toujours `Gate` pour lire `_count`, y compris quand aucune libération différée n’existe. Le chemin normal de libération réussie reste immédiat (`Record.TryNow`) ; la file concerne les reprises nécessaires, notamment unwind.

Proposition limitée : lecture volatile de `_count` et retour immédiat si zéro. Conserver le snapshot verrouillé et toute la boucle dès qu’un travail est visible. Une insertion concurrente après cette lecture sera traitée par un Drain suivant, comme une insertion postérieure au snapshot verrouillé du code actuel. La mémoire à libérer reste détenue par son Record ; rien n’est libéré de manière anticipée.

Ajouter `using System.Threading;` avant le namespace du fichier si absent.

Fichier à modifier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Pending.Releases.cs`.

Code à remplacer :

```csharp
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
```

Nouveau code complet de cette unité :

```csharp
internal static int Drain()
        {
            if (Volatile.Read(ref _count) == 0)
                return 0;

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
```

## Le Common peut-il compenser la traduction fine du 6502 en supprimant ses protections ?

Non. Les nombreuses transitions, phases et copies d’état créées par un frontend restent du travail à exécuter. Ne pas supprimer SafeHandle, leases, checkpoints, contrôles d’interruption, invalidation ou tables unwind ; ne pas augmenter le cache pour masquer les purges déclenchées par le frontend. Les restrictions de blocs et le choix d’un chemin de lecture sont corrigés dans le document machine/puce, pas dans les backends communs.

## Quels fichiers faut-il créer, supprimer ou déplacer ?

Aucun nouveau fichier de production, suppression ou déplacement proposé. Les unités Common concernées sont :

- `Services/Execution/Jit.Execution.Compilation.cs` : retrait ciblé.
- `Services/Native/Native.Pending.Releases.cs` : retour rapide sur file vide.
- `Services/Execution/Jit.Execution.Run.cs` : prélèvement Pending, rejet anticipé et publication conditionnelle.
- `Services/Execution/Jit.Callback.Bridge.cs` : TLS et signature unique.
- `Contracts/Jit.Code.Identity.cs`, `Models/Native.Entry.Layout.cs`, `X64/Services/Compilation/Jit.X64.Entry.cs`, `X64/Services/Compilation/Jit.X64.Compiler.cs`, `Services/Compilation/Jit.Compilation.Service.cs`, `Services/Execution/Jit.Execution.Engine.cs` : variante d’entrée entière cohérente.
- `Contracts/Jit.Frontend.cs`, `Services/Execution/Jit.Execution.Clock.cs` : contrat d’échéance constante et garde Deadline.
- `Services/Compilation/Jit.Compilation.Queue.cs` : garde de publication.
- `Services/Bindings/Jit.Binding.Registry.cs` : retrait global linéaire et libération conditionnelle.

Le point 2.4 donne également les six déclarations de consommateurs nécessaires au nouveau contrat commun. Elles ne changent aucun algorithme CPU et ne sont proposées que sous la condition de constance indiquée. Les remplacements du frontend 6502 restent dans le document BBC/6502.

## Quel ordre d’application est proposé ?

Ordre consolidé avec le dernier complément ChatGPT ; il s’agit d’un ordre d’application futur, sans autorisation de modifier les sources ou de tester dans le travail actuel :

1. Corrections Common : retrait ciblé disponible, `TakePending`, `PendingReleases.Drain` et points 2.1 à 2.6. Appliquer le lot ABI entier et une seule version cumulative de chaque méthode.
2. Invalidation ciblée et regroupement des blocs 6502, avec exclusion des instructions déjà incompatibles.
3. Repli atomique `Clock` vers `Step`.
4. Tables NMOS/CMOS et utilisation de leur `FirstPhase` dans la table native ; tick Econet de priorité faible.
5. Validations machine lorsqu’elles seront demandées.

Les bénéfices des optimisations restent à établir. La diminution du nombre de callbacks 6502 demeure le chantier structurel que ces seuls changements communs ne résolvent pas. Aucune proposition n’est appliquée dans les sources par ce document.

## Solution proposer par ChatGPT — complément sur la granularité du frontend

### Faut-il mettre le passage Clock vers Step dans le Common ?

Non. Le sens d’une instruction entière et les micro-phases MOS appartiennent au 6502. Le remplacement complet de `InterpretInstruction`, conditionné par `_portableAtomicInstructions`, figure dans le document machine/puce. Le Common conserve `StepResult`, les cycles effectivement engagés et les contraintes de budget.

### Le profil historique justifie-t-il de supprimer les protections de tous les callbacks ?

Non. Les 73,72 % et 6,6506 callbacks par instruction identifient un coût de frontend prioritaire sur un ancien build. Ils incluent du travail matériel utile et ne sont pas des compteurs MAJ 1. Les réductions proposées dans ce document restent ciblées ; les suppressions de synchronisation nécessitent un contrat d’effets de chaque helper et des sorties précises. Aucun changement générique ne doit supposer que tous les frontends avancent leurs horloges ou modifient leurs registres comme un 6502.

## Complément à traiter dans ce document

- [x] Évaluer les propositions ChatGPT sur le moteur commun.
  - [x] Ajouter le remplacement complet de `TakePending` et confronter le garde de budget aux trois émetteurs.
  - [x] Ajouter les constats sur les sauvegardes XMM, les callbacks, la file et les comparaisons historiques, en distinguant coûts et défauts.

## Solution proposer par ChatGPT — coûts communs supplémentaires

### Peut-on éviter l’échange atomique quand aucun signal n’est présent ?

Oui, comme optimisation candidate. `TakePending` fait actuellement un échange atomique à chaque tour, y compris pour zéro. Une lecture volatile préalable permet de réserver cet échange aux demandes présentes. Si un autre thread publie un signal après la lecture de zéro, ce signal reste en place : le chemin rapide ne l’efface pas. Les gardes natives et le prochain prélèvement restent nécessaires.

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs`. Remplacer la méthode complète ci-dessous. Ajouter explicitement `using System.Threading;` aux imports de ce fichier s’il n’est pas déjà présent.

Avant :
```csharp
internal static unsafe PendingExit TakePending(ExecutionFrame* frame)
        => (PendingExit)unchecked((uint)Interlocked.Exchange(
            ref Unsafe.As<uint, int>(ref frame->Pending), 0));
```

Nouveau code complet de la méthode :
```csharp
internal static unsafe PendingExit TakePending(ExecutionFrame* frame)
{
    ref int pending = ref Unsafe.As<uint, int>(ref frame->Pending);
    if (Volatile.Read(ref pending) == 0)
        return (PendingExit)0;

    return (PendingExit)unchecked((uint)Interlocked.Exchange(ref pending, 0));
}
```

### Le garde Deadline proposé est-il différent de celui déjà documenté ?

Le garde `required != pending` est équivalent au garde de transition initialement documenté. Le point 2.4 l’intègre dans une version plus complète de `RefreshHorizon` avec le contrat d’échéance constante : cette version cumulative est l’unique remplacement à retenir. Conserver les opérations atomiques lors des transitions effectives.

### Peut-on éviter une entrée native dont le budget est déjà insuffisant ?

Oui, mais l’ancienne proposition qui ajoutait seulement `horizon >= binding.Identity.BaseCycles` dans la condition de `Run` est remplacée par le point 2.1 ci-dessous. Cette version conserve le raccordement des liens, le chemin flottant et le traitement des demandes visibles avant le repli interprété. Ne pas cumuler les deux versions.

### Les sauvegardes XMM sont-elles un défaut que l’on peut supprimer directement ?

La suppression globale reste incorrecte. Le point 2.3 fourni ensuite propose maintenant une variante entière avec identité, caches, layout et unwind distincts et cohérents. Il remplace l’ancienne simple piste de spécialisation, sans constituer une validation ABI. Les sauvegardes du trampoline complet restent conservées. Leur coût intervient par entrée/sortie native, pas par callback.

### La vérification de file signifie-t-elle une compilation à chaque tour ?

Non. `Pump` dispose déjà d’un retour lorsque `_pending.Count == 0 || _ready.IsEmpty`. Le point 2.5 propose en complément un garde chez l’appelant afin d’éviter l’appel et ses vérifications quand la file est vide. Cela ne retire pas le chemin de publication ; le bénéfice de ce déplacement de test reste à mesurer.

### Peut-on supprimer les contrôles du pont et le recalcul d’échéance ?

Pas globalement. Le point 2.2 réduit la résolution répétée du propriétaire et de la signature tout en conservant les protections. Le point 2.4 supprime une lecture d’échéance uniquement sous un contrat constant illimité ; les frontends dynamiques gardent la réévaluation. Les appels matériels, engagements de cycles, interruptions et erreurs restent nécessaires. Réduire le nombre de callbacks par le code produit demeure distinct de la réduction de leur coût unitaire.

### Les bindings sont-ils tous retirés à tort ?

Non. `Services/Bindings/Jit.Binding.Registry.cs` gère aussi l’invalidation réelle, les liens et la durée de vie du code. La purge globale excessive sur échec de lecture directe est un défaut distinct, traité plus haut. Les compteurs de retrait seuls ne permettent pas d’attribuer tous les retraits à une saturation, ni de choisir arbitrairement une capacité supérieure. Aucune taille de cache n’est modifiée dans les propositions.

### Le surcoût historique concerne-t-il aussi les autres machines ?

Oui. Recoupement des documents existants : 34 synthèses en phrase donnent un CPU/image dynarec supérieur à l’interpréteur ; le tableau A3000 fournit une 35e comparaison dans le même sens. Les valeurs suivantes sont historiques, sous instrumentation Debug, et non de nouveaux résultats MAJ 1.

| Machine | Rapport CPU/image dynarec / interpréteur | Document source sous `docs/project/emulations/` |
|---|---:|---|
| A3000 | ×1,53 | `Acorn/Acorn A3000/Acorn.A3000.Surcouts.md` : 105,230 / 68,813 ms |
| BBC Model A | ×4,12 | `Acorn/BBC Micro Model A/BBC.Micro.ModelA.Surcouts.md` |
| Master System | ×6,83 | `Sega/MasterSystem/MasterSystem.Surcouts.md` |
| Mega Drive | ×3,77 | `Sega/MegaDrive/MegaDrive.Surcouts.md` |
| Saturn | ×5,20 | `Sega/Saturn/Saturn.Surcouts.md` |
| Dreamcast | ×7,39 | `Sega/Dreamcast/Dreamcast.Surcouts.md` |
| Master 512 | ×15,14 | `Acorn/BBC Master 512/BBC.Master.512.Surcouts.md` |

Le rapport Master System est 6,825… : arrondi au centième, il donne 6,83 plutôt que 6,82. Ces rapports concernent le CPU total du processus par image, intégration et travaux de compilation compris. Ils ne mesurent pas isolément le dispatcher commun et ne démontrent pas que la même cause explique les 35 machines. Le cas Master 512 comporte plusieurs CPU.

### Que retient-on exactement du complément ?

Les propositions cumulatives retenues sont détaillées dans « point 2 consolidé » ci-dessous. Le chemin vide de `TakePending`, le retrait ciblé et le garde de `PendingReleases.Drain` restent indépendants. Le garde Deadline appartient désormais à la version complète de `RefreshHorizon` du point 2.4 ; le rejet de budget est remplacé par le point 2.1 complet. Aucun gain chiffré n’est attribué à ces changements non appliqués et non testés.

## Complément Point 2 — travail documentaire

- [x] Intégrer les compléments pertinents de `Dynarec.Common.Surcouts.Point2.md`, sans appliquer le code.
  - [x] Modifier ce document pour préciser les doublons et remplacer la proposition de budget par la version complète du point 2.1.
  - [x] Ajouter dans ce document les remplacements manquants des points 2.2 à 2.6, avec leurs conditions et réserves.
  - [x] Modifier ce document pour supprimer les consignes devenues contradictoires et distinguer propositions, application et validation.

## Solution proposer par ChatGPT — point 2 consolidé

Source : document fourni `Dynarec.Common.Surcouts.Point2.md`, référence annoncée `ec1e26867`. Comparaison avec les propositions déjà présentes dans ce document ; aucun nouvel audit du code n’est requis par cet ajout. Les blocs sont conservés comme **propositions de remplacement**, pas comme code appliqué, compilé, mesuré ou validé.

### Qu’est-ce qui était déjà écrit et qu’est-ce qui manquait ?

| Point | État précédent | Décision documentaire |
|---|---|---|
| 2.1 — budget | Garde plus simple déjà proposé | Remplacé par la version ci-dessous : maintien des liens, de l’environnement flottant et contrôle Pending avant repli |
| 2.2 — pont | Coût et précautions décrits, sans remplacement complet | Ajouter le cache TLS et la résolution unique de signature dans le pont |
| 2.3 — entrée entière | Spécialisation évoquée, suppression globale XMM refusée | Ajouter la variante coordonnée identité/cache/layout/unwind ; validation ABI toujours indispensable |
| 2.4 — échéances | Garde atomique Deadline déjà proposé | Étendre au contrat d’échéance constante ; la version complète de `RefreshHorizon` ci-dessous remplace la précédente |
| 2.5 — publication | Retour rapide interne de Pump déjà identifié | Ajouter le garde avant l’appel comme candidat ; aucun bénéfice démontré, notamment en Debug |
| 2.6 — retrait | Politique FIFO existante mentionnée | Ajouter le parcours linéaire de la liste existante et le garde de libération vide |

Le principe de ces compléments est pertinent. L’absence de mesures empêche d’affirmer qu’un gain est acquis ou que ces six points expliquent toute la régression. Le cache TLS ne diminue pas le nombre de callbacks. Le contrat d’échéance constante ne s’applique pas au 6502. Le lot ABI doit rester indivisible : ne pas appliquer uniquement la suppression des sauvegardes XMM.

### Quelle version du rejet de budget faut-il retenir ?

Le point 2.1 suivant est la version de référence pour cette proposition. Il remplace la condition simplifiée précédemment écrite dans ce document ; conserver la condition originale d’entrée de `Run`. Ajouter `using System.Threading;` dans `Jit.Execution.Run.cs` si absent.

#### 2.1 — Ne pas entrer dans un bloc qui ne tient pas dans le budget

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs)

**Ancien :**

```csharp
            missedSource = null;
            missedSlot = 0;
            ExecutionFrame* frame = session.GetFrame();
```

**Nouveau :**

```csharp
            missedSource = null;
            missedSlot = 0;
            // The entry guard would return Budget before executing any guest code.
            // Keep the native path when an asynchronous request is already visible.
            if (!_options.GuestFloatingEnvironment &&
                horizon < binding.Identity.BaseCycles &&
                Volatile.Read(ref ((ExecutionFrame*)_frames.DangerousGetHandle())->Pending) == 0)
            {
                _frontend.CommitKey(binding.Key);
                return new ExecutionResult(executed, Exit.Budget);
            }

            ExecutionFrame* frame = session.GetFrame();
```

Conserver le LinkMiss effectué avant RunNative et le contrôle Budget dans Run. Le garde natif reste indispensable pour les liens directs et les demandes asynchrones. Le chemin avec environnement flottant reste inchangé pour conserver son aller-retour d'environnement. Aucun bloc raccourci artificiellement. Les blocs à BaseCycles=0 ne bénéficient pas de ce changement. La fréquence réelle des rejets doit être mesurée. La vérification Pending est un point de lecture, comme le garde natif ; une demande arrivée ensuite doit être traitée avant le prochain dispatch autant que possible.

#### 2.1 — Vérifier les demandes avant le repli interprété

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs)

**Ancien :**

```csharp
                                if (executed != before || _clock.BudgetFor(executed) == 0)
                                    continue;
```

**Nouveau :**

```csharp
                                if (executed != before || _clock.BudgetFor(executed) == 0 ||
                                    Volatile.Read(ref stable->Pending) != 0)
                                    continue;
```

Ne modifie pas les autres raisons de sortie. Une requête arrivant après cette lecture conserve la course normale à la frontière d'instruction ; ne pas promettre un arrêt instantané au milieu de l'instruction.

### Comment réduire le travail répété du pont sans supprimer ses protections ?

#### 2.2 — Mémoriser le dernier pont actif par thread

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs)

**Ancien :**

```csharp
        private GCHandle _weakOwner;
        private ExecutionFrame* _activeFrame;
```

**Nouveau :**

```csharp
        [ThreadStatic]
        private static CallbackBridge? s_cachedOwner;
        private GCHandle _weakOwner;
        private ExecutionFrame* _activeFrame;
```

Le GCHandle faible reste le mécanisme de résolution de secours et conserve le contrat du frame. Le cache TLS élimine sa résolution répétée lorsque les callbacks proviennent du même pont. Pas de pile TLS, ni de contrainte LIFO supplémentaire.

#### 2.2 — Enter

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs)

**Ancien :**

```csharp
                _failure = null;
                _leased = true;
```

**Nouveau :**

```csharp
                _failure = null;
                _leased = true;
                s_cachedOwner = this;
```



#### 2.2 — Leave

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs)

**Ancien :**

```csharp
            ExecutionFrame* frame = _activeFrame;
            _activeFrame = null;
```

**Nouveau :**

```csharp
            if (ReferenceEquals(s_cachedOwner, this))
                s_cachedOwner = null;
            ExecutionFrame* frame = _activeFrame;
            _activeFrame = null;
```



#### 2.2 — Dispatch (méthode complète)

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs)

**Ancien :**

```csharp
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
```

**Nouveau :**

```csharp
        private static uint Dispatch(ExecutionFrame* frame, Slot* arguments, int operation)
        {
            CallbackBridge? owner = null;
            try
            {
                if (frame == null || frame->OwnerHandle == 0)
                    return (uint)CallbackResult.Fault;
                owner = s_cachedOwner;
                if (owner is null || owner._activeFrame != frame ||
                    GCHandle.ToIntPtr(owner._weakOwner) != frame->OwnerHandle)
                {
                    owner = GCHandle.FromIntPtr(frame->OwnerHandle).Target as CallbackBridge;
                    if (owner is null)
                        return (uint)CallbackResult.Fault;
                    owner.EnsureOwner();
                }
                if (!owner._leased || owner._activeFrame != frame || owner._failure is not null)
                    return (uint)CallbackResult.Fault;
                s_cachedOwner = owner;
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
```

Cache local au thread : seul un Enter validé ou un Dispatch ayant validé le propriétaire peut l'alimenter. Après B.Leave, A retrouvera son pont par l'ancien chemin GCHandle au premier callback, puis le mémorise. Les appels croisés, les sessions imbriquées et les frames alternées restent possibles, sans imposer d'ordre de fermeture nouveau. Le contrôle du handle, du frame, de la lease et de la première exception reste en place. Aucun SuppressGCTransition.

#### 2.2 — Execute (méthode complète)

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs)

**Ancien :**

```csharp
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
```

**Nouveau :**

```csharp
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
            int helperId = frame->HelperId;
            HelperSignature? signature = null;
            if (operation == CallbackSlots.Invoke)
            {
                IReadOnlyList<HelperSignature> helpers = _frontend.Helpers;
                if ((uint)helperId >= (uint)helpers.Count)
                    throw new InvalidOperationException(IrErrors.CallbackTiming);
                signature = helpers[helperId];
                if (frame->ArgumentCount != signature.Arguments.Length)
                    throw new InvalidOperationException(IrErrors.CallbackTiming);
            }
            if (signature is null || signature.StateEffects != HelperStateEffects.None)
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
                    _frontend.PrepareHelper(helperId, instruction, dirty);
                }
                else
                    _frontend.SetInstructionPoint(instruction);
            }
            _clock.BeforeCallback(frame, identity.BaseCycles);
            CallbackEffect effect;
            if (operation == CallbackSlots.Invoke)
            {
                effect = _frontend.InvokeHelper(helperId,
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
```

Une seule lecture de Helpers et une seule résolution de signature. Les contrôles et les effets d'état sont conservés ; la signature invalide est rejetée avant PrepareHelper. La résolution d'identité existante reste nécessaire pour les blocs directement liés ; pas de cache d'identité persistant au-delà de la chaîne.

### Comment spécialiser l’entrée entière sans mélanger les layouts ABI ?

#### 2.3 — Distinguer une entrée x64 entière dans l'identité compilée

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs)

**Ancien :**

```csharp
        bool ForwardGuestState = true, bool GuestFloatingEnvironment = true, bool ParameterizedPc = false, bool TrackHelperStateWrites = false);
```

**Nouveau :**

```csharp
        bool ForwardGuestState = true, bool GuestFloatingEnvironment = true, bool ParameterizedPc = false, bool TrackHelperStateWrites = false)
    {
        internal bool CompactEntry { get; init; }
    }
```

La propriété init appartient à l'égalité et au hash du record struct CodeOptions, déjà intégrés à CodeIdentity. Les appels existants et la déconstruction positionnelle restent compatibles.

#### 2.3 — Refuser une combinaison d'ABI incohérente

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs)

**Ancien :**

```csharp
            Options = options;
            _memoryLayouts = memoryLayouts.ToArray();
```

**Nouveau :**

```csharp
            Options = options;
            if (options.CompactEntry &&
                (options.GuestFloatingEnvironment ||
                 target.Architecture != Native.Architecture.X64 ||
                 target.Convention != Native.CallingConvention.WindowsX64))
                throw new ArgumentException(IrErrors.Type);
            _memoryLayouts = memoryLayouts.ToArray();
```

La validation existante de GuestFloatingEnvironment=false refuse déjà le flottant, les types vectoriels et les opérations sur le statut FP. Elle reste intacte.

#### 2.3 — Layout natif : variante compacte

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Entry.Layout.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Entry.Layout.cs)

**Ancien :**

```csharp
        internal static EntryLayout For(Target target)
        {
            Abi abi = target.Abi;
```

**Nouveau :**

```csharp
        internal static EntryLayout For(Target target) => For(target, compactEntry: false);

        internal static EntryLayout For(Target target, bool compactEntry)
        {
            if (compactEntry &&
                (target.Architecture != Architecture.X64 ||
                 target.Convention != CallingConvention.WindowsX64))
                throw new ArgumentException(AbiErrors.Platform);
            Abi abi = target.Abi;
```



#### 2.3 — Layout natif : registres vectoriels

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Entry.Layout.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Models/Native.Entry.Layout.cs)

**Ancien :**

```csharp
                    int[] vectors = windows ? Enumerable.Range(6, 10).ToArray() : [];
```

**Nouveau :**

```csharp
                    int[] vectors = windows && !compactEntry
                        ? Enumerable.Range(6, 10).ToArray() : [];
```

Le calcul existant de StackBytes, FrameBytes et Saved suit automatiquement le layout. Conserver les huit registres généraux, l'alignement et le shadow space.

#### 2.3 — Génération du trampoline

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Entry.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Entry.cs)

**Ancien :**

```csharp
    internal static Native.MachineImage BuildX64Entry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.X64)
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target);
```

**Nouveau :**

```csharp
    internal static Native.MachineImage BuildX64Entry(Native.Target target)
        => BuildX64Entry(target, compactEntry: false);

    internal static Native.MachineImage BuildX64Entry(Native.Target target, bool compactEntry)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.X64)
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target, compactEntry);
```

Les boucles de sauvegarde/restauration et leurs FrameAction existants sont conservés. En compact elles sont vides ; le MXCSR hôte reste sauvegardé et restauré. Ne jamais retirer les sauvegardes XMM du trampoline complet.

#### 2.3 — Unwind des corps natifs

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Compiler.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Jit.X64.Compiler.cs)

**Ancien :**

```csharp
                Native.EntryLayout.For(_identity.Target), Native.CodeShape.Body,
```

**Nouveau :**

```csharp
                Native.EntryLayout.For(_identity.Target, _identity.Options.CompactEntry),
                Native.CodeShape.Body,
```

Indispensable : WindowsUnwindEncoding.BodyActions utilise ce layout pour reconstruire les sauvegardes de l'entrée. Le layout des corps doit être identique à celui du trampoline de leur moteur. Les chaînes de liens restent propres à un moteur et à ses bindings.

#### 2.3 — Cache du trampoline compact

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Service.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Service.cs)

**Ancien :**

```csharp
        private readonly Native.SharedCodeCache<Native.Target> _entries = new(BuildEntry);
```

**Nouveau :**

```csharp
        private readonly Native.SharedCodeCache<Native.Target> _entries = new(BuildEntry);
        private readonly Native.SharedCodeCache<Native.Target> _compactEntries =
            new(static target => BuildX64Entry(target, compactEntry: true));
```



#### 2.3 — Fournir les deux caches au moteur

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Service.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Service.cs)

**Ancien :**

```csharp
                    memoryLayouts, _entries, _code, _slots);
```

**Nouveau :**

```csharp
                    memoryLayouts, _entries, _code, _slots, _compactEntries);
```



#### 2.3 — Fermer les deux caches

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Service.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Service.cs)

**Ancien :**

```csharp
                try { _entries.Dispose(); }
                finally { _slots.Dispose(); }
```

**Nouveau :**

```csharp
                try { _entries.Dispose(); }
                finally
                {
                    try { _compactEntries.Dispose(); }
                    finally { _slots.Dispose(); }
                }
```



#### 2.3 — Constructeur du moteur : paramètre supplémentaire

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Engine.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Engine.cs)

**Ancien :**

```csharp
            Native.SharedCodeCache<CodeIdentity> code, SemaphoreSlim compilerSlots)
```

**Nouveau :**

```csharp
            Native.SharedCodeCache<CodeIdentity> code, SemaphoreSlim compilerSlots,
            Native.SharedCodeCache<Native.Target>? compactEntries = null)
```



#### 2.3 — Constructeur du moteur : même ABI pour tous les blocs

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Engine.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Engine.cs)

**Ancien :**

```csharp
            _options = options with
            {
                GuestFloatingEnvironment = frontend.UsesGuestFloatingEnvironment
            };
            _policy = policy;
            _entries = entries;
```

**Nouveau :**

```csharp
            bool guestFloatingEnvironment = frontend.UsesGuestFloatingEnvironment;
            bool compactEntry = compactEntries is not null &&
                !guestFloatingEnvironment &&
                target.Architecture == Native.Architecture.X64 &&
                target.Convention == Native.CallingConvention.WindowsX64;
            _options = options with
            {
                GuestFloatingEnvironment = guestFloatingEnvironment,
                CompactEntry = compactEntry
            };
            _policy = policy;
            _entries = compactEntry ? compactEntries! : entries;
```

Les constructions directes existantes sans cache compact utilisent toujours l'entrée pleine et l'identité pleine. La sélection est unique pendant toute la durée de vie du moteur. Linux x64, x86 et ARM64 inchangés (notamment le format packed ARM64).

### Comment éviter une échéance virtuelle toujours illimitée ?

#### 2.4 — Contrat d'échéance constante

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs)

**Ancien :**

```csharp
        ulong CyclesUntilEvent { get; }
```

**Nouveau :**

```csharp
        // False only when CyclesUntilEvent is always ulong.MaxValue
        // throughout the lifetime of this frontend.
        bool UsesEventDeadline => true;
        ulong CyclesUntilEvent { get; }
```

Valeur par défaut sûre : tous les frontends dynamiques et les tests existants conservent le comportement actuel.

#### 2.4 — Horloge : mémoriser le contrat une fois

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Clock.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Clock.cs)

**Ancien :**

```csharp
        private ulong _requested;
```

**Nouveau :**

```csharp
        private readonly bool _usesEventDeadline = frontend.UsesEventDeadline;
        private ulong _requested;
```



#### 2.4 — BudgetFor (méthode complète)

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Clock.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Clock.cs)

**Ancien :**

```csharp
        internal ulong BudgetFor(ulong executed)
        {
            if (executed >= _requested)
                return 0;
            return Math.Min(_requested - executed, frontend.CyclesUntilEvent);
        }
```

**Nouveau :**

```csharp
        internal ulong BudgetFor(ulong executed)
        {
            if (executed >= _requested)
                return 0;
            ulong remaining = _requested - executed;
            return _usesEventDeadline
                ? Math.Min(remaining, frontend.CyclesUntilEvent)
                : remaining;
        }
```



#### 2.4 — RefreshHorizon (méthode complète, inclut la correction atomique du point 1)

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Clock.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Clock.cs)

**Ancien :**

```csharp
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
```

**Nouveau :**

```csharp
        private void RefreshHorizon(ExecutionFrame* frame)
        {
            ulong limit = frame->ExecutedCycles >= _requested
                ? 0 : _requested - frame->ExecutedCycles;

            if (_usesEventDeadline)
            {
                ulong position = checked((ulong)frame->CallbackCycles + frame->DynamicCycles);
                ulong untilEvent = frontend.CyclesUntilEvent;
                if (untilEvent < limit && position < limit - untilEvent)
                    limit = position + untilEvent;
            }

            frame->RemainingCycles = checked((long)limit);
            ulong projected = checked((ulong)frame->BlockCycles + frame->DynamicCycles);
            bool required = projected > limit;
            bool pending = (Volatile.Read(ref frame->Pending)
                & (uint)PendingExit.Deadline) != 0;
            if (required != pending)
            {
                if (required)
                    AddPending(frame, PendingExit.Deadline);
                else
                    RemovePending(frame, PendingExit.Deadline);
            }
        }
```

Pour les frontends dynamiques, min(caller, position+untilEvent) saturé est équivalent : si untilEvent>=caller ou position>=caller-untilEvent, caller gagne ; sinon l'addition ne déborde pas. CallbackTime et CommitTo conservent leurs checked. Deadline appartient au thread propriétaire (les requêtes externes sont Stop et Interrupt).

#### 2.4 — Activer uniquement pour le frontend vérifié

Fichier : `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.Frontend.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.Frontend.cs)

**Ancien :**

```csharp
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

**Nouveau :**

```csharp
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

Le complément fourni décrit cette propriété comme constante sur ce frontend ; cette déclaration n’a pas fait l’objet d’un nouvel audit ici. `UsesEventDeadline=false` n’est admissible que si `CyclesUntilEvent` reste `ulong.MaxValue` pendant toute la durée de vie du frontend. Le 6502 conserve le contrat dynamique (`_portableSinglePhase` et `_canContinue`).

#### 2.4 — Activer uniquement pour le frontend vérifié

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Frontend.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Frontend.cs)

**Ancien :**

```csharp
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

**Nouveau :**

```csharp
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

Le complément fourni décrit cette propriété comme constante sur ce frontend ; cette déclaration n’a pas fait l’objet d’un nouvel audit ici. `UsesEventDeadline=false` n’est admissible que si `CyclesUntilEvent` reste `ulong.MaxValue` pendant toute la durée de vie du frontend. Le 6502 conserve le contrat dynamique (`_portableSinglePhase` et `_canContinue`).

#### 2.4 — Activer uniquement pour le frontend vérifié

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Jit.Frontend.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Jit.Frontend.cs)

**Ancien :**

```csharp
    public ulong CyclesUntilEvent => ulong.MaxValue;
```

**Nouveau :**

```csharp
    public bool UsesEventDeadline => false;
    public ulong CyclesUntilEvent => ulong.MaxValue;
```

Le complément fourni décrit cette propriété comme constante sur ce frontend ; cette déclaration n’a pas fait l’objet d’un nouvel audit ici. `UsesEventDeadline=false` n’est admissible que si `CyclesUntilEvent` reste `ulong.MaxValue` pendant toute la durée de vie du frontend. Le 6502 conserve le contrat dynamique (`_portableSinglePhase` et `_canContinue`).

#### 2.4 — Activer uniquement pour le frontend vérifié

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Frontend.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Frontend.cs)

**Ancien :**

```csharp
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

**Nouveau :**

```csharp
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

Le complément fourni décrit cette propriété comme constante sur ce frontend ; cette déclaration n’a pas fait l’objet d’un nouvel audit ici. `UsesEventDeadline=false` n’est admissible que si `CyclesUntilEvent` reste `ulong.MaxValue` pendant toute la durée de vie du frontend. Le 6502 conserve le contrat dynamique (`_portableSinglePhase` et `_canContinue`).

#### 2.4 — Activer uniquement pour le frontend vérifié

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Frontend.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Frontend.cs)

**Ancien :**

```csharp
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

**Nouveau :**

```csharp
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

Le complément fourni décrit cette propriété comme constante sur ce frontend ; cette déclaration n’a pas fait l’objet d’un nouvel audit ici. `UsesEventDeadline=false` n’est admissible que si `CyclesUntilEvent` reste `ulong.MaxValue` pendant toute la durée de vie du frontend. Le 6502 conserve le contrat dynamique (`_portableSinglePhase` et `_canContinue`).

#### 2.4 — Activer uniquement pour le frontend vérifié

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Z80/Services/Execution/Dynarec/Z80.Bus.Jit.Frontend.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/CPU/Zilog/Z80/Z80/Services/Execution/Dynarec/Z80.Bus.Jit.Frontend.cs)

**Ancien :**

```csharp
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

**Nouveau :**

```csharp
        public bool UsesEventDeadline => false;
        public ulong CyclesUntilEvent => ulong.MaxValue;
```

Le complément fourni décrit cette propriété comme constante sur ce frontend ; cette déclaration n’a pas fait l’objet d’un nouvel audit ici. `UsesEventDeadline=false` n’est admissible que si `CyclesUntilEvent` reste `ulong.MaxValue` pendant toute la durée de vie du frontend. Le 6502 conserve le contrat dynamique (`_portableSinglePhase` et `_canContinue`).

### Comment éviter l’appel de publication quand rien n’est prêt ?

#### 2.5 — File de compilation : fast path propriétaire

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Queue.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Queue.cs)

**Ancien :**

```csharp
        internal bool CanAccept
        {
```

**Nouveau :**

```csharp
        // Called only by the owning execution engine, between native chains.
        internal bool HasReady => _pending.Count != 0 && !_ready.IsEmpty;

        internal bool CanAccept
        {
```

Pas de nouvelle synchronisation ou temporisation. Le test de Count est propriétaire et n'est jamais lu par le worker. IsEmpty conserve le mécanisme de publication thread-safe existant. Pump reste le chemin validé lorsque du travail est disponible.

#### 2.5 — Ne pas appeler Pump si aucun travail n'est prêt

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs)

**Ancien :**

```csharp
                    _compilations.Pump(_publishCompilation);
```

**Nouveau :**

```csharp
                    if (_compilations.HasReady)
                        _compilations.Pump(_publishCompilation);
```

Ne pas supprimer les vérifications internes à Pump ni déplacer les publications à l'intérieur du code natif. Une arrivée après le test est traitée au prochain dispatch, comme avant.

### Comment éviter les rescans lors d’une invalidation globale ?

#### 2.6 — Invalidation globale linéaire

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Binding.Registry.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Binding.Registry.cs)

**Ancien :**

```csharp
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
```

**Nouveau :**

```csharp
        internal void RetireAll()
        {
            EnsureOwner();
            while (_oldest is BlockBinding binding)
                Retire(binding);
            if (_keys.Count != 0)
                throw new InvalidOperationException(IrErrors.Link);
        }
```

Le dictionnaire de .NET conserve des trous après les suppressions ; recommencer une énumération au début à chaque retrait peut coûter quadratiquement. Utiliser la liste FIFO déjà maintenue par Install et Retire. Les liens entrants, dépendances, libérations différées et notifications ne changent pas.

#### 2.6 — Ne pas appeler la libération différée lorsque rien n'est retiré

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Binding.Registry.cs`

[Source au commit audité](https://github.com/overthetop78/Retro-Media-Lab/blob/ec1e268673091814619503a2e60a67b7f975710d/src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Binding.Registry.cs)

**Ancien :**

```csharp
            _nativeActive = false;
            ReleaseRetired();
```

**Nouveau :**

```csharp
            _nativeActive = false;
            if (_retired is not null)
                ReleaseRetired();
```




### Quelles limites conserver avec ces nouveaux remplacements ?

- **2.2 :** le cache TLS doit être alimenté seulement après validation du propriétaire et nettoyé par `Leave`. Le retour GCHandle conserve les sessions imbriquées et alternées. La signature est lue une fois dans `CallbackBridge.Execute` ; cela ne signifie pas que tous les consommateurs de helper n’effectuent plus aucune consultation.
- **2.3 :** l’identité, les deux caches, les dispositions de pile et les informations unwind des entrées et corps doivent être cohérents ensemble. La variante compacte repose sur l’absence de code utilisant les registres XMM non volatils, y compris dans les chemins auxiliaires et les blocs chaînés ; le seul nom « CPU entier » ne le garantit pas. Le code ci-dessus propose cette spécialisation coordonnée, mais ne constitue pas sa validation ABI. Aucun lot partiel supprimant seulement les sauvegardes n’est retenu.
- **2.4 :** l’équivalence algébrique du calcul saturé tient car `position + untilEvent` n’est effectué que lorsque la somme est strictement inférieure à `limit`. Le contrat constant retire une lecture virtuelle uniquement aux frontends qui le garantissent ; il ne retire pas les événements matériels ni les contrôles d’interruption.
- **2.5 :** `Pump` avait déjà un chemin vide interne. Le nouveau garde déplace le premier test chez l’appelant et évite certains contrôles ; il ajoute aussi une propriété et répète les tests lorsque le travail est prêt. Son gain, particulièrement en Debug sans inlining, n’est pas établi.
- **2.6 :** le parcours réutilise la liste FIFO et les retraits existants. Il évite le redémarrage de l’énumération du dictionnaire après chaque suppression ; les liens, notifications et libérations restent nécessaires.

Les tests et campagnes suggérés par le document fourni ne sont pas exécutés et ne remplacent pas la consigne actuelle de travail documentaire. Aucun nouveau fichier C#, suppression, déplacement ou changement de production effectué. Aucun gain mesuré annoncé.

## Dernier complément — table native 6502

- [x] Compléter la proposition de précalcul sans toucher aux sources.
  - [x] Modifier `docs/project/emulations/Acorn/BBC Micro Model A/BBC.Micro.ModelA.Corrections.md` pour utiliser `definition.FirstPhase` dans la version complète proposée de `PortableDecode.Create`.
  - [x] Ajouter dans ce document l’appréciation de ce complément et son lien avec l’ordre consolidé, sans nouvelle compilation ni mesure.

Le complément `FirstPhase` est intégré au **nouveau fichier complet proposé** dans le document BBC/6502. Il supprime la classification redondante lors de la construction de la table native ; il n’élimine pas un décodage par instruction native. Les priorités retenues plus haut restent des propositions documentaires et non des corrections déjà appliquées.

## Application autorisée — corrections Common et 6502

Autorisation utilisateur : réaliser les corrections documentées. Aucune compilation, aucun test ni benchmark lancé dans cette application ; ces validations restent à décider par l’utilisateur.

- [x] Appliquer les corrections Common.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Compilation.cs` pour ajouter le retrait ciblé documenté.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Native/Native.Pending.Releases.cs` pour ajouter le retour rapide de Drain.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Execution.Run.cs` pour appliquer TakePending et le point 2.1 complet.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Execution/Jit.Callback.Bridge.cs` pour appliquer le point 2.2 complet.
  - [x] Modifier les six fichiers du point 2.3 : `Contracts/Jit.Code.Identity.cs`, `Models/Native.Entry.Layout.cs`, `X64/Services/Compilation/Jit.X64.Entry.cs`, `X64/Services/Compilation/Jit.X64.Compiler.cs`, `Services/Compilation/Jit.Compilation.Service.cs`, `Services/Execution/Jit.Execution.Engine.cs`, sous `src/RetroMediaLab.Chips/Common/Dynarec/`, avec les remplacements ABI coordonnés.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs` et `Services/Execution/Jit.Execution.Clock.cs` du même dossier pour le point 2.4.
  - [x] Modifier les six fichiers consommateurs explicitement listés au point 2.4 pour déclarer leurs échéances constantes.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Jit.Compilation.Queue.cs` et `Services/Execution/Jit.Execution.Run.cs` pour le point 2.5.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Bindings/Jit.Binding.Registry.cs` pour le point 2.6.
- [x] Appliquer les corrections machine et 6502.
  - [x] Modifier `Mos.6502.Jit.Frontend.cs` et `Mos.6502.Jit.Capture.cs`, sous `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/`, pour l’invalidation ciblée et les blocs documentés.
  - [x] Modifier `Mos.6502.Jit.Frontend.cs` dans le même dossier pour le repli atomique Step.
  - [x] Modifier les sept fichiers de tables et consommateurs du document BBC : `NMOS/Mos.6502.Decode.cs`, `NMOS/Mos.6502.NMOS.cs`, `CMOS/Mos.6502.CMOS.Decode.cs`, `CMOS/Mos.6502.CMOS.cs`, `Dynarec/Mos.6502.Jit.Decode.Table.cs`, `Dynarec/Mos.6502.Jit.Capture.cs`, `Dynarec/Mos.6502.IR.Direct.Reads.cs`, sous `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/`.
  - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs` pour le garde Econet documenté.
  - [x] Modifier les cinq fichiers du lot callbacks : `Constants/Mos.6502.Jit.Constants.cs`, `Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs`, `Services/Execution/Dynarec/Mos.6502.Jit.Callbacks.cs`, `Services/Execution/Dynarec/Mos.6502.IR.Phases.cs`, `Services/Execution/Dynarec/Mos.6502.IR.Addressing.cs`, sous `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/`, avec le contrat révisé et les helpers fusionnés.
- [x] Actualiser la traçabilité d’application.
  - [x] Modifier les deux documents de corrections pour distinguer code appliqué et validations restantes, après vérification des différences et des références remplacées.

### Bilan d’application

Corrections Common et raccordements appliqués : retrait ciblé différé jusqu’à la sortie native, `TakePending`, file vide de libération, rejet anticipé de budget complet, pont TLS/signature unique, variante d’entrée Windows x64 entière avec identité/cache/layout/unwind coordonnés, contrat d’échéance constante, publication conditionnelle et retrait linéaire des bindings. Aucun ancien chemin alternatif ajouté.

Les corrections 6502 et le garde Econet sont également appliqués et détaillés dans le document BBC/6502. Les recherches de références ne trouvent plus les quatre anciens identifiants de helpers supprimés dans ce périmètre. La relecture des changements a porté sur les remplacements documentés ; elle ne constitue ni compilation ni validation fonctionnelle, ABI ou de performance. Les binaires Reference et Current ne sont pas reconstruits ni supprimés. Aucun commit effectué.
