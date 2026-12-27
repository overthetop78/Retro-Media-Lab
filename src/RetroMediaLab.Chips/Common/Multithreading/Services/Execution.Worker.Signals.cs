using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionWorker
{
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
}
