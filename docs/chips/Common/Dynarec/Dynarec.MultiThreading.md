# Dynarec commun — Adaptation au multithreading

## Périmètre

Ce document contient uniquement les adaptations proposées pour `src/RetroMediaLab.Chips/Common/Dynarec/`. La coordination générique est définie dans [Multithreading.md](../Multithreading/Multithreading.md), sous `Common/Multithreading/`.

Le dynarec utilise le groupe générique par son inscription de participant. Le groupe ne connaît ni le contexte natif, ni les bindings, ni les ABI, ni les types du dynarec. Les blocs natifs publiés sont immuables et partageables ; les états, temporaires, tables de bindings et vues mémoire restent propres aux exécutions.

Le groupe est facultatif. En son absence, le runtime ne prend pas de verrou de coordination. Une option autorisant le multithreading ne crée aucun thread et ne répartit aucun travail implicitement.

## Fichiers

### Nouveau fichier

- `Runtime/Dynarec.Invalidation.Inbox.cs` : demandes inter-thread d’invalidation des bindings, appliquées par leur propriétaire.

### Fichier à modifier

- `Runtime/Dynarec.Execution.cs` : inscription du runtime comme participant, session de coordination facultative et boîte d’invalidation.

### Fichiers conservés

- `Runtime/Dynarec.Cache.cs` : cache partagé et publication protégée ; compilation hors verrou.
- `Runtime/Dynarec.Code.cs` : arène exécutable et retrait différé du code encore utilisé.
- `Runtime/Dynarec.Runtime.cs` : contexte natif et signalement inter-thread existant.
- `Runtime/Dynarec.Guest.Memory.cs` et `Runtime/Dynarec.Bindings.cs` : opérations effectuées sur le thread propriétaire.
- Émetteurs et gestion des ABI x86, x64, ARM64 sous Windows, Linux et macOS.

La proposition de `Runtime/Dynarec.Execution.Group.cs` est retirée : ce fichier n’a pas à être créé dans le dynarec. Aucun fichier source existant n’est à supprimer.

## Exécution et invalidation

`NativeRuntime` implémente `IExecutionParticipant`. Sa demande de sortie utilise le signal natif existant. Une session de groupe couvre un appel à `Run()`, compilation à froid comprise, puis est rendue après libération des handles empruntés. Aucun verrou de groupe n’est ajouté aux instructions ou aux transitions natives entre blocs.

`PostInvalidation()` est utilisable depuis un autre thread ; il ne modifie pas les tables du propriétaire. La boîte est traitée avant leur consultation. `Invalidate()` conserve son exigence de thread propriétaire.

Une invalidation publiée pendant une exécution provoque une sortie coopérative. Elle ne constitue pas une autorisation de modifier simultanément le code source lu par cette exécution. Pour une modification partagée, l’opération exclusive arrête d’abord tous les participants concernés ; elle publie les invalidations avant de modifier la mémoire, puis rend l’exclusivité. Une sortie `Invalidated` peut avoir exécuté zéro cycle.

Les groupes ne sont pas ajoutés aux émetteurs natifs. Le changement de propriétaire d’un runtime inactif ne fait pas partie de cette adaptation.

## Créer `Runtime/Dynarec.Invalidation.Inbox.cs`

Cette boîte reçoit les demandes depuis d’autres threads sans modifier leurs tables de bindings. Son propriétaire applique les demandes avant d’entrer dans du code natif. Une demande n’est retirée qu’après application réussie.

La file peut grandir lors des invalidations ; cette allocation n’appartient pas au chemin d’exécution sans invalidation. La lecture d’une file vide ne prend aucun verrou. Les demandes ne sont ni abandonnées ni remplacées par une invalidation intégrale silencieuse.

Code complet proposé :

