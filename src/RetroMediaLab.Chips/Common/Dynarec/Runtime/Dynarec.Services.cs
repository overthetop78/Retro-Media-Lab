using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ServiceDefinition
    {
        private readonly DataType[] _parameters;
        internal int Id { get; }
        internal nint Address { get; }
        internal DataType? Result { get; }
        internal ReadOnlySpan<DataType> Parameters => _parameters;
        internal ServiceEffects Effects { get; }
        internal bool WithContext { get; }
        // Lifetime protects only the function's executable code/library.
        // Per-CPU owners are borrowed by NativeRuntime.Run, never retained by the shared image.
        internal SafeHandle? Lifetime { get; }

        internal ServiceDefinition(int id, nint address, DataType? result,
            ReadOnlySpan<DataType> parameters, ServiceEffects effects,
            bool withContext, SafeHandle? lifetime = null)
        {
            if (id < 0 || address == 0) throw Errors.Create(ErrorCode.Service);
            ArgumentNullException.ThrowIfNull(effects);
            if (result is { } type) Scalar(type);
            foreach (DataType parameter in parameters) Scalar(parameter);
            Id = id;
            Address = address;
            Result = result;
            _parameters = parameters.ToArray();
            Effects = effects;
            WithContext = withContext;
            Lifetime = lifetime;
        }

        internal DataType[] NativeArguments(HostAbi abi)
        {
            var types = new DataType[_parameters.Length + (WithContext ? 1 : 0)];
            int first = WithContext ? 1 : 0;
            if (WithContext)
                types[0] = abi.PointerBytes == sizeof(long) ? DataType.I64 : DataType.I32;
            _parameters.CopyTo(types, first);
            return types;
        }

        private static void Scalar(DataType type)
        {
            if (type is not (DataType.I32 or DataType.I64 or DataType.F32 or DataType.F64))
                throw Errors.Create(ErrorCode.Service);
        }
    }

    internal sealed class ServiceCallSite
    {
        private readonly Value[] _arguments;
        internal int Service { get; }
        internal int FaultExitMap { get; }
        internal int SuccessExitMap { get; }
        internal ReadOnlySpan<Value> Arguments => _arguments;

        internal ServiceCallSite(int service, ReadOnlySpan<Value> arguments,
            int faultExitMap, int successExitMap)
        {
            if (service < 0 || faultExitMap < 0 || successExitMap < Limits.NoIndex)
                throw Errors.Create(ErrorCode.Service);
            Service = service;
            FaultExitMap = faultExitMap;
            SuccessExitMap = successExitMap;
            _arguments = arguments.ToArray();
        }
    }

    internal sealed class ServiceSet : IDisposable
    {
        private readonly object _gate = new();
        private readonly ServiceDefinition[] _definitions;
        private readonly List<SafeHandle> _lifetimes = [];
        private int _references = 1;
        private bool _ownerReleased;

        internal ServiceSet(ReadOnlySpan<ServiceDefinition> definitions)
        {
            _definitions = definitions.ToArray();
            _lifetimes.EnsureCapacity(_definitions.Length);
            try
            {
                for (int i = 0; i < _definitions.Length; i++)
                {
                    ServiceDefinition definition = _definitions[i];
                    if (definition is null || definition.Id != i)
                        throw Errors.Create(ErrorCode.Service);
                    if (definition.Lifetime is not { } lifetime) continue;
                    bool acquired = false;
                    try
                    {
                        lifetime.DangerousAddRef(ref acquired);
                        _lifetimes.Add(lifetime);
                        acquired = false;
                    }
                    finally { if (acquired) lifetime.DangerousRelease(); }
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // A cache entry retains this lease while its code can call a service.
        internal ServiceLease Retain()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int references = checked(_references + 1);
                var lease = new ServiceLease(this);
                _references = references;
                return lease;
            }
        }

        internal ServiceDefinition Get(int id)
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                if ((uint)id >= (uint)_definitions.Length)
                    throw Errors.Create(ErrorCode.Service);
                return _definitions[id];
            }
        }

        internal int Count
        {
            get
            {
                lock (_gate)
                {
                    ObjectDisposedException.ThrowIf(_references == 0, this);
                    return _definitions.Length;
                }
            }
        }

        internal int MaximumArgumentCount()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int maximum = 0;
                foreach (ServiceDefinition definition in _definitions)
                    maximum = Math.Max(maximum, checked(definition.Parameters.Length +
                        (definition.WithContext ? 1 : 0)));
                return maximum;
            }
        }

        internal bool UsesRuntimeTiming
        {
            get
            {
                foreach (ServiceDefinition definition in _definitions)
                    if (definition.Effects.Timing != TimingEffects.None) return true;
                return false;
            }
        }

        internal int MaximumOutgoingBytes(HostAbi abi)
        {
            ArgumentNullException.ThrowIfNull(abi);
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_references == 0, this);
                int maximum = abi.ShadowBytes;
                foreach (ServiceDefinition definition in _definitions)
                    foreach (ArgumentLocation argument in abi.Layout(definition.NativeArguments(abi)))
                        if (argument.Register < 0)
                            maximum = Math.Max(maximum, checked(argument.StackOffset -
                                abi.ReturnAddressBytes + argument.Bytes));
                return HostAbi.Align(maximum, Limits.StackAlignment);
            }
        }

        internal void Verify(IrRegion region, HostAbi abi)
        {
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                {
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        VerifyMemory(region, instruction, abi);
                        continue;
                    }
                    if (instruction.Op != IrOp.Service) continue;
                    if ((uint)instruction.Auxiliary >= (uint)region.Calls.Length)
                        throw Errors.Create(ErrorCode.Service);
                    ServiceCallSite call = region.Calls[instruction.Auxiliary];
                    ServiceDefinition definition = Get(call.Service);
                    if ((uint)call.FaultExitMap >= (uint)region.Exits.Length ||
                        (uint)call.SuccessExitMap >= (uint)region.Exits.Length ||
                        region.Exits[call.FaultExitMap].EffectCommitted ||
                        !region.Exits[call.SuccessExitMap].EffectCommitted ||
                        call.Arguments.Length != definition.Parameters.Length ||
                        (definition.Result is { } result
                            ? instruction.Result.IsNone || instruction.Result.Type != result
                            : !instruction.Result.IsNone))
                        throw Errors.Create(ErrorCode.Service);
                    for (int i = 0; i < call.Arguments.Length; i++)
                        if (call.Arguments[i].Type != definition.Parameters[i])
                            throw Errors.Create(ErrorCode.Service);
                    foreach (int field in definition.Effects.Reads.Fields)
                        if ((uint)field >= (uint)region.Fields.Length)
                            throw Errors.Create(ErrorCode.Service);
                    foreach (int field in definition.Effects.Writes.Fields)
                        if ((uint)field >= (uint)region.Fields.Length)
                            throw Errors.Create(ErrorCode.Service);
                    // The service owns fields that it writes. An exit snapshot
                    // must not overwrite those fields with pre-call SSA values.
                    foreach (StateBinding binding in region.Exits[call.SuccessExitMap].Bindings)
                        if (definition.Effects.Writes.Contains(binding.Field))
                            throw Errors.Create(ErrorCode.Service);
                }
        }

        private void VerifyMemory(IrRegion region, IrInstruction instruction, HostAbi abi)
        {
            MemoryAccess access = region.Accesses[instruction.Auxiliary];
            bool load = instruction.Op == IrOp.LoadMemory;
            Value value = load ? instruction.Result : instruction.B;
            ServiceDefinition definition = Get(load ? access.ReadService : access.WriteService);
            bool vector = value.Type == DataType.V128;
            DataType pointer = abi.PointerBytes == sizeof(ulong) ? DataType.I64 : DataType.I32;
            DataType scalar = value.Type is DataType.F32 or DataType.F64 ? value.Type
                : access.Bytes <= sizeof(uint) ? DataType.I32 : DataType.I64;
            int parameters = load && !vector ? 1 : 2;
            if (!definition.WithContext || definition.Parameters.Length != parameters ||
                definition.Parameters[0] != DataType.I64 ||
                definition.Result != (load && !vector ? scalar : (DataType?)null))
                throw Errors.Create(ErrorCode.Service);
            if (parameters == 2 && definition.Parameters[1] != (vector ? pointer : scalar))
                throw Errors.Create(ErrorCode.Service);
            foreach (int field in definition.Effects.Reads.Fields)
                if ((uint)field >= (uint)region.Fields.Length) throw Errors.Create(ErrorCode.Service);
            foreach (int field in definition.Effects.Writes.Fields)
                if ((uint)field >= (uint)region.Fields.Length) throw Errors.Create(ErrorCode.Service);
            foreach (StateBinding binding in region.Exits[(int)instruction.High].Bindings)
                if (definition.Effects.Writes.Contains(binding.Field)) throw Errors.Create(ErrorCode.Service);
        }

        ~ServiceSet() { try { Dispose(); } catch { } }
        public void Dispose()
        {
            lock (_gate)
            {
                if (_ownerReleased) return;
                _ownerReleased = true;
            }
            try { Release(); }
            finally { GC.SuppressFinalize(this); }
        }

        private void Release()
        {
            lock (_gate)
            {
                if (--_references != 0) return;
            }
            Exception? first = null;
            foreach (SafeHandle lifetime in _lifetimes)
                try { lifetime.DangerousRelease(); }
                catch (Exception error) { first ??= error; }
            _lifetimes.Clear();
            if (first is not null) throw Errors.Wrap(first);
        }

        internal sealed class ServiceLease : IDisposable
        {
            private ServiceSet? _owner;
            internal ServiceLease(ServiceSet owner) => _owner = owner;
            ~ServiceLease() { try { ReleaseOnce(); } catch { } }
            public void Dispose() { ReleaseOnce(); GC.SuppressFinalize(this); }
            private void ReleaseOnce() => Interlocked.Exchange(ref _owner, null)?.Release();
        }
    }
}
