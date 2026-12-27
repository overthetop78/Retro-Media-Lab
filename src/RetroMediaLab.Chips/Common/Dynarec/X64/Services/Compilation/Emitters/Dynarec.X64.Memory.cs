using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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
}
