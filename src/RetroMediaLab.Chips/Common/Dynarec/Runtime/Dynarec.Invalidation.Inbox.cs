using System;
using System.Collections.Generic;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class InvalidationInbox
    {
        private readonly record struct Range(ulong Space, ulong Address, ulong Bytes);
        private readonly object _gate = new();
        private readonly Queue<Range> _ranges = new();
        private readonly NativeRuntime _runtime;
        private readonly ExecutionStorage _execution;
        private int _pending;
        private bool _closed;

        internal InvalidationInbox(NativeRuntime runtime, ExecutionStorage execution)
            => (_runtime, _execution) = (runtime, execution);

        internal void Post(ulong space, ulong address, ulong bytes)
        {
            if (bytes != 0 && address > ulong.MaxValue - (bytes - 1))
                throw Errors.Create(ErrorCode.Code);
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_closed, this);
                if (bytes == 0) return;
                _ranges.Enqueue(new(space, address, bytes));
                Volatile.Write(ref _pending, _ranges.Count);
                // Close() shares this lock and precedes disposal of ExecutionStorage.
                _execution.Signal(Pending.Invalidated);
            }
        }

        // Called only by the runtime owner, outside native execution.
        internal void Drain()
        {
            if (Volatile.Read(ref _pending) == 0) return;
            while (true)
            {
                Range range;
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_closed, this);
                    if (_ranges.Count == 0) return;
                    range = _ranges.Peek();
                }
                _runtime.Invalidate(range.Space, range.Address, range.Bytes);
                lock (_gate)
                {
                    _ranges.Dequeue();
                    Volatile.Write(ref _pending, _ranges.Count);
                }
            }
        }

        internal void Close()
        {
            lock (_gate)
            {
                if (_closed) return;
                _closed = true;
                _ranges.Clear();
                Volatile.Write(ref _pending, 0);
            }
        }
    }
}
