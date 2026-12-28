using System.Threading;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601
{
    private sealed unsafe class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
    {
        private readonly Ssp1601 _owner;
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private PinnedState? _state;
        private ServiceOwner? _serviceOwner;
        private Dynarec.ExecutionStorage? _execution;
        private Dynarec.GuestMemory? _memory;
        private Dynarec.ServiceSet? _services;
        private Dynarec.NativeRuntime? _runtime;
        private bool _running;
        private bool _disposed;
        private ulong _changedStart, _changedEnd;

        internal PortableFrontend(Ssp1601 owner)
        {
            _owner = owner;
            try
            {
                _state = new(owner._state);
                _serviceOwner = new(this);
                _execution = new();
                _memory = new(_execution,
                [
                    new(SspConstants.InternalRamSpace, SspConstants.PageShift, SspConstants.PageShift),
                    new(SspConstants.ProgramSpace, SspConstants.ProgramAddressBits, SspConstants.CodePageShift)
                ]);
                _memory.MapRam(SspConstants.InternalRamSpace, 0,
                    owner._state.AsMemory(0, SspConstants.InternalRamBytes));
                _services = CreateServices();
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(SspConstants.DispatchAddressBits, 0), SspConstants.ArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void EnsureIdle()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running || _thread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(SspConstants.StateError);
        }

        public Dynarec.TranslationIdentity Identity => Ssp1601InstructionEmitter.FrontendIdentity;
        public int StateBytes => SspConstants.StateBytes;

        public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
            => new Ssp1601InstructionEmitter(location).Compile(_owner._bus.ProgramCode.Span);

        public bool IsCurrent(Dynarec.CodeDependency dependency)
        {
            ReadOnlySpan<byte> code = _owner._bus.ProgramCode.Span;
            return dependency.Space == SspConstants.ProgramSpace &&
                dependency.Length == sizeof(ushort) && (dependency.Address & 1) == 0 &&
                code.Length == SspConstants.ProgramBytes &&
                dependency.Address <= (ulong)(code.Length - sizeof(ushort)) &&
                BinaryPrimitives.ReadUInt16LittleEndian(code.Slice((int)dependency.Address, sizeof(ushort))) == dependency.Generation;
        }

        internal void InvalidateProgram(ushort? word = null)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_thread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(SspConstants.StateError);
            // A helper can write instruction RAM. Finish that instruction before
            // retiring its region, so no successful external access is replayed.
            ulong start = (ulong)word.GetValueOrDefault() * sizeof(ushort);
            ulong length = word.HasValue ? (ulong)sizeof(ushort) : SspConstants.ProgramBytes;
            if (!_running)
            {
                _runtime!.Invalidate(SspConstants.ProgramSpace, start, length);
                return;
            }
            _changedStart = _changedEnd == 0 ? start : Math.Min(_changedStart, start);
            _changedEnd = Math.Max(_changedEnd, start + length);
        }

        internal void Run()
        {
            EnsureIdle();
            _running = true;
            try
            {
                do
                {
                    int before = _owner._cycles;
                    // The interpreter completes an instruction even when its second
                    // cycle exceeds the caller budget. Reserve that same final cycle.
                    ulong budget = checked((ulong)before + SspConstants.MaximumInstructionCycles - 1);
                    Dynarec.NativeExecutionResult result;
                    try
                    {
                        result = _runtime!.Run(_state!, StateBytes,
                            _serviceOwner, new(unchecked((ushort)_owner.PortablePc), 0, 0, 0),
                            budget, budget, Dynarec.FloatingEnvironment.Default);
                    }
                    finally
                    {
                        if (_changedEnd != 0)
                        {
                            _runtime!.Invalidate(SspConstants.ProgramSpace, _changedStart, _changedEnd - _changedStart);
                            _changedEnd = 0;
                        }
                    }
                    if (result.Reason is not (Dynarec.ExitReason.Stop or Dynarec.ExitReason.Budget) ||
                        result.Executed != (ulong)(before - _owner._cycles) ||
                        result.Location.Pc != unchecked((ushort)_owner.PortablePc))
                        throw new InvalidOperationException(SspConstants.StateError);
                }
                while (_owner._cycles > 0 && Volatile.Read(ref _owner._stopRequested) == 0 && !_owner._bus.ShouldYield);
            }
            finally
            {
                _owner._pc = _owner.PortablePc;
                _running = false;
                GC.KeepAlive(this);
            }
        }

        private static PortableFrontend Owner(Dynarec.NativeContext* context)
        {
            if (context == null || context->ServiceOwner == 0 ||
                GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend frontend)
                throw new InvalidOperationException(SspConstants.StateError);
            frontend._owner._pc = frontend._owner.PortablePc;
            context->Location = new(unchecked((ushort)frontend._owner.PortablePc), 0, 0, 0);
            return frontend;
        }

        private static Dynarec.ServiceSet CreateServices()
        {
            var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            var read = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            var write = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Write, Dynarec.TimingEffects.None, false, false);
            return new([
                new((int)SspConstants.Helper.ProgramRead,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadProgram,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)SspConstants.Helper.ExternalRead,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadExternal,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)SspConstants.Helper.ExternalWrite,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteExternal,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new((int)SspConstants.Helper.AccumulatorLowRead,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&ReadAccumulatorLow,
                    null, [Dynarec.DataType.I32], hardware, true),
                new((int)SspConstants.Helper.StackRead,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&ReadStack,
                    Dynarec.DataType.I32, [], hardware, true),
                new((int)SspConstants.Helper.StackWrite,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&WriteStack,
                    null, [Dynarec.DataType.I32], hardware, true),
                new((int)SspConstants.Helper.ShouldYield,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ShouldYield,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new((int)SspConstants.Helper.ReadRam,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadRam,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)SspConstants.Helper.WriteRam,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteRam,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true)
            ]);
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadProgram(Dynarec.NativeContext* context, uint address)
        {
            try { return Owner(context)._owner._bus.ReadProgramWord((ushort)address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadExternal(Dynarec.NativeContext* context, uint register)
        {
            try { return Owner(context)._owner._bus.ReadExternalRegister((int)register); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteExternal(Dynarec.NativeContext* context, uint register, uint value)
        {
            try { Owner(context)._owner._bus.WriteExternalRegister((int)register, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ReadAccumulatorLow(Dynarec.NativeContext* context, uint instruction)
        {
            try { Owner(context)._owner._bus.AccumulatorLowRead((ushort)instruction); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadStack(Dynarec.NativeContext* context)
        {
            try { return Owner(context)._owner.ReadStack(); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteStack(Dynarec.NativeContext* context, uint value)
        {
            try { Owner(context)._owner.WriteStack(value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ShouldYield(Dynarec.NativeContext* context, uint cycles)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend._owner._cycles = unchecked(frontend._owner._cycles - checked((int)cycles));
                return frontend._owner._cycles <= 0 || frontend._changedEnd != 0 ||
                    Volatile.Read(ref frontend._owner._stopRequested) != 0 ||
                    frontend._owner._bus.ShouldYield ? 1u : 0u;
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private static void ValidateRam(ulong address)
        {
            if ((address & 1) != 0 || address > SspConstants.InternalRamBytes - sizeof(ushort))
                throw new InvalidOperationException(SspConstants.StateError);
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadRam(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                ValidateRam(address);
                return BinaryPrimitives.ReadUInt16LittleEndian(Owner(context)._owner._state.AsSpan((int)address, sizeof(ushort)));
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteRam(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try
            {
                ValidateRam(address);
                BinaryPrimitives.WriteUInt16LittleEndian(Owner(context)._owner._state.AsSpan((int)address, sizeof(ushort)), (ushort)value);
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }

        public void Dispose()
        {
            if (_disposed) return;
            EnsureIdle();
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
                finally { Release(_state); _state = null; _disposed = true; }
            }
            if (failure is not null) throw failure;
            void Release(IDisposable? item)
            {
                try { item?.Dispose(); }
                catch (Exception error) { failure = failure is null ? error : new AggregateException(failure, error); }
            }
        }

        private sealed class PinnedState : SafeHandle
        {
            private GCHandle _pin;
            internal PinnedState(byte[] state) : base(0, true)
            {
                _pin = GCHandle.Alloc(state, GCHandleType.Pinned);
                SetHandle(_pin.AddrOfPinnedObject());
            }
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            {
                _pin.Free(); handle = 0; return true;
            }
        }
        private sealed class ServiceOwner : SafeHandle
        {
            internal ServiceOwner(PortableFrontend owner) : base(0, true)
                => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
            public override bool IsInvalid => handle == 0;
            protected override bool ReleaseHandle()
            {
                GCHandle.FromIntPtr(handle).Free(); handle = 0; return true;
            }
        }
    }
}
