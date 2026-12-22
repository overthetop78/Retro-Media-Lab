using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static NativeImage EmitX86Entry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.X86)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new IntelAssembler(false);
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        int stack = Limits.X86StackRegister;
        int frame = Limits.X86FrameRegister;
        assembler.Push(frame);
        actions.Add(new(code.Position, FrameActionKind.PushGeneral, frame, sizeof(uint), 0));
        assembler.Move(frame, stack, false);
        actions.Add(new(code.Position, FrameActionKind.SetFrame, frame, 0, 0));
        foreach (int register in layout.Abi.SavedGeneral)
        {
            if (register == frame) continue;
            assembler.Push(register);
            actions.Add(new(code.Position, FrameActionKind.PushGeneral, register, sizeof(uint), 0));
        }
        // Keep a conventional EBP chain and align independently of the caller.
        assembler.ArithmeticImmediate(IrOp.And, stack, -Limits.StackAlignment, false);
        if (layout.OutgoingBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Subtract, stack, layout.OutgoingBytes, false);
            actions.Add(new(code.Position, FrameActionKind.Allocate, Limits.NoIndex, layout.OutgoingBytes, 0));
        }
        int prologueBytes = code.Position;
        assembler.Load(layout.Context, frame, checked(sizeof(uint) * 2), sizeof(uint), false, false);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(uint), false, false);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(uint), false, false);
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.HostMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.GuestMxcsr);
        }
        int epilogue = code.Label();
        assembler.LoadAddress(IntelRegisters.Accumulator, epilogue);
        assembler.Store(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.DispatchAddress, sizeof(uint), false, false);
        assembler.JumpRegister(IntelRegisters.Accumulator);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.GuestMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.HostMxcsr);
        }
        int saved = 0;
        foreach (int register in layout.Abi.SavedGeneral)
        {
            if (register == frame) continue;
            saved = checked(saved + sizeof(uint));
            assembler.Load(register, frame, -saved, sizeof(uint), false, false);
            epilogueActions.Add(new(code.Position, FrameActionKind.RestoreGeneral, register, sizeof(uint), 0));
        }
        assembler.Move(stack, frame, false);
        epilogueActions.Add(new(code.Position, FrameActionKind.SetStackFromFrame,
            stack, 0, checked(sizeof(uint) * 2)));
        assembler.Pop(frame);
        epilogueActions.Add(new(code.Position, FrameActionKind.PopGeneral, frame, sizeof(uint), 0));
        assembler.Return();
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(saved + sizeof(uint) + Limits.StackAlignment - 1 + layout.OutgoingBytes),
            actions.ToArray(), address => code.Finish(address), epilogueActions.ToArray());
    }
    internal sealed class X86WideEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly IntelAssembler _assembler;
        private readonly Func<Value, int, int> _read32;
        private readonly Action<Value, int> _write32;
        private readonly int _temporary;
        private readonly Dictionary<int, ulong> _constants = [];
        private readonly Dictionary<ulong, int> _literals = [];

        internal X86WideEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler,
            Func<Value, int, int> read32, Action<Value, int> write32, int temporary)
        {
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _read32 = read32; _write32 = write32; _temporary = temporary;
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant && instruction.Result.Type == DataType.I64)
                        _constants.Add(instruction.Result.Id, instruction.Immediate);
        }
        internal void Constant(ulong value, int vector)
        {
            if (!_literals.TryGetValue(value, out int label))
            { label = _assembler.Code.Label(); _literals.Add(value, label); }
            _assembler.SseLiteral(DataType.F64, vector, label);
        }
        internal void Read(Value value, int vector)
        {
            if (value.Type != DataType.I64) throw Errors.Create(ErrorCode.Graph);
            if (_constants.TryGetValue(value.Id, out ulong constant)) { Constant(constant, vector); return; }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            _assembler.SseMemory(DataType.F64, true, vector, _layout.Spills, location.SpillOffset);
        }
        internal void Write(Value value, int vector)
        {
            ValueLocation location = _allocation[value];
            if (value.Type != DataType.I64 || !location.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            _assembler.SseMemory(DataType.F64, false, vector, _layout.Spills, location.SpillOffset);
        }
        internal void Part(Value value, bool high, int register)
        {
            if (value.Type != DataType.I64) throw Errors.Create(ErrorCode.Graph);
            if (_constants.TryGetValue(value.Id, out ulong constant))
                _assembler.MoveImmediate(register, high ? constant >> PackedEncoding.Low32Bits : (uint)constant, false);
            else
            {
                ValueLocation location = _allocation[value];
                if (!location.IsSpilled) throw Errors.Create(ErrorCode.Layout);
                _assembler.Load(register, _layout.Spills,
                    checked(location.SpillOffset + (high ? sizeof(uint) : 0)), sizeof(uint), false, false);
            }
        }
        internal void Test(Value value)
        {
            Part(value, false, IntelRegisters.Accumulator); Part(value, true, IntelRegisters.Count);
            _assembler.Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
        }
        internal void Copy(PhysicalCopy copy)
        {
            if (copy.Type != DataType.I64 || !copy.Destination.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            if (!copy.Constant.IsNone) Read(copy.Constant, 0);
            else
            {
                if (!copy.Source.IsSpilled) throw Errors.Create(ErrorCode.Layout);
                _assembler.SseMemory(DataType.F64, true, 0, _layout.Spills, copy.Source.SpillOffset);
            }
            _assembler.SseMemory(DataType.F64, false, 0, _layout.Spills, copy.Destination.SpillOffset);
        }
        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.StoreState && instruction.A.Type == DataType.I64)
            {
                StateField field = _region.Fields[instruction.Auxiliary];
                Read(instruction.A, 0);
                _assembler.SseMemory(DataType.F64, false, 0, _layout.State, field.Offset,
                    instruction.B.IsNone ? Limits.NoIndex : _read32(instruction.B, IntelRegisters.Count));
                return true;
            }
            if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned && instruction.A.Type == DataType.I64)
            { Compare(instruction); return true; }
            if (instruction.Op == IrOp.Truncate && instruction.A.Type == DataType.I64 && instruction.Result.Type != DataType.I64)
            { Part(instruction.A, false, IntelRegisters.Accumulator); _write32(instruction.Result, IntelRegisters.Accumulator); return true; }
            if (instruction.Result.IsNone || instruction.Result.Type != DataType.I64) return false;
            switch (instruction.Op)
            {
                case IrOp.Constant: return true;
                case IrOp.Copy: case IrOp.Truncate:
                    Read(instruction.A, 0); Write(instruction.Result, 0); return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.SseMemory(DataType.F64, true, 0, _layout.State, field.Offset,
                        instruction.A.IsNone ? Limits.NoIndex : _read32(instruction.A, IntelRegisters.Count));
                    Write(instruction.Result, 0); return true;
                case IrOp.ZeroExtend: case IrOp.SignExtend:
                    if (instruction.A.Type == DataType.I64)
                    { Read(instruction.A, 0); Write(instruction.Result, 0); return true; }
                    int source = _read32(instruction.A, IntelRegisters.Accumulator);
                    if (source != IntelRegisters.Accumulator) _assembler.Move(IntelRegisters.Accumulator, source, false);
                    if (instruction.Op == IrOp.SignExtend && Bytes(instruction.A.Type) < sizeof(uint))
                        _assembler.ExtendRegister(IntelRegisters.Accumulator, IntelRegisters.Accumulator,
                            Bytes(instruction.A.Type), true, false);
                    ValueLocation target = _allocation[instruction.Result];
                    _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, target.SpillOffset, sizeof(uint));
                    if (instruction.Op == IrOp.SignExtend)
                        _assembler.ShiftImmediate(IrOp.ShiftArithmetic, IntelRegisters.Accumulator,
                            PackedEncoding.Low32Bits - 1, false);
                    else _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                    _assembler.Store(IntelRegisters.Accumulator, _layout.Spills, target.SpillOffset + sizeof(uint), sizeof(uint));
                    return true;
                case IrOp.Select:
                    if (instruction.A.Type == DataType.I64) Test(instruction.A);
                    else
                    {
                        int condition = _read32(instruction.A, IntelRegisters.Accumulator);
                        _assembler.Test(condition, condition, false);
                    }
                    int otherwise = _assembler.Code.Label(), done = _assembler.Code.Label();
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    Read(instruction.B, 0); _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise); Read(instruction.C, 0);
                    _assembler.Code.Bind(done); Write(instruction.Result, 0); return true;
                case IrOp.Not:
                    Read(instruction.A, 0); Constant(ulong.MaxValue, 1);
                    _assembler.PackedRegister(PackedEncoding.Xor, 0, 1);
                    Write(instruction.Result, 0); return true;
                case IrOp.Negate:
                    Read(instruction.A, 1); _assembler.PackedRegister(PackedEncoding.Xor, 0, 0);
                    _assembler.PackedRegister(PackedEncoding.Subtract64, 0, 1);
                    Write(instruction.Result, 0); return true;
                case IrOp.Add: case IrOp.Subtract: case IrOp.And: case IrOp.Or: case IrOp.Xor:
                    Read(instruction.A, 0); Read(instruction.B, 1);
                    _assembler.PackedRegister(instruction.Op switch
                    {
                        IrOp.Add => PackedEncoding.Add64, IrOp.Subtract => PackedEncoding.Subtract64,
                        IrOp.And => PackedEncoding.And, IrOp.Or => PackedEncoding.Or, IrOp.Xor => PackedEncoding.Xor,
                        _ => throw Errors.Create(ErrorCode.Graph)
                    }, 0, 1);
                    Write(instruction.Result, 0); return true;
                case IrOp.Multiply:
                    Multiply(instruction); Write(instruction.Result, 0); return true;
                case IrOp.ShiftLeft: case IrOp.ShiftRight: case IrOp.ShiftArithmetic: case IrOp.RotateRight:
                    Shift(instruction); Write(instruction.Result, 0); return true;
                default: return false;
            }
        }
        private void Compare(IrInstruction instruction)
        {
            int different = _assembler.Code.Label(), done = _assembler.Code.Label();
            Part(instruction.A, true, IntelRegisters.Accumulator); Part(instruction.B, true, IntelRegisters.Count);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
            Part(instruction.A, false, IntelRegisters.Accumulator); Part(instruction.B, false, IntelRegisters.Count);
            _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Count, false);
            _assembler.SetCondition(instruction.Op == IrOp.Equal ? IntelEncoding.EqualCondition : IntelEncoding.BelowCondition,
                IntelRegisters.Accumulator);
            _assembler.Jump(done);
            _assembler.Code.Bind(different);
            _assembler.SetCondition(instruction.Op == IrOp.Equal ? IntelEncoding.EqualCondition
                : instruction.Op == IrOp.LessSigned ? IntelEncoding.LessCondition : IntelEncoding.BelowCondition,
                IntelRegisters.Accumulator);
            _assembler.Code.Bind(done);
            _write32(instruction.Result, IntelRegisters.Accumulator);
        }
        private void Multiply(IrInstruction instruction)
        {
            Read(instruction.A, 0); Read(instruction.B, 1);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 1, PackedEncoding.Low32Bits);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, 1, 0);
            _assembler.SseMemory(DataType.F64, false, 1, _layout.Spills, _temporary);
            Read(instruction.A, 0);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, PackedEncoding.Low32Bits);
            Read(instruction.B, 1);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, 0, 1);
            _assembler.PackedMemory(PackedEncoding.Add64, 0, _layout.Spills, _temporary);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.LeftGroup, 0, PackedEncoding.Low32Bits);
            _assembler.SseMemory(DataType.F64, false, 0, _layout.Spills, _temporary);
            Read(instruction.A, 0); Read(instruction.B, 1);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, 0, 1);
            _assembler.PackedMemory(PackedEncoding.Add64, 0, _layout.Spills, _temporary);
        }
        private void Shift(IrInstruction instruction)
        {
            if (instruction.B.Type == DataType.I64) Part(instruction.B, false, IntelRegisters.Accumulator);
            else
            {
                int count = _read32(instruction.B, IntelRegisters.Accumulator);
                if (count != IntelRegisters.Accumulator) _assembler.Move(IntelRegisters.Accumulator, count, false);
            }
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, PackedEncoding.QuadwordCountMask, false);
            _assembler.VectorBits(true, 1, IntelRegisters.Accumulator, false);
            Read(instruction.A, 0);
            _assembler.PackedRegister(instruction.Op == IrOp.ShiftLeft
                ? PackedEncoding.ShiftLeft64 : PackedEncoding.ShiftRight64, 0, 1);
            if (instruction.Op is IrOp.ShiftLeft or IrOp.ShiftRight) return;
            _assembler.SseMemory(DataType.F64, false, 0, _layout.Spills, _temporary);
            Read(instruction.A, 0);
            if (instruction.Op == IrOp.ShiftArithmetic)
            {
                _assembler.PackedShift(PackedEncoding.ShiftDword, PackedEncoding.ArithmeticGroup,
                    0, PackedEncoding.Low32Bits - 1);
                _assembler.PackedShuffle(IntelEncoding.Operand16, 0, 0, PackedEncoding.BroadcastHighDword);
            }
            _assembler.Unary(IrOp.Negate, IntelRegisters.Accumulator, false);
            _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, PackedEncoding.QuadwordBits, false);
            _assembler.VectorBits(true, 1, IntelRegisters.Accumulator, false);
            _assembler.PackedRegister(PackedEncoding.ShiftLeft64, 0, 1);
            _assembler.PackedMemory(PackedEncoding.Or, 0, _layout.Spills, _temporary);
        }
        internal void EmitLiterals()
        {
            foreach (var literal in _literals)
            {
                _assembler.Code.Align(Limits.CopyScratchBytes);
                _assembler.Code.Bind(literal.Value);
                _assembler.Code.UInt64(literal.Key); _assembler.Code.UInt64(0);
            }
        }
    }

    internal sealed class X86ValueEmitter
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
        internal X86WideEmitter WideValues { get; }

        internal X86ValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, IntelAssembler assembler, int temporary)
        {
            if (layout.Target.Architecture != HostArchitecture.X86)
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
            WideValues = new X86WideEmitter(region, layout, allocation, assembler,
                ReadInteger, (result, register) => WriteInteger(result, register), temporary);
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
            if (copy.Type == DataType.I64) { WideValues.Copy(copy); return; }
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
            if (WideValues.TryEmit(instruction)) return true;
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
                if (instruction.B.Type == DataType.I64) WideValues.Part(instruction.B, false, IntelRegisters.Count);
                else
                {
                    int count = ReadInteger(instruction.B, IntelRegisters.Count);
                    if (count != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, count, false);
                }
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
            => type is DataType.I8 or DataType.I16 or DataType.I32;
    }

    internal sealed class X86FloatingEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X86ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly Dictionary<(DataType Type, ulong Low, ulong High), int> _literals = [];

        private readonly int _copyScratchOffset;

        internal X86FloatingEmitter(IrRegion region, HostLayout layout, X86ValueEmitter values, int copyScratchOffset)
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
                if (instruction.Result.Type == DataType.F64)
                {
                    _values.WideValues.Read(instruction.A, IntelEncoding.VectorScratch);
                    Write(instruction.Result, IntelEncoding.VectorScratch);
                }
                else if (instruction.A.Type == DataType.F64)
                    _values.WideValues.Write(instruction.Result,
                        Read(instruction.A, IntelEncoding.VectorScratch));
                else if (instruction.Result.Type == DataType.F32)
                {
                    int general = _values.ReadInteger(instruction.A, IntelRegisters.Accumulator);
                    _assembler.VectorBits(true, IntelEncoding.VectorScratch, general, false);
                    Write(instruction.Result, IntelEncoding.VectorScratch);
                }
                else
                {
                    int vector = Read(instruction.A, IntelEncoding.VectorScratch);
                    _assembler.VectorBits(false, vector, IntelRegisters.Accumulator, false);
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
            int target = Target(result);
            _assembler.SseMemory(result.Type, true, target, address, 0);
            if (access.BigEndian) Reverse(result.Type, target, target);
            Write(result, target);
        }
        internal void StoreHost(Value value, int address, MemoryAccess access)
        {
            int source = Read(value, IntelEncoding.VectorScratch);
            if (access.BigEndian) { Reverse(value.Type, source, IntelEncoding.VectorScratch); source = IntelEncoding.VectorScratch; }
            _assembler.SseMemory(value.Type, false, source, address, 0);
        }
        internal void Reverse(DataType type, int source, int target)
        {
            _assembler.SseMove(DataType.V128, IntelEncoding.VectorScratch, source);
            _assembler.SseMove(DataType.V128, IntelEncoding.SecondVectorScratch, source);
            _assembler.PackedShift(PackedEncoding.ShiftWord, PackedEncoding.LeftGroup,
                IntelEncoding.VectorScratch, Limits.ByteBits);
            _assembler.PackedShift(PackedEncoding.ShiftWord, PackedEncoding.RightGroup,
                IntelEncoding.SecondVectorScratch, Limits.ByteBits);
            _assembler.PackedRegister(PackedEncoding.Or, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
            _assembler.PackedShuffle(IntelEncoding.Scalar64, IntelEncoding.VectorScratch, IntelEncoding.VectorScratch,
                type == DataType.F32 ? PackedEncoding.ReversePairWords : PackedEncoding.ReverseWords);
            if (type == DataType.V128)
            {
                _assembler.PackedShuffle(IntelEncoding.Scalar32, IntelEncoding.VectorScratch,
                    IntelEncoding.VectorScratch, PackedEncoding.ReverseWords);
                _assembler.PackedShuffle(IntelEncoding.Operand16, IntelEncoding.VectorScratch,
                    IntelEncoding.VectorScratch, PackedEncoding.SwapQuadwords);
            }
            if (target != IntelEncoding.VectorScratch) _assembler.SseMove(type, target, IntelEncoding.VectorScratch);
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
                int offset = checked(ContextOffsets.Location + LocationOffset(field));
                ComparePart(offset, unchecked((uint)expected));
                if (field != LocationField.Continuation)
                    ComparePart(offset + sizeof(uint), unchecked((uint)(expected >> 32)));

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
                _assembler.SseMemory(DataType.F64, true, 0, _layout.Context, pc);
                _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.LeftGroup,
                    0, (byte)(PackedEncoding.QuadwordBits - _dispatch.AlignmentShift));
                _assembler.VectorBits(false, 0, IntelRegisters.Accumulator, false);
                _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, PackedEncoding.Low32Bits);
                _assembler.VectorBits(false, 0, IntelRegisters.Count, false);
                _assembler.Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, invalid);
            }
            _assembler.Load(IntelRegisters.Count, _layout.Context, ContextOffsets.Dispatch, sizeof(uint), false, false);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.SseMemory(DataType.F64, true, 0, _layout.Context, pc);
                int shift = checked(_dispatch.AlignmentShift + level * Limits.DispatchIndexBits);
                if (shift != 0)
                    _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, (byte)shift);
                _assembler.VectorBits(false, 0, IntelRegisters.Accumulator, false);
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
                _assembler.SseMemory(result.Type, true, 0, _layout.Spills, BufferOffset);
                _floating.Write(result, 0); return;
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
                        _assembler.SseMemory(DataType.V128, true, 0, _layout.Spills, BufferOffset);
                        _floating.Write(value, 0);
                    };
                else
                    _assembler.SseMemory(DataType.V128, false, _floating.Read(value, 0), _layout.Spills, BufferOffset);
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
                    _assembler.SseMemory(types[i], false, _floating.Read(argument.Value, 0), Limits.X86StackRegister, offset);
                else if (types[i] == DataType.I64 && argument.Value.Type == DataType.I64)
                {
                    _values.WideValues.Read(argument.Value, 0);
                    _assembler.SseMemory(DataType.F64, false, 0, Limits.X86StackRegister, offset);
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

    internal sealed class X86MemoryEmitter
    {
        private readonly record struct SlowPath(int Label, int Resume, int Block,
            int Position, IrInstruction Instruction);
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly X86ValueEmitter _values;
        private readonly IntelAssembler _assembler;
        private readonly GuestMemoryLayout _memory;
        private readonly AddressBits _addressBits;
        private readonly X86FloatingEmitter _floating;
        private readonly Action<int, int, IrInstruction> _slow;
        private readonly List<SlowPath> _paths = [];

        internal X86MemoryEmitter(IrRegion region, HostLayout layout,
            X86ValueEmitter values, X86FloatingEmitter floating,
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
            if (value.Type == DataType.I64 && access.Bytes == sizeof(ulong))
            {
                if (load)
                {
                    _assembler.SseMemory(DataType.F64, true, 0, IntelRegisters.Accumulator, 0);
                    if (access.BigEndian) _floating.Reverse(DataType.F64, 0, 0);
                    _values.WideValues.Write(value, 0);
                }
                else
                {
                    _values.WideValues.Read(value, 0);
                    if (access.BigEndian) _floating.Reverse(DataType.F64, 0, 0);
                    _assembler.SseMemory(DataType.F64, false, 0, IntelRegisters.Accumulator, 0);
                }
            }
            else if (vector)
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

        // EAX is the resolved host address; ECX holds the current table or backing.
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            if (guest.Type == DataType.I64 && space.AddressBits < Limits.AddressBits &&
                !_addressBits.Zero(guest, ulong.MaxValue << Math.Max(space.AddressBits, PackedEncoding.Low32Bits)))
            {
                _values.WideValues.Part(guest, true, IntelRegisters.Accumulator);
                if (space.AddressBits > PackedEncoding.Low32Bits)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator,
                        (byte)(space.AddressBits - PackedEncoding.Low32Bits), false);
                _assembler.Test(IntelRegisters.Accumulator, IntelRegisters.Accumulator, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            Address(guest);
            if (space.AddressBits < PackedEncoding.Low32Bits &&
                !_addressBits.Zero(guest, ulong.MaxValue << space.AddressBits))
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, false);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            if (access.Alignment != 1 && !_addressBits.Zero(guest, (ulong)(access.Alignment - 1)))
            {
                _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, false);
                _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, false);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, _layout.Context, ContextOffsets.Memory, sizeof(uint), false, false);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root), sizeof(uint), false, false);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (_addressBits.Slice(guest, shift, out int part))
                {
                    _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                        checked(part * sizeof(uint)), sizeof(uint), false, false);
                    continue;
                }
                if (guest.Type == DataType.I64)
                {
                    _values.WideValues.Read(guest, 0);
                    if (shift != 0) _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, 0, (byte)shift);
                    _assembler.VectorBits(false, 0, IntelRegisters.Accumulator, false);
                }
                else if (shift >= PackedEncoding.Low32Bits) _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                else
                {
                    Address(guest);
                    if (shift != 0) _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, (byte)shift, false);
                }
                _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, false);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer32Shift, false);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, false);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(uint), false, false);
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)(required | PageAccess.Device), false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)required, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Backing, sizeof(uint), false, false);
            Address(guest);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)space.PageMask, false);
            _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, access.Bytes, false);
            _assembler.CompareMemory(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Length, false);
            _assembler.JumpCondition(IntelEncoding.AboveCondition, slow);
            _assembler.ArithmeticImmediate(IrOp.Subtract, IntelRegisters.Accumulator, access.Bytes, false);
            if (write)
            {
                _assembler.TestMemory(IntelRegisters.Count, MemoryOffsets.Flags, (uint)BackingFlags.ObservedCode);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Host, sizeof(uint), false, false);
            _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Count, false);
        }
        private void Address(Value value)
        {
            if (value.Type == DataType.I64) _values.WideValues.Part(value, false, IntelRegisters.Accumulator);
            else
            {
                int source = _values.ReadInteger(value, IntelRegisters.Accumulator);
                if (source != IntelRegisters.Accumulator) _assembler.Move(IntelRegisters.Accumulator, source, false);
            }
        }

        private void Load(Value result, MemoryAccess access)
        {
            ValueLocation destination = _values.Allocation[result];
            int register = destination.IsSpilled ? IntelRegisters.Count : destination.Register;
            _assembler.Load(register, IntelRegisters.Accumulator, 0, access.Bytes, false, false);
            if (access.BigEndian && access.Bytes > sizeof(byte)) _assembler.SwapBytes(register, access.Bytes);
            if (access.Signed) _assembler.ExtendRegister(register, register, access.Bytes, true, false);
            if (result.Type == DataType.I64)
            {
                _assembler.Store(register, _layout.Spills, destination.SpillOffset, sizeof(uint));
                if (access.Signed) _assembler.ShiftImmediate(IrOp.ShiftArithmetic, register, PackedEncoding.Low32Bits - 1, false);
                else _assembler.MoveImmediate(register, 0, false);
                _assembler.Store(register, _layout.Spills, destination.SpillOffset + sizeof(uint), sizeof(uint));
            }
            else _values.WriteInteger(result, register);
        }
        private void Store(Value value, MemoryAccess access)
        {
            int source;
            if (value.Type == DataType.I64)
            { _values.WideValues.Part(value, false, IntelRegisters.Count); source = IntelRegisters.Count; }
            else source = _values.ReadInteger(value, IntelRegisters.Count);
            if (access.BigEndian && access.Bytes > sizeof(byte))
            {
                if (source != IntelRegisters.Count) _assembler.Move(IntelRegisters.Count, source, false);
                source = IntelRegisters.Count; _assembler.SwapBytes(source, access.Bytes);
            }
            _assembler.Store(source, IntelRegisters.Accumulator, 0, access.Bytes);
        }
    }

    internal static CompiledRegionImage CompileX86Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 ||
            HostTarget.Current.Architecture != HostArchitecture.X86 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region, layout.TimingModel);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X86Values, AbiRegisters.X86Vectors,
            layout.ReservedGeneral, layout.ReservedVector, general64: false);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(false);
        var values = new X86ValueEmitter(region, layout, allocation, assembler, preservation.CopyScratchOffset);
        var floating = new X86FloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new X86ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X86CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X86MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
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
        values.WideValues.EmitLiterals();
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

    internal static NativeImage EmitX86Missing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new IntelAssembler(false);
        assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)ExitReason.CodeMissing, false);
        assembler.Store(IntelRegisters.Accumulator, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context, ContextOffsets.ReturnAddress, sizeof(uint), false, false);
        assembler.JumpRegister(IntelRegisters.Accumulator);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, address => assembler.Code.Finish(address));
    }

    internal sealed class X86Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal X86Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.X86)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitX86Entry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitX86Missing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileX86Region(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }


}
