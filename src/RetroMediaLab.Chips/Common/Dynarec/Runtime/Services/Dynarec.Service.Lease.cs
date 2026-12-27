using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ServiceSet
    {
        internal sealed class ServiceLease : IDisposable
        {
            private ServiceSet? _owner;
            internal ServiceLease(ServiceSet owner) => _owner = owner;
            ~ServiceLease() { try { ReleaseOnce(); } catch { } }
            public void Dispose() { ReleaseOnce(); GC.SuppressFinalize(this); }
            private void ReleaseOnce() => Interlocked.Exchange(ref _owner, null)?.Release();
        }
    }
}
