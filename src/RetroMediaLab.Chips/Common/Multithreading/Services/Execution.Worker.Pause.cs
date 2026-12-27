using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionWorker
{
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
}
