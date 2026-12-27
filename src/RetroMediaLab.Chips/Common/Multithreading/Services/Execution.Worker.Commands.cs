using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionWorker
{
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
}
