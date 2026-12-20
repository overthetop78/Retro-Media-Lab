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
