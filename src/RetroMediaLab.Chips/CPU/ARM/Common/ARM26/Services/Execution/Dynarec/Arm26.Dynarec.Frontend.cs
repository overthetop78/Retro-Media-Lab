using System.Runtime.InteropServices;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly CpuArm26 _cpu;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private PinnedState? _state;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private Func<bool>? _canContinue;
        private bool _running;
        private bool _invalidated;
        private uint? _changedWord;
        private bool _disposed;
        private ulong _generation;

        internal PortableFrontend(CpuArm26 cpu)
        {
            _cpu = cpu;
            try
            {
                _cpu.ExportPortableControl();
                _state = new(cpu._registers);
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution,
                    [new(Arm26CompilationConstants.BusSpace, Arm26CompilationConstants.BusAddressBits,
                        Arm26CompilationConstants.SoftwareDependencyPageShift)]);
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(Arm26CompilationConstants.BusAddressBits, Arm26CompilationConstants.InstructionAlignmentShift),
                    Arm26CompilationConstants.ArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public Dynarec.TranslationIdentity Identity => new(new Guid(Arm26CompilationConstants.FrontendId),
            Arm26CompilationConstants.FrontendRevision, Arm26CompilationConstants.StateLayoutRevision,
            Arm26CompilationConstants.HelperLayoutRevision);
        public int StateBytes => Arm26CompilationConstants.StateBytes;

        public bool IsCurrent(Dynarec.CodeDependency dependency)
            => dependency.Space == Arm26CompilationConstants.BusSpace && dependency.Generation == _generation;

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
        }

        private void HandleFault()
        {
            _cpu.ImportPortableStatus();
            uint fault = _cpu._registers[Arm26CompilationConstants.FaultWord];
            _cpu._registers[Arm26CompilationConstants.FaultWord] = 0;
            switch (fault)
            {
                case Arm26CompilationConstants.AddressFault: _cpu.AddressException(); break;
                case Arm26CompilationConstants.DataFault: _cpu.DataAbort(); break;
                case Arm26CompilationConstants.UndefinedFault: _cpu.UndefinedInstruction(); break;
                default: throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            }
            _cpu.ExportPortableControl();
        }

        internal void RunWhile(Func<bool> canContinue)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(canContinue);
            if (_running || _canContinue is not null)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            _canContinue = canContinue;
            try
            {
                while (canContinue())
                {
                    if (_invalidated) ApplyInvalidation();
                    if (!_cpu._pipelineReady || _cpu._deferredOperandMode.HasValue)
                    {
                        _cpu.ExecuteOneInterpreted();
                        continue;
                    }
                    Dynarec.NativeExecutionResult result;
                    _running = true;
                    try
                    {
                        result = _runtime!.Run(_state!, StateBytes, _serviceOwner,
                            _cpu.ExportPortableControl(), long.MaxValue, long.MaxValue,
                            Dynarec.FloatingEnvironment.Default);
                    }
                    finally
                    {
                        _running = false;
                        GC.KeepAlive(this);
                    }
                    _cpu.CommitPortableKey(result.Location);
                    if (_invalidated) ApplyInvalidation();
                    switch (result.Reason)
                    {
                        case Dynarec.ExitReason.Budget:
                        case Dynarec.ExitReason.Interrupt:
                            break;
                        case Dynarec.ExitReason.Service:
                            HandleFault();
                            break;
                        case Dynarec.ExitReason.Stop:
                        case Dynarec.ExitReason.Pending:
                            return;
                        default:
                            throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
                    }
                }
            }
            finally
            {
                _canContinue = null;
                GC.KeepAlive(this);
            }
        }

        internal void Invalidate()
        {
            EnsureOwner();
            // The currently executing instruction must finish before its region
            // is retired: a completed bus access must never be replayed.
            _changedWord = null;
            _invalidated = true;
            if (!_running) ApplyInvalidation();
        }

        private void ApplyInvalidation()
        {
            if (_changedWord is uint address)
            {
                _runtime!.Invalidate(Arm26CompilationConstants.BusSpace, address, Arm26Constants.WordBytes);
                _changedWord = null;
            }
            else
            {
                _runtime!.Invalidate(Arm26CompilationConstants.BusSpace, 0,
                    1UL << Arm26CompilationConstants.BusAddressBits);
                _generation++;
            }
            _invalidated = false;
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureOwner();
            if (_running || _canContinue is not null)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            Exception? failure = null;
            try
            {
                Release(_runtime); _runtime = null;
                Release(_memory); _memory = null;
                Release(_services); _services = null;
                Release(_execution); _execution = null;
            }
            finally
            {
                try { Release(_serviceOwner); _serviceOwner = null; }
                finally
                {
                    Release(_state); _state = null;
                    _disposed = true;
                }
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error)
                { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }

        private sealed class PinnedState : SafeHandle
        {
            private GCHandle _pin;
            internal PinnedState(uint[] state) : base(0, true)
            {
                _pin = GCHandle.Alloc(state, GCHandleType.Pinned);
                SetHandle(_pin.AddrOfPinnedObject());
            }
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            { _pin.Free(); handle = 0; return true; }
        }

        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend owner) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            { GCHandle.FromIntPtr(handle).Free(); handle = 0; return true; }
        }
    }
}
