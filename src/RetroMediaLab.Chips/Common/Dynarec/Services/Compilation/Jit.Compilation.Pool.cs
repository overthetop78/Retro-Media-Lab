namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal static class CompilationPool
    {
        private static readonly object Gate = new();
        private static Holder? _current;

        internal sealed class Holder(CompilationService service)
        {
            internal readonly CompilationService Service = service;
            internal int Users;
        }

        internal sealed class Lease : IDisposable
        {
            private Holder? _holder;
            internal Lease(Holder holder) => _holder = holder;
            internal CompilationService Service => Volatile.Read(ref _holder)?.Service
                ?? throw new ObjectDisposedException(nameof(Lease));
            public void Dispose()
            {
                Holder? holder = Interlocked.Exchange(ref _holder, null);
                if (holder is not null)
                    Release(holder);
            }
        }

        internal static Lease Acquire()
        {
            lock (Gate)
            {
                Holder? holder = _current;
                if (holder is null)
                {
                    var service = new CompilationService(CompilationPolicy.ConcurrentCompilers);
                    try
                    {
                        holder = new Holder(service);
                        var firstLease = new Lease(holder);
                        holder.Users = 1;
                        _current = holder;
                        return firstLease;
                    }
                    catch
                    {
                        service.Dispose();
                        throw;
                    }
                }
                var lease = new Lease(holder);
                holder.Users = checked(holder.Users + 1);
                return lease;
            }
        }

        private static void Release(Holder holder)
        {
            bool last;
            lock (Gate)
            {
                if (holder.Users <= 0 || !ReferenceEquals(_current, holder))
                    throw new InvalidOperationException(IrErrors.Compilation);
                last = --holder.Users == 0;
                if (last)
                    _current = null;
            }
            if (last)
                holder.Service.Dispose();
        }
    }
}