```csharp
using System;
using System.Collections.Generic;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class InvalidationInbox
    {
        private readonly record struct Range(ulong Space, ulong Address, ulong Bytes);
        private readonly object _gate = new();
        private readonly Queue<Range> _ranges = new();
        private readonly NativeRuntime _runtime;
        private readonly ExecutionStorage _execution;
        private int _pending;
        private bool _closed;

        internal InvalidationInbox(NativeRuntime runtime, ExecutionStorage execution)
            => (_runtime, _execution) = (runtime, execution);

        internal void Post(ulong space, ulong address, ulong bytes)
        {
            if (bytes != 0 && address > ulong.MaxValue - (bytes - 1))
                throw Errors.Create(ErrorCode.Code);
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_closed, this);
                if (bytes == 0) return;
                _ranges.Enqueue(new(space, address, bytes));
                Volatile.Write(ref _pending, _ranges.Count);
                // Close() shares this lock and precedes disposal of ExecutionStorage.
                _execution.Signal(Pending.Invalidated);
            }
        }

        // Called only by the runtime owner, outside native execution.
        internal void Drain()
        {
            if (Volatile.Read(ref _pending) == 0) return;
            while (true)
            {
                Range range;
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_closed, this);
                    if (_ranges.Count == 0) return;
                    range = _ranges.Peek();
                }
                _runtime.Invalidate(range.Space, range.Address, range.Bytes);
                lock (_gate)
                {
                    _ranges.Dequeue();
                    Volatile.Write(ref _pending, _ranges.Count);
                }
            }
        }

        internal void Close()
        {
            lock (_gate)
            {
                if (_closed) return;
                _closed = true;
                _ranges.Clear();
                Volatile.Write(ref _pending, 0);
            }
        }
    }
}
```

## Modifier `Runtime/Dynarec.Execution.cs` par ajouts localisés

Ne pas remplacer intégralement ce fichier. Les blocs suivants portent uniquement sur la participation au groupe et les invalidations. `Install()`, la compilation, la récupération de capacité et la publication du code ne sont pas remplacées.

Le dernier audit de récupération de capacité concerne aussi le nouveau moteur. Toute correction retenue à ce titre doit être conservée lors de cette adaptation. Les ajouts localisés ci-dessous ne remplacent ni `Install()`, ni les chemins de récupération de capacité ; ils doivent être appliqués à la version contenant les corrections retenues, sans rétablir une ancienne version du runtime.

Les corrections antérieures de champs d’état superposés et de progression des boucles sont également conservées. L’inbox, la participation au groupe et le jeton sont des ajouts aux points d’entrée de l’exécution. Aucun verrou de coordination n’est ajouté aux instructions, à la traduction de chaque instruction ou au dispatch des blocs déjà chauds.

### Imports et interface du participant

Ancien :

```csharp
using System.Threading;
```

Nouveau :

```csharp
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;
```

Ancien :

```csharp
    internal sealed class NativeRuntime : ICodeInvalidationTarget, IDisposable
```

Nouveau :

```csharp
    internal sealed class NativeRuntime : ICodeInvalidationTarget, IExecutionParticipant, IDisposable
```

### Champs du runtime

Remplacer uniquement :

```csharp
        private bool _running;
```

Par :

```csharp
        private readonly InvalidationInbox _invalidationInbox;
        private ExecutionGroup.Registration? _groupRegistration;
        private bool _running;
```

### Paramètre facultatif du constructeur

Ancienne fin de signature :

```csharp
            bool guestFloatingEnvironment, bool usesVectorRegisters)
```

Nouvelle fin de signature :

```csharp
            bool guestFloatingEnvironment, bool usesVectorRegisters, ExecutionGroup? group = null)
```

### Création de la boîte

Ancien :

```csharp
            _backend = backend; _dispatch = dispatch;
```

Nouveau :

```csharp
            _backend = backend; _dispatch = dispatch;
            _invalidationInbox = new(this, execution);
```

### Inscription pendant la construction

Dans le `try` du constructeur, ancien :

```csharp
                _serviceLease = services.Retain();
```

Nouveau :

```csharp
                _groupRegistration = group?.Register(this);
                _serviceLease = services.Retain();
```

Le nettoyage déjà présent dans le `catch` du constructeur reste conservé. La désinscription ajoutée ci-dessous fait ainsi partie du nettoyage d’une construction interrompue.

### Session de groupe pendant `Run()`

Ancien :

```csharp
            bool stateReference = false, serviceReference = false;
```

Nouveau :

```csharp
            OwnerCommandScope.RejectExecution();
            if (!TryEnterGroup(cancellationToken, out ExecutionGroup.Session entered))
                return new(location, ExitReason.Pending, 0, 0,
                    Math.Min(budget, cyclesUntilEvent), 0, Pending.None, floating);
            using ExecutionGroup.Session groupSession = entered;
            bool stateReference = false, serviceReference = false;
```

