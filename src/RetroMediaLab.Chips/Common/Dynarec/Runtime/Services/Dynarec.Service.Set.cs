using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ServiceSet : IDisposable
    {
        internal ServiceSet(ReadOnlySpan<ServiceDefinition> definitions)
        {
            _definitions = definitions.ToArray();
            _lifetimes.EnsureCapacity(_definitions.Length);
            try
            {
                for (int i = 0; i < _definitions.Length; i++)
                {
                    ServiceDefinition definition = _definitions[i];
                    if (definition is null || definition.Id != i)
                        throw Errors.Create(ErrorCode.Service);
                    if (definition.Lifetime is not { } lifetime) continue;
                    bool acquired = false;
                    try
                    {
                        lifetime.DangerousAddRef(ref acquired);
                        _lifetimes.Add(lifetime);
                        acquired = false;
                    }
                    finally { if (acquired) lifetime.DangerousRelease(); }
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // A cache entry retains this lease while its code can call a service.
        internal ServiceLease Retain()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int references = checked(_references + 1);
                var lease = new ServiceLease(this);
                _references = references;
                return lease;
            }
        }

        internal ServiceDefinition Get(int id)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                if ((uint)id >= (uint)_definitions.Length)
                    throw Errors.Create(ErrorCode.Service);
                return _definitions[id];
            }
        }

        internal int Count
        {
            get
            {
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_references == 0, this);
                    return _definitions.Length;
                }
            }
        }
    }
}
