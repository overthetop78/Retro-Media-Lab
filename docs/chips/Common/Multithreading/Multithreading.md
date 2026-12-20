# Multithreading commun

## Périmètre

Ce document fournit le code proposé pour `src/RetroMediaLab.Chips/Common/Multithreading/`. Les mécanismes sont indépendants du dynarec et utilisables avec tout moteur d’exécution.

L’activation du multithreading autorise une répartition du travail ; elle ne crée pas implicitement de threads. Une exécution séquentielle conserve son fonctionnement. Aucun modèle de puce, aucune machine et aucune convention d’appel native ne sont introduits ici.

Les groupes coordonnent des participants distincts. Un participant possède un thread d’exécution et n’exécute qu’une session à la fois. Une demande exclusive arrête coopérativement les sessions actives avant d’exécuter son opération.

## Fichiers à créer

```text
src/RetroMediaLab.Chips/Common/Multithreading/
├── Constants/
│   └── Multithreading.Diagnostics.Constants.cs
├── Contracts/
│   ├── Multithreading.Error.Definition.cs
│   ├── Execution.Work.Result.cs
│   ├── IExecution.Work.cs
│   ├── IExecution.Participant.cs
│   └── IMultithreading.Diagnostic.cs
├── Diagnostics/
│   └── Multithreading.Errors.cs
├── Enums/
│   ├── Multithreading.Error.Code.cs
│   └── Execution.Worker.State.cs
└── Services/
    ├── Execution.Group.cs
    ├── Execution.Worker.cs
    ├── Managed.Execution.cs
    └── Owner.Command.Scope.cs
```

Aucun fichier source existant n’est à modifier ou supprimer pour créer cette partie générique. L’adaptation du dynarec est décrite séparément dans `../Dynarec/Dynarec.MultiThreading.md` après stabilisation du code ci-dessous.

## Créer `Contracts/IExecution.Participant.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Multithreading;

public interface IExecutionParticipant
{
    // Signal a cooperative exit. Do not wait for the execution to finish here.
    void RequestExit();
}
```

`RequestExit` est une demande coopérative, non une instruction d’arrêt définitif de la puce. Elle peut être émise pour une pause, une commande, une exclusivité ou un arrêt du worker. L’implémentation signale la demande puis retourne sans attendre. Une demande reçue entre le lancement logique d’un travail et l’entrée effective dans son moteur ne doit pas être effacée par une remise à zéro inconditionnelle au début d’`Execute`. L’implémentation utilise son signal de sortie existant ou le jeton pour interrompre une attente, puis rend le nombre réel d’unités consommées. Elle ne modifie pas les registres de contrôle matériels pour simuler cette demande de l’hôte.

Le worker appelle déjà l’annulation du jeton et `RequestExit`. Aucun second contrôle par instruction n’est ajouté au module générique ; les adaptateurs doivent préserver ce signal lors du raccordement.

## Créer `Contracts/IMultithreading.Diagnostic.cs`

```csharp
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Multithreading;

public interface IMultithreadingDiagnostic
{
    string DiagnosticId { get; }
    string LocalizationKey { get; }
    IReadOnlyList<object?> Arguments { get; }
}
```

## Créer `Enums/Multithreading.Error.Code.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Multithreading;

internal enum MultithreadingErrorCode : byte
{
    Session = 1,
    ExclusiveReentry = 2,
    Registrations = 3,
    WorkerState = 4
}
```

## Créer `Contracts/Multithreading.Error.Definition.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Multithreading;

internal readonly record struct MultithreadingErrorDefinition(
    string Id, string LocalizationKey, string InvariantMessage);
```

## Créer `Constants/Multithreading.Diagnostics.Constants.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Multithreading;


internal static class MultithreadingErrorCatalog
{
    internal static readonly MultithreadingErrorDefinition Session = new(
        "MT0001", "Multithreading.Error.Session",
        "The execution session is active, closed, or owned by another thread.");

    internal static readonly MultithreadingErrorDefinition ExclusiveReentry = new(
        "MT0002", "Multithreading.Error.ExclusiveReentry",
        "An exclusive operation cannot wait for its own execution session.");

    internal static readonly MultithreadingErrorDefinition Registrations = new(
        "MT0003", "Multithreading.Error.Registrations",
        "The execution group still contains registrations or active operations.");

    internal static readonly MultithreadingErrorDefinition WorkerState = new(
        "MT0004", "Multithreading.Error.WorkerState",
        "The worker lifecycle or work request is invalid.");
}
```

## Créer `Diagnostics/Multithreading.Errors.cs`

```csharp
using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Multithreading;

internal sealed class MultithreadingException : InvalidOperationException, IMultithreadingDiagnostic
{
    private readonly MultithreadingErrorDefinition _definition;
    internal MultithreadingException(MultithreadingErrorDefinition definition)
        : base(definition.InvariantMessage) => _definition = definition;

    public string DiagnosticId => _definition.Id;
    public string LocalizationKey => _definition.LocalizationKey;
    public IReadOnlyList<object?> Arguments => Array.Empty<object?>();
}

