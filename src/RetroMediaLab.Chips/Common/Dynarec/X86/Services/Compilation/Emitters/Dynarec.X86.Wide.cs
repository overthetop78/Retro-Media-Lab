using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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
        internal void Copy(PhysicalCopy copy)
        {
            if (copy.Type != DataType.I64 || !copy.Destination.IsSpilled) throw Errors.Create(ErrorCode.Layout);
            if (!copy.Constant.IsNone) Read(copy.Constant, IntelEncoding.VectorScratch);
            else
            {
                if (!copy.Source.IsSpilled) throw Errors.Create(ErrorCode.Layout);
                _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.Spills, copy.Source.SpillOffset);
            }
            _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Spills, copy.Destination.SpillOffset);
        }
        internal bool TryEmit(IrInstruction instruction)
        {
            if (instruction.Op == IrOp.StoreState && instruction.A.Type == DataType.I64)
            {
                StateField field = _region.Fields[instruction.Auxiliary];
                Read(instruction.A, IntelEncoding.VectorScratch);
                _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.State, field.Offset,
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
                    Read(instruction.A, IntelEncoding.VectorScratch); Write(instruction.Result, IntelEncoding.VectorScratch); return true;
                case IrOp.LoadState:
                    StateField field = _region.Fields[instruction.Auxiliary];
                    _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, _layout.State, field.Offset,
                        instruction.A.IsNone ? Limits.NoIndex : _read32(instruction.A, IntelRegisters.Count));
                    Write(instruction.Result, IntelEncoding.VectorScratch); return true;
                case IrOp.ZeroExtend: case IrOp.SignExtend:
                    if (instruction.A.Type == DataType.I64)
                    { Read(instruction.A, IntelEncoding.VectorScratch); Write(instruction.Result, IntelEncoding.VectorScratch); return true; }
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
                    int condition = _read32(instruction.A, IntelRegisters.Accumulator);
                    _assembler.Test(condition, condition, false);
                    int otherwise = _assembler.Code.Label(), done = _assembler.Code.Label();
                    _assembler.JumpCondition(IntelEncoding.EqualCondition, otherwise);
                    Read(instruction.B, IntelEncoding.VectorScratch); _assembler.Jump(done);
                    _assembler.Code.Bind(otherwise); Read(instruction.C, IntelEncoding.VectorScratch);
                    _assembler.Code.Bind(done); Write(instruction.Result, IntelEncoding.VectorScratch); return true;
                case IrOp.Not:
                    Read(instruction.A, IntelEncoding.VectorScratch); Constant(ulong.MaxValue, IntelEncoding.SecondVectorScratch);
                    _assembler.PackedRegister(PackedEncoding.Xor, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                    Write(instruction.Result, IntelEncoding.VectorScratch); return true;
                case IrOp.Negate:
                    Read(instruction.A, IntelEncoding.SecondVectorScratch); _assembler.PackedRegister(PackedEncoding.Xor, IntelEncoding.VectorScratch, IntelEncoding.VectorScratch);
                    _assembler.PackedRegister(PackedEncoding.Subtract64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
                    Write(instruction.Result, IntelEncoding.VectorScratch); return true;
                case IrOp.Add: case IrOp.Subtract: case IrOp.And: case IrOp.Or: case IrOp.Xor:
                    Read(instruction.A, IntelEncoding.VectorScratch); Read(instruction.B, IntelEncoding.SecondVectorScratch);
                    _assembler.PackedRegister(instruction.Op switch
                    {
                        IrOp.Add => PackedEncoding.Add64, IrOp.Subtract => PackedEncoding.Subtract64,
                        IrOp.And => PackedEncoding.And, IrOp.Or => PackedEncoding.Or, IrOp.Xor => PackedEncoding.Xor,
                        _ => throw Errors.Create(ErrorCode.Graph)
                    }, 0, 1);
                    Write(instruction.Result, IntelEncoding.VectorScratch); return true;
                case IrOp.Multiply:
                    Multiply(instruction); Write(instruction.Result, IntelEncoding.VectorScratch); return true;
                case IrOp.ShiftLeft: case IrOp.ShiftRight: case IrOp.ShiftArithmetic: case IrOp.RotateRight:
                    Shift(instruction); Write(instruction.Result, IntelEncoding.VectorScratch); return true;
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
            Read(instruction.A, IntelEncoding.VectorScratch); Read(instruction.B, IntelEncoding.SecondVectorScratch);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, IntelEncoding.SecondVectorScratch, PackedEncoding.Low32Bits);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, IntelEncoding.SecondVectorScratch, IntelEncoding.VectorScratch);
            _assembler.SseMemory(DataType.F64, false, IntelEncoding.SecondVectorScratch, _layout.Spills, _temporary);
            Read(instruction.A, IntelEncoding.VectorScratch);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, IntelEncoding.VectorScratch, PackedEncoding.Low32Bits);
            Read(instruction.B, IntelEncoding.SecondVectorScratch);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
            _assembler.PackedMemory(PackedEncoding.Add64, 0, _layout.Spills, _temporary);
            _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.LeftGroup, IntelEncoding.VectorScratch, PackedEncoding.Low32Bits);
            _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Spills, _temporary);
            Read(instruction.A, IntelEncoding.VectorScratch); Read(instruction.B, IntelEncoding.SecondVectorScratch);
            _assembler.PackedRegister(PackedEncoding.MultiplyUnsigned32, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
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
            _assembler.VectorBits(true, IntelEncoding.SecondVectorScratch, IntelRegisters.Accumulator, false);
            Read(instruction.A, IntelEncoding.VectorScratch);
            _assembler.PackedRegister(instruction.Op == IrOp.ShiftLeft
                ? PackedEncoding.ShiftLeft64 : PackedEncoding.ShiftRight64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
            if (instruction.Op is IrOp.ShiftLeft or IrOp.ShiftRight) return;
            _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, _layout.Spills, _temporary);
            Read(instruction.A, IntelEncoding.VectorScratch);
            if (instruction.Op == IrOp.ShiftArithmetic)
            {
                _assembler.PackedShift(PackedEncoding.ShiftDword, PackedEncoding.ArithmeticGroup,
                    IntelEncoding.VectorScratch, PackedEncoding.Low32Bits - 1);
                _assembler.PackedShuffle(IntelEncoding.Operand16, IntelEncoding.VectorScratch, IntelEncoding.VectorScratch, PackedEncoding.BroadcastHighDword);
            }
            _assembler.Unary(IrOp.Negate, IntelRegisters.Accumulator, false);
            _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, PackedEncoding.QuadwordBits, false);
            _assembler.VectorBits(true, IntelEncoding.SecondVectorScratch, IntelRegisters.Accumulator, false);
            _assembler.PackedRegister(PackedEncoding.ShiftLeft64, IntelEncoding.VectorScratch, IntelEncoding.SecondVectorScratch);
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
}
