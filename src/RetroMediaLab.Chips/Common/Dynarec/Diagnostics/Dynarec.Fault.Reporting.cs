using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private sealed class FaultSink : IDisposable
    {
        private nint _handle;
        private Exception? _error;
        internal FaultSink() => _handle = GCHandle.ToIntPtr(GCHandle.Alloc(this));
        internal nint Address => _handle;
        internal void Capture(Exception error) => Interlocked.CompareExchange(ref _error, error, null);
        internal Exception? Take() => Interlocked.Exchange(ref _error, null);
        public void Dispose()
        {
            nint handle = Interlocked.Exchange(ref _handle, 0);
            if (handle != 0) GCHandle.FromIntPtr(handle).Free();
        }
    }

    // Called only from the catch of a typed managed helper. Never throw across
    // the unmanaged call boundary, including while recording the original error.
    internal static unsafe void ReportFault(NativeContext* context, Exception error)
    {
        if (context == null) return;
        try
        {
            if (context->FaultOwner != 0 &&
                GCHandle.FromIntPtr(context->FaultOwner).Target is FaultSink sink)
                sink.Capture(error);
        }
        catch { }
        finally { context->Reason = ExitReason.Fault; }
    }
}