internal static class MultithreadingErrors
{
    internal static MultithreadingException Create(MultithreadingErrorCode code)
        => new(code switch
        {
            MultithreadingErrorCode.Session => MultithreadingErrorCatalog.Session,
            MultithreadingErrorCode.ExclusiveReentry => MultithreadingErrorCatalog.ExclusiveReentry,
            MultithreadingErrorCode.Registrations => MultithreadingErrorCatalog.Registrations,
            MultithreadingErrorCode.WorkerState => MultithreadingErrorCatalog.WorkerState,
            _ => throw new ArgumentOutOfRangeException(nameof(code))
        });
}
```

Les identifiants et clés de localisation sont stables et séparés du code de coordination. Les messages invariants ne sont pas analysés pour choisir une traduction. La bibliothèque ne dépend d’aucun service d’interface utilisateur.

## Créer `Contracts/Execution.Work.Result.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Multithreading;

public readonly record struct ExecutionWorkResult(ulong Executed, bool Interrupted);
```

## Créer `Contracts/IExecution.Work.cs`

```csharp
using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public interface IExecutionWork : IExecutionParticipant, IDisposable
{
    // Execute at most budget units. Units are defined by the work implementation.
    ExecutionWorkResult Execute(ulong budget, CancellationToken cancellationToken = default);
}
```

## Créer `Services/Execution.Group.cs`

Les participants sont empruntés : le groupe ne les détruit pas. Leur désinscription attend la fin d’une demande de sortie déjà envoyée, afin que le participant reste utilisable pendant ce signalement. Les demandes de sortie et l’opération exclusive sont appelées hors du verrou du groupe.

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed class ExecutionGroup : IDisposable
{
    private readonly object _gate = new();
    private readonly HashSet<Registration> _members = [];
    private int _active;
    private bool _exclusive;
    private int _exclusiveThreadId;
    private bool _disposed;

    public Registration Register(IExecutionParticipant participant)
    {
        ArgumentNullException.ThrowIfNull(participant);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            foreach (Registration member in _members)
                if (ReferenceEquals(member.Participant, participant))
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            var registration = new Registration(this, participant);
            _members.Add(registration);
            return registration;
        }
    }

    public void WithStoppedExecutions(Action action)
    {
        OwnerCommandScope.RejectExecution();
        ArgumentNullException.ThrowIfNull(action);
        int threadId = Environment.CurrentManagedThreadId;
        Registration[] requests;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_exclusiveThreadId == threadId)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
            foreach (Registration member in _members)
                if (member.Active && member.OwnerThreadId == threadId)
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
            while (_exclusive)
            {
                Monitor.Wait(_gate);
                ObjectDisposedException.ThrowIf(_disposed, this);
            }
            requests = new Registration[_active];
            int index = 0;
            foreach (Registration member in _members)
                if (member.Active)
                {
                    member.SignalReferences = 1;
                    member.SignalThreadId = threadId;
                    requests[index++] = member;
                }
            _exclusive = true;
            _exclusiveThreadId = threadId;
        }
        try
        {
            Exception? failure = null;
            foreach (Registration member in requests)
            {
                try { member.Participant.RequestExit(); }
                catch (Exception error)
                {
                    failure = failure is null ? error : new AggregateException(failure, error);
                }
                finally
                {
                    lock (_gate)
                    {
                        member.SignalThreadId = 0;
                        member.SignalReferences--;
                        Monitor.PulseAll(_gate);
                    }
                }
            }
            if (failure is not null) ExceptionDispatchInfo.Throw(failure);
            lock (_gate)
                while (_active != 0) Monitor.Wait(_gate);
            action();
        }
        finally
        {
            lock (_gate)
            {
                _exclusiveThreadId = 0;
                _exclusive = false;
                Monitor.PulseAll(_gate);
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            if (_exclusive || _active != 0 || _members.Count != 0)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.Registrations);
            _disposed = true;
            Monitor.PulseAll(_gate);
        }
    }

    public sealed class Registration : IDisposable
    {
        private ExecutionGroup? _group;
        private bool _closing;
        internal readonly IExecutionParticipant Participant;
        internal readonly int OwnerThreadId = Environment.CurrentManagedThreadId;
        internal bool Active;
        internal int SignalReferences;
        internal int SignalThreadId;

        internal Registration(ExecutionGroup group, IExecutionParticipant participant)
            => (_group, Participant) = (group, participant);

        public Session Enter(CancellationToken cancellationToken = default)
        {
            ExecutionGroup group = _group
                ?? throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            if (OwnerThreadId != Environment.CurrentManagedThreadId)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            OwnerCommandScope.RejectExecution();
            CancellationTokenRegistration cancellation = default;
            bool entered = false;
            try
            {
                lock (group._gate)
                {
                    ObjectDisposedException.ThrowIf(group._disposed, group);
                    if (_group != group || _closing || Active)
                        throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                    if (group._exclusiveThreadId == OwnerThreadId)
                        throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
                    if (group._exclusive && cancellationToken.CanBeCanceled)
                        cancellation = cancellationToken.UnsafeRegister(static state =>
                        {
                            var target = (ExecutionGroup)state!;
                            lock (target._gate) Monitor.PulseAll(target._gate);
                        }, group);
                    while (group._exclusive)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        foreach (Registration member in group._members)
                            if (member.Active && member.OwnerThreadId == OwnerThreadId)
                                throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
                        Monitor.Wait(group._gate);
                        ObjectDisposedException.ThrowIf(group._disposed, group);
                        if (_group != group || _closing)
                            throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                    }
                    cancellationToken.ThrowIfCancellationRequested();
                    int active = checked(group._active + 1);
                    Active = true;
                    group._active = active;
                    entered = true;
                    return new Session(this);
                }
            }
            finally
            {
                // Dispose can wait for a callback taking group._gate.
                // It must therefore run after releasing that gate.
                try { cancellation.Dispose(); }
                catch
                {
                    if (entered) Leave();
                    throw;
                }
            }
        }

        internal void Leave()
        {
            ExecutionGroup group = _group
                ?? throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            lock (group._gate)
            {
                if (!Active || OwnerThreadId != Environment.CurrentManagedThreadId)
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                Active = false;
                group._active--;
                Monitor.PulseAll(group._gate);
            }
        }

        public void Dispose()
        {
            ExecutionGroup? group = _group;
            if (group is null) return;
            lock (group._gate)
            {
                if (_group is null) return;
                if (Active)
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                if (SignalReferences != 0 && SignalThreadId == Environment.CurrentManagedThreadId)
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
                _closing = true;
                while (SignalReferences != 0) Monitor.Wait(group._gate);
                if (_group is null) return;
                group._members.Remove(this);
                _group = null;
            }
        }
    }

    public ref struct Session
    {
        private Registration? _registration;
        internal Session(Registration registration) => _registration = registration;
        public void Dispose()
        {
            Registration? registration = _registration;
            if (registration is null) return;
            registration.Leave();
            _registration = null;
        }
    }
}
```

