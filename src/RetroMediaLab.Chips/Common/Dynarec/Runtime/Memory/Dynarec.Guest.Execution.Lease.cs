using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class GuestMemory
    {
        internal ExecutionLease RegisterExecution(ExecutionStorage execution)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(execution);
            if (execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            var lease = new ExecutionLease(this, execution);
            _executions.Add(lease.Weak);
            return lease;
        }

        internal sealed class ExecutionLease : IDisposable
        {
            private GuestMemory? _owner;
            private readonly ExecutionStorage _execution;
            private bool _active;
            internal WeakReference<ExecutionLease> Weak { get; }
            internal ExecutionLease(GuestMemory owner, ExecutionStorage execution)
            { _owner = owner; _execution = execution; Weak = new(this); }
            internal void Enter()
            {
                GuestMemory owner = _owner ?? throw Errors.Create(ErrorCode.Session);
                owner.EnsureOwner();
                if (_active) throw Errors.Create(ErrorCode.Session);
                owner._activeExecutions = checked(owner._activeExecutions + 1);
                _active = true;
            }
            internal void Leave()
            {
                GuestMemory owner = _owner ?? throw Errors.Create(ErrorCode.Session);
                owner.EnsureOwner();
                if (!_active) throw Errors.Create(ErrorCode.Session);
                _active = false; owner._activeExecutions--;
            }
            internal void Signal()
            {
                if (_active && _execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            }
            public void Dispose()
            {
                GuestMemory? owner = _owner;
                if (owner is null) return;
                if (owner._thread != Environment.CurrentManagedThreadId || _active)
                    throw Errors.Create(ErrorCode.Session);
                owner._executions.Remove(Weak); _owner = null;
            }
        }
    }
}
