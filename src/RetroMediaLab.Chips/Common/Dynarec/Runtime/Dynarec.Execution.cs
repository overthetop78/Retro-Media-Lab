using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed class NativeRuntime : ICodeInvalidationTarget, IExecutionParticipant, IDisposable
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemory _memory;
        private readonly ServiceSet _services;
        private readonly IRegionFrontend _frontend;
        private readonly TranslationIdentity _identity;
        private readonly int _stateBytes;
        private readonly INativeBackend _backend;
        private readonly HostLayout _layout;
        private readonly DispatchGeometry _dispatch;
        private readonly Dictionary<TranslationDomainKey, BindingDomain> _domains = [];
        private readonly NativeImage _entryFrame;
        private readonly SharedCodeCache _codeCache = new();
        private CodeArena.ArenaOwner? _arena;
        private SharedCodeCache.CodeLease? _entry;
        private SharedCodeCache.CodeLease? _missing;
        private ServiceSet.ServiceLease? _serviceLease;
        private GuestMemory.ExecutionLease? _memoryLease;
        private readonly InvalidationInbox _invalidationInbox;
        private ExecutionGroup.Registration? _groupRegistration;
        private bool _running;
        private bool _disposed;

        private struct ExecutionReferences : IDisposable
        {
            private SafeHandle? _state;
            private SafeHandle? _service;
            private bool _stateReference;
            private bool _serviceReference;
            internal nint StateAddress { get; private set; }
            internal nint ServiceAddress { get; private set; }

            internal static ExecutionReferences Acquire(
                SafeHandle state, SafeHandle? serviceOwner)
            {
                var references = new ExecutionReferences
                {
                    _state = state,
                    _service = serviceOwner
                };
                try
                {
                    state.DangerousAddRef(ref references._stateReference);
                    if (state.IsInvalid) throw Errors.Create(ErrorCode.State);
                    references.StateAddress = state.DangerousGetHandle();
                    if (serviceOwner is not null)
                    {
                        serviceOwner.DangerousAddRef(ref references._serviceReference);
                        if (serviceOwner.IsInvalid) throw Errors.Create(ErrorCode.Service);
                        references.ServiceAddress = serviceOwner.DangerousGetHandle();
                    }
                    return references;
                }
                catch
                {
                    references.Dispose();
                    throw;
                }
            }

            internal bool Matches(SafeHandle state, SafeHandle? serviceOwner)
                => ReferenceEquals(_state, state) && ReferenceEquals(_service, serviceOwner);

            public void Dispose()
            {
                SafeHandle? state = _state;
                SafeHandle? service = _service;
                bool releaseState = _stateReference;
                bool releaseService = _serviceReference;
                _state = null;
                _service = null;
                _stateReference = false;
                _serviceReference = false;
                StateAddress = 0;
                ServiceAddress = 0;
                try
                {
                    if (releaseService) service!.DangerousRelease();
                }
                finally
                {
                    if (releaseState) state!.DangerousRelease();
                }
            }
        }

        private ExecutionReferences _boundReferences;
        private bool _hasBoundReferences;

        internal NativeRuntime(ExecutionStorage execution, GuestMemory memory,
            ServiceSet services, IRegionFrontend frontend, INativeBackend backend,
            DispatchGeometry dispatch, int arenaBytes,
            bool guestFloatingEnvironment, bool usesVectorRegisters,
            ExecutionGroup? group = null,
            SafeHandle? boundState = null,
            SafeHandle? boundServiceOwner = null)
        {
            ArgumentNullException.ThrowIfNull(execution);
            ArgumentNullException.ThrowIfNull(memory);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(frontend);
            ArgumentNullException.ThrowIfNull(backend);
            if (boundState is null && boundServiceOwner is not null)
                throw Errors.Create(ErrorCode.Session);
            if (execution.IsExecuting || backend.Target != HostTarget.Current || frontend.StateBytes <= 0)
                throw Errors.Create(ErrorCode.Session);
            dispatch.Validate();
            _execution = execution; _memory = memory; _services = services;
            _frontend = frontend; _identity = frontend.Identity; _stateBytes = frontend.StateBytes;
            _backend = backend; _dispatch = dispatch;
            _invalidationInbox = new(this, execution);
            _ = _domains.Values;
            var abi = new HostAbi(backend.Target);
            ExecutionTimingModel timingModel = frontend.TimingModel;
            if (timingModel == ExecutionTimingModel.GuestCounter && services.UsesRuntimeTiming)
                throw Errors.Create(ErrorCode.Service);
            _layout = new HostLayout(backend.Target, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi), timingModel);
            _entryFrame = backend.CreateEntry(_layout);
            try
            {
                _groupRegistration = group?.Register(this);
                _serviceLease = services.Retain();
                _memoryLease = memory.RegisterExecution(execution);
                CodeArena.ArenaOwner arena = _arena = CodeArena.Acquire(arenaBytes);
                _entry = _codeCache.Acquire(Fingerprint(CacheImageKind.Entry, _layout),
                    () => backend.Publish(arena, _entryFrame, 0, null));
                _missing = _codeCache.Acquire(Fingerprint(CacheImageKind.MissingCode, _layout),
                    () => backend.Publish(arena, backend.CreateMissing(_layout, _entryFrame), 0, null));
                if (boundState is not null)
                {
                    _boundReferences = ExecutionReferences.Acquire(boundState, boundServiceOwner);
                    _hasBoundReferences = true;
                }
            }
            catch (Exception error)
            {
                try { Dispose(); }
                catch (Exception cleanup) { throw Errors.Wrap(new AggregateException(error, cleanup)); }
                throw;
            }
        }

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
            if (!TryEnterGroup(cancellationToken, out ExecutionGroup.Session entered))
                return new(location, ExitReason.Pending, 0, 0,
                    Math.Min(budget, cyclesUntilEvent), 0, Pending.None, floating);
            using ExecutionGroup.Session groupSession = entered;
            ExecutionReferences references = default;
            _running = true;
            try
            {
                nint stateAddress;
                nint serviceAddress;
                if (_hasBoundReferences)
                {
                    if (!_boundReferences.Matches(state, serviceOwner))
                        throw Errors.Create(ErrorCode.Session);
                    stateAddress = _boundReferences.StateAddress;
                    serviceAddress = _boundReferences.ServiceAddress;
                }
                else
                {
                    references = ExecutionReferences.Acquire(state, serviceOwner);
                    stateAddress = references.StateAddress;
                    serviceAddress = references.ServiceAddress;
                }
                ulong executed = 0, committed = 0;
                ulong remaining = Math.Min(budget, cyclesUntilEvent);
                uint exitMap = 0;
                while (true)
                {
                    _invalidationInbox.Drain();
                    Pending pending = _execution.TakePending();
                    if (pending != Pending.None || remaining == 0)
                        return new(location, pending == Pending.None ? ExitReason.Budget : Reason(pending),
                            executed, committed, remaining, exitMap, pending, floating);

                    BindingDomain domain = Domain(location);
                    if (!domain.TryGet(location.Pc, out nint address))
                    {
                        Install(domain, location);
                        if (!domain.TryGet(location.Pc, out address)) throw Errors.Create(ErrorCode.Code);
                    }
                    _execution.EnsureSpillCapacity(checked((nuint)domain.SpillBytes));
                    NativeExecutionResult result = Invoke(domain, address, stateAddress,
                        serviceAddress, location, budget, executed, committed, remaining, floating);
                    location = result.Location; executed = result.Executed;
                    committed = result.Committed; remaining = result.Remaining;
                    floating = result.Floating; exitMap = result.ExitMap;
                    if (result.Reason == ExitReason.CodeMissing && result.Pending == Pending.None)
                        continue;
                    return result;
                }
            }
            finally
            {
                try { references.Dispose(); }
                finally { _running = false; }
            }
        }

        private NativeExecutionResult Invoke(BindingDomain domain, nint address,
            nint state, nint serviceOwner, TranslationLocation location, ulong limit,
            ulong executed, ulong committed, ulong remaining, FloatingEnvironment floating)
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
                context->Executed = executed; context->Committed = committed;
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
                    context->Executed < executed || context->Committed < committed ||
                    context->Committed > context->Executed)
                    throw Errors.Create(ErrorCode.State);
                Pending pending = _execution.TakePending();
                ExitReason reason = pending != Pending.None &&
                    context->Reason is ExitReason.Pending or ExitReason.CodeMissing or ExitReason.Budget
                    ? Reason(pending) : context->Reason;
                result = new(context->Location, reason, context->Executed, context->Committed,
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

        internal bool HasEntry(TranslationLocation location)
        {
            EnsureOwner();
            _invalidationInbox.Drain();
            return _domains.TryGetValue(TranslationDomainKey.From(location), out BindingDomain? domain)
                && domain.TryGet(location.Pc, out _);
        }

        private BindingDomain Domain(TranslationLocation location)
        {
            TranslationDomainKey key = TranslationDomainKey.From(location);
            if (_domains.TryGetValue(key, out BindingDomain? domain)) return domain;
            domain = new BindingDomain(_execution, _memory, _frontend.IsCurrent,
                _dispatch, key, _layout.Key, _missing!.Code.Address);
            try { _domains.Add(key, domain); }
            catch { domain.Dispose(); throw; }
            return domain;
        }

        private void Install(BindingDomain domain, TranslationLocation location)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            IrRegion region = _frontend.Translate(location, _memory);
            if (region.Identity != _identity || region.StateBytes != _stateBytes || region.Location != location)
                throw Errors.Create(ErrorCode.Graph);
            CodeFingerprint key = Fingerprint(region, _layout, _memory.Layout, _services, _dispatch);
            SharedCodeCache.CodeLease? lease = _codeCache.Acquire(key, () =>
            {
                CompiledRegionImage compiled = _backend.Compile(region, _layout, _memory.Layout,
                    _services, _dispatch, _entryFrame);
                return PublishWithCapacityRecovery(compiled);
            });
            try { domain.Install(location, lease, region.Dependencies); lease = null; }
            finally { lease?.Dispose(); }
        }

        private PublishedImage PublishWithCapacityRecovery(CompiledRegionImage compiled)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            while (true)
            {
                try
                {
                    return _backend.Publish(arena, compiled.Image, compiled.SpillBytes, _services);
                }
                catch (DynarecException error) when (error.Code == ErrorCode.Capacity)
                {
                    if (!TryRetireForCapacity()) throw;
                }
            }
        }

        private bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            BindingDomain? oldest = null;
            long sequence = long.MaxValue;
            foreach (BindingDomain domain in _domains.Values)
            {
                long candidate = domain.OldestSequence;
                if (candidate < sequence) { sequence = candidate; oldest = domain; }
            }
            return oldest?.TryRetireForCapacity() ?? false;
        }

        public void Invalidate(ulong space, ulong address, ulong bytes)
        {
            EnsureOwner();
            Exception? first = null;
            foreach (BindingDomain domain in _domains.Values)
                try { domain.Invalidate(space, address, bytes); }
                catch (Exception error) { first ??= error; }
            if (first is not null) throw Errors.Wrap(first);
        }

        internal void PostInvalidation(ulong space, ulong address, ulong bytes)
            => _invalidationInbox.Post(space, address, bytes);

        void IExecutionParticipant.RequestExit() => _execution.Signal(Pending.Invalidated);

        internal void Signal(Pending pending) => _execution.Signal(pending);

        private bool TryEnterGroup(CancellationToken cancellationToken,
            out ExecutionGroup.Session session)
        {
            session = default;
            if (cancellationToken.IsCancellationRequested) return false;
            try
            {
                if (_groupRegistration is { } registration)
                    session = registration.Enter(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            if (!cancellationToken.IsCancellationRequested) return true;
            session.Dispose();
            session = default;
            return false;
        }

        private static ExitReason Reason(Pending pending)
            => (pending & Pending.Stop) != 0 ? ExitReason.Stop
                : (pending & Pending.Interrupt) != 0 ? ExitReason.Interrupt
                : (pending & Pending.Invalidated) != 0 ? ExitReason.Invalidated
                : (pending & Pending.Deadline) != 0 ? ExitReason.Budget : ExitReason.Pending;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId) throw Errors.Create(ErrorCode.Session);
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running || _execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            Exception? first = null;
            try
            {
                _invalidationInbox.Close();
                Release(_groupRegistration); _groupRegistration = null;
                foreach (BindingDomain domain in _domains.Values) Release(domain);
                _domains.Clear();
            }
            finally
            {
                try { Release(_missing); _missing = null; }
                finally
                {
                    try { Release(_entry); _entry = null; }
                    finally
                    {
                        try { Release(_serviceLease); _serviceLease = null; }
                        finally
                        {
                            try { Release(_memoryLease); _memoryLease = null; }
                            finally
                            {
                                try
                                {
                                    Release(_arena);
                                    _arena = null;
                                }
                                finally
                                {
                                    try { _boundReferences.Dispose(); }
                                    catch (Exception error)
                                    {
                                        first = first is null ? error :
                                            new AggregateException(first, error);
                                    }
                                    finally
                                    {
                                        _hasBoundReferences = false;
                                        _disposed = true;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            if (first is not null) throw Errors.Wrap(first);
            void Release(IDisposable? resource)
            {
                try { resource?.Dispose(); }
                catch (Exception error) { first = first is null ? error : new AggregateException(first, error); }
            }
        }
    }
}