## Utilisation et durée de vie

`Register()` est appelé sur le thread qui exécutera le participant. Chaque appel à `Enter()` produit une session à libérer avec `using` ou dans un `finally`. Des inscriptions distinctes peuvent être actives simultanément ; une inscription ne peut pas être exécutée simultanément par deux threads.

`RequestExit()` signale une sortie coopérative et retourne sans attendre. L’exclusivité attend ensuite que les sessions soient rendues. Aucun thread n’est interrompu de force et aucun travail natif ou interprété n’est terminé artificiellement au milieu d’un effet observable.

La désinscription ne libère pas le participant emprunté. Le groupe est détruit après désinscription de tous les participants et fin des opérations exclusives.

Les verrous de coordination sont pris aux frontières des sessions. Une session ne crée pas d’objet sur le tas. Les tableaux de demandes d’arrêt sont créés uniquement pour les opérations exclusives ; aucun résultat de performance n’est attribué à ce code non exécuté.

## Entrées imbriquées et exclusivité

Une entrée dans un autre participant du même groupe est autorisée tant qu’aucune exclusivité n’est en cours. Si une exclusivité est en cours et que le thread possède déjà une session active du groupe, `Enter()` rejette cette nouvelle entrée avec `ExclusiveReentry` avant toute attente. Le test et l’attente utilisent le même verrou : l’exclusivité ne peut pas commencer entre les deux.

Cette règle empêche le cycle où B attend une exclusivité qui attend elle-même la sortie de A sur le même thread. L’erreur est explicite ; elle ne doit pas être ignorée en prétendant que B a exécuté du travail.

## Créer `Services/Execution.Worker.cs`

`Start()` crée explicitement le thread. La factory est exécutée sur ce thread et les ressources qu’elle retourne y sont détruites dans le `finally`. Il n’existe qu’une demande en cours ; son résultat doit être récupéré avant la demande suivante. Les demandes et résultats sont stockés dans le worker, sans création d’une tâche ou d’une promesse par quantum.

