using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ArmCallEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ServiceSet _services;
        private readonly ArmValueEmitter _values;
        private readonly ArmFloatingEmitter _floating;
        private readonly ArmControlEmitter _control;
        private readonly CallPreservation _preservation;
        private readonly RegionBudgetPlan _budget;
        private readonly ArmAssembler _assembler;
        private readonly Action<StateBinding> _materialize;
        internal int SpillBytes { get; }
        internal int BufferOffset => _preservation.MemoryBufferOffset;

        internal ArmCallEmitter(IrRegion region, HostLayout layout, ServiceSet services,
            ArmValueEmitter values, ArmFloatingEmitter floating,
            ArmControlEmitter control, CallPreservation preservation,
            RegionBudgetPlan budget, Action<StateBinding> materialize)
        {
            if (layout.OutgoingBytes < services.MaximumOutgoingBytes(layout.Abi))
                throw Errors.Create(ErrorCode.Capacity);
            _region = region; _layout = layout; _services = services; _values = values;
            _floating = floating; _control = control; _preservation = preservation; _budget = budget;
            _assembler = values.Assembler; _materialize = materialize;
            SpillBytes = HostAbi.Align(checked(preservation.SpillBytes +
                services.MaximumArgumentCount() * sizeof(ulong)), Limits.StorageAlignmentBytes);
        }

        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            if (instruction.Op != IrOp.Service) return false;
            ServiceCallSite site = _region.Calls[instruction.Auxiliary];
            ServiceDefinition definition = _services.Get(site.Service);
            var arguments = new NativeCallArgument[site.Arguments.Length];
            for (int i = 0; i < arguments.Length; i++)
                arguments[i] = NativeCallArgument.From(site.Arguments[i], definition.Parameters[i]);
            Emit(block, position, definition, arguments, instruction.Result,
                site.FaultExitMap, site.SuccessExitMap);
            return true;
        }

        internal void Emit(int block, int position, ServiceDefinition definition,
            ReadOnlySpan<NativeCallArgument> arguments, Value result,
            int faultMap, int successMap, int integerResultBytes = 0,
            bool signedResult = false, Action? captureResult = null)
        {
            if ((uint)faultMap >= (uint)_region.Exits.Length ||
                (uint)successMap >= (uint)_region.Exits.Length ||
                arguments.Length != definition.Parameters.Length)
                throw Errors.Create(ErrorCode.Service);
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].Type != definition.Parameters[i])
                    throw Errors.Create(ErrorCode.Service);
            if (!result.IsNone && result.Type is DataType.F32 or DataType.F64)
            {
                if (definition.Result != result.Type) throw Errors.Create(ErrorCode.Service);
            }
            ReadOnlySpan<SavedRegister> saved = _preservation.At(block, position);
            foreach (SavedRegister register in saved)
            {
                if (register.Vector)
                    _assembler.VectorMemory(DataType.V128, false, register.Register, _layout.Spills, register.Offset);
                else _assembler.Store(register.Register, _layout.Spills, register.Offset, sizeof(ulong));
            }
            foreach (StateBinding binding in _region.Exits[faultMap].Bindings)
                if (definition.Effects.Reads.Contains(binding.Field)) _materialize(binding);
            MarshalArguments(definition, arguments);
            bool timing = definition.Effects.Timing != TimingEffects.None;
            if (timing)
            {
                _assembler.Store(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong));
                _assembler.Store(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong));
            }
            if (_layout.GuestFloatingEnvironment) SwapArmEnvironment(_assembler, _layout.Context, false);
            _assembler.MoveImmediate(ArmEncoding.Scratch, unchecked((ulong)definition.Address), true);
            _assembler.Call(ArmEncoding.Scratch);
            if (_layout.GuestFloatingEnvironment)
            {
                _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.GuestFpcr, sizeof(ulong), false, true);
                _assembler.FloatingControl(true, false, ArmEncoding.Scratch);
                _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.GuestFpsr, sizeof(ulong), false, true);
                _assembler.FloatingControl(true, true, ArmEncoding.Scratch);
            }
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
            {
                _assembler.Load(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
                _assembler.Load(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
            }
            if (!result.IsNone)
            {
                if (result.Type is DataType.F32 or DataType.F64)
                    _floating.Write(result, ArmEncoding.VectorReturnRegister);
                else
                {
                    if (definition.Result is not (DataType.I32 or DataType.I64))
                        throw Errors.Create(ErrorCode.Service);
                    if (integerResultBytes != 0)
                        _assembler.Extend(ArmEncoding.IntegerReturnRegister, ArmEncoding.IntegerReturnRegister, integerResultBytes, signedResult, result.Type == DataType.I64);
                    else if (definition.Result == DataType.I32 && result.Type == DataType.I64)
                        _assembler.Move(ArmEncoding.IntegerReturnRegister, ArmEncoding.IntegerReturnRegister, false);
                    _values.WriteInteger(result, ArmEncoding.IntegerReturnRegister);
                }
            }
            captureResult?.Invoke();
            for (int i = saved.Length - 1; i >= 0; i--)
            {
                SavedRegister register = saved[i];
                if (register.Vector)
                    _assembler.VectorMemory(DataType.V128, true, register.Register, _layout.Spills, register.Offset);
                else _assembler.Load(register.Register, _layout.Spills, register.Offset, sizeof(ulong), false, true);
            }
            _control.EmitCallbackChecks(faultMap, successMap);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
                _control.EmitCallbackBudget(_budget.At(block, position), successMap);
        }

        internal void EmitMemory(int block, int position, IrInstruction instruction)
        {
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            bool load = instruction.Op == IrOp.LoadMemory;
            Value value = load ? instruction.Result : instruction.B;
            ServiceDefinition definition = _services.Get(load ? access.ReadService : access.WriteService);
            var arguments = new NativeCallArgument[definition.Parameters.Length];
            arguments[0] = NativeCallArgument.From(instruction.A, DataType.I64);
            Action? capture = null;
            Value result = load ? instruction.Result : Value.None;
            if (value.Type == DataType.V128)
            {
                result = Value.None;
                arguments[1] = NativeCallArgument.Buffer(_layout.Abi, BufferOffset);
                if (load)
                {
                    capture = () =>
                    {
                        ValueLocation target = _values.Allocation[value];
                        int register = target.IsSpilled ? ArmEncoding.VectorScratch : target.Register;
                        _assembler.VectorMemory(DataType.V128, true, register, _layout.Spills, BufferOffset);
                        _floating.Write(value, register);
                    };
                }
                else
                {
                    int source = _floating.Read(value, ArmEncoding.VectorScratch);
                    _assembler.VectorMemory(DataType.V128, false, source, _layout.Spills, BufferOffset);
                }
            }
            else if (!load)
                arguments[1] = NativeCallArgument.From(value, definition.Parameters[1]);
            bool integer = value.Type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            Emit(block, position, definition, arguments, result,
                checked((int)instruction.Immediate), checked((int)instruction.High),
                load && integer ? access.Bytes : 0, access.Signed, capture);
        }

        private void MarshalArguments(ServiceDefinition definition, ReadOnlySpan<NativeCallArgument> arguments)
        {
            DataType[] types = definition.NativeArguments(_layout.Abi);
            ArgumentLocation[] locations = _layout.Abi.Layout(types);
            var sources = new NativeCallArgument[types.Length];
            int first = definition.WithContext ? 1 : 0;
            if (definition.WithContext) sources[0] = NativeCallArgument.Context(_layout.Abi);
            arguments.CopyTo(sources.AsSpan(first));
            var physical = new PhysicalCopy[types.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                NativeCallArgument argument = sources[i];
                if (argument.Kind == CallArgumentKind.Context)
                    physical[i] = new(types[i], Value.None, new(_layout.Context, Limits.NoIndex), default);
                else if (argument.Kind == CallArgumentKind.Value)
                {
                    Value value = argument.Value;
                    if (value.IsNone) throw Errors.Create(ErrorCode.Service);
                    if (value.Type != types[i])
                    {
                        if (Vector(value.Type) || Vector(types[i])) throw Errors.Create(ErrorCode.Service);
                        int source = _values.ReadInteger(value, ArmEncoding.Scratch);
                        int offset = checked(_preservation.SpillBytes + i * sizeof(ulong));
                        _assembler.Store(source, _layout.Spills, offset, Bytes(types[i]));
                        physical[i] = new(types[i], Value.None, new(Limits.NoIndex, offset), default);
                    }
                    else
                    {
                        Value constant = _values.IsConstant(value, out _, out _) ? value : Value.None;
                        physical[i] = new(types[i], constant,
                            constant.IsNone ? _values.Allocation[value] : default, default);
                    }
                }
                else if (argument.Kind == CallArgumentKind.SpillAddress)
                {
                    if (argument.Offset < 0 || argument.Offset > SpillBytes - Limits.CopyScratchBytes)
                        throw Errors.Create(ErrorCode.Capacity);
                }
                else throw Errors.Create(ErrorCode.Service);
            }

            // Stack arguments are written before any argument register is overwritten.
            for (int i = 0; i < sources.Length; i++)
            {
                ArgumentLocation location = locations[i];
                if (location.Register >= 0) continue;
                int offset = checked(location.StackOffset - _layout.Abi.ReturnAddressBytes);
                if (offset < 0 || offset > _layout.OutgoingBytes - location.Bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                if (sources[i].Kind == CallArgumentKind.SpillAddress)
                {
                    ArgumentAddress(ArmEncoding.Scratch, sources[i].Offset);
                    _assembler.Store(ArmEncoding.Scratch, Limits.Arm64StackRegister, offset, sizeof(ulong));
                }
                else
                {
                    PhysicalCopy source = physical[i];
                    if (Vector(types[i]))
                    {
                        ReadVectorSource(source, ArmEncoding.VectorScratch);
                        _assembler.VectorMemory(types[i], false, ArmEncoding.VectorScratch, Limits.Arm64StackRegister, offset);
                    }
                    else
                    {
                        ReadIntegerSource(source, ArmEncoding.Scratch);
                        _assembler.Store(ArmEncoding.Scratch, Limits.Arm64StackRegister, offset, Bytes(types[i]));
                    }
                }
            }
            var moves = new List<PhysicalCopy>();
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind != CallArgumentKind.SpillAddress)
                    moves.Add(physical[i] with { Destination = new(locations[i].Register, Limits.NoIndex) });
            foreach (PhysicalCopy copy in ParallelCopies.SchedulePhysical(moves.ToArray(), _preservation.CopyScratchOffset))
            {
                if (Vector(copy.Type)) _floating.Copy(copy);
                else _values.CopyInteger(copy);
            }
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind == CallArgumentKind.SpillAddress)
                    ArgumentAddress(locations[i].Register, sources[i].Offset);
        }

        private void ArgumentAddress(int destination, int offset)
        {
            if (offset <= ArmEncoding.ImmediateMaximum)
                _assembler.AddImmediate(destination, _layout.Spills, offset, true);
            else
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)offset, true);
                _assembler.Arithmetic(IrOp.Add, destination, _layout.Spills, ArmEncoding.ThirdScratch, true);
            }
        }

        private void ReadIntegerSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _values.ReadInteger(source.Constant, target);
                if (register != target) _assembler.Move(target, register, source.Type == DataType.I64);
            }
            else if (source.Source.IsSpilled)
                _assembler.Load(target, _layout.Spills, source.Source.SpillOffset,
                    Bytes(source.Type), false, source.Type == DataType.I64);
            else _assembler.Move(target, source.Source.Register, source.Type == DataType.I64);
        }
        private void ReadVectorSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _floating.Read(source.Constant, target);
                if (register != target) _assembler.VectorMove(source.Type, target, register);
            }
            else if (source.Source.IsSpilled)
                _assembler.VectorMemory(source.Type, true, target, _layout.Spills, source.Source.SpillOffset);
            else _assembler.VectorMove(source.Type, target, source.Source.Register);
        }
        private static bool Vector(DataType type) => type is DataType.F32 or DataType.F64 or DataType.V128;
    }
}
