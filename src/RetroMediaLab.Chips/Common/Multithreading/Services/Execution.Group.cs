using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionGroup : IDisposable
{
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
}