```csharp
using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed class ExecutionWorker : IDisposable
{
    private sealed class OwnerCommand(Action<IExecutionWork> action)
    {
        internal readonly Action<IExecutionWork> Action = action;
        internal bool Completed;
        internal ExceptionDispatchInfo? Failure;
    }

    private readonly object _gate = new();
    private readonly Func<IExecutionWork> _factory;
    private readonly string? _name;
    private readonly Queue<OwnerCommand> _commands = new();
    private Thread? _thread;
    private IExecutionWork? _work;
    private CancellationTokenSource? _quantumCancellation;
    private ExceptionDispatchInfo? _failure;
    private bool _started, _ready, _finished, _stopping, _paused, _pausing;
    private bool _pending, _executing, _commandExecuting, _resultReady, _waiting, _disposed;
    private int _signals, _pauseThreadId;
    private ulong _budget;
    private long _sequence, _consumedSequence;
    private ExecutionWorkResult _result;

    public ExecutionWorker(Func<IExecutionWork> factory, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
        _name = name;
    }

    public ExecutionWorkerState State
    {
        get
        {
            lock (_gate)
            {
                if (_disposed) return ExecutionWorkerState.Disposed;
                if (_failure is not null) return ExecutionWorkerState.Faulted;
                if (_finished) return ExecutionWorkerState.Stopped;
                if (_stopping) return ExecutionWorkerState.Stopping;
                if (_pausing) return ExecutionWorkerState.Pausing;
                if (_commandExecuting) return ExecutionWorkerState.ExecutingCommand;
                if (_paused) return ExecutionWorkerState.Paused;
                if (!_started) return ExecutionWorkerState.Created;
                if (!_ready) return ExecutionWorkerState.Starting;
                return _executing ? ExecutionWorkerState.Executing : ExecutionWorkerState.Idle;
            }
        }
    }

    public void Start()
    {
        OwnerCommandScope.RejectExecution();
        bool launched = false;
        try
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_started || _stopping) throw InvalidState();
                var thread = new Thread(MainLoop) { IsBackground = true };
                if (!string.IsNullOrEmpty(_name)) thread.Name = _name;
                _thread = thread;
                try { thread.Start(); _started = true; launched = true; }
                catch { _thread = null; throw; }
                while (!_ready) Monitor.Wait(_gate);
                _failure?.Throw();
            }
        }
        catch (Exception failure)
        {
            if (launched)
                try { Stop(); }
                catch (Exception cleanup)
                {
                    if (!ReferenceEquals(failure, cleanup))
                        throw new AggregateException(failure, cleanup);
                }
            ExceptionDispatchInfo.Throw(failure);
        }
    }

    public long Dispatch(ulong budget)
    {
        OwnerCommandScope.RejectExecution();
        ArgumentOutOfRangeException.ThrowIfZero(budget);
        lock (_gate)
        {
            EnsureReady();
            if (_stopping || _paused || _pausing || _pending || _executing ||
                _commandExecuting || _commands.Count != 0 || _resultReady)
                throw InvalidState();
            _sequence = checked(_sequence + 1);
            _budget = budget;
            _pending = true;
            Monitor.PulseAll(_gate);
            return _sequence;
        }
    }

    public ExecutionWorkResult WaitCompletion(long sequence)
    {
        OwnerCommandScope.RejectExecution();
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (IsOwnerThread() || !_started || sequence != _sequence ||
                sequence <= _consumedSequence || _waiting) throw InvalidState();
            _waiting = true;
            try
            {
                while (!_resultReady && !_finished) Monitor.Wait(_gate);
                _failure?.Throw();
                if (!_resultReady) throw InvalidState();
                ExecutionWorkResult result = _result;
                _resultReady = false;
                _consumedSequence = sequence;
                return result;
            }
            finally { _waiting = false; }
        }
    }

    public void Pause()
    {
        OwnerCommandScope.RejectExecution();
        int threadId = Environment.CurrentManagedThreadId;
        lock (_gate)
        {
            EnsureReady();
            if (IsOwnerThread()) throw InvalidState();
            while (_pausing)
            {
                if (_pauseThreadId == threadId) throw InvalidState();
                Monitor.Wait(_gate);
                EnsureReady();
            }
            if (_stopping) throw InvalidState();
            if (_paused) return;
            _pausing = true;
            _pauseThreadId = threadId;
            _paused = true;
            CancelPending();
            Monitor.PulseAll(_gate);
        }
        Exception? failure = null;
        try
        {
            try { SignalExit(); }
            catch (Exception error) { AddFailure(ref failure, error); }
            lock (_gate)
            {
                while (!_finished && (_executing || _commandExecuting || _signals != 0 || _stopping))
                    try { Monitor.Wait(_gate); }
                    catch (ThreadInterruptedException error) { AddFailure(ref failure, error); }
                _failure?.Throw();
            }
        }
        finally
        {
            lock (_gate)
            {
                _pausing = false;
                _pauseThreadId = 0;
                Monitor.PulseAll(_gate);
            }
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    public void Resume()
    {
        OwnerCommandScope.RejectExecution();
        lock (_gate)
        {
            EnsureReady();
            if (_stopping || _pausing) throw InvalidState();
            _paused = false;
            Monitor.PulseAll(_gate);
        }
    }

    public void InvokeOwner(Action<IExecutionWork> action)
    {
        OwnerCommandScope.RejectExecution();
        ArgumentNullException.ThrowIfNull(action);
        var command = new OwnerCommand(action);
        lock (_gate)
        {
            EnsureReady();
            if (_stopping || IsOwnerThread()) throw InvalidState();
            _commands.Enqueue(command);
            CancelPending();
            Monitor.PulseAll(_gate);
        }
        Exception? failure = null;
        try { SignalExit(); }
        catch (Exception error) { AddFailure(ref failure, error); }
        lock (_gate)
        {
            while (!command.Completed && !_finished)
                try { Monitor.Wait(_gate); }
                catch (ThreadInterruptedException error) { AddFailure(ref failure, error); }
            if (command.Failure is not null) AddFailure(ref failure, command.Failure.SourceException);
            if (_failure is not null) AddFailure(ref failure, _failure.SourceException);
            if (!command.Completed) AddFailure(ref failure, InvalidState());
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    public void RequestStop()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            BeginStop();
        }
        SignalExit();
    }

    public void Stop()
    {
        OwnerCommandScope.RejectExecution();
        Thread? thread;
        lock (_gate)
        {
            if (_disposed) return;
            if (IsOwnerThread()) throw InvalidState();
            thread = _thread;
            BeginStop();
        }
        Exception? failure = null;
        try { SignalExit(); }
        catch (Exception error) { AddFailure(ref failure, error); }
        finally
        {
            if (thread is not null)
                try { JoinStopped(thread); }
                catch (Exception error) { AddFailure(ref failure, error); }
        }
        lock (_gate)
            if (_failure is not null) AddFailure(ref failure, _failure.SourceException);
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    public void Dispose()
    {
        OwnerCommandScope.RejectExecution();
        lock (_gate)
        {
            if (_disposed) return;
            if (IsOwnerThread()) throw InvalidState();
        }
        try { Stop(); }
        finally { lock (_gate) _disposed = true; }
    }

    private void MainLoop()
    {
        IExecutionWork? work = null;
        Exception? failure = null;
        try
        {
            work = _factory() ?? throw InvalidState();
            lock (_gate) { _work = work; _ready = true; Monitor.PulseAll(_gate); }
            while (true)
            {
                OwnerCommand? command = null;
                ulong budget = 0;
                CancellationToken token = default;
                CancellationTokenSource? retired = null;
                lock (_gate)
                {
                    while (!_stopping && (_signals != 0 ||
                        (_commands.Count == 0 && (_paused || _pausing || !_pending))))
                        Monitor.Wait(_gate);
                    if (_stopping) break;
                    if (_commands.Count != 0)
                    {
                        command = _commands.Dequeue();
                        _commandExecuting = true;
                    }
                    else
                    {
                        if (_quantumCancellation is null || _quantumCancellation.IsCancellationRequested)
                        {
                            retired = _quantumCancellation;
                            _quantumCancellation = new CancellationTokenSource();
                        }
                        token = _quantumCancellation.Token;
                        budget = _budget;
                        _pending = false;
                        _executing = true;
                    }
                }
                if (command is not null)
                {
                    ExceptionDispatchInfo? commandFailure = null;
                    try
                    {
                        using OwnerCommandScope.Scope scope = OwnerCommandScope.Enter();
                        command.Action(work);
                    }
                    catch (Exception error) { commandFailure = ExceptionDispatchInfo.Capture(error); }
                    finally
                    {
                        lock (_gate)
                        {
                            command.Failure = commandFailure;
                            command.Completed = true;
                            _commandExecuting = false;
                            Monitor.PulseAll(_gate);
                        }
                    }
                    continue;
                }
                retired?.Dispose();
                ExecutionWorkResult result = work.Execute(budget, token);
                if (result.Executed > budget) throw InvalidState();
                lock (_gate)
                {
                    _result = result;
                    _resultReady = true;
                    _executing = false;
                    Monitor.PulseAll(_gate);
                }
            }
        }
        catch (Exception error) { failure = error; }
        finally
        {
            CancellationTokenSource? cancellation;
            lock (_gate)
            {
                BeginStop();
                while (_signals != 0)
                    try { Monitor.Wait(_gate); }
                    catch (ThreadInterruptedException error) { AddFailure(ref failure, error); }
                _work = null;
                cancellation = _quantumCancellation;
                _quantumCancellation = null;
            }
            try { work?.Dispose(); }
            catch (Exception error) { AddFailure(ref failure, error); }
            finally
            {
                try { cancellation?.Dispose(); }
                catch (Exception error) { AddFailure(ref failure, error); }
                lock (_gate)
                {
                    _failure = failure is null ? null : ExceptionDispatchInfo.Capture(failure);
                    _executing = false;
                    _commandExecuting = false;
                    _finished = true;
                    _ready = true;
                    Monitor.PulseAll(_gate);
                }
            }
        }
    }

    private void SignalExit()
    {
        IExecutionWork work;
        CancellationTokenSource? cancellation;
        lock (_gate)
        {
            if (!_executing || _work is null) return;
            work = _work;
            cancellation = _quantumCancellation;
            _signals = checked(_signals + 1);
        }
        Exception? failure = null;
        try
        {
            try { cancellation?.Cancel(); }
            catch (Exception error) { AddFailure(ref failure, error); }
            try { work.RequestExit(); }
            catch (Exception error) { AddFailure(ref failure, error); }
        }
        finally
        {
            lock (_gate) { _signals--; Monitor.PulseAll(_gate); }
        }
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    // Called with _gate held.
    private void BeginStop()
    {
        _stopping = true;
        CancelPending();
        while (_commands.TryDequeue(out OwnerCommand? command))
        {
            command.Failure = ExceptionDispatchInfo.Capture(new OperationCanceledException());
            command.Completed = true;
        }
        if (!_started) { _finished = true; _ready = true; }
        Monitor.PulseAll(_gate);
    }

    private void CancelPending()
    {
        if (!_pending) return;
        _pending = false;
        _result = new(0, true);
        _resultReady = true;
    }

    private bool IsOwnerThread() => _thread?.ManagedThreadId == Environment.CurrentManagedThreadId;

    private void EnsureReady()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _failure?.Throw();
        if (!_started || !_ready || _finished) throw InvalidState();
    }

    private static void JoinStopped(Thread thread)
    {
        Exception? interruption = null;
        while (true)
            try { thread.Join(); break; }
            catch (ThreadInterruptedException error) { interruption ??= error; }
        if (interruption is not null) ExceptionDispatchInfo.Throw(interruption);
    }

    private static void AddFailure(ref Exception? target, Exception failure)
        => target = target is null ? failure : new AggregateException(target, failure);

    private static MultithreadingException InvalidState()
        => MultithreadingErrors.Create(MultithreadingErrorCode.WorkerState);
}
```



