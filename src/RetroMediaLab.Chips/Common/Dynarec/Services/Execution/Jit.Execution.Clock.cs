using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe class ExecutionClock(IFrontend frontend)
    {
        private readonly bool _usesEventDeadline = frontend.UsesEventDeadline;
        private ulong _requested;
        private ulong _committed;
        internal ulong Committed => _committed;

        internal void Begin(ulong requested)
        {
            if (requested > long.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(requested));
            _requested = requested;
            _committed = 0;
        }

        internal ulong BudgetFor(ulong executed)
        {
            if (executed >= _requested)
                return 0;
            ulong remaining = _requested - executed;
            return _usesEventDeadline
                ? Math.Min(remaining, frontend.CyclesUntilEvent)
                : remaining;
        }

        internal void ProcessDueEvents()
            => frontend.AdvanceCycles(0);

        internal void BeforeCallback(ExecutionFrame* frame, uint blockCycles)
        {
            if (frame->CallbackCycles > frame->CallbackLimit || frame->CallbackLimit > blockCycles)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            frame->BlockCycles = blockCycles;
            CommitTo(CallbackTime(frame));
        }

        internal void AfterCallback(ExecutionFrame* frame, CallbackEffect effect)
        {
            effect.Validate(frame->CallbackCycles, frame->CallbackLimit);
            frame->CallbackCycles = checked(frame->CallbackCycles + effect.AdvancedBaseCycles);
            frame->DynamicCycles = checked(frame->DynamicCycles + effect.ExtraCycles);
            ulong alreadyAdvanced = effect.AdvancedBaseCycles;
            if (effect.ExtraCyclesCommitted)
                alreadyAdvanced = checked(alreadyAdvanced + effect.ExtraCycles);
            _committed = checked(_committed + alreadyAdvanced);
            CommitTo(CallbackTime(frame));
            RefreshHorizon(frame);
        }

        internal void AfterNative(ExecutionFrame* frame)
            => CommitTo(frame->ExecutedCycles);

        internal ulong AfterInterpreted(ulong before, StepResult step)
        {
            if (_committed != before)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            ulong after = checked(before + step.Cycles);
            if (step.CyclesCommitted)
                _committed = after;
            else
                CommitTo(after);
            return after;
        }

        private static ulong CallbackTime(ExecutionFrame* frame)
            => checked(frame->ExecutedCycles + frame->CallbackCycles + frame->DynamicCycles);

        private void CommitTo(ulong target)
        {
            if (target < _committed)
                throw new InvalidOperationException(IrErrors.CallbackTiming);
            ulong delta = target - _committed;
            if (delta != 0)
            {
                frontend.AdvanceCycles(delta);
                _committed = target;
            }
        }

        private void RefreshHorizon(ExecutionFrame* frame)
        {
            ulong limit = frame->ExecutedCycles >= _requested
                ? 0 : _requested - frame->ExecutedCycles;

            if (_usesEventDeadline)
            {
                ulong position = checked((ulong)frame->CallbackCycles + frame->DynamicCycles);
                ulong untilEvent = frontend.CyclesUntilEvent;
                if (untilEvent < limit && position < limit - untilEvent)
                    limit = position + untilEvent;
            }

            frame->RemainingCycles = checked((long)limit);
            ulong projected = checked((ulong)frame->BlockCycles + frame->DynamicCycles);
            bool required = projected > limit;
            bool pending = (Volatile.Read(ref frame->Pending)
                & (uint)PendingExit.Deadline) != 0;
            if (required != pending)
            {
                if (required)
                    AddPending(frame, PendingExit.Deadline);
                else
                    RemovePending(frame, PendingExit.Deadline);
            }
        }
    }
}
