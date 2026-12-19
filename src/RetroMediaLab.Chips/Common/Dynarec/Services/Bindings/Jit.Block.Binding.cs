namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class BlockBinding : IDisposable
    {
        internal void TransferOwner(int thread) => _ownerThread = thread;

        private readonly record struct Incoming(BlockBinding Source, int Slot);
        private readonly object _instance;
        private readonly Key _key;
        private int _ownerThread;
        private readonly LinkMemory _links;
        private readonly Native.SharedCodeCache<CodeIdentity>.Lease _code;
        private readonly BlockBinding?[] _targets = new BlockBinding?[LinkConstants.StorageCount];
        private readonly HashSet<Incoming> _incoming = [];
        private readonly int[] _nextWay = new int[LinkConstants.Count];
        private bool _retired;
        private bool _disposed;

        internal CodeIdentity Identity { get; }
        internal Key Key => _key;
        internal ulong Generation { get; }
        internal Dependency[] Dependencies { get; }
        internal BlockBinding? RetiredNext { get; set; }
        internal BlockBinding? CachePrevious { get; set; }
        internal BlockBinding? CacheNext { get; set; }
        internal bool AwaitingRelease { get; set; }
        internal bool IsRetired => _retired;
        internal bool BelongsTo(object instance) => ReferenceEquals(_instance, instance);
        internal nint Links => _links.Pointer;
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(_retired || _disposed, this);
                return _code.Address;
            }
        }

        // The caller transfers the code lease only after this constructor succeeds.
        internal BlockBinding(object instance, int ownerThread, ulong generation,
            CodeIdentity identity, Native.SharedCodeCache<CodeIdentity>.Lease code)
        {
            ArgumentNullException.ThrowIfNull(instance);
            ArgumentNullException.ThrowIfNull(identity);
            ArgumentNullException.ThrowIfNull(code);
            if (ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
            _instance = instance;
            _ownerThread = ownerThread;
            Generation = generation;
            _key = identity.Key;
            Identity = code.Key;
            if (!Identity.Equals(identity))
                throw new ArgumentException(IrErrors.Link);
            Dependencies = Identity.CopyDependencies();
            _links = new LinkMemory();
            _code = code;
        }

        internal void LinkTo(int slot, BlockBinding target)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(target);
            CheckSlot(slot);
            ObjectDisposedException.ThrowIf(_retired || target._retired || target._disposed, this);
            if (!ReferenceEquals(_instance, target._instance) || _ownerThread != target._ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
            if (ReferenceEquals(_targets[slot], target))
                return;

            Unlink(slot);
            var incoming = new Incoming(this, slot);
            target._incoming.Add(incoming);
            try
            {
                _targets[slot] = target;
                _links.Publish(slot, target.Key, target.Address, target.Links);
            }
            catch
            {
                _targets[slot] = null;
                target._incoming.Remove(incoming);
                _links.Clear(slot);
                throw;
            }
        }

        internal void LinkPolymorphic(int slot, BlockBinding target)
        {
            EnsureOwner();
            if ((uint)slot >= LinkConstants.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            int empty = -1;
            for (int way = 0; way < LinkConstants.Ways; way++)
            {
                int index = slot + way * LinkConstants.Count;
                if (ReferenceEquals(_targets[index], target))
                    return;
                if (_targets[index] is null && empty < 0)
                    empty = index;
            }
            if (empty < 0)
            {
                empty = slot + _nextWay[slot] * LinkConstants.Count;
                _nextWay[slot] = (_nextWay[slot] + 1) % LinkConstants.Ways;
            }
            LinkTo(empty, target);
        }

        internal void Unlink(int slot)
        {
            EnsureOwner();
            CheckSlot(slot);
            _links.Clear(slot);
            BlockBinding? old = _targets[slot];
            _targets[slot] = null;
            if (old is not null)
                old._incoming.Remove(new Incoming(this, slot));
        }

        internal void Retire()
        {
            EnsureOwner();
            if (_retired)
                return;
            _retired = true;
            while (_incoming.Count != 0)
            {
                Incoming first = default;
                foreach (Incoming incoming in _incoming)
                {
                    first = incoming;
                    break;
                }
                first.Source.Unlink(first.Slot);
            }
            for (int slot = 0; slot < LinkConstants.StorageCount; slot++)
                Unlink(slot);
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
        }

        private static void CheckSlot(int slot)
        {
            if ((uint)slot >= LinkConstants.StorageCount)
                throw new ArgumentOutOfRangeException(nameof(slot));
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            Retire();
            _disposed = true;
            try
            {
                _links.Dispose();
            }
            finally
            {
                _code.Dispose();
            }
        }
    }
}