## Créer `Services/Managed.Execution.cs`

Cet adaptateur donne à une exécution gérée la même participation au groupe. Il ne contient aucun décodeur d’instructions. Ses fonctions fournies par l’appelant exécutent un quantum borné, signalent sa sortie et, si elle est possédée, libèrent son implémentation.

```csharp
using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed class ManagedExecution : IExecutionWork
{
    private readonly Func<ulong, CancellationToken, ExecutionWorkResult> _execute;
    private readonly Action _requestExit;
    private readonly Action? _dispose;
    private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;
    private ExecutionGroup.Registration? _registration;
    private bool _running, _disposed;

    public ManagedExecution(Func<ulong, CancellationToken, ExecutionWorkResult> execute,
        Action requestExit, Action? dispose = null, ExecutionGroup? group = null)
    {
        ArgumentNullException.ThrowIfNull(execute);
        ArgumentNullException.ThrowIfNull(requestExit);
        _execute = execute;
        _requestExit = requestExit;
        _dispose = dispose;
        _registration = group?.Register(this);
    }

    public ExecutionWorkResult Execute(ulong budget, CancellationToken cancellationToken = default)
    {
        EnsureOwner();
        ObjectDisposedException.ThrowIf(_disposed, this);
        OwnerCommandScope.RejectExecution();
        ArgumentOutOfRangeException.ThrowIfZero(budget);
        if (_running) throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
        ExecutionGroup.Session entered = default;
        try
        {
            if (cancellationToken.IsCancellationRequested) return new(0, true);
            if (_registration is { } registration) entered = registration.Enter(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // No work has started: only the entry wait was cancelled.
            return new(0, true);
        }
        using ExecutionGroup.Session session = entered;
        if (cancellationToken.IsCancellationRequested) return new(0, true);
        _running = true;
        try
        {
            ExecutionWorkResult result = _execute(budget, cancellationToken);
            if (result.Executed > budget)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            return result;
        }
        finally { _running = false; }
    }

    public void RequestExit()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _requestExit();
    }

    public void Dispose()
    {
        if (_disposed) return;
        EnsureOwner();
        if (_running) throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
        _registration?.Dispose();
        _registration = null;
        try { _dispose?.Invoke(); }
        finally { _disposed = true; }
    }

    private void EnsureOwner()
    {
        if (_ownerThreadId != Environment.CurrentManagedThreadId)
            throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
    }
}
```

