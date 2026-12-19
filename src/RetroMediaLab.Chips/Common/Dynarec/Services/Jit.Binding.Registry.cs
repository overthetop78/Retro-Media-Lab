using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class BindingRegistry : IDisposable
    {
        internal void ValidateOwnershipTransfer()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_nativeActive) throw new InvalidOperationException(IrErrors.Link);
        }
        internal void TransferOwner(int thread)
        {
            foreach (BlockBinding binding in _keys.Values) binding.TransferOwner(thread);
            for (BlockBinding? binding = _retired; binding is not null; binding = binding.RetiredNext)
                binding.TransferOwner(thread);
            _ownerThread = thread;
        }

        internal long Installations { get; private set; }
        internal long Retirements { get; private set; }
        internal int Count => _keys.Count;

        private readonly object _instance;
        private int _ownerThread;
        private readonly int _maximumBindings;
        private readonly DependencyIndex _index;
        private readonly Action _signalCodeChanged;
        private readonly Action? _releaseIdle;
        private readonly Action<int>? _releaseIdleForCapacity;
        private readonly Dictionary<Key, BlockBinding> _keys = [];
        private readonly Dictionary<nint, BlockBinding> _links = [];
        private BlockBinding? _retired;
        private BlockBinding? _oldest;
        private BlockBinding? _newest;
        private bool _nativeActive;
        private bool _disposed;
        internal int RequiredHomeBytes { get; private set; }
        internal int RequiredArguments { get; private set; }

        internal BindingRegistry(object instance, int maximumBindings,
            DependencyIndex index, Action signalCodeChanged, Action? releaseIdle = null,
            Action<int>? releaseIdleForCapacity = null)
        {
            ArgumentNullException.ThrowIfNull(instance);
            ArgumentNullException.ThrowIfNull(index);
            ArgumentNullException.ThrowIfNull(signalCodeChanged);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBindings);
            if (!index.BelongsTo(instance))
                throw new ArgumentException(IrErrors.Link);
            _instance = instance;
            _ownerThread = Environment.CurrentManagedThreadId;
            _maximumBindings = maximumBindings;
            _index = index;
            _signalCodeChanged = signalCodeChanged;
            _releaseIdle = releaseIdle;
            _releaseIdleForCapacity = releaseIdleForCapacity;
        }

        internal bool TryGet(Key key, out BlockBinding? binding)
        {
            EnsureOwner();
            return _keys.TryGetValue(key, out binding);
        }

        internal bool CanInstall(Key key)
        {
            EnsureOwner();
            return !_nativeActive && !_keys.ContainsKey(key);
        }

        private void ReleaseIdleForCapacity(int bytes)
        {
            if (_releaseIdleForCapacity is not null)
                _releaseIdleForCapacity(bytes);
            else
                _releaseIdle?.Invoke();
        }

        internal bool ReclaimCapacity(int bytes)
        {
            EnsureOwner();
            if (_nativeActive)
                return false;
            if (Native.CodePool.HasCapacity(bytes))
                return true;

            ReleaseIdleForCapacity(bytes);
            while (!Native.CodePool.HasCapacity(bytes))
            {
                if (_oldest is null)
                    return false;
                Retire(_oldest);
                ReleaseIdleForCapacity(bytes);
            }
            return true;
        }

        internal CodeIdentity ResolveIdentity(nint links)
        {
            EnsureOwner();
            if (!_nativeActive || !_links.TryGetValue(links, out BlockBinding? binding))
                throw new InvalidOperationException(IrErrors.Link);
            return binding.Identity;
        }

        // Always consumes code, including refusal and exceptional exits.
        internal bool Install(ulong generation, CodeIdentity identity,
            Native.SharedCodeCache<CodeIdentity>.Lease code, out BlockBinding? binding)
        {
            ArgumentNullException.ThrowIfNull(code);
            BlockBinding? candidate = null;
            bool installed = false;
            bool tracked = false;
            binding = null;
            try
            {
                EnsureOwner();
                ArgumentNullException.ThrowIfNull(identity);
                if (!CanInstall(identity.Key))
                    return false;
                // FIFO replacement is outside native execution: no bookkeeping on
                // chained hot-path entries, and all incoming links retire normally.
                if (_keys.Count >= _maximumBindings)
                    Retire(_oldest!);
                _keys.EnsureCapacity(checked(_keys.Count + 1));
                _links.EnsureCapacity(checked(_links.Count + 1));
                candidate = new BlockBinding(_instance, _ownerThread, generation, identity, code);
                _index.Track(candidate);
                tracked = true;
                _keys.Add(candidate.Key, candidate);
                _links.Add(candidate.Links, candidate);
                RequiredHomeBytes = Math.Max(RequiredHomeBytes, identity.RequiredHomeBytes);
                RequiredArguments = Math.Max(RequiredArguments, identity.RequiredArguments);
                candidate.CachePrevious = _newest;
                if (_newest is not null)
                    _newest.CacheNext = candidate;
                else
                    _oldest = candidate;
                _newest = candidate;
                binding = candidate;
                installed = true;
                Installations++;
                return true;
            }
            finally
            {
                if (!installed)
                {
                    if (candidate is null)
                        code.Dispose();
                    else
                    {
                        try
                        {
                            _keys.Remove(candidate.Key);
                            _links.Remove(candidate.Links);
                            if (tracked)
                                _index.Untrack(candidate);
                        }
                        finally
                        {
                            candidate.Dispose();
                        }
                    }
                }
            }
        }

        internal BlockBinding? FindLinkSource(nint sourceLinks)
        {
            EnsureOwner();
            return sourceLinks != 0 &&
                _links.TryGetValue(sourceLinks, out BlockBinding? source) && !source.IsRetired
                ? source : null;
        }

        internal void LinkMiss(nint sourceLinks, int slot, BlockBinding target)
        {
            BlockBinding? source = FindLinkSource(sourceLinks);
            if (source is not null)
                LinkMiss(source, slot, target);
        }

        internal void LinkMiss(BlockBinding source, int slot, BlockBinding target)
        {
            EnsureOwner();
            if (!_nativeActive && !source.IsRetired && !target.IsRetired)
                source.LinkPolymorphic(slot, target);
        }

        internal void BeginNative()
        {
            EnsureOwner();
            if (_nativeActive)
                throw new InvalidOperationException(IrErrors.Link);
            _nativeActive = true;
        }

        internal void EndNative()
        {
            EnsureOwner();
            if (!_nativeActive)
                throw new InvalidOperationException(IrErrors.Link);
            _nativeActive = false;
            ReleaseRetired();
        }

        internal void Retire(BlockBinding binding)
        {
            EnsureOwner();
            if (!binding.BelongsTo(_instance))
                throw new InvalidOperationException(IrErrors.Link);
            if (binding.AwaitingRelease)
                return;
            Retirements++;
            binding.Retire();
            _index.Untrack(binding);
            if (_keys.TryGetValue(binding.Key, out BlockBinding? installed) &&
                ReferenceEquals(installed, binding))
            {
                _keys.Remove(binding.Key);
                if (binding.CachePrevious is { } previous)
                    previous.CacheNext = binding.CacheNext;
                else
                    _oldest = binding.CacheNext;
                if (binding.CacheNext is { } next)
                    next.CachePrevious = binding.CachePrevious;
                else
                    _newest = binding.CachePrevious;
                binding.CachePrevious = null;
                binding.CacheNext = null;
            }
            binding.AwaitingRelease = true;
            binding.RetiredNext = _retired;
            _retired = binding;
            if (_nativeActive)
                _signalCodeChanged();
            else
                ReleaseRetired();
        }

        internal void RetireAll()
        {
            EnsureOwner();
            while (_keys.Count != 0)
            {
                BlockBinding? first = null;
                foreach (BlockBinding binding in _keys.Values)
                {
                    first = binding;
                    break;
                }
                Retire(first!);
            }
        }

        private void ReleaseRetired()
        {
            ExceptionDispatchInfo? error = null;
            while (_retired is BlockBinding binding)
            {
                _retired = binding.RetiredNext;
                binding.RetiredNext = null;
                try
                {
                    _links.Remove(binding.Links);
                    binding.Dispose();
                }
                catch (Exception exception)
                {
                    error ??= ExceptionDispatchInfo.Capture(exception);
                }
            }
            error?.Throw();
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.Link);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            EnsureOwner();
            if (_nativeActive)
                throw new InvalidOperationException(IrErrors.Link);
            try
            {
                RetireAll();
            }
            finally
            {
                try
                {
                    ReleaseRetired();
                }
                finally
                {
                    _disposed = true;
                }
            }
        }
    }
}
