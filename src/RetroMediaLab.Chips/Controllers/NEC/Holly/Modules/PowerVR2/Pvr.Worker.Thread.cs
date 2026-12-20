using System.Collections.Concurrent;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed class PvrWorkerThread(string name) : IDisposable
{
    private static readonly Action Exit = static () => { };
    private readonly BlockingCollection<Action> _queue = new();
    private readonly object _mutex = new();
    private Thread? _thread;
    private bool _disposed;

    internal void Stop()
    {
        lock (_mutex)
            StopThread();
    }

    internal void Run(Action action)
    {
        lock (_mutex)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            Start();
            _queue.Add(action);
        }
    }

    internal Task<T> RunFuture<T>(Func<T> function)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Run(() =>
        {
            try
            {
                result.SetResult(function());
            }
            catch (Exception error)
            {
                result.SetException(error);
            }
        });
        return result.Task;
    }

    private void Start()
    {
        if (_thread is { IsAlive: true })
            return;

        while (_queue.TryTake(out _))
        {
        }

        var thread = new Thread(Work) { Name = name };
        thread.Start();
        _thread = thread;
    }

    private void Work()
    {
        while (true)
        {
            Action task = _queue.Take();
            if (ReferenceEquals(task, Exit))
                break;
            task();
        }
    }

    private void StopThread()
    {
        if (_thread is not { IsAlive: true } thread)
            return;

        try
        {
            _queue.Add(Exit);
        }
        finally
        {
            thread.Join();
            _thread = null;
        }
    }

    public void Dispose()
    {
        lock (_mutex)
        {
            if (_disposed)
                return;

            try
            {
                StopThread();
            }
            finally
            {
                _disposed = true;
                _queue.Dispose();
            }
        }
    }
}