## Même travail en exécution directe ou sur un worker

En exécution directe, le travail est créé, appelé avec `Execute(budget)` et libéré sur le thread appelant. Aucun `ExecutionWorker` n’est créé pour cette voie.

En exécution sur un worker, la même factory est fournie à `ExecutionWorker`. Son `Start()` explicite la crée sur le nouveau thread ; `Dispatch()` soumet un quantum, `WaitCompletion()` récupère les unités réellement exécutées. Le résultat doit être récupéré avant la demande suivante.

Le worker ne s’inscrit pas lui-même dans le groupe : c’est le moteur exécuté qui participe. Ainsi, un runtime natif déjà inscrit n’est pas enveloppé dans une seconde session du même groupe. Pour un moteur géré, `ManagedExecution` fournit cette participation.

`Pause()` demande la sortie du quantum actif et empêche le départ du suivant. Une demande encore en attente est rendue avec zéro unité exécutée et `Interrupted = true`. `Resume()` permet de soumettre un nouveau quantum ; aucun temps manquant n’est inventé. `Stop()` attend la destruction effective du travail sur son thread propriétaire.

## Temps émulé et rendez-vous

`ExecutionGroup` assure une quiescence commune ; il ne définit aucune fréquence matérielle. `ExecutionWorker` interdit de soumettre un nouveau quantum tant que le précédent n’est pas terminé et récupéré. Les unités retournées sont les unités réellement exécutées, pas le temps mural passé sur le thread.

La machine soumet d’abord les budgets aux puces exécutées sur leurs workers. Pendant que ces puces travaillent, son thread principal exécute la machine et les puces auxquelles aucun thread n’est dédié. Elle récupère ensuite les résultats aux rendez-vous imposés par les dépendances matérielles. Lorsqu’une dépendance exige d’attendre plus tôt, elle choisit elle-même ce point d’attente. Le module ne transforme pas cette organisation en une barrière périodique automatique et ne choisit pas les tailles des budgets. Une machine monothread conserve son chemin direct ; l’option utilisateur multithread ne lui impose aucun worker ni groupe supplémentaire.

L’adaptateur géré est fourni, mais aucune puce interprétée concrète n’est raccordée dans ce document. De même, aucun choix utilisateur n’est implémenté dans une interface : les primitives de travail direct et de worker sont utilisables pour ce futur raccordement.

## État de la proposition

Les 13 fichiers décrits dans ce document sont appliqués aux sources. Ils n’ont pas été compilés ni exécutés. La création, l’entrée et la fermeture d’un groupe sont indépendantes de Windows, Linux ou macOS et ne contiennent aucune dépendance au dynarec.


## Créer `Enums/Execution.Worker.State.cs`

```csharp
namespace RetroMediaLab.Chips.Common.Multithreading;

public enum ExecutionWorkerState : byte
{
    Created, Starting, Idle, Executing, Pausing, Paused,
    ExecutingCommand, Stopping, Stopped, Faulted, Disposed
}
```

## Créer `Services/Owner.Command.Scope.cs`

Une commande de propriétaire ne doit pas ouvrir une session d’émulation ni attendre une seconde opération de coordination. Le contexte est local au thread et ne crée aucun objet par commande.

