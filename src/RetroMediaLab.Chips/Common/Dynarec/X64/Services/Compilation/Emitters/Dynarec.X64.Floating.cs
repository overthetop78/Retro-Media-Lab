using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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
}