Le `using` couvre le `try/finally` existant de `Run()`. Les handles empruntés sont libérés avant que le groupe considère le participant comme arrêté. La session par défaut ne prend aucun verrou si aucun groupe n’est fourni.

### Traitement des demandes inter-thread

Dans la boucle de `Run()`, ancien :

```csharp
                    Pending pending = _execution.TakePending();
```

Nouveau :

```csharp
                    _invalidationInbox.Drain();
                    Pending pending = _execution.TakePending();
```

Conserver le code qui suit, y compris les traitements de capacité présents dans la version du fichier à laquelle ces ajouts seront appliqués.

### Entrées inter-thread du runtime

Ancien :

```csharp
        internal void Signal(Pending pending) => _execution.Signal(pending);
```

Nouveau :

```csharp
        internal void PostInvalidation(ulong space, ulong address, ulong bytes)
            => _invalidationInbox.Post(space, address, bytes);

        void IExecutionParticipant.RequestExit() => _execution.Signal(Pending.Invalidated);

        internal void Signal(Pending pending) => _execution.Signal(pending);
```

### Fermeture de la boîte et de l’inscription

Dans le `try` de `Dispose()`, ancien :

```csharp
                foreach (BindingDomain domain in _domains.Values) Release(domain);
```

Nouveau :

```csharp
                _invalidationInbox.Close();
                Release(_groupRegistration); _groupRegistration = null;
                foreach (BindingDomain domain in _domains.Values) Release(domain);
```

Le retrait de l’inscription attend la fin d’un signalement déjà commencé. L’objet `ExecutionStorage` reste vivant jusque-là. Les `finally` et le traitement des erreurs de libération existants restent conservés.

Le propriétaire construit `ExecutionStorage` sur le thread d’exécution et le conserve vivant jusqu’à la fin de `NativeRuntime.Dispose`. Il ferme d’abord les entrées inter-thread via le runtime et attend les signalements engagés, puis détruit `ExecutionStorage`. Un appelant ne peut pas disposer cet objet indépendamment pendant que le runtime peut encore recevoir une invalidation.

`NativeRuntime` emprunte cet objet et ne le détruit pas lui-même. Le signalement dans `InvalidationInbox.Post` reste sous le verrou de la boîte : il est ainsi protégé contre `Close` et contre la fin de cette durée de vie. Cet appel signale un bit avec le mécanisme existant ; il n’exécute pas la puce et n’attend pas sa terminaison.

## Vues mémoire par propriétaire

Un objet `GuestMemory` n’est pas à partager directement entre plusieurs threads : il possède des tables et un thread propriétaire. Des vues distinctes sont créées sur leurs threads respectifs. Le partage d’un stockage sous-jacent ne rend pas les opérations de mapping inter-thread.

Les opérations sont effectuées sur le thread propriétaire. Elles peuvent intervenir entre deux exécutions natives ou dans un helper ayant suspendu l’exécution native, conformément aux garanties de retrait différé. Elles ne peuvent pas modifier concurremment les tables d’un autre propriétaire.

Pour le code source partagé, la modification est effectuée pendant l’exclusivité du groupe. Les invalidations de toutes les vues concernées sont publiées avant l’écriture. Ainsi, un échec de mise en file empêche de commencer l’écriture ; si l’écriture elle-même échoue après modification partielle, les invalidations sont déjà publiées. Un simple signal asynchrone n’autorise pas une écriture concurrente pendant l’exécution du code concerné.

## Portée de cette adaptation

Le runtime natif utilise le groupe générique. Il ne crée pas de worker, ne choisit pas de thread hôte et ne définit pas les échéances du temps émulé. Les primitives de worker et d’exécution gérée sont décrites dans `../Multithreading/Multithreading.md`.

Les diagnostics natifs existants sont conservés. Les erreurs du groupe générique possèdent leurs propres identifiants et clés de localisation.

L’inbox et les changements localisés du runtime décrits dans ce document sont appliqués aux sources. Ils n’ont pas été compilés ni exécutés. La présence des verrous et des vérifications écrits ne constitue pas une validation fonctionnelle ni une mesure de performances.

## Annulation de l’attente d’entrée du runtime

Ajouter le jeton à la fin de la signature de `Run()`. Ancienne fin de signature :

```csharp
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating)
```

Nouvelle fin de signature :

```csharp
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
```