```csharp
using System;

namespace RetroMediaLab.Chips.Common.Multithreading;

internal static class OwnerCommandScope
{
    [ThreadStatic] private static bool _active;

    internal static void RejectExecution()
    {
        if (_active) throw MultithreadingErrors.Create(MultithreadingErrorCode.WorkerState);
    }

    internal static Scope Enter()
    {
        RejectExecution();
        _active = true;
        return new Scope(Environment.CurrentManagedThreadId);
    }

    internal readonly ref struct Scope
    {
        private readonly int _ownerThreadId;
        internal Scope(int ownerThreadId) => _ownerThreadId = ownerThreadId;
        public void Dispose()
        {
            if (!_active || _ownerThreadId != Environment.CurrentManagedThreadId)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.WorkerState);
            _active = false;
        }
    }
}
```

## Pause, arrêt et attente d’exclusivité

Chaque quantum d’un worker reçoit un `CancellationToken`. Il doit être transmis jusqu’à toute entrée de groupe susceptible d’attendre. La pause, l’arrêt et une commande propriétaire annulent ce jeton en plus de demander la sortie de l’exécution en cours.

`Registration.Enter(token)` enregistre un réveil uniquement lorsqu’il doit attendre l’exclusivité. L’annulation réveille cette attente ; l’entrée est annulée avant de compter une session active. La désinscription du callback d’annulation se fait hors du verrou du groupe, afin de ne pas attendre un callback qui attendrait ce même verrou.

Une annulation avant le début du travail produit zéro unité exécutée et `Interrupted = true`. Une exécution déjà commencée rend son nombre réel d’unités consommées. Son implémentation ne doit pas masquer une exécution partielle en lançant simplement une exception d’annulation interprétée comme zéro unité.

Le jeton est réutilisé entre les quanta non interrompus. Après annulation, un nouveau `CancellationTokenSource` est créé sur le propriétaire au prochain quantum ; l’ancien est libéré après la fin des signalements. Il n’y a pas de nouvelle source d’annulation à chaque quantum normal.

## Cycle de vie concurrent

`State` expose notamment `Pausing`, `Paused`, `ExecutingCommand`, `Stopping` et `Stopped`. Pendant `Pausing`, `Dispatch()` et `Resume()` sont refusés. Une seconde demande de pause attend la première ; une demande réentrante de cette même opération est rejetée. `Paused` n’est atteint qu’après sortie effective de l’exécution et fin des signalements nécessaires.

Un arrêt interdit les nouvelles demandes, annule les attentes d’entrée du quantum et les commandes encore en file. Une commande déjà en cours se termine sur son propriétaire. `Stop()` attend ensuite la fin du thread et la libération de son travail dans le `finally` ; aucun thread n’est abandonné.

`RequestStop` poste une demande d’arrêt ; `Stop` attend la fin effective du thread. La création, la pause et l’arrêt supposent que la factory, les commandes et le travail respectent leurs engagements et finissent par rendre la main. Le module n’interrompt pas de force une opération bloquée. Un callback de sortie ou d’annulation ne doit pas attendre `Stop`, `Pause`, `WaitCompletion` ou `InvokeOwner` de manière à dépendre de sa propre fin de signalement. Les opérations synchrones de coordination sont pilotées par la machine, hors des callbacks qui doivent uniquement signaler la sortie.

Aucun timeout arbitraire ne doit abandonner le thread ou détruire un travail encore utilisé.

## Commandes exécutées par le propriétaire

`InvokeOwner(Action<IExecutionWork>)` soumet une commande et attend son résultat. Elle peut être utilisée pendant `WithStoppedExecutions()` : le worker interrompt son éventuelle attente d’entrée, rend le quantum avec son avancement réel puis traite la commande sans ouvrir de session d’émulation. Les commandes sont prioritaires sur les nouveaux quanta et restent traitables quand l’émulation est en pause.

Le travail reçu par la commande est emprunté. La commande ne doit pas le détruire : le worker en conserve la propriété. Une commande propriétaire ne lance pas une nouvelle exécution et n’attend pas une autre opération de coordination. `OwnerCommandScope` rejette ces réentrées dans les chemins fournis, afin de ne pas créer un cycle d’attente entre coordinateur et propriétaire.

Le coordinateur pilote l’exclusivité et soumet les commandes aux propriétaires. Le module assure leur ordre, leur exécution sur le bon thread, la propagation des erreurs et l’attente de leur achèvement. Il ne choisit pas les fréquences ni les échéances matérielles. Après un échec d’une modification partagée, le coordinateur doit maintenir ou arrêter les participants concernés avant de permettre leur reprise ; aucune restauration matérielle implicite n’est inventée par le module.

L’exécution sur le bon propriétaire ne constitue pas à elle seule une exclusivité sur les autres puces. Pour une mutation partagée, la machine ouvre `WithStoppedExecutions` puis appelle `InvokeOwner` pour chaque propriétaire concerné. Sur son thread principal, elle applique directement les opérations qui lui appartiennent dans cette même phase exclusive. `InvokeOwner` peut fonctionner sans exclusivité pour une opération strictement locale. Les commandes restent synchrones et ne doivent pas conserver le travail emprunté pour le modifier plus tard. Une commande et un appel `Execute` ne sont pas exécutés simultanément par un même worker.

## Pilotage des opérations

