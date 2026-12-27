using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class X86ControlEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X86ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly DispatchGeometry _dispatch;
        private readonly int[] _blocks;
        private readonly Action<StateBinding> _materialize;
        private readonly Action<int, int> _phiEdge;
        private readonly Dictionary<(ExitReason Reason, int Map), int> _exits = [];
        private readonly Dictionary<int, int> _serviceExits = [];

        internal X86ControlEmitter(IrRegion region, HostLayout layout,
            X86ValueEmitter values, DispatchGeometry dispatch,
            Action<StateBinding> materialize, Action<int, int> phiEdge)
        {
            dispatch.Validate();
            _region = region; _layout = layout; _values = values;
            _assembler = values.Assembler; _dispatch = dispatch;
            _materialize = materialize; _phiEdge = phiEdge;
            _blocks = new int[region.Blocks.Length];
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = _assembler.Code.Label();
        }

        internal void BeginBlock(int block) => _assembler.Code.Bind(_blocks[block]);

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.Guard)
            {
                ExitReason reason = (ExitReason)instruction.Immediate;
                if (instruction.Immediate > uint.MaxValue || !Enum.IsDefined(reason) || reason == ExitReason.None)
                    throw Errors.Create(ErrorCode.Graph);
                if (_values.IsConstant(instruction.A, out ulong value, out _))
                {
                    if (value == 0) _assembler.Jump(ExitLabel(reason, instruction.Auxiliary));
                }
                else
                {
                    _values.JumpIf(instruction.A, false, ExitLabel(reason, instruction.Auxiliary));
                }
                return true;
            }
            if (instruction.Op == IrOp.BudgetGuard)
            {
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                    ContextOffsets.Pending, sizeof(uint), false, false);
                _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition,
                    ExitLabel(ExitReason.Pending, instruction.Auxiliary));
                CompareBudget(instruction.Immediate);
                _assembler.JumpCondition(IntelEncoding.BelowCondition,
                    ExitLabel(ExitReason.Budget, instruction.Auxiliary));
                return true;
            }
            if (instruction.Op == IrOp.ChargeCycles)
            {
                if (instruction.Immediate != 0)
                {
                    _values.WideValues.Constant(instruction.Immediate, IntelEncoding.SecondVectorScratch);
                    if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                    {
                        _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
                        _assembler.PackedRegister(PackedEncoding.Subtract64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                        _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Budget);
                    }
                    _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Executed);
                    _assembler.PackedRegister(PackedEncoding.Add64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                    _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Context, ContextOffsets.Executed);
                }
                return true;
            }
            return false;
        }

        internal void EndBlock(IrBlock block, int nextBlock)
        {
            Terminal end = block.Terminal;
            switch (end.Kind)
            {
                case TerminalKind.Jump:
                    _phiEdge(block.Id, end.Taken);
                    if (end.Taken != nextBlock) _assembler.Jump(_blocks[end.Taken]);
                    break;
                case TerminalKind.Branch:
                    if (nextBlock == end.Taken && _region.Blocks[end.NotTaken].Phis.IsEmpty)
                    {
                        _values.JumpIf(end.Condition, false, _blocks[end.NotTaken]);
                        _phiEdge(block.Id, end.Taken);
                        break;
                    }
                    if (nextBlock == end.NotTaken && _region.Blocks[end.Taken].Phis.IsEmpty)
                    {
                        _values.JumpIf(end.Condition, true, _blocks[end.Taken]);
                        _phiEdge(block.Id, end.NotTaken);
                        break;
                    }
                    int otherwise = _assembler.Code.Label();
                    _values.JumpIf(end.Condition, false, otherwise);
                    _phiEdge(block.Id, end.Taken);
                    _assembler.Jump(_blocks[end.Taken]);
                    _assembler.Code.Bind(otherwise);
                    _phiEdge(block.Id, end.NotTaken);
                    _assembler.Jump(_blocks[end.NotTaken]);
                    break;
                case TerminalKind.Exit:
                    if (end.Reason == ExitReason.None &&
                        _layout.TimingModel == ExecutionTimingModel.GuestCounter)
                    {
                        _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                            ContextOffsets.Pending, sizeof(uint), false, false);
                        _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                        _assembler.JumpCondition(IntelEncoding.NotEqualCondition,
                            ExitLabel(ExitReason.Pending, end.ExitMap));
                    }
                    EmitExit(end.Reason, end.ExitMap);
                    break;
                default:
                    throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void EmitCallbackBudget(ulong required, int successMap)
        {
            if (required == 0) return;
            CompareBudget(required);
            _assembler.JumpCondition(IntelEncoding.BelowCondition,
                ExitLabel(ExitReason.Budget, successMap));
        }

        internal void EmitCallbackChecks(int faultMap, int successMap)
        {
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Reason, sizeof(uint), false, false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)ExitReason.Fault, false);
            _assembler.JumpCondition(IntelEncoding.EqualCondition, ExitLabel(ExitReason.Fault, faultMap));
            _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
            if (!_serviceExits.TryGetValue(successMap, out int label))
            {
                label = _assembler.Code.Label();
                _serviceExits.Add(successMap, label);
            }
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, label);
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Pending, sizeof(uint), false, false);
            _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, ExitLabel(ExitReason.Pending, successMap));
        }

        internal void EmitColdExits()
        {
            foreach (var pair in _exits)
            {
                _assembler.Code.Bind(pair.Value);
                EmitExit(pair.Key.Reason, pair.Key.Map);
            }
            foreach (var pair in _serviceExits)
            {
                _assembler.Code.Bind(pair.Value);
                EmitExit(ExitReason.Service, pair.Key, true);
            }
        }

        private int ExitLabel(ExitReason reason, int map)
        {
            if ((uint)map >= (uint)_region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
            if (_exits.TryGetValue((reason, map), out int label)) return label;
            label = _assembler.Code.Label();
            _exits.Add((reason, map), label);
            return label;
        }

        private void CompareBudget(ulong cycles)
        {
            int done = _assembler.Code.Label();
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Budget + sizeof(uint), sizeof(uint), false, false);
            _assembler.MoveImmediate(IntelRegisters.Count, cycles >> PackedEncoding.Low32Bits, false);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, done);
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.Budget, sizeof(uint), false, false);
            _assembler.MoveImmediate(IntelRegisters.Count, (uint)cycles, false);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.Code.Bind(done);
        }

        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = target.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, target.Pc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _))
                StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                int differentDomain = dynamicFields == 0 ? Limits.NoIndex : _assembler.Code.Label();
                if (differentDomain >= 0)
                {
                    CompareDynamic(LocationField.Mode, _region.Location.Mode, differentDomain);
                    CompareDynamic(LocationField.Variant, _region.Location.Variant, differentDomain);
                    CompareDynamic(LocationField.MemoryView, _region.Location.MemoryView, differentDomain);
                    CompareDynamic(LocationField.Continuation, _region.Location.Continuation, differentDomain);
                }
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                if (differentDomain >= 0)
                {
                    _assembler.Code.Bind(differentDomain);
                    ReturnToHost(ExitReason.CodeMissing, mapIndex);
                }
                return;
            }
            if (preserveReason) ReturnWithExistingReason(mapIndex);
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone)
                {
                    if (!_values.IsConstant(dynamic, out fixedValue, out _))
                    {
                        StoreDynamicLocation(field, dynamic);
                        dynamicFields |= 1u << (int)field;
                        return false;
                    }
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                int offset = checked(ContextOffsets.Location + LocationOffset(field));
                ComparePart(offset, unchecked((uint)expected));
                if (field != LocationField.Continuation)
                    ComparePart(offset + sizeof(uint), unchecked((uint)(expected >> PackedEncoding.Low32Bits)));

                void ComparePart(int address, uint value)
                {
                    _assembler.Load(IntelRegisters.Accumulator, _layout.Context, address, sizeof(uint), false, false);
                    _assembler.MoveImmediate(IntelRegisters.Data, value, false);
                    _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Data, false);
                    _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
                }
            }
        }

        private void StoreDynamicLocation(LocationField field, Value value)
        {
            int offset = checked(ContextOffsets.Location + LocationOffset(field));
            if (field == LocationField.Continuation)
            {
                int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
                _assembler.Store(source, _layout.Context, offset, sizeof(uint));
            }
            else
            {
                _values.WideValues.Part(value, false, IntelRegisters.Accumulator);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Context, offset, sizeof(uint));
                _values.WideValues.Part(value, true, IntelRegisters.Accumulator);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Context, offset + sizeof(uint), sizeof(uint));
            }
        }

        private static int LocationOffset(LocationField field) => field switch
        {
            LocationField.Pc => LocationOffsets.Pc,
            LocationField.Mode => LocationOffsets.Mode,
            LocationField.Variant => LocationOffsets.Variant,
            LocationField.MemoryView => LocationOffsets.MemoryView,
            LocationField.Continuation => LocationOffsets.Continuation,
            _ => throw Errors.Create(ErrorCode.Graph)
        };

        private void ReturnToHost(ExitReason reason, int mapIndex)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)reason, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.Reason, sizeof(uint));
            ReturnWithExistingReason(mapIndex);
        }

        private void ReturnWithExistingReason(int mapIndex)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)mapIndex, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.ExitMap, sizeof(uint));
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.ReturnAddress, sizeof(uint), false, false);
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }

        private void DispatchDynamic(int map)
        {
            int invalid = _assembler.Code.Label();
            int pc = checked(ContextOffsets.Location + LocationOffsets.Pc);
            if (_dispatch.AddressBits < Limits.AddressBits)
            {
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context, pc + sizeof(uint), sizeof(uint), false, false);
                if (_dispatch.AddressBits > PackedEncoding.Low32Bits)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator,
                        (byte)(_dispatch.AddressBits - PackedEncoding.Low32Bits), false);
                _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
                if (_dispatch.AddressBits < PackedEncoding.Low32Bits)
                {
                    _assembler.Load(IntelRegisters.Accumulator, _layout.Context, pc, sizeof(uint), false, false);
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, (byte)_dispatch.AddressBits, false);
                    _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                    _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
                }
            }
            if (_dispatch.AlignmentShift != 0)
            {
                _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, pc);
                _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.LeftGroup,
                    IntelEncoding.VectorScratch, (byte)(PackedEncoding.QuadwordBits - _dispatch.AlignmentShift));
                _assembler.VectorBits(false, IntelEncoding.VectorScratch, IntelRegisters.Accumulator, false);
                _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, IntelEncoding.VectorScratch, PackedEncoding.Low32Bits);
                _assembler.VectorBits(false, IntelEncoding.VectorScratch, IntelRegisters.Count, false);
                _assembler.Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
            }
            _assembler.Load(IntelRegisters.Count, _layout.Context, ContextOffsets.Dispatch, sizeof(uint), false, false);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Context, pc);
                int shift = checked(_dispatch.AlignmentShift + level * Limits.DispatchIndexBits);
                if (shift != 0)
                    _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, IntelEncoding.VectorScratch, (byte)shift);
                _assembler.VectorBits(false, IntelEncoding.VectorScratch, IntelRegisters.Accumulator, false);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, false);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer32Shift, false);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(uint), false, false);
            }
            _assembler.JumpRegister(IntelRegisters.Count);
            _assembler.Code.Bind(invalid);
            ReturnToHost(ExitReason.Unsupported, map);
        }
        private void StoreLocation(int offset, ulong value, int bytes)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)value, false);
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context,
                checked(ContextOffsets.Location + offset), sizeof(uint));
            if (bytes == sizeof(ulong))
            {
                _assembler.MoveImmediate(IntelRegisters.Accumulator, value >> PackedEncoding.Low32Bits, false);
                _assembler.Store(IntelRegisters.Accumulator, _layout.Context,
                    checked(ContextOffsets.Location + offset + sizeof(uint)), sizeof(uint));
            }
        }
        private void DispatchConstant(ulong pc)
        {
            if ((_dispatch.AddressBits < Limits.AddressBits && (pc >> _dispatch.AddressBits) != 0) ||
                (pc & ((1UL << _dispatch.AlignmentShift) - 1)) != 0) throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _dispatch.AlignmentShift;
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context, ContextOffsets.Dispatch, sizeof(uint), false, false);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                    checked(part * sizeof(uint)), sizeof(uint), false, false);
            }
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }
    }
}
