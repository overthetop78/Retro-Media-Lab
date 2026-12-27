using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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
}
