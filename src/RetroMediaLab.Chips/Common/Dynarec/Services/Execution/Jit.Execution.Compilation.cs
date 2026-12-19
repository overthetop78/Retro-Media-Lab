namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        private bool _nativeBlocked;
        private int _requiredNativeCapacity;

        private void ObserveForCompilation(Key key)
        {
            if (_nativeBlocked || _compilations.IsPending(key) || !_bindings.CanInstall(key))
                return;
            if (_requiredNativeCapacity != 0)
            {
                if (!_bindings.ReclaimCapacity(_requiredNativeCapacity))
                    return;
                _requiredNativeCapacity = 0;
            }
            if (!_heat.TryGetValue(key, out uint remaining))
            {
                if (_heat.Count >= _policy.MaximumBindings)
                    _heat.Remove(_heatOrder.Dequeue());
                _heatOrder.Enqueue(key);
                remaining = _policy.HotThreshold;
            }
            if (remaining > 1)
            {
                _heat[key] = remaining - 1;
                return;
            }
            _heat[key] = _policy.RetryDispatches;
            if (!_compilations.CanAccept)
                return;
            CaptureResult capture = _frontend.Capture(key);
            capture.Validate();
            if (capture.Status != CaptureStatus.Ready)
                return;
            var identity = new CodeIdentity(_frontend.Contract, _target,
                _options, _memory.Layouts, capture.Block!);
            ValidateCapture(key, identity);
            DependencyIndex.Ticket ticket = _dependencies.Capture(identity.CapturedDependencies);
            bool transferred = false;
            try
            {
                if (_code.TryAcquire(identity, out var cached))
                {
                    if (_bindings.Install(_generation, identity, cached!, out var installed))
                    {
                        ObserveInstallation(installed!);
                    }
                    return;
                }
                transferred = _compilations.Request(identity, ticket, _generation);
            }
            finally
            {
                if (!transferred)
                    ticket.Dispose();
            }
        }

        private void ValidateCapture(Key key, CodeIdentity identity)
        {
            IrBlock block = identity.ReadCompilationBlock();
            if (identity.Key != key || block.StateBytes != _frontend.StateBytes)
                throw new InvalidOperationException(IrErrors.Capture);
            foreach (Instruction instruction in block.Instructions)
            {
                if (instruction.Op != IrOp.Call)
                    continue;
                CallSite call = block.Calls[instruction.Auxiliary];
                if ((uint)call.Helper >= (uint)_frontend.Helpers.Count)
                    throw new InvalidOperationException(IrErrors.Capture);
                HelperSignature signature = _frontend.Helpers[call.Helper];
                if (call.StateEffects != signature.StateEffects ||
                    call.Arguments.Length != signature.Arguments.Length ||
                    (instruction.Result.IsNone ? (IrType?)null : instruction.Result.Type) != signature.Result)
                    throw new InvalidOperationException(IrErrors.Capture);
                for (int index = 0; index < call.Arguments.Length; index++)
                {
                    if (call.Arguments[index].Type != signature.Arguments[index])
                        throw new InvalidOperationException(IrErrors.Capture);
                }
            }
        }

        private void PublishCompilation(CompilationWork work)
        {
            if (_timing is { } timing && work.MeasureAcquisition
                && work.ProfilingEpoch == _timingEpoch)
                timing.Compilation += work.AcquisitionTicks;
            if (work.Error is Exception exception)
            {
                if (Native.TryClassifyUnavailable(exception, out Native.Availability unavailable))
                {
                    LastNativeUnavailability = unavailable;
                    _nativeBlocked = !unavailable.Retryable;
                    if (exception is Native.CodePool.CapacityException capacity)
                    {
                        _requiredNativeCapacity = Math.Max(_requiredNativeCapacity, capacity.RequestedBytes);
                        if (_bindings.ReclaimCapacity(_requiredNativeCapacity))
                            _requiredNativeCapacity = 0;
                    }
                    return;
                }
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
            }
            if (work.Cancelled || work.Generation != _generation || !work.Ticket.IsCurrent)
                return;
            if (_bindings.TryGet(work.Identity.Key, out _))
                return;
            // Install consumes the lease and retires the oldest binding at capacity.
            if (_bindings.Install(_generation, work.Identity, work.TakeCode(), out var installed))
            {
                ObserveInstallation(installed!);
            }
        }

        internal void RetireCurrentNativeBinding()
        {
            EnsureOwner();

            if (_runningFrame == null)
                throw new InvalidOperationException(IrErrors.Link);

            BlockBinding? binding =
                _bindings.FindLinkSource(_runningFrame->CurrentLinks);

            if (binding is not null)
                _bindings.Retire(binding);
        }

        internal void InvalidateCode()
        {
            EnsureOwner();
            _generation = checked(_generation + 1);
            _bindings.RetireAll();
            _heat.Clear();
            _heatOrder.Clear();
        }

        internal void RetryNativeCompilation()
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            _nativeBlocked = false;
            _entryRetryRemaining = 0;
            _requiredNativeCapacity = 0;
            LastNativeUnavailability = null;
            _heat.Clear();
            _heatOrder.Clear();
        }
    }
}
