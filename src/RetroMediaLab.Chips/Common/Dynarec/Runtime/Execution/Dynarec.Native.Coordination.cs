using System;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            CountInvalidation();
            InvalidateDomains(space, address, bytes);
        }

        void ICodeInvalidationTarget.Invalidate(ulong space, ulong address, ulong bytes)
            => InvalidateDomains(space, address, bytes);

        private void InvalidateDomains(ulong space, ulong address, ulong bytes)
        {
            Exception? first = null;
            foreach (BindingDomain domain in _domains.Values)
            {
                try { domain.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
                if (!domain.IsEmpty) continue;
                // The native frame still has the table address until it returns.
                if (_running || _execution.IsExecuting) _emptyDomainsPending = true;
                else
                    try { ReleaseDomain(domain); }
                    catch (Exception error) { first ??= error; }
            }
            if (first is not null) throw Errors.Wrap(first);
        }

        void IExecutionParticipant.RequestExit() => _execution.Signal(Pending.Invalidated);

        internal void Signal(Pending pending) => _execution.Signal(pending);

        private bool TryEnterGroup(CancellationToken cancellationToken,
            out ExecutionGroup.Session session)
        {
            session = default;
            if (cancellationToken.IsCancellationRequested) return false;
            try
            {
                if (_groupRegistration is { } registration)
                    session = registration.Enter(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            if (!cancellationToken.IsCancellationRequested) return true;
            session.Dispose();
            session = default;
            return false;
        }

        private static ExitReason Reason(Pending pending)
            => (pending & Pending.Stop) != 0 ? ExitReason.Stop
                : (pending & Pending.Interrupt) != 0 ? ExitReason.Interrupt
                : (pending & Pending.Invalidated) != 0 ? ExitReason.Invalidated
                : (pending & Pending.Deadline) != 0 ? ExitReason.Budget : ExitReason.Pending;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }
    }
}
