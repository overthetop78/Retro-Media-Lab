using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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
                    _assembler.SseMemory(DataType.F64, true, IntelEncoding.VectorScratch, IntelRegisters.Accumulator, 0);
                    if (access.BigEndian) _floating.Reverse(DataType.F64, IntelEncoding.VectorScratch, IntelEncoding.VectorScratch);
                    _values.WideValues.Write(value, IntelEncoding.VectorScratch);
                }
                else
                {
                    _values.WideValues.Read(value, IntelEncoding.VectorScratch);
                    if (access.BigEndian) _floating.Reverse(DataType.F64, IntelEncoding.VectorScratch, IntelEncoding.VectorScratch);
                    _assembler.SseMemory(DataType.F64, false, IntelEncoding.VectorScratch, IntelRegisters.Accumulator, 0);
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
                    _values.WideValues.Read(guest, IntelEncoding.VectorScratch);
                    if (shift != 0) _assembler.PackedShift(PackedEncoding.ShiftQuadword, PackedEncoding.RightGroup, IntelEncoding.VectorScratch, (byte)shift);
                    _assembler.VectorBits(false, IntelEncoding.VectorScratch, IntelRegisters.Accumulator, false);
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
}
