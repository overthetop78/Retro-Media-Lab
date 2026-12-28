using System;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime : ICodeInvalidationTarget, IExecutionParticipant, IDisposable
    {
        internal NativeRuntime(ExecutionStorage execution, GuestMemory memory,
            ServiceSet services, IRegionFrontend frontend, INativeBackend backend,
            DispatchGeometry dispatch, int arenaBytes,
            bool guestFloatingEnvironment, bool usesVectorRegisters,
            ExecutionGroup? group = null,
            SafeHandle? boundState = null,
            SafeHandle? boundServiceOwner = null,
            int maximumBindings = int.MaxValue)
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
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBindings);
            dispatch.Validate();
            _maximumBindings = maximumBindings;
            _execution = execution; _memory = memory; _services = services;
            _frontend = frontend; _identity = frontend.Identity; _stateBytes = frontend.StateBytes;
            _backend = backend; _dispatch = dispatch;
            _ = _domains.Values;
            var abi = new HostAbi(backend.Target);
            ExecutionTimingModel timingModel = frontend.TimingModel;
            if (timingModel == ExecutionTimingModel.GuestCounter && services.UsesRuntimeTiming)
                throw Errors.Create(ErrorCode.Service);
            _layout = new HostLayout(abi, guestFloatingEnvironment,
                usesVectorRegisters, services.MaximumOutgoingBytes(abi), timingModel);
            _entryFrame = backend.CreateEntry(_layout);
            try
            {
                _groupRegistration = group?.Register(this);
                _serviceLease = services.Retain();
                _memoryLease = memory.RegisterExecution(execution);
                _memorySubscription = memory.Subscribe(this);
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
    }
}
