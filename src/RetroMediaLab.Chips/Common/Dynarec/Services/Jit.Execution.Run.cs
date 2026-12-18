using System.Diagnostics;
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        internal ExecutionResult Run(ulong requestedCycles)
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            if (requestedCycles > long.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(requestedCycles));
            _running = true;
            var timing = _timing;
            long runStart = timing is null ? 0 : Stopwatch.GetTimestamp();
            ulong executed = 0;
            nint missedLinks = 0;
            int missedSlot = 0;
            ExecutionFrame* stable = (ExecutionFrame*)_frames.DangerousGetHandle();
            _clock.Begin(requestedCycles);
            try
            {
                while (executed < requestedCycles)
                {
                    _compilations.Pump(_publishCompilation);
                    PendingExit pending = TakePending(stable);
                    if ((pending & PendingExit.Stop) != 0)
                    {
                        AddPending(stable, pending & ~PendingExit.Stop);
                        return new ExecutionResult(executed, Exit.Stopped);
                    }
                    if ((pending & PendingExit.Interrupt) != 0)
                    {
                        StepResult interrupt = _frontend.HandleInterrupts();
                        executed = _clock.AfterInterpreted(executed, interrupt);
                        if (interrupt.Reason is Exit.Halt or Exit.Stopped or Exit.Fault)
                            return new ExecutionResult(executed, interrupt.Reason);
                        if (executed >= requestedCycles)
                            break;
                    }
                    ulong horizon = _clock.BudgetFor(executed);
                    if (horizon == 0)
                    {
                        _clock.ProcessDueEvents();
                        horizon = _clock.BudgetFor(executed);
                        if (horizon == 0)
                            return new ExecutionResult(executed, Exit.Budget);
                    }
                    Key key = _frontend.GetKey();
                    bool hasBinding = _bindings.TryGet(key, out BlockBinding? binding);
                    if (hasBinding && !_nativeBlocked && AcquireEntry())
                    {
                        if (missedLinks != 0)
                            _bindings.LinkMiss(missedLinks, missedSlot, binding!);
                        ulong before = executed;
                        ExecutionResult result = RunNative(binding!, executed, horizon,
                            out missedLinks, out missedSlot);
                        executed = result.Cycles;
                        switch (result.Reason)
                        {
                            case Exit.Dispatch:
                            case Exit.CodeChanged:
                                continue;
                            case Exit.Interrupt:
                                // A native Guard may request this exit without a callback signal.
                                AddPending(stable, PendingExit.Interrupt);
                                continue;
                            case Exit.Budget:
                                if (executed >= requestedCycles)
                                    return result;
                                if (executed != before || _clock.BudgetFor(executed) == 0)
                                    continue;
                                break;
                            case Exit.Fault:
                                StepResult fault = _frontend.HandleFault();
                                executed = _clock.AfterInterpreted(executed, fault);
                                if (fault.Reason is Exit.Halt or Exit.Stopped or Exit.Fault)
                                    return new ExecutionResult(executed, fault.Reason);
                                continue;
                            case Exit.Interpret:
                                break;
                            case Exit.Halt:
                                return result;
                            case Exit.Stopped:
                                RemovePending(stable, PendingExit.Stop);
                                return result;
                            default:
                                throw new InvalidOperationException(IrErrors.Type);
                        }
                    }
                    else if (!hasBinding)
                        ObserveForCompilation(key);

                    missedLinks = 0;
                    StepResult step = _frontend.InterpretInstruction();
                    if (step.Cycles == 0 && step.Reason is not (Exit.Halt or Exit.Stopped or Exit.Fault)
                        && (step.Reason != Exit.Dispatch || _frontend.GetKey() == key))
                    {
                        throw new InvalidOperationException(IrErrors.Progress);
                    }
                    executed = _clock.AfterInterpreted(executed, step);
                    if (step.Reason is Exit.Halt or Exit.Stopped or Exit.Fault)
                        return new ExecutionResult(executed, step.Reason);
                }
                return new ExecutionResult(executed, Exit.Budget);
            }
            finally
            {
                if (timing is not null)
                    timing.Total += Stopwatch.GetTimestamp() - runStart;
                _running = false;
                GC.KeepAlive(this);
            }
        }

        private uint _entryRetryRemaining;

        private bool AcquireEntry()
        {
            if (_entryRetryRemaining != 0)
            {
                _entryRetryRemaining--;
                return false;
            }
            if (_entry is not null)
                return true;
            try
            {
                _entry = _entries.Acquire(_target);
                return true;
            }
            catch (Exception exception) when (Native.TryClassifyUnavailable(exception, out _))
            {
                Native.TryClassifyUnavailable(exception, out Native.Availability unavailable);
                LastNativeUnavailability = unavailable;
                _nativeBlocked = !unavailable.Retryable;
                _entryRetryRemaining = _policy.RetryDispatches;
                return false;
            }
        }

        private ExecutionResult RunNative(BlockBinding binding, ulong executed, ulong horizon,
            out nint missedLinks, out int missedSlot)
        {
            missedLinks = 0;
            missedSlot = 0;
            using FrameMemory.Lease lease = _frames.Acquire(
                _bindings.RequiredHomeBytes, _bindings.RequiredArguments);
            ExecutionFrame* frame = lease.Pointer;
            bool memoryReference = false;
            bool callbacksEntered = false;
            bool bindingsEntered = false;
            try
            {
                _memory.DangerousAddRef(ref memoryReference);
                frame->State = (void*)_frontend.StatePointer;
                frame->StateBytes = checked((nuint)_frontend.StateBytes);
                frame->MemorySpaces = _memory.RootTable;
                frame->MemorySpaceCount = checked((nuint)_memory.Layouts.Length);
                frame->Entry = binding.Address;
                frame->CurrentLinks = binding.Links;
                frame->MissLinks = 0;
                frame->MissSlot = 0;
                frame->Pc = binding.Key.Pc;
                frame->Mode = binding.Key.Mode;
                frame->Variant = binding.Key.Variant;
                frame->ExecutedCycles = executed;
                frame->RemainingCycles = checked((long)horizon);
                frame->Reason = Exit.Dispatch;
                FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
                ValidateFloatingEnvironment(_target, environment);
                WriteFloatingEnvironment(frame, environment);
                _callbacks.Enter(frame);
                callbacksEntered = true;
                _bindings.BeginNative();
                bindingsEntered = true;
                _runningFrame = frame;
                var enter = (delegate* unmanaged[Cdecl]<ExecutionFrame*, void>)_entry!.Address;
                var timing = _timing;
                long executionStart = timing is null ? 0 : Stopwatch.GetTimestamp();
                _diagnosticEntries++;
                try
                {
                    enter(frame);
                }
                finally
                {
                    if (timing is not null)
                        timing.Execution += Stopwatch.GetTimestamp() - executionStart;
                }
                _callbacks.ThrowFailure();
                _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
                _frontend.CommitKey(new Key(frame->Pc, frame->Mode, frame->Variant));
                _clock.AfterNative(frame);
                missedLinks = frame->MissLinks;
                missedSlot = frame->MissSlot;
                return new ExecutionResult(frame->ExecutedCycles, frame->Reason);
            }
            finally
            {
                _runningFrame = null;
                try
                {
                    if (callbacksEntered)
                        _callbacks.Leave();
                }
                finally
                {
                    try
                    {
                        if (bindingsEntered)
                            _bindings.EndNative();
                    }
                    finally
                    {
                        if (memoryReference)
                            _memory.DangerousRelease();
                        GC.KeepAlive(this);
                    }
                }
            }
        }
    }
}
