using System.Runtime.ExceptionServices;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastExecutionWorker : IDisposable
{
    private const string ThreadName = "SegaEmu-SH4";
    private const string PendingGeneration = "A SH-4 generation is already in flight.";
    private readonly object _gate = new();
    private readonly ExecutionWorker _worker;
    private readonly Action _run, _cancel, _wake, _releaseOwner;
    private long _requested, _completed, _consumed;
    private int _threadId;
    private ExceptionDispatchInfo? _failure;
    private bool _disposing, _completing;
    private volatile bool _exitRequested;

    internal DreamcastExecutionWorker(Action run, Action cancel, Action wake, Action releaseOwner)
    {
        _run = run;
        _cancel = cancel;
        _wake = wake;
        _releaseOwner = releaseOwner;
        _worker = new ExecutionWorker(CreateWork, ThreadName);
        try { _worker.Start(); }
        catch
        {
            _worker.Dispose();
            throw;
        }
    }

    internal int ThreadId => Volatile.Read(ref _threadId);
    internal bool ExitRequested => _exitRequested;
    internal bool IsWorkerThread => ThreadId != 0 && ThreadId == Environment.CurrentManagedThreadId;
    internal bool IsAlive => _worker.State is not (ExecutionWorkerState.Stopped
        or ExecutionWorkerState.Faulted or ExecutionWorkerState.Disposed);

    private IExecutionWork CreateWork()
    {
        Volatile.Write(ref _threadId, Environment.CurrentManagedThreadId);
        return new ManagedExecution(Execute, RequestExit, ReleaseOwner);
    }

    private void RequestExit()
    {
        _exitRequested = true;
        _cancel();
    }

    private ExecutionWorkResult Execute(ulong budget, CancellationToken cancellationToken)
    {
        long generation = Volatile.Read(ref _requested);
        try { _run(); }
        catch (Exception error) { Capture(error); }
        finally
        {
            Volatile.Write(ref _completed, generation);
            try { _wake(); }
            catch (Exception error) { Capture(error); }
        }
        _failure?.Throw();
        return new(budget, cancellationToken.IsCancellationRequested);
    }

    internal long Request()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposing, this);
            _failure?.Throw();
            if (_requested != _consumed || _completing)
                throw new InvalidOperationException(PendingGeneration);
            long generation = checked(_requested + 1);
            _exitRequested = false;
            Volatile.Write(ref _requested, generation);
            try { return _worker.Dispatch(1); }
            catch
            {
                Volatile.Write(ref _requested, _consumed);
                throw;
            }
        }
    }

    internal bool IsCompleted(long generation) => Volatile.Read(ref _completed) >= generation;

    internal void InvokeOwner(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _worker.InvokeOwner(_ => action());
    }

    internal void Complete(long generation)
    {
        lock (_gate)
        {
            while (_completing) Monitor.Wait(_gate);
            if (generation <= _consumed)
            {
                _failure?.Throw();
                return;
            }
            if (generation != _requested || IsWorkerThread)
                throw new InvalidOperationException(PendingGeneration);
            _completing = true;
        }
        try
        {
            try
            {
                _worker.WaitCompletion(generation);
                bool stopping;
                lock (_gate) stopping = _disposing;
                if (stopping) _worker.Stop();
            }
            catch (Exception error)
            {
                lock (_gate) _failure = ExceptionDispatchInfo.Capture(error);
                try { _worker.Stop(); }
                catch (Exception stopError) { Capture(stopError); }
            }
        }
        finally
        {
            lock (_gate)
            {
                _consumed = generation;
                _completing = false;
                Monitor.PulseAll(_gate);
            }
        }
        _failure?.Throw();
    }

    internal void Drain()
    {
        if (IsWorkerThread) return;
        long generation = Volatile.Read(ref _requested);
        try { if (!IsCompleted(generation)) _cancel(); }
        finally { Complete(generation); }
    }

    private void Capture(Exception error)
    {
        lock (_gate) _failure ??= ExceptionDispatchInfo.Capture(error);
    }

    private void ReleaseOwner()
    {
        Exception? failure = null;
        try { _releaseOwner(); }
        catch (Exception error) { failure = error; }
        finally
        {
            Volatile.Write(ref _completed, Volatile.Read(ref _requested));
            try { _wake(); }
            catch (Exception error)
            {
                failure = failure is null ? error : new AggregateException(failure, error);
            }
            finally { Volatile.Write(ref _threadId, 0); }
        }
        if (failure is not null)
        {
            Capture(failure);
            ExceptionDispatchInfo.Throw(failure);
        }
    }

    public void Dispose()
    {
        lock (_gate) _disposing = true;
        if (IsWorkerThread)
        {
            try { _worker.RequestStop(); }
            finally { _wake(); }
            return;
        }
        try { _worker.Dispose(); }
        finally { _wake(); }
        _failure?.Throw();
    }
}
