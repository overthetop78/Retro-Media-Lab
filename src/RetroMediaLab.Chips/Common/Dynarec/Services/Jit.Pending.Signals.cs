using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal static unsafe void AddPending(ExecutionFrame* frame, PendingExit pending)
    {
        Interlocked.Or(ref Unsafe.As<uint, int>(ref frame->Pending), unchecked((int)pending));
    }

    internal static unsafe void RemovePending(ExecutionFrame* frame, PendingExit pending)
    {
        Interlocked.And(ref Unsafe.As<uint, int>(ref frame->Pending), unchecked((int)~pending));
    }

    internal static unsafe PendingExit TakePending(ExecutionFrame* frame)
        => (PendingExit)unchecked((uint)Interlocked.Exchange(
            ref Unsafe.As<uint, int>(ref frame->Pending), 0));
}
