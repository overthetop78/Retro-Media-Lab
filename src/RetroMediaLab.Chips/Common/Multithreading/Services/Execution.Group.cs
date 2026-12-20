using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed class ExecutionGroup : IDisposable
{
    private readonly object _gate = new();
    private readonly HashSet<Registration> _members = [];
    private int _active;
    private bool _exclusive;
    private int _exclusiveThreadId;
    private bool _disposed;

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

    public sealed class Registration : IDisposable
    {
        private ExecutionGroup? _group;
        private bool _closing;
        internal readonly IExecutionParticipant Participant;
        internal readonly int OwnerThreadId = Environment.CurrentManagedThreadId;
        internal bool Active;
        internal int SignalReferences;
        internal int SignalThreadId;

        internal Registration(ExecutionGroup group, IExecutionParticipant participant)
            => (_group, Participant) = (group, participant);

        public Session Enter(CancellationToken cancellationToken = default)
        {
            ExecutionGroup group = _group
                ?? throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            if (OwnerThreadId != Environment.CurrentManagedThreadId)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            OwnerCommandScope.RejectExecution();
            CancellationTokenRegistration cancellation = default;
            bool entered = false;
            try
            {
                lock (group._gate)
                {
                    ObjectDisposedException.ThrowIf(group._disposed, group);
                    if (_group != group || _closing || Active)
                        throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                    if (group._exclusiveThreadId == OwnerThreadId)
                        throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
                    if (group._exclusive && cancellationToken.CanBeCanceled)
                        cancellation = cancellationToken.UnsafeRegister(static state =>
                        {
                            var target = (ExecutionGroup)state!;
                            lock (target._gate) Monitor.PulseAll(target._gate);
                        }, group);
                    while (group._exclusive)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        foreach (Registration member in group._members)
                            if (member.Active && member.OwnerThreadId == OwnerThreadId)
                                throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
                        Monitor.Wait(group._gate);
                        ObjectDisposedException.ThrowIf(group._disposed, group);
                        if (_group != group || _closing)
                            throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                    }
                    cancellationToken.ThrowIfCancellationRequested();
                    int active = checked(group._active + 1);
                    Active = true;
                    group._active = active;
                    entered = true;
                    return new Session(this);
                }
            }
            finally
            {
                // Dispose can wait for a callback taking group._gate.
                // It must therefore run after releasing that gate.
                try { cancellation.Dispose(); }
                catch
                {
                    if (entered) Leave();
                    throw;
                }
            }
        }

        internal void Leave()
        {
            ExecutionGroup group = _group
                ?? throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            lock (group._gate)
            {
                if (!Active || OwnerThreadId != Environment.CurrentManagedThreadId)
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                Active = false;
                group._active--;
                Monitor.PulseAll(group._gate);
            }
        }

        public void Dispose()
        {
            ExecutionGroup? group = _group;
            if (group is null) return;
            lock (group._gate)
            {
                if (_group is null) return;
                if (Active)
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
                if (SignalReferences != 0 && SignalThreadId == Environment.CurrentManagedThreadId)
                    throw MultithreadingErrors.Create(MultithreadingErrorCode.ExclusiveReentry);
                _closing = true;
                while (SignalReferences != 0) Monitor.Wait(group._gate);
                if (_group is null) return;
                group._members.Remove(this);
                _group = null;
            }
        }
    }

    public ref struct Session
    {
        private Registration? _registration;
        internal Session(Registration registration) => _registration = registration;
        public void Dispose()
        {
            Registration? registration = _registration;
            if (registration is null) return;
            registration.Leave();
            _registration = null;
        }
    }
}
