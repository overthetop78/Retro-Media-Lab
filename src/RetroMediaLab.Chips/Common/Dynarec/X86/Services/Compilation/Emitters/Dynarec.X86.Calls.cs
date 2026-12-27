using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class X86CallEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ServiceSet _services;
        private readonly X86ValueEmitter _values;
        private readonly X86FloatingEmitter _floating;
        private readonly X86ControlEmitter _control;
        private readonly CallPreservation _preservation;
        private readonly RegionBudgetPlan _budget;
        private readonly IntelAssembler _assembler;
        private readonly Action<StateBinding> _materialize;
        internal int SpillBytes => _preservation.SpillBytes;
        internal int BufferOffset => _preservation.MemoryBufferOffset;

        internal X86CallEmitter(IrRegion region, HostLayout layout, ServiceSet services,
            X86ValueEmitter values, X86FloatingEmitter floating,
            X86ControlEmitter control, CallPreservation preservation,
            RegionBudgetPlan budget, Action<StateBinding> materialize)
        {
            if (layout.OutgoingBytes < services.MaximumOutgoingBytes(layout.Abi))
                throw Errors.Create(ErrorCode.Capacity);
            _region = region; _layout = layout; _services = services; _values = values;
            _floating = floating; _control = control; _preservation = preservation; _budget = budget;
            _assembler = values.Assembler; _materialize = materialize;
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
            ReadOnlySpan<NativeCallArgument> arguments, Value result, int faultMap, int successMap,
            int integerResultBytes = 0, bool signedResult = false, Action? captureResult = null)
        {
            if ((uint)faultMap >= (uint)_region.Exits.Length || (uint)successMap >= (uint)_region.Exits.Length ||
                arguments.Length != definition.Parameters.Length) throw Errors.Create(ErrorCode.Service);
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].Type != definition.Parameters[i]) throw Errors.Create(ErrorCode.Service);
            ReadOnlySpan<SavedRegister> saved = _preservation.At(block, position);
            foreach (SavedRegister register in saved)
            {
                if (register.Vector) _assembler.VectorMemory(false, register.Register, _layout.Spills, register.Offset);
                else _assembler.Store(register.Register, _layout.Spills, register.Offset, sizeof(uint));
            }
            foreach (StateBinding binding in _region.Exits[faultMap].Bindings)
                if (definition.Effects.Reads.Contains(binding.Field)) _materialize(binding);
            MarshalArguments(definition, arguments);
            if (_layout.GuestFloatingEnvironment)
            {
                _assembler.FloatingControl(false, _layout.Context, ContextOffsets.GuestMxcsr);
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.HostMxcsr);
            }
            _assembler.MoveImmediate(IntelRegisters.Accumulator, unchecked((uint)(nuint)definition.Address), false);
            _assembler.Call(IntelRegisters.Accumulator);
            if (_layout.GuestFloatingEnvironment)
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.GuestMxcsr);
            if (!result.IsNone) Capture(definition, result, integerResultBytes, signedResult);
            captureResult?.Invoke();
            for (int i = saved.Length - 1; i >= 0; i--)
            {
                SavedRegister register = saved[i];
                if (register.Vector) _assembler.VectorMemory(true, register.Register, _layout.Spills, register.Offset);
                else _assembler.Load(register.Register, _layout.Spills, register.Offset, sizeof(uint), false, false);
            }
            _control.EmitCallbackChecks(faultMap, successMap);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
                _control.EmitCallbackBudget(_budget.At(block, position), successMap);
        }
        private void Capture(ServiceDefinition definition, Value result, int bytes, bool signed)
        {
            if (result.Type is DataType.F32 or DataType.F64)
            {
                if (definition.Result != result.Type) throw Errors.Create(ErrorCode.Service);
                _assembler.StoreX87Return(result.Type, _layout.Spills, BufferOffset);
                _assembler.SseMemory(result.Type, true, IntelEncoding.VectorScratch, _layout.Spills, BufferOffset);
                _floating.Write(result, IntelEncoding.VectorScratch); return;
            }
            if (definition.Result is not (DataType.I32 or DataType.I64)) throw Errors.Create(ErrorCode.Service);
            if (bytes != 0 && bytes <= sizeof(uint))
                _assembler.ExtendRegister(IntelRegisters.Accumulator, IntelRegisters.Accumulator, bytes, signed, false);
            if (result.Type != DataType.I64)
            { _values.WriteInteger(result, IntelRegisters.Accumulator); return; }
            ValueLocation destination = _values.Allocation[result];
            if (!destination.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, destination.SpillOffset, sizeof(uint));
            if (definition.Result == DataType.I64 && (bytes == 0 || bytes == sizeof(ulong)))
                _assembler.Store(IntelRegisters.Data, _layout.Spills, destination.SpillOffset + sizeof(uint), sizeof(uint));
            else
            {
                if (signed && bytes != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftArithmetic, IntelRegisters.Accumulator,
                        PackedEncoding.Low32Bits - 1, false);
                else _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, destination.SpillOffset + sizeof(uint), sizeof(uint));
            }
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
                    capture = () =>
                    {
                        _assembler.SseMemory(DataType.V128, true, IntelEncoding.VectorScratch, _layout.Spills, BufferOffset);
                        _floating.Write(value, IntelEncoding.VectorScratch);
                    };
                else
                    _assembler.SseMemory(DataType.V128, false, _floating.Read(value, IntelEncoding.VectorScratch), _layout.Spills, BufferOffset);
            }
            else if (!load) arguments[1] = NativeCallArgument.From(value, definition.Parameters[1]);
            bool integer = value.Type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            Emit(block, position, definition, arguments, result,
                checked((int)instruction.Immediate), checked((int)instruction.High),
                load && integer ? access.Bytes : 0, access.Signed, capture);
        }
        private void MarshalArguments(ServiceDefinition definition, ReadOnlySpan<NativeCallArgument> arguments)
        {
            DataType[] types = definition.NativeArguments(_layout.Abi);
            ArgumentLocation[] locations = _layout.Abi.Layout(types);
            for (int i = 0; i < types.Length; i++)
            {
                ArgumentLocation target = locations[i];
                int offset = checked(target.StackOffset - _layout.Abi.ReturnAddressBytes);
                if (target.Register >= 0 || offset < 0 || offset > _layout.OutgoingBytes - target.Bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                if (definition.WithContext && i == 0)
                { _assembler.Store(_layout.Context, Limits.X86StackRegister, offset, sizeof(uint)); continue; }
                NativeCallArgument argument = arguments[i - (definition.WithContext ? 1 : 0)];
                if (argument.Kind == CallArgumentKind.SpillAddress)
                {
                    if (argument.Offset < 0 || argument.Offset > SpillBytes - Limits.CopyScratchBytes)
                        throw Errors.Create(ErrorCode.Capacity);
                    _assembler.Address(IntelRegisters.Accumulator, _layout.Spills, argument.Offset, false);
                    _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset, sizeof(uint));
                }
                else if (argument.Kind != CallArgumentKind.Value) throw Errors.Create(ErrorCode.Service);
                else if (types[i] is DataType.F32 or DataType.F64)
                    _assembler.SseMemory(types[i], false, _floating.Read(argument.Value, IntelEncoding.VectorScratch), Limits.X86StackRegister, offset);
                else if (types[i] == DataType.I64 && argument.Value.Type == DataType.I64)
                {
                    _values.WideValues.Read(argument.Value, IntelEncoding.VectorScratch);
                    _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, Limits.X86StackRegister, offset);
                }
                else
                {
                    int source = _values.ReadInteger(argument.Value, IntelRegisters.Accumulator);
                    _assembler.Store(source, Limits.X86StackRegister, offset, sizeof(uint));
                    if (types[i] == DataType.I64)
                    {
                        _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                        _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset + sizeof(uint), sizeof(uint));
                    }
                }
            }
        }
    }
}
