using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionWorker : IDisposable
{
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
