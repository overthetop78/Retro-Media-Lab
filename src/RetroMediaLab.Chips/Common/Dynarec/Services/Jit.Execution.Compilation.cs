namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class ExecutionEngine
    {
        private bool _nativeBlocked;

        private void ObserveForCompilation(Key key)
        {
            if (_nativeBlocked || _compilations.IsPending(key))
                return;
            if (!_heat.TryGetValue(key, out uint remaining))
                remaining = _policy.HotThreshold;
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
            IrBlock block = capture.Block!;
            ValidateCapture(key, block);
            var identity = new CodeIdentity(_frontend.Contract, _target,
                _options, _memory.Layouts, block);
            DependencyIndex.Ticket ticket = _dependencies.Capture(block.Dependencies);
            bool transferred = false;
            try
            {
                if (_code.TryAcquire(identity, out var cached))
                {
                    if (_bindings.Install(_generation, identity, cached!, out var installed))
                        ObserveInstallation(installed!);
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

        private void ValidateCapture(Key key, IrBlock block)
        {
            Verify(block);
            if (block.Key != key || block.StateBytes != _frontend.StateBytes)
                throw new InvalidOperationException(IrErrors.Capture);
            foreach (Instruction instruction in block.Instructions)
            {
                if (instruction.Op != IrOp.Call)
                    continue;
                CallSite call = block.Calls[instruction.Auxiliary];
                if ((uint)call.Helper >= (uint)_frontend.Helpers.Count)
                    throw new InvalidOperationException(IrErrors.Capture);
                HelperSignature signature = _frontend.Helpers[call.Helper];
                if (call.Arguments.Length != signature.Arguments.Length ||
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
                    return;
                }
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
            }
            if (work.Cancelled || work.Generation != _generation || !work.Ticket.IsCurrent)
                return;
            if (_bindings.TryGet(work.Identity.Key, out _))
                return;
            // Install consumes the lease even if capacity prevents publication.
            if (_bindings.Install(_generation, work.Identity, work.TakeCode(), out var installed))
                ObserveInstallation(installed!);
        }

        internal void InvalidateCode()
        {
            EnsureOwner();
            _generation = checked(_generation + 1);
            _bindings.RetireAll();
            _heat.Clear();
        }

        internal void RetryNativeCompilation()
        {
            EnsureOwner();
            if (_running)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            _nativeBlocked = false;
            _entryRetryRemaining = 0;
            LastNativeUnavailability = null;
            _heat.Clear();
        }
    }
}
