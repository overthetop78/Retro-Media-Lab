using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal static class ExecutionClock
    {
        internal static ulong Uncommitted(NativeContext* context)
        {
            Check(context);
            if (context->Committed > context->Executed) throw Errors.Create(ErrorCode.State);
            return context->Executed - context->Committed;
        }

        // The frontend first advances its hardware by this many CPU cycles.
        internal static void MarkCommitted(NativeContext* context, ulong cycles)
        {
            if (cycles > Uncommitted(context)) throw Errors.Create(ErrorCode.State);
            context->Committed = checked(context->Committed + cycles);
        }

        internal static void AddCycles(NativeContext* context, ulong cycles)
        {
            Check(context);
            context->Executed = checked(context->Executed + cycles);
            context->Budget = cycles >= context->Budget ? 0 : context->Budget - cycles;
            SetDeadline(context, context->Budget == 0);
        }

        // Distance is supplied by the frontend after handling observable events.
        // Its unit is the CPU-cycle unit used by the emitted IR.
        internal static void Schedule(NativeContext* context, ulong distance)
        {
            Check(context);
            ulong caller = context->Executed >= context->RunLimit
                ? 0 : context->RunLimit - context->Executed;
            context->Budget = Math.Min(caller, distance);
            SetDeadline(context, context->Budget == 0);
        }

        private static void SetDeadline(NativeContext* context, bool required)
        {
            ref int flags = ref context->PendingFlags;
            bool pending = (Volatile.Read(ref flags) & (int)Pending.Deadline) != 0;
            if (pending == required) return;
            if (required) Interlocked.Or(ref flags, (int)Pending.Deadline);
            else Interlocked.And(ref flags, ~(int)Pending.Deadline);
        }

        private static void Check(NativeContext* context)
        {
            if (context == null) throw Errors.Create(ErrorCode.Session);
        }
    }
}