La machine pilote les séquences de pause, d’exclusivité, de commande et de reprise, et fournit les budgets correspondant à ses échéances. Le module garantit que les commandes acceptées sont exécutées sur leur propriétaire, hors session d’émulation, et que leur résultat est rendu avant la reprise de l’opération appelante.

Les commandes sont synchrones : elles ne lancent pas de travail différé ni de callback `async void` après leur retour. La machine ne considère pas une erreur comme une modification réussie et ne reprend pas les participants concernés après une mutation partagée partiellement échouée sans traiter cet état.

La reprise concurrente pendant `Pausing` est refusée ; elle n’est ni anticipée ni conservée comme une reprise différée. Les commandes de propriétaire restent distinctes de l’exécution invitée et n’avancent pas son horloge à elles seules.

## Coût visible du chemin normal

Les indications suivantes décrivent le code proposé ; elles ne sont pas des mesures de débit ou d’allocation exécutées.

| Étape | Travail effectué | Allocation habituelle attendue |
|---|---|---|
| `Dispatch` | Verrou du worker, écriture budget/séquence, réveil des attentes | Aucune |
| Prise de demande | Verrou du worker, récupération du budget et du jeton, marquage de l’exécution | Aucune après la première source d’annulation |
| Entrée de groupe facultative | Verrou du groupe, vérification de l’exclusivité, comptage de la session | Aucune sans attente annulable |
| Exécution | Appel direct à `IExecutionWork.Execute`, puis au moteur retenu | Dépend du moteur ; aucune tâche créée par le worker |
| Sortie de groupe | Décompte de la session et réveil du coordinateur éventuel | Aucune |
| Publication du résultat | Verrou du worker, écriture du résultat et réveil de l’attente | Aucune |
| `WaitCompletion` | Attente si nécessaire, copie du résultat, libération de son emplacement | Aucune |
| Inbox dynarec vide | Lecture `Volatile` et retour | Aucune ; aucun verrou de file |

Le worker ne traduit pas le travail et ne le découpe pas en instructions. Un appel peut réaliser tout le budget autorisé par le moteur et ses événements. La compilation à froid du dynarec reste distincte de l’exécution de son cache chaud.

Les commandes propriétaire allouent un objet et peuvent agrandir leur file. Les exclusivités créent un tableau de demandes. Après annulation, une nouvelle source d’annulation est créée au prochain travail. Ces coûts ne doivent pas être déplacés sur chaque quantum normal.

Les échanges ont un coût de verrous et de réveils. Aucun amortissement n’est garanti pour quelques instructions ; le calibrage et le maintien de puces sur le chemin direct relèvent de la machine.

`PulseAll` ne doit pas être remplacé globalement par `Pulse` : les attentes de travail, résultat, pause, arrêt et commandes partagent le verrou. Réveiller une attente qui ne peut pas progresser peut empêcher la bonne attente de recevoir son signal. Une spécialisation demanderait des files distinctes et une mesure préalable.

Les boucles autour de `Monitor.Wait` revérifient leur condition après un réveil ; elles ne constituent pas une attente active. Aucune attente active, aucun `Sleep` périodique ni suppression des protections de durée de vie n’est ajouté pour gagner une opération.

## Vérifications ciblées après matérialisation

Ces vérifications restent à écrire ou à exécuter sur le code matérialisé. Aucun résultat n’est revendiqué ici et aucun nouveau banc n’est créé par cette révision documentaire.

| Cas | Comportement à vérifier |
|---|---|
| Chemin direct | Exécution sur le principal sans worker, avec et sans groupe facultatif |
| Propriétaire | Factory, exécution, commande et destruction sur le thread dédié ; aucun `Execute` pendant une commande |
| Recouvrement réel | Deux workers progressent pendant un travail direct sur le principal ; rendez-vous contrôlés, sans hypothèse de durée murale |
| Résultats | Une demande et un résultat à la fois, bonne séquence, aucun résultat perdu, refus d’un nouvel envoi avant consommation, pause d’une demande en attente rendue comme interrompue à zéro unité |
| Pause et reprise | Pause pendant `Execute`, refus de reprise pendant `Pausing`, deux pauses concurrentes et fin des signaux tardifs avant reprise |
| Exclusivité | Pause et arrêt annulent `Registration.Enter` ; commande propriétaire servie pendant l’exclusivité sans nouvelle session ni attente circulaire |
| Signaux tardifs | Aucun nouveau travail ni destruction ne dépasse un `RequestExit` volontairement maintenu en cours dans le banc |
| Contrôle dynarec | Annulation avant entrée : zéro cycle, `ExitReason.Pending`, `Pending.None`, état invité inchangé ; vrai `Stop` distinct conservé ; compteurs réels après interruption partielle |
| Invalidations | Publication pendant et avant `Run`, demande conservée après erreur d’application, inbox fermée avant destruction d’`ExecutionStorage`, mutation partagée correctement coordonnée |
| Erreurs et fermeture | Échecs de factory, exécution, commande, signal et destruction rendus explicitement ; aucun thread résiduel après arrêt réussi |
| Coût | Même travail déterministe direct et via worker après chauffe ; allocations, CPU, débit et latences pour plusieurs budgets fournis par le banc ; compilation froide du dynarec mesurée séparément |

Le banc n’ajoute pas un rendez-vous entre threads à chaque instruction du moteur réel. Les mécanismes de contrôle sont limités aux points nécessaires à la reproduction des courses étudiées.
