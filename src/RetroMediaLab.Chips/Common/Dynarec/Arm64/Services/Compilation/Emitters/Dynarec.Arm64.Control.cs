using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ArmControlEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ArmValueEmitter _values;
        private readonly ArmAssembler _assembler;
        private readonly DispatchGeometry _dispatch;
        private readonly int[] _blocks;
        private readonly Action<StateBinding> _materialize;
        private readonly Action<int, int> _phiEdge;
        private readonly Dictionary<(ExitReason Reason, int Map), int> _exits = [];
        private readonly Dictionary<int, int> _serviceExits = [];

        internal ArmControlEmitter(IrRegion region, HostLayout layout,
            ArmValueEmitter values, DispatchGeometry dispatch,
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
                CheckPending(instruction.Auxiliary);
                CompareBudget(instruction.Immediate);
                _assembler.Jump(ExitLabel(ExitReason.Budget, instruction.Auxiliary), ArmEncoding.BelowCondition);
                return true;
            }
            if (instruction.Op == IrOp.ChargeCycles)
            {
                if (instruction.Immediate != 0)
                {
                    _assembler.MoveImmediate(ArmEncoding.Scratch, instruction.Immediate, true);
                    if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                        _assembler.Arithmetic(IrOp.Subtract, _layout.Budget,
                            _layout.Budget, ArmEncoding.Scratch, true);
                    _assembler.Arithmetic(IrOp.Add, _layout.Executed,
                        _layout.Executed, ArmEncoding.Scratch, true);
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
                    _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
                    _assembler.Code.Bind(otherwise);
                    _phiEdge(block.Id, end.NotTaken); _assembler.Jump(_blocks[end.NotTaken]);
                    break;
                case TerminalKind.Exit:
                    if (end.Reason == ExitReason.None &&
                        _layout.TimingModel == ExecutionTimingModel.GuestCounter)
                        CheckPending(end.ExitMap);
                    EmitExit(end.Reason, end.ExitMap);
                    break;
                default: throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void EmitCallbackBudget(ulong required, int successMap)
        {
            if (required == 0) return;
            CompareBudget(required);
            _assembler.Jump(ExitLabel(ExitReason.Budget, successMap), ArmEncoding.BelowCondition);
        }

        internal void EmitCallbackChecks(int faultMap, int successMap)
        {
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Reason, sizeof(uint), false, false);
            _assembler.MoveImmediate(ArmEncoding.SecondScratch, (uint)ExitReason.Fault, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.SecondScratch, false);
            _assembler.Jump(ExitLabel(ExitReason.Fault, faultMap), ArmEncoding.EqualCondition);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.RegisterMask, false);
            if (!_serviceExits.TryGetValue(successMap, out int label))
            { label = _assembler.Code.Label(); _serviceExits.Add(successMap, label); }
            _assembler.Jump(label, ArmEncoding.NotEqualCondition);
            CheckPending(successMap);
        }

        internal void EmitColdExits()
        {
            foreach (var pair in _exits)
            { _assembler.Code.Bind(pair.Value); EmitExit(pair.Key.Reason, pair.Key.Map); }
            foreach (var pair in _serviceExits)
            { _assembler.Code.Bind(pair.Value); EmitExit(ExitReason.Service, pair.Key, true); }
        }

        private int ExitLabel(ExitReason reason, int map)
        {
            if ((uint)map >= (uint)_region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
            if (_exits.TryGetValue((reason, map), out int label)) return label;
            label = _assembler.Code.Label(); _exits.Add((reason, map), label); return label;
        }
        private void CompareBudget(ulong required)
        {
            _assembler.MoveImmediate(ArmEncoding.Scratch, required, true);
            _assembler.Compare(_layout.Budget, ArmEncoding.Scratch, true);
        }
        private void CheckPending(int map)
        {
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Pending, sizeof(uint), false, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.RegisterMask, false);
            _assembler.Jump(ExitLabel(ExitReason.Pending, map), ArmEncoding.NotEqualCondition);
        }

        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            Value pc = map.Dynamic(LocationField.Pc);
            ulong targetPc = map.Location.Pc;
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out targetPc, out _);
            if (constantPc) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamic(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, map.Location.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, map.Location.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, map.Location.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, map.Location.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                int differentDomain = dynamicFields == 0 ? -1 : _assembler.Code.Label();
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
            }
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex, preserveReason);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone && !_values.IsConstant(dynamic, out fixedValue, out _))
                { StoreDynamic(field, dynamic); dynamicFields |= 1u << (int)field; return false; }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                bool wide = field != LocationField.Continuation;
                _assembler.Load(ArmEncoding.Scratch, _layout.Context,
                    checked(ContextOffsets.Location + LocationOffset(field)),
                    wide ? sizeof(ulong) : sizeof(uint), false, true);
                _assembler.MoveImmediate(ArmEncoding.SecondScratch, expected, wide);
                _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.SecondScratch, wide);
                _assembler.Jump(different, ArmEncoding.NotEqualCondition);
            }
        }

        private void ReturnToHost(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if (!preserveReason)
            {
                _assembler.MoveImmediate(ArmEncoding.Scratch, (uint)reason, false);
                _assembler.Store(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Reason, sizeof(uint));
            }
            _assembler.MoveImmediate(ArmEncoding.Scratch, (uint)mapIndex, false);
            _assembler.Store(ArmEncoding.Scratch, _layout.Context, ContextOffsets.ExitMap, sizeof(uint));
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
            _assembler.JumpRegister(ArmEncoding.Scratch);
        }
        private void StoreLocation(int offset, ulong value, int bytes)
        {
            _assembler.MoveImmediate(ArmEncoding.Scratch, value, bytes == sizeof(ulong));
            _assembler.Store(ArmEncoding.Scratch, _layout.Context, checked(ContextOffsets.Location + offset), bytes);
        }
        private void StoreDynamic(LocationField field, Value value)
        {
            int source = _values.ReadInteger(value, ArmEncoding.Scratch);
            _assembler.Store(source, _layout.Context, checked(ContextOffsets.Location + LocationOffset(field)),
                field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
        }
        private static int LocationOffset(LocationField field) => field switch
        {
            LocationField.Pc => LocationOffsets.Pc, LocationField.Mode => LocationOffsets.Mode,
            LocationField.Variant => LocationOffsets.Variant, LocationField.MemoryView => LocationOffsets.MemoryView,
            LocationField.Continuation => LocationOffsets.Continuation,
            _ => throw Errors.Create(ErrorCode.Graph)
        };

        private void DispatchConstant(ulong pc)
        {
            if ((_dispatch.AddressBits < Limits.AddressBits && (pc >> _dispatch.AddressBits) != 0) ||
                (pc & ((1UL << _dispatch.AlignmentShift) - 1)) != 0) throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _dispatch.AlignmentShift;
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                _assembler.Load(ArmEncoding.Scratch, ArmEncoding.Scratch, checked(part * sizeof(ulong)), sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(ArmEncoding.Scratch);
        }

        private void DispatchDynamic(int map)
        {
            int invalid = _assembler.Code.Label();
            _assembler.Load(ArmEncoding.SecondScratch, _layout.Context,
                checked(ContextOffsets.Location + LocationOffsets.Pc), sizeof(ulong), false, true);
            if (_dispatch.AddressBits < Limits.AddressBits)
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, _dispatch.AddressBits, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(invalid, ArmEncoding.NotEqualCondition);
            }
            if (_dispatch.AlignmentShift != 0)
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (1UL << _dispatch.AlignmentShift) - 1, true);
                _assembler.Arithmetic(IrOp.And, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(invalid, ArmEncoding.NotEqualCondition);
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.SecondScratch,
                    ArmEncoding.SecondScratch, _dispatch.AlignmentShift, true);
            }
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, level * Limits.DispatchIndexBits, true);
                _assembler.Extend(ArmEncoding.ThirdScratch, ArmEncoding.ThirdScratch, sizeof(byte), false, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.ThirdScratch,
                    ArmEncoding.ThirdScratch, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
                _assembler.Load(ArmEncoding.Scratch, ArmEncoding.Scratch, 0, sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(ArmEncoding.Scratch);
            _assembler.Code.Bind(invalid);
            ReturnToHost(ExitReason.Unsupported, map);
        }
    }
}
