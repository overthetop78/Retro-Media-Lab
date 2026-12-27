using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class ExecutionStorage
    {
        internal ref struct Session
        {
            private ExecutionStorage? _owner;
            private readonly ulong _epoch;
            private readonly NativeContext* _pointer;

            internal Session(ExecutionStorage owner, NativeContext* pointer, ulong epoch)
            {
                _owner = owner;
                _pointer = pointer;
                _epoch = epoch;
            }

            internal NativeContext* Pointer
            {
                get
                {
                    ExecutionStorage owner = _owner ??
                        throw new ObjectDisposedException(nameof(Session));
                    if (!owner._active || owner._epoch != _epoch)
                        throw new ObjectDisposedException(nameof(Session));
                    return _pointer;
                }
            }

            public void Dispose()
            {
                ExecutionStorage? owner = _owner;
                _owner = null;
                owner?.Leave(_epoch);
            }
        }
    }
}
