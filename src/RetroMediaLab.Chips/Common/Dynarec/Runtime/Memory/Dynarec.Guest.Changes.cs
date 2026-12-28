using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class GuestMemory
    {
#if RML_DYNAREC_COUNTERS
        internal ulong WriteNotifications { get; private set; }
        internal ulong ChangeNotifications { get; private set; }
        internal ulong ObserverNotifications { get; private set; }
#endif
        internal IDisposable Subscribe(ICodeInvalidationTarget target)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(target);
            var weak = new WeakReference<ICodeInvalidationTarget>(target);
            var subscription = new ChangeSubscription(this, weak);
            _observers.Add(weak);
            return subscription;
        }

        private void NotifyChanged(ulong space, ulong address, ulong bytes)
        {
#if RML_DYNAREC_COUNTERS
            ChangeNotifications++;
#endif
            Exception? first = null;
            for (int i = 0; i < _observers.Count; i++)
            {
                if (!_observers[i].TryGetTarget(out ICodeInvalidationTarget? target))
                {
                    _observers.RemoveAt(i--);
                    continue;
                }
#if RML_DYNAREC_COUNTERS
                ObserverNotifications++;
#endif
                try { target.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
            }
            if (first is not null) throw Errors.Wrap(first);
        }

        private sealed class ChangeSubscription(GuestMemory owner,
            WeakReference<ICodeInvalidationTarget> target) : IDisposable
        {
            private GuestMemory? _owner = owner;
            public void Dispose()
            {
                GuestMemory? current = _owner;
                if (current is null) return;
                if (current._thread != Environment.CurrentManagedThreadId)
                    throw Errors.Create(ErrorCode.Session);
                current._observers.Remove(target);
                _owner = null;
            }
        }

        private void Signal()
        {
            if (_execution.IsExecuting) _execution.Signal(Pending.Invalidated);
            for (int i = 0; i < _executions.Count; i++)
                if (_executions[i].TryGetTarget(out ExecutionLease? lease)) lease.Signal();
                else _executions.RemoveAt(i--);
        }
    }
}
