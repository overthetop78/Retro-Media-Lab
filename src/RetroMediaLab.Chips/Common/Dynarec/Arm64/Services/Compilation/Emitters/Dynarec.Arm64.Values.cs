using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ArmValueEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly RegisterAllocation _allocation;
        private readonly ArmAssembler _assembler;
        private readonly ComparisonBranches _branchComparisons;
        private readonly bool[] _constant;
        private readonly ulong[] _low;
        private readonly ulong[] _high;
        internal ArmAssembler Assembler => _assembler;
        internal RegisterAllocation Allocation => _allocation;

        internal ArmValueEmitter(IrRegion region, HostLayout layout,
            RegisterAllocation allocation, ArmAssembler assembler)
        {
            if (layout.Target.Architecture != HostArchitecture.Arm64 ||
                (allocation.UsedGeneral & layout.ReservedGeneral) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _allocation = allocation; _assembler = assembler;
            _branchComparisons = new(region, layout.Abi.PointerBytes);
            _constant = new bool[region.Types.Length];
            _low = new ulong[region.Types.Length]; _high = new ulong[region.Types.Length];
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
                _assembler.MoveImmediate(scratch, _low[value.Id] & Mask(value.Type), Wide(value));
                return scratch;
            }
            ValueLocation location = _allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.Load(scratch, _layout.Spills, location.SpillOffset,
                Bytes(value.Type), false, Wide(value));
            return scratch;
        }

        internal void WriteInteger(Value value, int source)
        {
            if (!Integer(value.Type)) throw Errors.Create(ErrorCode.Graph);
            ValueLocation location = _allocation[value];
            if (location.IsSpilled)
            {
                _assembler.Store(source, _layout.Spills, location.SpillOffset, Bytes(value.Type));
                return;
            }
            if (Bytes(value.Type) < sizeof(uint))
                _assembler.Extend(location.Register, source, Bytes(value.Type), false, false);
            else _assembler.Move(location.Register, source, Wide(value));
        }

        internal void CopyInteger(PhysicalCopy copy)
        {
            if (!Integer(copy.Type)) throw Errors.Create(ErrorCode.Graph);
            int target = copy.Destination.IsSpilled ? ArmEncoding.Scratch : copy.Destination.Register;
            if (!copy.Constant.IsNone)
            {
                int source = ReadInteger(copy.Constant, target);
                if (source != target) _assembler.Move(target, source, copy.Type == DataType.I64);
            }
            else if (copy.Source.IsSpilled)
                _assembler.Load(target, _layout.Spills, copy.Source.SpillOffset,
                    Bytes(copy.Type), false, copy.Type == DataType.I64);
            else if (target != copy.Source.Register)
                _assembler.Move(target, copy.Source.Register, copy.Type == DataType.I64);
            if (copy.Destination.IsSpilled)
                _assembler.Store(target, _layout.Spills, copy.Destination.SpillOffset, Bytes(copy.Type));
        }

        internal int StateAddress(Value byteIndex)
        {
            if (byteIndex.IsNone) return _layout.State;
            int index = ReadInteger(byteIndex, ArmEncoding.SecondScratch);
            _assembler.Arithmetic(IrOp.Add, ArmEncoding.ThirdScratch, _layout.State, index, true);
            return ArmEncoding.ThirdScratch;
        }

        internal bool TryEmit(IrInstruction instruction)
        {
            if (_branchComparisons.Folded(instruction.Result)) return true;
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
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                _assembler.Store(source, StateAddress(instruction.B), field.Offset, Bytes(field.Type));
                return true;
            }
            if (instruction.Result.IsNone || !Integer(instruction.Result.Type)) return false;
            Value result = instruction.Result;
            ValueLocation destination = _allocation[result];
            int target = destination.IsSpilled ? ArmEncoding.Scratch : destination.Register;
            if (instruction.Op == IrOp.ReadFloatingStatus)
            {
                if (!_layout.GuestFloatingEnvironment) throw Errors.Create(ErrorCode.Layout);
                _assembler.ReadFloatingStatus(_layout.Context, ArmEncoding.Scratch);
                WriteInteger(result, ArmEncoding.Scratch);
                return true;
            }
            if (instruction.Op == IrOp.LoadState)
            {
                StateField field = _region.Fields[instruction.Auxiliary];
                _assembler.Load(target, StateAddress(instruction.A), field.Offset, Bytes(field.Type), false, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is IrOp.Copy or IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate)
            {
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                if (instruction.Op == IrOp.SignExtend)
                {
                    _assembler.Extend(target, source, Bytes(instruction.A.Type), true, Wide(result));
                    WriteInteger(result, target);
                }
                else WriteInteger(result, source);
                return true;
            }
            if (instruction.Op is IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic or IrOp.RotateRight)
            {
                EmitShift(instruction, target);
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op == IrOp.Select)
            {
                int condition = ReadInteger(instruction.A, ArmEncoding.Scratch);
                _assembler.Compare(condition, ArmEncoding.RegisterMask, Wide(instruction.A));
                int yes = ReadInteger(instruction.B, ArmEncoding.Scratch);
                int no = ReadInteger(instruction.C, ArmEncoding.SecondScratch);
                _assembler.Select(target, yes, no, ArmEncoding.NotEqualCondition, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is IrOp.Not or IrOp.Negate)
            {
                int source = ReadInteger(instruction.A, ArmEncoding.Scratch);
                if (instruction.Op == IrOp.Not)
                {
                    _assembler.MoveImmediate(ArmEncoding.SecondScratch, Mask(result.Type), Wide(result));
                    _assembler.Arithmetic(IrOp.Xor, target, source, ArmEncoding.SecondScratch, Wide(result));
                }
                else _assembler.Arithmetic(IrOp.Subtract, target, ArmEncoding.RegisterMask, source, Wide(result));
                WriteInteger(result, target);
                return true;
            }
            if (instruction.Op is not (IrOp.Add or IrOp.Subtract or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                or IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)) return false;
            if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)
            {
                byte condition = EmitComparisonFlags(instruction);
                _assembler.MoveImmediate(target, 1, false);
                _assembler.Select(target, target, ArmEncoding.RegisterMask, condition, false);
            }
            else
            {
                int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
                int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
                _assembler.Arithmetic(instruction.Op, target, left, right, Wide(result));
            }
            WriteInteger(result, target);
            return true;
        }

        private byte EmitComparisonFlags(IrInstruction instruction)
        {
            int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
            int right = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
            bool wide = Wide(instruction.A);
            if (instruction.Op == IrOp.LessSigned && Bytes(instruction.A.Type) < sizeof(uint))
            {
                _assembler.Extend(ArmEncoding.Scratch, left, Bytes(instruction.A.Type), true, false);
                _assembler.Extend(ArmEncoding.SecondScratch, right, Bytes(instruction.B.Type), true, false);
                left = ArmEncoding.Scratch; right = ArmEncoding.SecondScratch;
            }
            _assembler.Compare(left, right, wide);
            return instruction.Op == IrOp.Equal ? ArmEncoding.EqualCondition
                : instruction.Op == IrOp.LessSigned ? ArmEncoding.SignedLessCondition : ArmEncoding.BelowCondition;
        }

        internal void JumpIf(Value condition, bool whenTrue, int label)
        {
            if (_branchComparisons.TryGet(condition, out IrInstruction comparison))
            {
                byte flags = EmitComparisonFlags(comparison);
                _assembler.Jump(label, whenTrue ? flags : (byte)(flags ^ 1));
                return;
            }
            int value = ReadInteger(condition, ArmEncoding.Scratch);
            _assembler.Compare(value, ArmEncoding.RegisterMask, condition.Type == DataType.I64);
            _assembler.Jump(label, whenTrue ? ArmEncoding.NotEqualCondition : ArmEncoding.EqualCondition);
        }

        private void EmitShift(IrInstruction instruction, int target)
        {
            int bits = Bytes(instruction.Result.Type) * Limits.ByteBits;
            bool wide = Wide(instruction.Result);
            bool known = IsConstant(instruction.B, out ulong count, out _);
            if (!known)
            {
                int source = ReadInteger(instruction.B, ArmEncoding.SecondScratch);
                if (source != ArmEncoding.SecondScratch) _assembler.Move(ArmEncoding.SecondScratch, source, false);
            }
            int left = ReadInteger(instruction.A, ArmEncoding.Scratch);
            if (left != target) _assembler.Move(target, left, wide);
            if (instruction.Op == IrOp.ShiftArithmetic && bits < sizeof(uint) * Limits.ByteBits)
                _assembler.Extend(target, target, Bytes(instruction.A.Type), true, false);
            if (instruction.Op == IrOp.RotateRight && bits < sizeof(uint) * Limits.ByteBits)
                for (int step = bits; step < sizeof(uint) * Limits.ByteBits; step *= 2)
                {
                    _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.ThirdScratch, target, step, false);
                    _assembler.Arithmetic(IrOp.Or, target, target, ArmEncoding.ThirdScratch, false);
                }
            if (known)
                _assembler.ShiftImmediate(instruction.Op, target, target, (int)(count & (ulong)(bits - 1)), wide);
            else
            {
                if (bits < sizeof(uint) * Limits.ByteBits)
                {
                    _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(bits - 1), false);
                    _assembler.Arithmetic(IrOp.And, ArmEncoding.SecondScratch,
                        ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, false);
                }
                _assembler.ShiftVariable(instruction.Op, target, target, ArmEncoding.SecondScratch, wide);
            }
        }

        private static bool Wide(Value value) => value.Type == DataType.I64;
        private static bool Integer(DataType type) => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
        private static ulong Mask(DataType type)
            => type == DataType.I64 ? ulong.MaxValue : (1UL << (Bytes(type) * Limits.ByteBits)) - 1;
    }
}
