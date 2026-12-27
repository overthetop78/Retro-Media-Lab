using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ArmFloatingEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ArmValueEmitter _values;
        private readonly ArmAssembler _assembler;
        private readonly Dictionary<(DataType Type, ulong Low, ulong High), int> _literals = [];

        private readonly int _copyScratchOffset;

        internal ArmFloatingEmitter(IrRegion region, HostLayout layout, ArmValueEmitter values, int copyScratchOffset)
        {
            if ((values.Allocation.UsedVector & Limits.VectorScratchMask) != 0) throw Errors.Create(ErrorCode.Layout);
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
                { label = _assembler.Code.Label(); _literals.Add(key, label); }
                _assembler.LoadAddress(ArmEncoding.ThirdScratch, label);
                _assembler.VectorMemory(value.Type, true, scratch, ArmEncoding.ThirdScratch, 0);
                return scratch;
            }
            ValueLocation location = _values.Allocation[value];
            if (!location.IsSpilled) return location.Register;
            _assembler.VectorMemory(value.Type, true, scratch, _layout.Spills, location.SpillOffset);
            return scratch;
        }
        internal void Write(Value value, int source)
        {
            ValueLocation location = _values.Allocation[value];
            if (location.IsSpilled)
                _assembler.VectorMemory(value.Type, false, source, _layout.Spills, location.SpillOffset);
            else if (location.Register != source) _assembler.VectorMove(value.Type, location.Register, source);
        }
        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.Bitcast)
            {
                if (Vector(instruction.Result.Type))
                {
                    int general = _values.ReadInteger(instruction.A, ArmEncoding.Scratch);
                    _assembler.FloatingBits(false, instruction.Result.Type, ArmEncoding.VectorScratch, general);
                    Write(instruction.Result, ArmEncoding.VectorScratch);
                }
                else
                {
                    int vector = Read(instruction.A, ArmEncoding.VectorScratch);
                    _assembler.FloatingBits(true, instruction.A.Type, ArmEncoding.Scratch, vector);
                    _values.WriteInteger(instruction.Result, ArmEncoding.Scratch);
                }
                return true;
            }
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Vector(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = Read(instruction.A, ArmEncoding.VectorScratch);
                _assembler.VectorMemory(field.Type, false, source, _values.StateAddress(instruction.B), field.Offset);
                return true;
            }
            if (instruction.Result.IsNone || !Vector(instruction.Result.Type)) return false;
            Value result = instruction.Result;
            ValueLocation location = _values.Allocation[result];
            int target = location.IsSpilled ? ArmEncoding.VectorScratch : location.Register;
            switch (instruction.Op)
            {
                case IrOp.Copy:
                    Write(result, Read(instruction.A, target)); return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.VectorMemory(field.Type, true, target, _values.StateAddress(instruction.A), field.Offset);
                    Write(result, target); return true;
                case IrOp.Select:
                    int condition = _values.ReadInteger(instruction.A, ArmEncoding.Scratch);
                    _assembler.Compare(condition, ArmEncoding.RegisterMask, instruction.A.Type == DataType.I64);
                    int yes = Read(instruction.B, ArmEncoding.VectorScratch), no = Read(instruction.C, ArmEncoding.SecondVectorScratch);
                    int otherwise = _assembler.Code.Label(), done = _assembler.Code.Label();
                    _assembler.Jump(otherwise, ArmEncoding.EqualCondition);
                    _assembler.VectorMove(result.Type, target, yes); _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise); _assembler.VectorMove(result.Type, target, no);
                    _assembler.Code.Bind(done); Write(result, target); return true;
                case IrOp.FloatMultiplyAdd:
                {
                    if (location.IsSpilled)
                        _assembler.VectorMemory(DataType.V128, false, ArmEncoding.FmaBorrowedVector,
                            _layout.Spills, _copyScratchOffset);
                    int first = Read(instruction.A, ArmEncoding.VectorScratch);
                    if (first != ArmEncoding.VectorScratch) _assembler.VectorMove(result.Type, ArmEncoding.VectorScratch, first);
                    int second = Read(instruction.B, ArmEncoding.SecondVectorScratch);
                    if (second != ArmEncoding.SecondVectorScratch) _assembler.VectorMove(result.Type, ArmEncoding.SecondVectorScratch, second);
                    int addend = Read(instruction.C,
                        location.IsSpilled ? ArmEncoding.FmaBorrowedVector : target);
                    _assembler.FusedMultiplyAdd(result.Type, target, ArmEncoding.VectorScratch, ArmEncoding.SecondVectorScratch, addend);
                    if (location.IsSpilled)
                        _assembler.VectorMemory(DataType.V128, true, ArmEncoding.FmaBorrowedVector,
                            _layout.Spills, _copyScratchOffset);
                    Write(result, target);
                    return true;
                }
                case IrOp.FloatAdd: case IrOp.FloatSubtract: case IrOp.FloatMultiply: case IrOp.FloatDivide:
                case IrOp.FloatSqrt: case IrOp.VectorAnd: case IrOp.VectorOr: case IrOp.VectorXor:
                    int left = Read(instruction.A, ArmEncoding.VectorScratch);
                    int right = instruction.B.IsNone ? ArmEncoding.VectorScratch : Read(instruction.B, ArmEncoding.SecondVectorScratch);
                    _assembler.FloatingArithmetic(instruction.Op, result.Type, target, left, right);
                    Write(result, target); return true;
                default: return false;
            }
        }
        internal void Copy(PhysicalCopy copy)
        {
            int target = copy.Destination.IsSpilled ? ArmEncoding.VectorScratch : copy.Destination.Register;
            if (!copy.Constant.IsNone)
            {
                int source = Read(copy.Constant, target);
                if (source != target) _assembler.VectorMove(copy.Type, target, source);
            }
            else if (copy.Source.IsSpilled)
                _assembler.VectorMemory(copy.Type, true, target, _layout.Spills, copy.Source.SpillOffset);
            else if (copy.Source.Register != target) _assembler.VectorMove(copy.Type, target, copy.Source.Register);
            if (copy.Destination.IsSpilled)
                _assembler.VectorMemory(copy.Type, false, target, _layout.Spills, copy.Destination.SpillOffset);
        }
        internal void LoadHost(Value result, int address, MemoryAccess access)
        {
            ValueLocation location = _values.Allocation[result];
            int target = location.IsSpilled ? ArmEncoding.VectorScratch : location.Register;
            _assembler.VectorMemory(result.Type, true, target, address, 0);
            if (access.BigEndian)
            {
                if (result.Type == DataType.V128) _assembler.ReverseVector(target, target);
                else
                {
                    _assembler.FloatingBits(true, result.Type, ArmEncoding.SecondScratch, target);
                    _assembler.Reverse(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, access.Bytes);
                    _assembler.FloatingBits(false, result.Type, target, ArmEncoding.SecondScratch);
                }
            }
            Write(result, target);
        }
        internal void StoreHost(Value value, int address, MemoryAccess access)
        {
            int source = Read(value, ArmEncoding.VectorScratch);
            if (access.BigEndian)
            {
                if (value.Type == DataType.V128)
                { _assembler.ReverseVector(ArmEncoding.VectorScratch, source); source = ArmEncoding.VectorScratch; }
                else
                {
                    _assembler.FloatingBits(true, value.Type, ArmEncoding.SecondScratch, source);
                    _assembler.Reverse(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, access.Bytes);
                    _assembler.Store(ArmEncoding.SecondScratch, address, 0, access.Bytes);
                    return;
                }
            }
            _assembler.VectorMemory(value.Type, false, source, address, 0);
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
        private static bool Vector(DataType type) => type is DataType.F32 or DataType.F64 or DataType.V128;
    }
}
