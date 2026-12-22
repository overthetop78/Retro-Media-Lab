using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static NativeImage EmitX64Entry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.X64)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new IntelAssembler(true);
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        ReadOnlySpan<int> general = layout.Abi.SavedGeneral;
        ReadOnlySpan<int> vectors = layout.UsesVectorRegisters
            ? layout.Abi.SavedVectors : ReadOnlySpan<int>.Empty;
        int pushed = checked(general.Length * layout.Abi.PointerBytes);
        int payload = checked(layout.OutgoingBytes +
            vectors.Length * Limits.X64PreservedVectorBytes);
        int frameBytes = layout.Abi.CallFrameBytes(payload, pushed);
        int stack = Limits.X86StackRegister;
        foreach (int register in general)
        {
            assembler.Push(register);
            actions.Add(new(code.Position, FrameActionKind.PushGeneral,
                register, layout.Abi.PointerBytes, 0));
        }
        if (frameBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Subtract, stack, frameBytes, true);
            actions.Add(new(code.Position, FrameActionKind.Allocate,
                Limits.NoIndex, frameBytes, 0));
        }
        for (int i = 0; i < vectors.Length; i++)
        {
            int offset = checked(layout.OutgoingBytes + i * Limits.X64PreservedVectorBytes);
            assembler.VectorMemory(false, vectors[i], stack, offset);
            actions.Add(new(code.Position, FrameActionKind.SaveVector,
                vectors[i], Limits.X64PreservedVectorBytes, offset));
        }
        int prologueBytes = code.Position;
        int contextArgument = layout.Abi.Layout([DataType.I64])[0].Register;
        assembler.Move(layout.Context, contextArgument, true);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(ulong), false, true);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(ulong), false, true);
        assembler.Load(layout.Memory, layout.Context, ContextOffsets.Memory, sizeof(ulong), false, true);
        assembler.Load(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
        assembler.Load(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.HostMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.GuestMxcsr);
        }
        int epilogue = code.Label();
        assembler.LoadAddress(IntelRegisters.Accumulator, epilogue);
        assembler.Store(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(ulong));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.DispatchAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(IntelRegisters.Accumulator);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        assembler.Store(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong));
        assembler.Store(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong));
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.GuestMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.HostMxcsr);
        }
        for (int i = vectors.Length - 1; i >= 0; i--)
        {
            int offset = checked(layout.OutgoingBytes + i * Limits.X64PreservedVectorBytes);
            assembler.VectorMemory(true, vectors[i], stack, offset);
            epilogueActions.Add(new(code.Position, FrameActionKind.RestoreVector,
                vectors[i], Limits.X64PreservedVectorBytes, offset));
        }
        if (frameBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Add, stack, frameBytes, true);
            epilogueActions.Add(new(code.Position, FrameActionKind.Release, Limits.NoIndex, frameBytes, 0));
        }
        for (int i = general.Length - 1; i >= 0; i--)
        {
            assembler.Pop(general[i]);
            epilogueActions.Add(new(code.Position, FrameActionKind.PopGeneral, general[i], sizeof(ulong), 0));
        }
        assembler.Return();
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(pushed + frameBytes), actions.ToArray(), address => code.Finish(address), epilogueActions.ToArray());
    }
    internal sealed class X64ValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly IntelAssembler _assembler;
        private readonly ComparisonBranches _branchComparisons;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal IntelAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;

        internal X64ValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler)
        {
            if (layout.Target.Architecture != HostArchitecture.X64)
                throw Errors.Create(ErrorCode.Target);
            if ((allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _branchComparisons = new(region, layout.Abi.PointerBytes);
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length];
            _high = new ulong[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                    {
                        _constant[instruction.Result.Id] = true;
                        _low[instruction.Result.Id] = instruction.Immediate;
                        _high[instruction.Result.Id] = instruction.High;
                    }
        }

        internal bool IsConstant(Value value, out ulong low, out ulong high)
        {
            low = _low[value.Id]; high = _high[value.Id];
            return _constant[value.Id];
        }

        internal int ReadInteger(Value value, int scratch)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_constant[value.Id])
            {
                _assembler.MoveImmediate(scratch, _low[value.Id], Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value result, int source, bool normalize = true)
        {
            ValueLocation destination = _allocation[result];
            if (destination.IsSpilled)
            {
                // A narrow store performs truncation without changing a live source.
                _assembler.Store(source, _layout.Spills, destination.SpillOffset, Bytes(result.Type));
                return;
            }
            if (destination.Register != source)
                _assembler.Move(destination.Register, source, Wide(result));
            if (normalize && Bytes(result.Type) < sizeof(uint))
                _assembler.ArithmeticImmediate(IrOp.And, destination.Register,
                    checked((1 << (Bytes(result.Type) * Limits.ByteBits)) - 1), false);
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelRegisters.Accumulator : copy.Destination.Register;
            if (!copy.Constant.IsNone)
                source = ReadInteger(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.Load(scratch, _layout.Spills,
                    copy.Source.SpillOffset, Bytes(copy.Type), false, copy.Type == DataType.I64);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.Store(source, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
            else if (copy.Destination.Register != source)
                _assembler.Move(copy.Destination.Register, source, copy.Type == DataType.I64);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (_branchComparisons.Folded(instruction.Result)) return true;
            Value result = instruction.Result;
            if (instruction.Op == IrOp.ClearFloatingStatus)
            {
                if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                _assembler.ClearFloatingStatus(_layout.Context);
                return true;
            }
            if (instruction.Op == IrOp.Constant) return true;
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Integer(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                int index = instruction.B.IsNone ? Limits.NoIndex : ReadInteger(instruction.B, IntelRegisters.Count);
                _assembler.Store(source, _layout.State, field.Offset, Bytes(field.Type), index);
                return true;
            }
            if (result.IsNone || !Integer(result.Type)) return false;
            int target = Target(result);
            switch (instruction.Op)
            {
                case IrOp.ReadFloatingStatus:
                    if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                    _assembler.ReadFloatingStatus(_layout.Context, IntelRegisters.Accumulator);
                    WriteInteger(result, IntelRegisters.Accumulator, false);
                    return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.Load(target, _layout.State, field.Offset,
                        Bytes(field.Type), false, Wide(result),
                        instruction.A.IsNone ? Limits.NoIndex : ReadInteger(instruction.A, IntelRegisters.Count));
                    WriteInteger(result, target, false);
                    return true;
                case IrOp.Copy:
                    WriteInteger(result, ReadInteger(instruction.A, IntelRegisters.Accumulator));
                    return true;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    Binary(instruction);
                    return true;
                case IrOp.Not:
                case IrOp.Negate:
                    int unary = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (unary != target) _assembler.Move(target, unary, Wide(result));
                    _assembler.Unary(instruction.Op, target, Wide(result));
                    WriteInteger(result, target);
                    return true;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    Shift(instruction);
                    return true;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    Compare(instruction);
                    return true;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                case IrOp.Truncate:
                    int extended = ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    if (instruction.Op == IrOp.Truncate)
                    {
                        if (result.Type == DataType.I32)
                        {
                            // Also clear the high half when source and destination
                            // share a physical register after an I64-to-I32 truncate.
                            _assembler.Move(target, extended, false);
                            WriteInteger(result, target, false);
                        }
                        else WriteInteger(result, extended);
                    }
                    else
                    {
                        _assembler.ExtendRegister(target, extended, Bytes(instruction.A.Type),
                            instruction.Op == IrOp.SignExtend, Wide(result));
                        WriteInteger(result, target);
                    }
                    return true;
                case IrOp.Select:
                    Select(instruction);
                    return true;
                default:
                    return false;
            }
        }

        private void Binary(IrInstruction instruction)
        {
            Value result = instruction.Result;
            bool wide = Wide(result);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            int destination = Target(result);
            bool commutative = instruction.Op != IrOp.Subtract;
            if (destination == right && destination != left)
            {
                if (commutative) (left, right) = (right, left);
                else destination = IntelRegisters.Accumulator;
            }
            if (destination != left) _assembler.Move(destination, left, wide);
            if (instruction.Op == IrOp.Multiply) _assembler.Multiply(destination, right, wide);
            else _assembler.Arithmetic(instruction.Op, destination, right, wide);
            WriteInteger(result, destination);
        }

        private void Shift(IrInstruction instruction)
        {
            int bytes = Bytes(instruction.Result.Type);
            int mask = checked(bytes * Limits.ByteBits - 1);
            byte? immediate = null;
            if (_constant[instruction.B.Id]) immediate = (byte)(_low[instruction.B.Id] & (uint)mask);
            else
            {
                int count = ReadInteger(instruction.B, IntelRegisters.Count);
                if (count != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, count, false);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, mask, false);
            }
            int source = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int destination = Target(instruction.Result);
            if (source != destination) _assembler.Move(destination, source, Wide(instruction.Result));
            if (bytes < sizeof(uint))
                _assembler.ShiftNarrow(instruction.Op, destination, bytes, immediate);
            else if (immediate is { } count)
                _assembler.ShiftImmediate(instruction.Op, destination, count, Wide(instruction.Result));
            else _assembler.ShiftCl(instruction.Op, destination, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private byte EmitComparisonFlags(IrInstruction instruction)
        {
            bool signed = instruction.Op == IrOp.LessSigned;
            bool wide = Wide(instruction.A);
            int left = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            int right = ReadInteger(instruction.B, IntelRegisters.Count);
            if (signed && Bytes(instruction.A.Type) < sizeof(uint))
            {
                _assembler.ExtendRegister(IntelRegisters.Accumulator, left, Bytes(instruction.A.Type), true, false);
                left = IntelRegisters.Accumulator;
                _assembler.ExtendRegister(IntelRegisters.Count, right, Bytes(instruction.B.Type), true, false);
                right = IntelRegisters.Count;
            }
            _assembler.Compare(left, right, wide);
            return instruction.Op switch
            {
                IrOp.Equal => IntelEncoding.EqualCondition,
                IrOp.LessSigned => IntelEncoding.LessCondition,
                _ => IntelEncoding.BelowCondition
            };
        }

        private void Compare(IrInstruction instruction)
        {
            byte condition = EmitComparisonFlags(instruction);
            int destination = Target(instruction.Result);
            _assembler.SetCondition(condition, destination);
            WriteInteger(instruction.Result, destination, false);
        }

        internal void JumpIf(Value condition, bool whenTrue, int label)
        {
            if (_branchComparisons.TryGet(condition, out IrInstruction comparison))
            {
                byte flags = EmitComparisonFlags(comparison);
                _assembler.JumpCondition(whenTrue ? flags : (byte)(flags ^ 1), label);
                return;
            }
            int value = ReadInteger(condition, IntelRegisters.Accumulator);
            _assembler.Test(value, value, false);
            _assembler.JumpCondition(whenTrue ? IntelEncoding.NotEqualCondition : IntelEncoding.EqualCondition, label);
        }

        private void Select(IrInstruction instruction)
        {
            int destination = Target(instruction.Result);
            int condition = ReadInteger(instruction.A, IntelRegisters.Accumulator);
            _assembler.Test(condition, condition, false);
            int whenTrue = ReadInteger(instruction.B, IntelRegisters.Count);
            if (whenTrue == destination)
            {
                _assembler.Move(IntelRegisters.Count, whenTrue, Wide(instruction.Result));
                whenTrue = IntelRegisters.Count;
            }
            int whenFalse = ReadInteger(instruction.C, IntelRegisters.Accumulator);
            if (destination != whenFalse) _assembler.Move(destination, whenFalse, Wide(instruction.Result));
            _assembler.ConditionalMove(IntelEncoding.NotEqualCondition, destination, whenTrue, Wide(instruction.Result));
            WriteInteger(instruction.Result, destination);
        }

        private int Target(Value value)
        {
            ValueLocation location = _allocation[value];
            return location.IsSpilled ? IntelRegisters.Accumulator : location.Register;
        }
        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type)
            => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
    }

    internal sealed class X64ControlEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X64ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly DispatchGeometry _dispatch;
        private readonly int[] _blocks;
        private readonly Action<StateBinding> _materialize;
        private readonly Action<int, int> _phiEdge;
        private readonly Dictionary<(ExitReason Reason, int Map), int> _exits = [];
        private readonly Dictionary<int, int> _serviceExits = [];

        internal X64ControlEmitter(IrRegion region, HostLayout layout,
            X64ValueEmitter values, DispatchGeometry dispatch,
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
                if (instruction.Immediate <= int.MaxValue)
                {
                    int cycles = (int)instruction.Immediate;
                    if (cycles != 0)
                    {
                        if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                            _assembler.ArithmeticImmediate(IrOp.Subtract, _layout.Budget, cycles, true);
                        _assembler.ArithmeticImmediate(IrOp.Add, _layout.Executed, cycles, true);
                    }
                }
                else
                {
                    _assembler.MoveImmediate(IntelRegisters.Accumulator, instruction.Immediate, true);
                    if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                        _assembler.Arithmetic(IrOp.Subtract, _layout.Budget, IntelRegisters.Accumulator, true);
                    _assembler.Arithmetic(IrOp.Add, _layout.Executed, IntelRegisters.Accumulator, true);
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
            if (cycles <= int.MaxValue)
                _assembler.CompareImmediate(_layout.Budget, (int)cycles, true);
            else
            {
                _assembler.MoveImmediate(IntelRegisters.Accumulator, cycles, true);
                _assembler.Compare(_layout.Budget, IntelRegisters.Accumulator, true);
            }
        }

        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            ulong targetPc = target.Pc;
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out targetPc, out _);
            if (constantPc) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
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
                bool wide = field != LocationField.Continuation;
                _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                    checked(ContextOffsets.Location + LocationOffset(field)),
                    wide ? sizeof(ulong) : sizeof(uint), false, true);
                _assembler.MoveImmediate(IntelRegisters.Data, expected, wide);
                _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Data, wide);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
            }

        }

        private void StoreDynamicLocation(LocationField field, Value value)
        {
            int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
            _assembler.Store(source, _layout.Context,
                checked(ContextOffsets.Location + LocationOffset(field)),
                field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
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
                ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }

        private void DispatchDynamic(int mapIndex)
        {
            int invalid = _assembler.Code.Label();
            _assembler.Load(IntelRegisters.Count, _layout.Context,
                checked(ContextOffsets.Location + LocationOffsets.Pc), sizeof(ulong), false, true);
            if (_dispatch.AddressBits < Limits.AddressBits)
            {
                _assembler.Move(IntelRegisters.Data, IntelRegisters.Count, true);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Data, (byte)_dispatch.AddressBits, true);
                _assembler.Test(IntelRegisters.Data, IntelRegisters.Data, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
            }
            if (_dispatch.AlignmentShift != 0)
            {
                _assembler.Move(IntelRegisters.Data, IntelRegisters.Count, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Data,
                    (byte)(Limits.AddressBits - _dispatch.AlignmentShift), true);
                _assembler.Test(IntelRegisters.Data, IntelRegisters.Data, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)_dispatch.AlignmentShift, true);
            }
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.Move(IntelRegisters.Data, IntelRegisters.Count, true);
                if (level != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Data,
                        checked((byte)(level * Limits.DispatchIndexBits)), true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Data, (int)Limits.DispatchMask, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Data, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Data, true);
                _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Accumulator, 0, sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(IntelRegisters.Accumulator);
            _assembler.Code.Bind(invalid);
            ReturnToHost(ExitReason.CodeMissing, mapIndex);
        }

        private void StoreLocation(int offset, ulong value, int bytes)
        {
            _assembler.MoveImmediate(IntelRegisters.Accumulator, value, bytes == sizeof(ulong));
            _assembler.Store(IntelRegisters.Accumulator, _layout.Context,
                checked(ContextOffsets.Location + offset), bytes);
        }

        private void DispatchConstant(ulong pc)
        {
            if ((_dispatch.AddressBits < Limits.AddressBits && (pc >> _dispatch.AddressBits) != 0) ||
                (pc & ((1UL << _dispatch.AlignmentShift) - 1)) != 0)
                throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _dispatch.AlignmentShift;
            _assembler.Load(IntelRegisters.Accumulator, _layout.Context,
                ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                    checked(part * sizeof(ulong)), sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(IntelRegisters.Accumulator);
        }
    }

    internal sealed class X64MemoryEmitter
    {
        private readonly record struct SlowPath(int Label, int Resume, int Block,
            int Position, IrInstruction Instruction);
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X64ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly GuestMemoryLayout _memory;
        private readonly AddressBits _addressBits;
        private readonly X64FloatingEmitter _floating;
        private readonly Action<int, int, IrInstruction> _slow;
        private readonly List<SlowPath> _paths = [];

        internal X64MemoryEmitter(IrRegion region, HostLayout layout,
            X64ValueEmitter values, X64FloatingEmitter floating,
            GuestMemoryLayout memory, Action<int, int, IrInstruction> slow)
        {
            _region = region; _layout = layout; _values = values;
            _addressBits = new(region);
            _assembler = values.Assembler; _memory = memory; _floating = floating; _slow = slow;
        }

        internal bool TryEmit(int block, int position, IrInstruction instruction)
        {
            bool load = instruction.Op == IrOp.LoadMemory;
            if (!load && instruction.Op != IrOp.StoreMemory) return false;
            Value value = load ? instruction.Result : instruction.B;
            bool vector = value.Type is DataType.F32 or DataType.F64 or DataType.V128;
            MemoryAccess access = _region.Accesses[instruction.Auxiliary];
            int spaceIndex = _memory.SpaceIndex(access.Space);
            MemorySpaceSpec space = _memory.Space(spaceIndex);
            int slow = _assembler.Code.Label();
            int resume = _assembler.Code.Label();
            _paths.Add(new(slow, resume, block, position, instruction));
            ResolveAddress(instruction.A, access, spaceIndex, space, !load, slow);
            if (vector)
            {
                if (load) _floating.LoadHost(instruction.Result, IntelRegisters.Accumulator, access);
                else _floating.StoreHost(instruction.B, IntelRegisters.Accumulator, access);
            }
            else if (load) Load(instruction.Result, access);
            else Store(instruction.B, access);
            _assembler.Code.Bind(resume);
            return true;
        }

        internal void EmitColdPaths()
        {
            foreach (SlowPath path in _paths)
            {
                _assembler.Code.Bind(path.Label);
                _slow(path.Block, path.Position, path.Instruction);
                _assembler.Jump(path.Resume);
            }
        }

        // The returned host address is in RAX. Only RAX/RCX are temporary here.
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            Address(guest);
            if (space.AddressBits < Limits.AddressBits &&
                !_addressBits.Zero(guest, ulong.MaxValue << space.AddressBits))
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, true);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            if (access.Alignment != 1 && !_addressBits.Zero(guest, (ulong)(access.Alignment - 1)))
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, true);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, _layout.Memory,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root),
                sizeof(ulong), false, true);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (_addressBits.Slice(guest, shift, out int part))
                {
                    _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                        checked(part * sizeof(ulong)), sizeof(ulong), false, true);
                    continue;
                }
                Address(guest);
                if (shift != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, checked((byte)shift), true);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, true);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(ulong), false, true);
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Count,
                MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator,
                (int)(required | PageAccess.Device), false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)required, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                MemoryOffsets.Backing, sizeof(ulong), false, true);
            Address(guest);
            if (space.PageMask == 0) _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
            else _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)space.PageMask, false);
            _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, access.Bytes, false);
            _assembler.CompareMemory(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Length, false);
            _assembler.JumpCondition(IntelEncoding.AboveCondition, slow);
            _assembler.ArithmeticImmediate(IrOp.Subtract, IntelRegisters.Accumulator, access.Bytes, false);
            if (write)
            {
                _assembler.TestMemory(IntelRegisters.Count, MemoryOffsets.Flags, (uint)BackingFlags.ObservedCode);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Host, sizeof(ulong), false, true);
            _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Count, true);
        }

        private void Address(Value value)
        {
            int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
            if (source != IntelRegisters.Accumulator)
                _assembler.Move(IntelRegisters.Accumulator, source, value.Type == DataType.I64);
        }

        private void Load(Value result, MemoryAccess access)
        {
            ValueLocation destination = _values.Allocation[result];
            int register = destination.IsSpilled ? IntelRegisters.Count : destination.Register;
            _assembler.Load(register, IntelRegisters.Accumulator, 0, access.Bytes, false, result.Type == DataType.I64);
            if (access.BigEndian) _assembler.SwapBytes(register, access.Bytes);
            if (access.Signed)
                _assembler.ExtendRegister(register, register, access.Bytes, true, result.Type == DataType.I64);
            _values.WriteInteger(result, register);
        }

        private void Store(Value value, MemoryAccess access)
        {
            int source = _values.ReadInteger(value, IntelRegisters.Count);
            if (access.BigEndian && access.Bytes > sizeof(byte))
            {
                if (source != IntelRegisters.Count)
                    _assembler.Move(IntelRegisters.Count, source, value.Type == DataType.I64);
                source = IntelRegisters.Count;
                _assembler.SwapBytes(source, access.Bytes);
            }
            _assembler.Store(source, IntelRegisters.Accumulator, 0, access.Bytes);
        }
    }

    internal sealed class X64FloatingEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X64ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly Dictionary<(DataType Type, ulong Low, ulong High), int> _literals = [];

        private readonly int _copyScratchOffset;

        internal X64FloatingEmitter(IrRegion region, HostLayout layout, X64ValueEmitter values, int copyScratchOffset)
        {
            if ((values.Allocation.UsedVector & ((1UL << IntelEncoding.VectorScratch) |
                (1UL << IntelEncoding.SecondVectorScratch))) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
            _copyScratchOffset = copyScratchOffset;
        }

        internal int Read(Value value, int scratch)
        {
            if (!Vector(value.Type)) throw Errors.Create(ErrorCode.Graph);
            if (_values.IsConstant(value, out ulong low, out ulong high))
            {
                var key = (value.Type, low, high);
                if (!_literals.TryGetValue(key, out int label))
                {
                    label = _assembler.Code.Label();
                    _literals.Add(key, label);
                }
                _assembler.SseLiteral(value.Type, scratch, label);
                return scratch;
            }
            ValueLocation location = _values.Allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.SseMemory(value.Type, true, scratch, _layout.Spills, location.SpillOffset);
            return scratch;
        }

        internal void Write(Value value, int source)
        {
            ValueLocation location = _values.Allocation[value];
            if (location.IsSpilled)
                _assembler.SseMemory(value.Type, false, source, _layout.Spills, location.SpillOffset);
            else if (location.Register != source) _assembler.SseMove(value.Type, location.Register, source);
        }

        internal void Copy(PhysicalCopy copy)
        {
            if (!Vector(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int source;
            int scratch = copy.Destination.IsSpilled ? IntelEncoding.VectorScratch : copy.Destination.Register;
            if (!copy.Constant.IsNone) source = Read(copy.Constant, scratch);
            else if (copy.Source.IsSpilled)
            {
                _assembler.SseMemory(copy.Type, true, scratch, _layout.Spills, copy.Source.SpillOffset);
                source = scratch;
            }
            else source = copy.Source.Register;
            if (copy.Destination.IsSpilled)
                _assembler.SseMemory(copy.Type, false, source, _layout.Spills, copy.Destination.SpillOffset);
            else if (copy.Destination.Register != source)
                _assembler.SseMove(copy.Type, copy.Destination.Register, source);
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.Bitcast)
            {
                if (Vector(instruction.Result.Type))
                {
                    int general = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    _assembler.VectorBits(true, IntelEncoding.VectorScratch, general,
                        instruction.Result.Type == DataType.F64);
                    Write(instruction.Result, IntelEncoding.VectorScratch);
                }
                else
                {
                    int vector = Read(instruction.A, IntelEncoding.VectorScratch);
                    _assembler.VectorBits(false, vector, IntelRegisters.Accumulator,
                        instruction.A.Type == DataType.F64);
                    _values.WriteInteger(instruction.Result, IntelRegisters.Accumulator);
                }
                return true;
            }
            if (instruction.Op == IrOp.StoreState && Vector(instruction.A.Type))
            {
                int source = Read(instruction.A, IntelEncoding.VectorScratch);
                _assembler.SseMemory(instruction.A.Type, false, source, _layout.State,
                    _region.Fields[instruction.Auxiliary].Offset,
                    instruction.B.IsNone ? Limits.NoIndex : _values.ReadInteger(instruction.B, IntelRegisters.Count));
                return true;
            }
            Value result = instruction.Result;
            if (result.IsNone || !Vector(result.Type)) return false;
            int destination = Target(result);
            switch (instruction.Op)
            {
                case IrOp.Constant: return true;
                case IrOp.Copy:
                    Write(result, Read(instruction.A, IntelEncoding.VectorScratch));
                    return true;
                case IrOp.LoadState:
                    _assembler.SseMemory(result.Type, true, destination, _layout.State,
                        _region.Fields[instruction.Auxiliary].Offset,
                        instruction.A.IsNone ? Limits.NoIndex : _values.ReadInteger(instruction.A, IntelRegisters.Count));
                    Write(result, destination);
                    return true;
                case IrOp.Select:
                    int condition = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    int otherwise = _assembler.Code.Label();
                    int done = _assembler.Code.Label();
                    _assembler.Test(condition, condition, false);
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    Write(result, Read(instruction.B, IntelEncoding.VectorScratch));
                    _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise);
                    Write(result, Read(instruction.C, IntelEncoding.VectorScratch));
                    _assembler.Code.Bind(done);
                    return true;
                case IrOp.FloatMultiplyAdd:
                {
                    bool memoryAddend = _values.IsConstant(instruction.C, out _, out _) ||
                        _values.Allocation[instruction.C].IsSpilled;
                    int addend = memoryAddend ? IntelEncoding.SecondVectorScratch
                        : _values.Allocation[instruction.C].Register;
                    if (memoryAddend)
                    {
                        Read(instruction.C, addend);
                        _assembler.SseMemory(result.Type, false, addend,
                            _layout.Spills, _copyScratchOffset);
                    }
                    int first = Read(instruction.A, IntelEncoding.VectorScratch);
                    if (first != IntelEncoding.VectorScratch)
                        _assembler.SseMove(result.Type, IntelEncoding.VectorScratch, first);
                    int multiplier = Read(instruction.B, IntelEncoding.SecondVectorScratch);
                    if (memoryAddend)
                        _assembler.FusedMultiplyAddMemory(result.Type, IntelEncoding.VectorScratch,
                            multiplier, _layout.Spills, _copyScratchOffset);
                    else
                        _assembler.FusedMultiplyAdd(result.Type, IntelEncoding.VectorScratch,
                            multiplier, addend);
                    Write(result, IntelEncoding.VectorScratch);
                    return true;
                }
                case IrOp.FloatSqrt:
                    int source = Read(instruction.A, IntelEncoding.VectorScratch);
                    _assembler.SseArithmetic(instruction.Op, result.Type, destination, source);
                    Write(result, destination);
                    return true;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                    int left = Read(instruction.A, IntelEncoding.VectorScratch);
                    int right = Read(instruction.B, IntelEncoding.SecondVectorScratch);
                    if (destination == right && destination != left)
                        destination = IntelEncoding.VectorScratch;
                    if (destination != left) _assembler.SseMove(result.Type, destination, left);
                    _assembler.SseArithmetic(instruction.Op, result.Type, destination, right);
                    Write(result, destination);
                    return true;
                default: return false;
            }
        }

        internal void LoadHost(Value result, int address, MemoryAccess access)
        {
            int destination = Target(result);
            if (!access.BigEndian)
                _assembler.SseMemory(result.Type, true, destination, address, 0);
            else if (result.Type != DataType.V128)
            {
                _assembler.Load(IntelRegisters.Count, address, 0, access.Bytes, false, access.Bytes == sizeof(ulong));
                _assembler.SwapBytes(IntelRegisters.Count, access.Bytes);
                _assembler.VectorBits(true, destination, IntelRegisters.Count, access.Bytes == sizeof(ulong));
            }
            else
            {
                // The low numeric half comes from the second half of a BE value.
                _assembler.Load(IntelRegisters.Count, address, sizeof(ulong), sizeof(ulong), false, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.VectorBits(true, destination, IntelRegisters.Count, true);
                _assembler.Load(IntelRegisters.Count, address, 0, sizeof(ulong), false, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.VectorBits(true, IntelEncoding.SecondVectorScratch, IntelRegisters.Count, true);
                _assembler.CombineLowHalves(destination, IntelEncoding.SecondVectorScratch);
            }
            Write(result, destination);
        }

        internal void StoreHost(Value value, int address, MemoryAccess access)
        {
            int source = Read(value, IntelEncoding.VectorScratch);
            if (!access.BigEndian)
                _assembler.SseMemory(value.Type, false, source, address, 0);
            else if (value.Type != DataType.V128)
            {
                _assembler.VectorBits(false, source, IntelRegisters.Count, access.Bytes == sizeof(ulong));
                _assembler.SwapBytes(IntelRegisters.Count, access.Bytes);
                _assembler.Store(IntelRegisters.Count, address, 0, access.Bytes);
            }
            else
            {
                _assembler.VectorHighToLow(IntelEncoding.SecondVectorScratch, source);
                _assembler.VectorBits(false, IntelEncoding.SecondVectorScratch, IntelRegisters.Count, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.Store(IntelRegisters.Count, address, 0, sizeof(ulong));
                _assembler.VectorBits(false, source, IntelRegisters.Count, true);
                _assembler.SwapBytes(IntelRegisters.Count, sizeof(ulong));
                _assembler.Store(IntelRegisters.Count, address, sizeof(ulong), sizeof(ulong));
            }
        }

        internal void EmitLiterals()
        {
            foreach (var literal in _literals)
            {
                _assembler.Code.Align(Bytes(literal.Key.Type));
                _assembler.Code.Bind(literal.Value);
                if (literal.Key.Type == DataType.F32) _assembler.Code.UInt32((uint)literal.Key.Low);
                else
                {
                    _assembler.Code.UInt64(literal.Key.Low);
                    if (literal.Key.Type == DataType.V128) _assembler.Code.UInt64(literal.Key.High);
                }
            }
        }

        private int Target(Value value)
        {
            ValueLocation location = _values.Allocation[value];
            return location.IsSpilled ? IntelEncoding.VectorScratch : location.Register;
        }
        private static bool Vector(DataType type)
            => type is DataType.F32 or DataType.F64 or DataType.V128;
    }

    internal readonly record struct NativeCallArgument(CallArgumentKind Kind,
        DataType Type, Value Value, int Offset = 0)
    {
        internal static NativeCallArgument From(Value value, DataType type)
            => new(CallArgumentKind.Value, type, value);
        internal static NativeCallArgument Context(HostAbi abi)
            => new(CallArgumentKind.Context, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None);
        internal static NativeCallArgument Buffer(HostAbi abi, int offset)
            => new(CallArgumentKind.SpillAddress, abi.PointerBytes == sizeof(ulong)
                ? DataType.I64 : DataType.I32, Value.None, offset);
    }

    internal sealed class X64CallEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ServiceSet _services;
        private readonly X64ValueEmitter _values;
        private readonly X64FloatingEmitter _floating;
        private readonly X64ControlEmitter _control;
        private readonly CallPreservation _preservation;
        private readonly RegionBudgetPlan _budget;
        private readonly IntelAssembler _assembler;
        private readonly Action<StateBinding> _materialize;
        internal int SpillBytes { get; }
        internal int BufferOffset => _preservation.MemoryBufferOffset;

        internal X64CallEmitter(IrRegion region, HostLayout layout, ServiceSet services,
            X64ValueEmitter values, X64FloatingEmitter floating,
            X64ControlEmitter control, CallPreservation preservation,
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
                    _assembler.VectorMemory(false, register.Register, _layout.Spills, register.Offset);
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
            if (_layout.GuestFloatingEnvironment)
            {
                _assembler.FloatingControl(false, _layout.Context, ContextOffsets.GuestMxcsr);
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.HostMxcsr);
            }
            _assembler.MoveImmediate(IntelRegisters.Accumulator, unchecked((ulong)definition.Address), true);
            _assembler.Call(IntelRegisters.Accumulator);
            if (_layout.GuestFloatingEnvironment)
                _assembler.FloatingControl(true, _layout.Context, ContextOffsets.GuestMxcsr);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
            {
                _assembler.Load(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
                _assembler.Load(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
            }
            if (!result.IsNone)
            {
                if (result.Type is DataType.F32 or DataType.F64)
                    _floating.Write(result, IntelEncoding.VectorScratch);
                else
                {
                    if (definition.Result is not (DataType.I32 or DataType.I64))
                        throw Errors.Create(ErrorCode.Service);
                    if (integerResultBytes != 0)
                        _assembler.ExtendRegister(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                            integerResultBytes, signedResult, result.Type == DataType.I64);
                    else if (definition.Result == DataType.I32 && result.Type == DataType.I64)
                        _assembler.Move(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                    _values.WriteInteger(result, IntelRegisters.Accumulator);
                }
            }
            captureResult?.Invoke();
            for (int i = saved.Length - 1; i >= 0; i--)
            {
                SavedRegister register = saved[i];
                if (register.Vector)
                    _assembler.VectorMemory(true, register.Register, _layout.Spills, register.Offset);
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
                        int register = target.IsSpilled ? IntelEncoding.VectorScratch : target.Register;
                        _assembler.SseMemory(DataType.V128, true, register, _layout.Spills, BufferOffset);
                        _floating.Write(value, register);
                    };
                }
                else
                {
                    int source = _floating.Read(value, IntelEncoding.VectorScratch);
                    _assembler.SseMemory(DataType.V128, false, source, _layout.Spills, BufferOffset);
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
                        int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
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
                    _assembler.Address(IntelRegisters.Accumulator, _layout.Spills, sources[i].Offset, true);
                    _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset, sizeof(ulong));
                }
                else
                {
                    PhysicalCopy source = physical[i];
                    if (Vector(types[i]))
                    {
                        ReadVectorSource(source, IntelEncoding.VectorScratch);
                        _assembler.SseMemory(types[i], false, IntelEncoding.VectorScratch, Limits.X86StackRegister, offset);
                    }
                    else
                    {
                        ReadIntegerSource(source, IntelRegisters.Accumulator);
                        _assembler.Store(IntelRegisters.Accumulator, Limits.X86StackRegister, offset, Bytes(types[i]));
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
                    _assembler.Address(locations[i].Register, _layout.Spills, sources[i].Offset, true);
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
                if (register != target) _assembler.SseMove(source.Type, target, register);
            }
            else if (source.Source.IsSpilled)
                _assembler.SseMemory(source.Type, true, target, _layout.Spills, source.Source.SpillOffset);
            else _assembler.SseMove(source.Type, target, source.Source.Register);
        }
        private static bool Vector(DataType type) => type is DataType.F32 or DataType.F64 or DataType.V128;
    }

    internal static CompiledRegionImage CompileX64Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X64 ||
            HostTarget.Current.Architecture != HostArchitecture.X64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region, layout.TimingModel);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X64Values, AbiRegisters.X64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(true);
        var values = new X64ValueEmitter(region, layout, allocation, assembler);
        var floating = new X64FloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new X64ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X64CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X64MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        var entryOffsets = new int[region.Blocks.Length];
        int[] blockOrder = NativeBlockOrder(region);
        for (int ordinal = 0; ordinal < blockOrder.Length; ordinal++)
        {
            int id = blockOrder[ordinal];
            IrBlock block = region.Blocks[id];
            entryOffsets[id] = assembler.Code.Position;
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block, ordinal + 1 < blockOrder.Length ? blockOrder[ordinal + 1] : Limits.NoIndex);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address),
            entries: region.Entries.ToArray().Select(entry =>
                new NativeEntry(entry.Location, entryOffsets[entry.Block])).ToArray());
        return new(region, image, calls.SpillBytes);

        void Materialize(StateBinding binding)
        {
            var store = new IrInstruction(IrOp.StoreState, Value.None, binding.Value,
                Value.None, Value.None, Auxiliary: binding.Field);
            if (!values.TryEmit(store) && !floating.TryEmit(store))
                throw Errors.Create(ErrorCode.Graph);
        }
        void Phi(int predecessor, int successor)
        {
            CopyRequest[] copies = ParallelCopies.PhiEdge(region, predecessor, successor);
            foreach (PhysicalCopy copy in ParallelCopies.Schedule(copies, allocation,
                value => values.IsConstant(value, out _, out _), preservation.CopyScratchOffset))
            {
                if (copy.Type is DataType.F32 or DataType.F64 or DataType.V128) floating.Copy(copy);
                else values.CopyInteger(copy);
            }
        }
    }

    internal static NativeImage EmitX64Missing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.X64 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new IntelAssembler(true);
        assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)ExitReason.CodeMissing, false);
        assembler.Store(IntelRegisters.Accumulator, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(IntelRegisters.Accumulator);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, address => assembler.Code.Finish(address));
    }

    internal sealed class X64Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal X64Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.X64)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitX64Entry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitX64Missing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileX64Region(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }

}
