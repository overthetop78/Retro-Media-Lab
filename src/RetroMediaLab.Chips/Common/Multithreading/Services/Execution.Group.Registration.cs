using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionGroup
{
    public sealed class Registration : IDisposable
    {
        private ExecutionGroup? _group;
        private bool _closing;
        private ulong _epoch;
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
            ulong enteredEpoch = 0;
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
                    ulong epoch = checked(_epoch + 1);
                    Active = true;
                    _epoch = epoch;
                    group._active = active;
                    enteredEpoch = epoch;
                    return new Session(this, epoch);
                }
            }
            finally
            {
                // Dispose can wait for a callback taking group._gate.
                // It must therefore run after releasing that gate.
                try { cancellation.Dispose(); }
                catch
                {
                    if (enteredEpoch != 0) Leave(enteredEpoch);
                    throw;
                }
            }
        }

        internal void Leave(ulong epoch)
        {
            if (OwnerThreadId != Environment.CurrentManagedThreadId)
                throw MultithreadingErrors.Create(MultithreadingErrorCode.Session);
            ExecutionGroup? group = _group;
            if (group is null) return;
            lock (group._gate)
            {
                if (!Active || _epoch != epoch) return;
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
}
