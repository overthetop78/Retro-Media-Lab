namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class MemoryContext
    {
        internal void ValidateOwnershipTransfer()
            => ObjectDisposedException.ThrowIf(_kernel is null, this);
        internal void TransferOwner(int thread) => _ownerThread = thread;

        private int _ownerThread;
        private NativeMemoryKernel? _kernel;
        private Action<BlockBinding>? _retire;

        internal MemoryContext(NativeMemoryKernel kernel, Action<BlockBinding> retire)
        {
            ArgumentNullException.ThrowIfNull(kernel);
            ArgumentNullException.ThrowIfNull(retire);
            _ownerThread = Environment.CurrentManagedThreadId;
            _kernel = kernel;
            _retire = retire;
        }

        internal ReadOnlySpan<MemoryLayout> Layouts => Kernel.Layouts;

        internal void Map(ulong space, ulong address, FastPage page)
        {
            NativeMemoryKernel kernel = Kernel;
            kernel.Map(space, address, page, _retire!);
        }

        internal void Unmap(ulong space, ulong address)
        {
            NativeMemoryKernel kernel = Kernel;
            kernel.Unmap(space, address, _retire!);
        }

        internal void BeforePhysicalWrite(Dependency physical)
        {
            NativeMemoryKernel kernel = Kernel;
            kernel.BeforePhysicalWrite(physical, _retire!);
        }

        internal void Detach()
        {
            EnsureOwner();
            _retire = null;
            _kernel = null;
        }

        private NativeMemoryKernel Kernel
        {
            get
            {
                EnsureOwner();
                return _kernel ?? throw new ObjectDisposedException(nameof(MemoryContext));
            }
        }

        private void EnsureOwner()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
        }
    }
}