Ajouter la méthode complète suivante dans `NativeRuntime` :

```csharp
        private bool TryEnterGroup(CancellationToken cancellationToken,
            out ExecutionGroup.Session session)
        {
            session = default;
            if (cancellationToken.IsCancellationRequested) return false;
            try
            {
                if (_groupRegistration is { } registration)
                    session = registration.Enter(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            if (!cancellationToken.IsCancellationRequested) return true;
            session.Dispose();
            session = default;
            return false;
        }
```

Une annulation avant le début de l’exécution renvoie une sortie transitoire `Pending`, zéro cycle consommé et aucun flag `Stop` fabriqué. Le raccordement au worker la traduit en résultat interrompu. Il ne déclenche pas l’arrêt matériel de la puce. Les flags déjà postés dans `ExecutionStorage` ne sont pas effacés par ce retour. Une fois l’exécution commencée, le signal natif existant demande la sortie coopérative ; le résultat conserve le nombre réel de cycles exécutés et ceux déjà transmis au matériel.

Cette sortie de contrôle devient `ExecutionWorkResult(0, true)` lors du raccordement. Le worker connaît déjà son état de pause ou d’arrêt et la machine conserve la décision de reprendre. Les autres motifs de sortie du runtime ne doivent pas être tous assimilés à cette annulation. Aucun `catch` général autour de `Run()` ne doit transformer une exécution partielle en zéro cycle exécuté.

Le jeton reçu par `IExecutionWork.Execute()` doit être transmis à `NativeRuntime.Run()`. Le laisser à sa valeur par défaut dans un raccordement de worker empêcherait d’annuler l’attente d’exclusivité. L’adaptateur géré transmet ce jeton à son entrée de groupe de la même façon.

## Commandes de mapping sur le propriétaire

Le coordinateur ouvre l’exclusivité du groupe puis appelle `ExecutionWorker.InvokeOwner()` pour les opérations qui appartiennent à chaque propriétaire. Le worker annule son éventuelle attente d’entrée, rend son quantum puis exécute la commande hors de toute session d’émulation. Il n’essaie donc pas d’entrer à nouveau dans le groupe qui bloque ces sessions.

Le propriétaire applique ses mappings, ses restaurations ou ses réinitialisations avec les API existantes. Les vues des autres propriétaires sont traitées par leurs propres commandes. La commande signale son achèvement ou propage son erreur au coordinateur avant la fin de l’exclusivité.

`PostInvalidation()` reste exclusivement une demande d’invalidation de bindings. Il ne transporte pas un mapping, ne déplace pas de table et ne remplace jamais une commande de propriétaire.

## Modification partagée demandée pendant une exécution active

Un helper actif peut enregistrer une demande de modification partagée, mais ne doit pas attendre l’exclusivité. Il demande une sortie vers le service au moyen des mécanismes existants, conserve un point de reprise cohérent et rend son résultat avec les cycles réellement consommés. Aucune écriture partagée n’est effectuée en prétendant que les autres participants sont déjà arrêtés.

Après restitution de la session native et de la session du groupe, le coordinateur peut attendre l’exclusivité. Il publie les invalidations requises avant les écritures concernées, envoie les commandes de propriétaire et applique la modification dans l’ordre prévu. La reprise utilise le point conservé ; elle ne rejoue pas un accès déjà effectué et ne compte pas une instruction interrompue comme terminée.

Une commande de propriétaire ne peut pas appeler `Run()` ou attendre une nouvelle exclusivité. `OwnerCommandScope` et le rejet des entrées imbriquées bloquantes protègent ces chemins. La machine pilote la demande, les échéances et la reprise ; les modules communs garantissent l’exécution des opérations sur leurs propriétaires et la coordination de leurs sessions.

## Vérification de l’annulation de contrôle après matérialisation

Le banc devra distinguer le retour anticipé `ExitReason.Pending` / `Pending.None` d’un vrai signal `Stop` posté dans `ExecutionStorage`. Le premier n’exécute aucun cycle et ne consomme aucun flag existant. Une interruption après début d’exécution conserve au contraire ses cycles réels, y compris ceux déjà transmis au matériel.

Les autres vérifications de cycle de vie, de recouvrement, d’invalidation et de coût sont décrites dans `../Multithreading/Multithreading.md`. Elles restent à réaliser sur le code matérialisé.
