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
