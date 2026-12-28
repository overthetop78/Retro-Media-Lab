using System;
using System.Runtime.InteropServices;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
        {
            if (_layout.TimingModel != ExecutionTimingModel.RuntimeBudget)
                throw Errors.Create(ErrorCode.Session);
            return RunCore(state, stateBytes, serviceOwner, location,
                budget, cyclesUntilEvent, floating, cancellationToken);
        }

        internal NativeExecutionResult Run(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location, FloatingEnvironment floating,
            CancellationToken cancellationToken = default)
        {
            if (_layout.TimingModel != ExecutionTimingModel.GuestCounter)
                throw Errors.Create(ErrorCode.Session);
            return RunCore(state, stateBytes, serviceOwner, location,
                long.MaxValue, long.MaxValue, floating, cancellationToken);
        }

        private NativeExecutionResult RunCore(SafeHandle state, int stateBytes,
            SafeHandle? serviceOwner, TranslationLocation location,
            ulong budget, ulong cyclesUntilEvent, FloatingEnvironment floating,
            CancellationToken cancellationToken)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(state);
            if (_running || _execution.IsExecuting || stateBytes != _stateBytes ||
                budget > long.MaxValue || _frontend.Identity != _identity || _frontend.StateBytes != _stateBytes)
                throw Errors.Create(ErrorCode.Session);
            if (_layout.GuestFloatingEnvironment) floating.Validate(_layout.Target);
            OwnerCommandScope.RejectExecution();
            CountRun();
            if (!TryEnterGroup(cancellationToken, out ExecutionGroup.Session entered))
                return new(location, ExitReason.Pending, 0,
                    Math.Min(budget, cyclesUntilEvent), 0, Pending.None, floating);
            using ExecutionGroup.Session groupSession = entered;
            ExecutionReferences references = default;
            _running = true;
            try
            {
                if (_hasBoundReferences)
                {
                    if (!_boundReferences.Matches(state, serviceOwner))
                        throw Errors.Create(ErrorCode.Session);
                    if (state.IsInvalid) throw Errors.Create(ErrorCode.State);
                    if (serviceOwner is { IsInvalid: true }) throw Errors.Create(ErrorCode.Service);
                }
                else
                    references = ExecutionReferences.Acquire(state, serviceOwner);

                // Un même propriétaire peut épingler une autre adresse entre deux tranches.
                // Ne conserver aucun pointeur au-delà de cet appel.
                nint stateAddress = state.DangerousGetHandle();
                nint serviceAddress = serviceOwner?.DangerousGetHandle() ?? 0;
                ulong executed = 0;
                ulong remaining = Math.Min(budget, cyclesUntilEvent);
                uint exitMap = 0;
                while (true)
                {
                    Pending pending = _execution.TakePending();
                    if (pending != Pending.None || remaining == 0)
                        return new(location, pending == Pending.None ? ExitReason.Budget : Reason(pending),
                            executed, remaining, exitMap, pending, floating);

                    var key = TranslationDomainKey.From(location);
                    BindingDomain? domain = _lastDomain;
                    if (domain is null || domain.Key != key)
                        _lastDomain = domain = Domain(key);
                    if (!domain.TryGet(location.Pc, out nint address))
                    {
                        try { Install(domain, location); }
                        catch
                        {
                            if (domain.IsEmpty) ReleaseDomain(domain);
                            throw;
                        }
                        CountInstallation();
                        if (!domain.TryGet(location.Pc, out address)) throw Errors.Create(ErrorCode.Code);
                    }
                    CountLookup();
                    _execution.EnsureSpillCapacity(checked((nuint)domain.SpillBytes));
                    NativeExecutionResult result = Invoke(domain, address, stateAddress,
                        serviceAddress, location, budget, executed, remaining, floating);
                    CountNativeExit(location, in result, result.Executed - executed);
                    location = result.Location; executed = result.Executed;
                    remaining = result.Remaining;
                    floating = result.Floating; exitMap = result.ExitMap;
                    if (result.Reason == ExitReason.CodeMissing && result.Pending == Pending.None)
                        continue;
                    return result;
                }
            }
            finally
            {
                try { if (!_hasBoundReferences) references.Dispose(); }
                finally
                {
                    _running = false;
                    if (_emptyDomainsPending) CollectEmptyDomains();
                }
            }
        }

        private NativeExecutionResult Invoke(BindingDomain domain, nint address,
            nint state, nint serviceOwner, TranslationLocation location, ulong limit,
            ulong executed, ulong remaining, FloatingEnvironment floating)
        {
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            NativeExecutionResult result = default;
            Exception? failure = null;
            bool entered = false, memoryEntered = false;
            try
            {
                _memoryLease!.Enter(); memoryEntered = true;
                arena.Enter(); entered = true;
                using ExecutionStorage.Session session = _execution.Enter(state, _memory.Address,
                    domain.Address, serviceOwner, location, limit);
                NativeContext* context = session.Pointer;
                context->Executed = executed;
                context->Budget = remaining;
                context->GuestMxcsr = floating.Mxcsr;
                context->GuestFpcr = floating.Fpcr;
                context->GuestFpsr = floating.Fpsr;
                context->DispatchAddress = address;
                nint root = _entry!.Code.Address;
                ((delegate* unmanaged[Cdecl]<NativeContext*, void>)root)(context);
                Exception? fault = _execution.TakeFault();
                if (fault is not null) throw Errors.Wrap(fault);
                if (!Enum.IsDefined(context->Reason) || context->Reason is ExitReason.None or ExitReason.Fault ||
                    context->Executed < executed)
                    throw Errors.Create(ErrorCode.State);
                Pending pending = _execution.TakePending();
                ExitReason reason = pending != Pending.None &&
                    context->Reason is ExitReason.Pending or ExitReason.CodeMissing or ExitReason.Budget
                    ? Reason(pending) : context->Reason;
                result = new(context->Location, reason, context->Executed,
                    context->Budget, context->ExitMap, pending,
                    new(context->GuestMxcsr, context->GuestFpcr, context->GuestFpsr));
            }
            catch (Exception error) { failure = error; }
            finally
            {
                if (entered)
                    try { arena.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                if (memoryEntered)
                    try { _memoryLease!.Leave(); }
                    catch (Exception error)
                    { failure = failure is null ? error : new AggregateException(failure, error); }
                try { _memory.CollectRetired(); }
                catch (Exception error)
                { failure = failure is null ? error : new AggregateException(failure, error); }
            }
            if (failure is not null) throw Errors.Wrap(failure);
            return result;
        }
    }
}
