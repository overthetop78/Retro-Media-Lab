using System.Threading;
using System.Diagnostics;
using System.Runtime.CompilerServices;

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
            BlockBinding? missedSource = null;
            var session = new NativeSession(this);
            int missedSlot = 0;
            ExecutionFrame* stable = (ExecutionFrame*)_frames.DangerousGetHandle();
            _clock.Begin(requestedCycles);
            try
            {
                while (executed < requestedCycles)
                {
                    if (_compilations.HasReady)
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
                        if (missedSource is not null)
                            _bindings.LinkMiss(missedSource, missedSlot, binding!);
                        ulong before = executed;
                        ExecutionResult result = RunNative(binding!, executed, horizon,
                            ref session, out missedSource, out missedSlot);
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
                                if (executed != before || _clock.BudgetFor(executed) == 0 ||
                                    Volatile.Read(ref stable->Pending) != 0)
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

                    missedSource = null;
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
                try { session.Dispose(); }
                finally
                {
                    if (timing is not null)
                        timing.Total += Stopwatch.GetTimestamp() - runStart;
                    _running = false;
                    GC.KeepAlive(this);
                }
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
                if (exception is Native.CodePool.CapacityException capacity)
                {
                    _requiredNativeCapacity = Math.Max(_requiredNativeCapacity, capacity.RequestedBytes);
                    if (_bindings.ReclaimCapacity(_requiredNativeCapacity))
                        _requiredNativeCapacity = 0;
                }
                _entryRetryRemaining = _policy.RetryDispatches;
                return false;
            }
        }

        // A Run owns the stable frame and callback table until it returns.
        // Compilation can publish larger blocks between native chains, never during them.
        private ref struct NativeSession(ExecutionEngine engine)
        {
            private FrameMemory.Lease _lease;
            private ExecutionFrame* _frame;
            private bool _memoryReference;
            private bool _callbacksEntered;

            internal ExecutionFrame* GetFrame()
            {
                int homes = engine._bindings.RequiredHomeBytes;
                int arguments = engine._bindings.RequiredArguments;
                if (_frame == null)
                {
                    _lease = engine._frames.Acquire(homes, arguments, out _frame);
                    engine._memory.DangerousAddRef(ref _memoryReference);
                    engine._callbacks.Enter(_frame);
                    _callbacksEntered = true;
                }
                else if ((nuint)homes > _frame->HomeBytes ||
                    (nuint)arguments > _frame->ArgumentCapacity)
                {
                    _lease.EnsureCapacity(homes, arguments);
                }
                return _frame;
            }

            public void Dispose()
            {
                try
                {
                    if (_callbacksEntered) engine._callbacks.Leave();
                }
                finally
                {
                    try
                    {
                        if (_memoryReference) engine._memory.DangerousRelease();
                    }
                    finally { _lease.Dispose(); }
                }
            }
        }

        private ExecutionResult RunNative(BlockBinding binding, ulong executed, ulong horizon,
            ref NativeSession session, out BlockBinding? missedSource, out int missedSlot)
        {
            missedSource = null;
            missedSlot = 0;
            // The entry guard would return Budget before executing any guest code.
            // Keep the native path when an asynchronous request is already visible.
            if (!_options.GuestFloatingEnvironment &&
                horizon < binding.Identity.BaseCycles &&
                Volatile.Read(ref ((ExecutionFrame*)_frames.DangerousGetHandle())->Pending) == 0)
            {
                _frontend.CommitKey(binding.Key);
                return new ExecutionResult(executed, Exit.Budget);
            }

            ExecutionFrame* frame = session.GetFrame();
            bool bindingsEntered = false;
            try
            {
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
                frame->SkipGuestFloatingEnvironment = _options.GuestFloatingEnvironment ? 0UL : 1UL;
                if (_options.GuestFloatingEnvironment)
                {
                    FloatingEnvironment environment = _frontend.GetFloatingEnvironment(_target);
                    ValidateFloatingEnvironment(_target, environment);
                    WriteFloatingEnvironment(frame, environment);
                }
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
                if (_options.GuestFloatingEnvironment)
                    _frontend.SetFloatingEnvironment(_target, ReadFloatingEnvironment(frame));
                _frontend.CommitKey(new Key(frame->Pc, frame->Mode, frame->Variant));
                _clock.AfterNative(frame);
                missedSource = frame->MissLinks != 0 ? _bindings.FindLinkSource(frame->MissLinks) : null;
                missedSlot = frame->MissSlot;
                return new ExecutionResult(frame->ExecutedCycles, frame->Reason);
            }
            finally
            {
                _runningFrame = null;
                _callbacks.ResetIdentity();
                if (bindingsEntered)
                    _bindings.EndNative();
            }
        }
    }
}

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
    {
        ref int pending = ref Unsafe.As<uint, int>(ref frame->Pending);
        if (Volatile.Read(ref pending) == 0)
            return (PendingExit)0;

        return (PendingExit)unchecked((uint)Interlocked.Exchange(ref pending, 0));
    }
}
