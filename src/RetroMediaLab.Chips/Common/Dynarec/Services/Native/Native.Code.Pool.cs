namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class CodePool
    {
        private static readonly object Gate = new();
        private static int _capacity = MappingConstants.DefaultArenaBytes;
        private static CodeMapping? _mapping;
        private static RegionAllocator? _allocator;
        private static int _active;

        internal sealed class CapacityException(int requestedBytes)
            : OutOfMemoryException(MappingErrors.Full)
        {
            internal int RequestedBytes { get; } = requestedBytes;
        }

        internal static bool HasCapacity(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            int aligned = checked((bytes + MappingConstants.CodeAlignment - 1)
                & -MappingConstants.CodeAlignment);
            PendingReleases.Drain();
            lock (Gate)
                return _allocator?.CanAllocate(aligned) ?? aligned <= _capacity;
        }

        internal static void Configure(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            int page = Environment.SystemPageSize;
            int aligned = checked((capacity + page - 1) / page * page);
            lock (Gate)
            {
                if (_active != 0) throw new InvalidOperationException(MappingErrors.PoolBusy);
                _capacity = aligned;
            }
        }

        internal static Allocation Allocate(int bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
            int aligned = checked((bytes + MappingConstants.CodeAlignment - 1)
                & -MappingConstants.CodeAlignment);
            PendingReleases.Drain();
            lock (Gate)
            {
                if (_mapping is null)
                {
                    var allocator = new RegionAllocator(_capacity);
                    var mapping = CodeMapping.Create(_capacity);
                    _allocator = allocator;
                    _mapping = mapping;
                }
                int offset = _allocator!.Allocate(aligned);
                if (offset < 0)
                {
                    if (_active == 0) CloseMapping();
                    throw new CapacityException(aligned);
                }
                try
                {
                    var allocation = new Allocation(_mapping, offset, bytes, aligned);
                    _active = checked(_active + 1);
                    return allocation;
                }
                catch
                {
                    _allocator.Free(offset, aligned);
                    if (_active == 0) CloseMapping();
                    throw;
                }
            }
        }

        private static void Return(CodeMapping mapping, int offset, int reserved)
        {
            lock (Gate)
            {
                if (!ReferenceEquals(mapping, _mapping) || _active <= 0)
                    throw new InvalidOperationException(MappingErrors.Allocation);
                _allocator!.Free(offset, reserved);
                if (--_active == 0) CloseMapping();
            }
        }

        private static void CloseMapping()
        {
            CodeMapping? mapping = _mapping;
            _mapping = null;
            _allocator = null;
            mapping?.Dispose();
        }

        internal sealed class Allocation : IDisposable
        {
            private readonly object _gate = new();
            private readonly CodeMapping _mapping;
            private readonly int _offset;
            private readonly int _reserved;
            private bool _published;
            private bool _disposed;
            internal int Length { get; }
            internal nint Address
            {
                get
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    return _mapping.ExecutableAddress + _offset;
                }
            }

            internal Allocation(CodeMapping mapping, int offset, int length, int reserved)
            {
                _mapping = mapping;
                _offset = offset;
                Length = length;
                _reserved = reserved;
            }

            internal void Publish(ReadOnlySpan<byte> finalCode)
            {
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    if (_published) throw new InvalidOperationException(MappingErrors.Published);
                    if (finalCode.Length != Length) throw new ArgumentException(MappingErrors.Allocation);
                    _mapping.Write(_offset, finalCode);
                    _published = true;
                }
            }

            public void Dispose()
            {
                lock (_gate)
                {
                    if (_disposed) return;
                    _disposed = true;
                    Return(_mapping, _offset, _reserved);
                }
            }
        }
    }
}
