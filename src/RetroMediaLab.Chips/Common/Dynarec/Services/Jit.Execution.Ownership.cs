namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        internal bool HasBinding(Key key)
        {
            EnsureOwner();
            return _bindings.TryGet(key, out _);
        }

        // Precondition: the frontend owner holds its exclusive CPU/lifetime lease.
        // This is a cold hand-off, not a way to enter an engine concurrently.
        internal void TransferOwnership()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running || _runningFrame != null)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            int thread = Environment.CurrentManagedThreadId;
            if (_ownerThread == thread) return;

            // Validate every participant before changing any owner identity.
            _compilations.ValidateOwnershipTransfer();
            _dependencies.ValidateOwnershipTransfer();
            _memory.ValidateOwnershipTransfer();
            _memoryContext.ValidateOwnershipTransfer();
            _callbacks.ValidateOwnershipTransfer();
            _bindings.ValidateOwnershipTransfer();

            _compilations.TransferOwner(thread);
            _dependencies.TransferOwner(thread);
            _memory.TransferOwner(thread);
            _memoryContext.TransferOwner(thread);
            _callbacks.TransferOwner(thread);
            _bindings.TransferOwner(thread);
            _ownerThread = thread;
        }
    }
}
