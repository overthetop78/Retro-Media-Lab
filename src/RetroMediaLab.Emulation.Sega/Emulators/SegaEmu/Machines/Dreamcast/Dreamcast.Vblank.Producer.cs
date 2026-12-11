using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastVblankProducer : IDisposable
{
    private const string ThreadName = "SegaEmu-SH4";
    private const string PendingGeneration = "A SH-4 generation is already in flight.";
    private readonly object _gate = new();
    private readonly AutoResetEvent _request = new(false);
    private readonly ManualResetEvent _stop = new(false);
    private readonly WaitHandle[] _signals;
    private readonly Thread _thread;
    private readonly Action _run;
    private readonly Action _cancel;
    private readonly Action _wake;
    private long _requested;
    private long _completed;
    private ExceptionDispatchInfo? _failure;
    private bool _executing;
    private bool _disposing;
    private bool _disposeOnExit;
    private int _signalsDisposed;

    internal DreamcastVblankProducer(Action run, Action cancel, Action wake)
    {
        _run = run;
        _cancel = cancel;
        _wake = wake;
        _signals = [_stop, _request];
        _thread = new Thread(Execute) { IsBackground = true, Name = ThreadName };
        try { _thread.Start(); }
        catch
        {
            DisposeSignals();
            throw;
        }
    }

    internal int ThreadId => _thread.ManagedThreadId;
    internal bool IsAlive => _thread.IsAlive;
    internal bool IsWorkerThread => Thread.CurrentThread == _thread;

    internal long Request()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposing, this);
            _failure?.Throw();
            if (_requested != _completed || _executing)
                throw new InvalidOperationException(PendingGeneration);
            long generation = ++_requested;
            _request.Set();
            return generation;
        }
    }

    internal bool IsCompleted(long generation) => Volatile.Read(ref _completed) >= generation;

    internal void Complete(long generation)
    {
        ExceptionDispatchInfo? failure;
        lock (_gate)
        {
            while (_completed < generation || _executing)
                Monitor.Wait(_gate);
            failure = _failure;
        }
        if (failure is not null)
        {
            if (!IsWorkerThread) _thread.Join();
            failure.Throw();
        }
    }

    internal void Drain()
    {
        if (!IsWorkerThread)
        {
            long generation = Volatile.Read(ref _requested);
            try
            {
                if (!IsCompleted(generation))
                    _cancel();
            }
            finally
            {
                Complete(generation);
            }
        }
    }

    private void Capture(Exception error)
    {
        lock (_gate)
            _failure ??= ExceptionDispatchInfo.Capture(error);
    }

    private void Execute()
    {
        try
        {
            while (WaitHandle.WaitAny(_signals) == 1)
            {
                long generation;
                lock (_gate)
                {
                    if (_disposing) break;
                    generation = _requested;
                    _executing = true;
                }
                try { _run(); }
                catch (Exception error) { Capture(error); }
                finally
                {
                    Volatile.Write(ref _completed, generation);
                    try { _wake(); }
                    catch (Exception error) { Capture(error); }
                    finally
                    {
                        lock (_gate)
                        {
                            _executing = false;
                            Monitor.PulseAll(_gate);
                        }
                    }
                }
                if (_failure is not null) break;
            }
        }
        catch (Exception error) { Capture(error); }
        finally
        {
            try { _wake(); }
            catch (Exception error) { Capture(error); }
            finally
            {
                lock (_gate)
                {
                    Volatile.Write(ref _completed, _requested);
                    _executing = false;
                    Monitor.PulseAll(_gate);
                }
                if (_disposeOnExit) DisposeSignals();
            }
        }
    }

    public void Dispose()
    {
        bool cancel;
        lock (_gate)
        {
            cancel = !_disposing;
            if (cancel)
            {
                _disposing = true;
                _disposeOnExit = IsWorkerThread;
                _stop.Set();
                _request.Set();
            }
        }
        try
        {
            if (cancel)
            {
                try { _cancel(); }
                finally { _wake(); }
            }
        }
        finally
        {
            if (!IsWorkerThread)
            {
                try { _thread.Join(); }
                finally { DisposeSignals(); }
            }
        }
    }

    private void DisposeSignals()
    {
        if (Interlocked.Exchange(ref _signalsDisposed, 1) != 0) return;
        try { _request.Dispose(); }
        finally { _stop.Dispose(); }
    }
}
