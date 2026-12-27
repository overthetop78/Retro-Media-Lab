using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ArmMemoryEmitter
    {
        private readonly record struct SlowPath(int Label, int Resume, int Block,
            int Position, IrInstruction Instruction);
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ArmValueEmitter _values;
        private readonly ArmAssembler _assembler;
        private readonly GuestMemoryLayout _memory;
        private readonly AddressBits _addressBits;
        private readonly ArmFloatingEmitter _floating;
        private readonly Action<int, int, IrInstruction> _slow;
        private readonly List<SlowPath> _paths = [];

        internal ArmMemoryEmitter(IrRegion region, HostLayout layout,
            ArmValueEmitter values, ArmFloatingEmitter floating,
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
                if (load) _floating.LoadHost(instruction.Result, ArmEncoding.Scratch, access);
                else _floating.StoreHost(instruction.B, ArmEncoding.Scratch, access);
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

        // X16 returns the host address. X17 and X15 are reserved temporary registers.
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            Address(guest);
            if (space.AddressBits < Limits.AddressBits &&
                !_addressBits.Zero(guest, ulong.MaxValue << space.AddressBits))
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.Scratch, space.AddressBits, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            }
            if (access.Alignment != 1 && !_addressBits.Zero(guest, (ulong)(access.Alignment - 1)))
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(access.Alignment - 1), true);
                _assembler.Arithmetic(IrOp.And, ArmEncoding.ThirdScratch,
                    ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            }
            _assembler.Load(ArmEncoding.SecondScratch, _layout.Memory,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root), sizeof(ulong), false, true);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (_addressBits.Slice(guest, shift, out int part))
                {
                    _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch,
                        checked(part * sizeof(ulong)), sizeof(ulong), false, true);
                    continue;
                }
                Address(guest);
                if (shift != 0)
                    _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.Scratch, ArmEncoding.Scratch, shift, true);
                _assembler.Extend(ArmEncoding.Scratch, ArmEncoding.Scratch, sizeof(byte), false, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.Scratch,
                    ArmEncoding.Scratch, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, ArmEncoding.SecondScratch,
                    ArmEncoding.SecondScratch, ArmEncoding.Scratch, true);
                _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, 0, sizeof(ulong), false, true);
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(ArmEncoding.Scratch, ArmEncoding.SecondScratch, MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)(required | PageAccess.Device), false);
            _assembler.Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, false);
            _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)required, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.ThirdScratch, false);
            _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, MemoryOffsets.Backing, sizeof(ulong), false, true);
            Address(guest);
            if (space.PageMask == 0) _assembler.MoveImmediate(ArmEncoding.Scratch, 0, false);
            else
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, space.PageMask, true);
                _assembler.Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
            }
            _assembler.AddImmediate(ArmEncoding.Scratch, ArmEncoding.Scratch, access.Bytes, true);
            _assembler.Load(ArmEncoding.ThirdScratch, ArmEncoding.SecondScratch, MemoryOffsets.Length, sizeof(uint), false, true);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
            _assembler.Jump(slow, ArmEncoding.AboveCondition);
            _assembler.AddImmediate(ArmEncoding.Scratch, ArmEncoding.Scratch, access.Bytes, true, subtract: true);
            if (write)
            {
                _assembler.Load(ArmEncoding.ThirdScratch, ArmEncoding.SecondScratch, MemoryOffsets.Flags, sizeof(uint), false, false);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, false);
                _assembler.Jump(slow, ArmEncoding.NotEqualCondition);
            }
            _assembler.Load(ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, MemoryOffsets.Host, sizeof(ulong), false, true);
            _assembler.Arithmetic(IrOp.Add, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.SecondScratch, true);
        }

        private void Address(Value value)
        {
            int source = _values.ReadInteger(value, ArmEncoding.Scratch);
            if (source != ArmEncoding.Scratch)
                _assembler.Move(ArmEncoding.Scratch, source, value.Type == DataType.I64);
        }

        private void Load(Value result, MemoryAccess access)
        {
            ValueLocation destination = _values.Allocation[result];
            int register = destination.IsSpilled ? ArmEncoding.SecondScratch : destination.Register;
            _assembler.Load(register, ArmEncoding.Scratch, 0, access.Bytes, false, result.Type == DataType.I64);
            if (access.BigEndian && access.Bytes > sizeof(byte)) _assembler.Reverse(register, register, access.Bytes);
            if (access.Signed)
                _assembler.Extend(register, register, access.Bytes, true, result.Type == DataType.I64);
            _values.WriteInteger(result, register);
        }

        private void Store(Value value, MemoryAccess access)
        {
            int source = _values.ReadInteger(value, ArmEncoding.SecondScratch);
            if (access.BigEndian && access.Bytes > sizeof(byte))
            {
                if (source != ArmEncoding.SecondScratch)
                    _assembler.Move(ArmEncoding.SecondScratch, source, value.Type == DataType.I64);
                source = ArmEncoding.SecondScratch;
                _assembler.Reverse(source, source, access.Bytes);
            }
            _assembler.Store(source, ArmEncoding.Scratch, 0, access.Bytes);
        }
    }
}
