using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ArmAssembler
    {
        private readonly record struct Reference(int Position, int Label, uint Opcode, bool Conditional);
        private readonly List<Reference> _branches = [];
        internal CodeBuffer Code { get; } = new();

        internal void Move(int destination, int source, bool wide)
        {
            Code.UInt32(ArmEncoding.MoveRegister | Width(wide) |
                (Register(source) << ArmEncoding.SecondRegisterShift) | Register(destination));
        }

        internal void MoveImmediate(int destination, ulong value, bool wide)
        {
            if (!wide && value > uint.MaxValue) throw Errors.Create(ErrorCode.Code);
            uint rd = Register(destination);
            Code.UInt32(ArmEncoding.MoveZero | Width(wide) |
                ((uint)(value & ArmEncoding.HalfwordMask) << ArmEncoding.RegisterShift) | rd);
            int chunks = (wide ? sizeof(ulong) : sizeof(uint)) / sizeof(ushort);
            for (int i = 1; i < chunks; i++)
            {
                uint part = (uint)((value >> (i * ArmEncoding.HalfwordBits)) & ArmEncoding.HalfwordMask);
                if (part != 0)
                    Code.UInt32(ArmEncoding.MoveKeep | Width(wide) |
                        ((uint)i << ArmEncoding.HalfwordShift) |
                        (part << ArmEncoding.RegisterShift) | rd);
            }
        }

        internal void Arithmetic(IrOp operation, int destination,
            int left, int right, bool wide, bool flags = false)
        {
            uint opcode = operation switch
            {
                IrOp.Add => ArmEncoding.Add,
                IrOp.Subtract => ArmEncoding.Subtract,
                IrOp.And => ArmEncoding.And,
                IrOp.Or => ArmEncoding.Or,
                IrOp.Xor => ArmEncoding.Xor,
                IrOp.Multiply => ArmEncoding.Multiply,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            if (flags && operation is not (IrOp.Add or IrOp.Subtract))
                throw Errors.Create(ErrorCode.Code);
            Three(opcode | (flags ? ArmEncoding.SetFlags : 0),
                destination, left, right, wide);
        }

        internal void Compare(int left, int right, bool wide)
            => Arithmetic(IrOp.Subtract, ArmEncoding.RegisterMask, left, right, wide, true);

        // Register 31 denotes SP in this encoding, rather than the zero register.
        internal void AddImmediate(int destination, int source, int immediate,
            bool wide, bool subtract = false)
        {
            if ((uint)immediate > ArmEncoding.ImmediateMaximum)
                throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.AddImmediate | Width(wide) |
                (subtract ? ArmEncoding.SubtractBit : 0) |
                ((uint)immediate << ArmEncoding.ImmediateShift) |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void ShiftImmediate(IrOp operation, int destination,
            int source, int count, bool wide)
        {
            int bits = (wide ? sizeof(ulong) : sizeof(uint)) * Limits.ByteBits;
            if ((uint)count >= (uint)bits) throw Errors.Create(ErrorCode.Code);
            uint opcode;
            uint rotate;
            uint last;
            switch (operation)
            {
                case IrOp.ShiftLeft:
                    opcode = ArmEncoding.UnsignedBitfield;
                    rotate = (uint)((bits - count) & (bits - 1));
                    last = (uint)(bits - count - 1);
                    break;
                case IrOp.ShiftRight:
                    opcode = ArmEncoding.UnsignedBitfield;
                    rotate = (uint)count;
                    last = (uint)(bits - 1);
                    break;
                case IrOp.ShiftArithmetic:
                    opcode = ArmEncoding.SignedBitfield;
                    rotate = (uint)count;
                    last = (uint)(bits - 1);
                    break;
                case IrOp.RotateRight:
                    Code.UInt32(ArmEncoding.Extract |
                        (wide ? ArmEncoding.WideBitfield : 0) |
                        (Register(source) << ArmEncoding.SecondRegisterShift) |
                        ((uint)count << ArmEncoding.ImmediateShift) |
                        (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
                    return;
                default:
                    throw Errors.Create(ErrorCode.Code);
            }
            Code.UInt32(opcode | (wide ? ArmEncoding.WideBitfield : 0) |
                (rotate << ArmEncoding.SecondRegisterShift) |
                (last << ArmEncoding.ImmediateShift) |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void Select(int destination, int whenTrue, int whenFalse, byte condition, bool wide)
        {
            if (condition >= ArmEncoding.ConditionCount) throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.ConditionalSelect | Width(wide) |
                (Register(whenFalse) << ArmEncoding.SecondRegisterShift) |
                ((uint)condition << ArmEncoding.SelectConditionShift) |
                (Register(whenTrue) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void Extend(int destination, int source, int bytes, bool signed, bool wide)
        {
            int resultBytes = wide ? sizeof(ulong) : sizeof(uint);
            if (bytes == resultBytes) { Move(destination, source, wide); return; }
            if (bytes is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)) || bytes > resultBytes)
                throw Errors.Create(ErrorCode.Code);
            Code.UInt32((signed ? ArmEncoding.SignedBitfield : ArmEncoding.UnsignedBitfield) |
                (wide ? ArmEncoding.WideBitfield : 0) |
                ((uint)(bytes * Limits.ByteBits - 1) << ArmEncoding.ImmediateShift) |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void Reverse(int destination, int source, int bytes)
        {
            uint opcode = bytes switch
            {
                sizeof(ushort) => ArmEncoding.Reverse16,
                sizeof(uint) => ArmEncoding.Reverse32,
                sizeof(ulong) => ArmEncoding.Reverse64,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Code.UInt32(opcode | (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void ShiftVariable(IrOp operation, int destination,
            int source, int count, bool wide)
            => Three(operation switch
            {
                IrOp.ShiftLeft => ArmEncoding.ShiftLeftVariable,
                IrOp.ShiftRight => ArmEncoding.ShiftRightVariable,
                IrOp.ShiftArithmetic => ArmEncoding.ShiftArithmeticVariable,
                IrOp.RotateRight => ArmEncoding.RotateRightVariable,
                _ => throw Errors.Create(ErrorCode.Code)
            }, destination, source, count, wide);

        internal void Load(int destination, int address, int displacement,
            int bytes, bool signed, bool wide)
            => Memory(true, destination, address, displacement, bytes, signed, wide);

        internal void Store(int source, int address, int displacement, int bytes)
            => Memory(false, source, address, displacement, bytes, false, bytes == sizeof(ulong));

        private void Memory(bool load, int value, int address, int displacement,
            int bytes, bool signed, bool wide)
        {
            uint size = bytes switch
            {
                sizeof(byte) => 0,
                sizeof(ushort) => 1,
                sizeof(uint) => 2,
                sizeof(ulong) => 3,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            if (bytes == sizeof(ulong) && !wide) throw Errors.Create(ErrorCode.Code);
            bool signExtend = load && signed && bytes < sizeof(ulong) &&
                (bytes < sizeof(uint) || wide);
            bool scaled = displacement >= 0 && displacement % bytes == 0 &&
                displacement / bytes <= ArmEncoding.ImmediateMaximum;
            uint opcode;
            uint immediate;
            if (scaled)
            {
                opcode = load ? (signExtend ? ArmEncoding.SignedLoadScaled : ArmEncoding.LoadScaled)
                    : ArmEncoding.StoreScaled;
                immediate = (uint)(displacement / bytes) << ArmEncoding.ImmediateShift;
            }
            else
            {
                if (displacement < ArmEncoding.UnscaledMinimum || displacement > ArmEncoding.UnscaledMaximum)
                    throw Errors.Create(ErrorCode.Code);
                opcode = load ? (signExtend ? ArmEncoding.SignedLoadUnscaled : ArmEncoding.LoadUnscaled)
                    : ArmEncoding.StoreUnscaled;
                immediate = (unchecked((uint)displacement) & ArmEncoding.UnscaledImmediateMask)
                    << ArmEncoding.UnscaledImmediateShift;
            }
            if (signExtend && !wide) opcode |= ArmEncoding.SignedResult32;
            Code.UInt32(opcode | (size << ArmEncoding.SizeShift) | immediate |
                (Register(address) << ArmEncoding.RegisterShift) | Register(value));
        }

        internal void Jump(int label, byte? condition = null)
        {
            if (condition is { } cc && cc >= ArmEncoding.ConditionCount)
                throw Errors.Create(ErrorCode.Code);
            uint opcode = condition is { } c ? ArmEncoding.ConditionalBranch | c : ArmEncoding.Branch;
            _branches.Add(new(Code.Position, label, opcode, condition.HasValue));
            Code.UInt32(opcode);
        }

        internal void Call(int register)
        {
            if ((uint)register >= ArmEncoding.RegisterMask) throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.CallRegister | (Register(register) << ArmEncoding.RegisterShift));
        }

        internal void JumpRegister(int register)
        {
            if ((uint)register >= ArmEncoding.RegisterMask) throw Errors.Create(ErrorCode.Code);
            Code.UInt32(ArmEncoding.JumpRegister | (Register(register) << ArmEncoding.RegisterShift));
        }

        internal void Return() => Code.UInt32(ArmEncoding.Return);

        internal void LoadAddress(int destination, int label)
        {
            Code.UInt32(ArmEncoding.LiteralLoad64 |
                ((uint)ArmEncoding.LiteralDataWords << ArmEncoding.RegisterShift) | Register(destination));
            Code.UInt32(ArmEncoding.Branch | ArmEncoding.LiteralSkipWords);
            Code.AbsoluteLabel(label, sizeof(ulong));
        }

        internal void PushPair(int first, int second)
            => Pair(ArmEncoding.StorePairPre, first, second,
                Limits.Arm64StackRegister, -Limits.StackAlignment);

        internal void PopPair(int first, int second)
        {
            if (first == second) throw Errors.Create(ErrorCode.Code);
            Pair(ArmEncoding.LoadPairPost, first, second,
                Limits.Arm64StackRegister, Limits.StackAlignment);
        }

        internal void DoublePair(bool load, int first, int second, int address, int offset)
        {
            if (load && first == second) throw Errors.Create(ErrorCode.Code);
            Pair(load ? ArmEncoding.LoadDoublePair : ArmEncoding.StoreDoublePair,
                first, second, address, offset);
        }

        internal void VectorMove(DataType type, int destination, int source)
        {
            uint opcode = type switch
            {
                DataType.F32 => ArmEncoding.ScalarMove32,
                DataType.F64 => ArmEncoding.ScalarMove32 | ArmEncoding.ScalarDoubleBit,
                DataType.V128 => ArmEncoding.VectorMove128 | (Register(source) << ArmEncoding.SecondRegisterShift),
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Code.UInt32(opcode | (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void FusedMultiplyAdd(DataType type, int destination, int first, int second, int addend)
        {
            if (type is not (DataType.F32 or DataType.F64))
                throw Errors.Create(ErrorCode.Code);
            uint opcode = ArmEncoding.FloatMultiplyAdd32;
            if (type == DataType.F64) opcode |= ArmEncoding.ScalarDoubleBit;
            Code.UInt32(opcode |
                ((uint)Register(second) << ArmEncoding.SecondRegisterShift) |
                ((uint)Register(addend) << ArmEncoding.AddendRegisterShift) |
                ((uint)Register(first) << ArmEncoding.RegisterShift) |
                (uint)Register(destination));
        }

        internal void FloatingArithmetic(IrOp operation, DataType type, int destination, int left, int right)
        {
            bool vector = type == DataType.V128;
            uint opcode;
            if (vector)
                opcode = operation switch
                {
                    IrOp.VectorAnd => ArmEncoding.VectorAnd128,
                    IrOp.VectorOr => ArmEncoding.VectorOr128,
                    IrOp.VectorXor => ArmEncoding.VectorXor128,
                    _ => throw Errors.Create(ErrorCode.Code)
                };
            else
            {
                if (type is not (DataType.F32 or DataType.F64)) throw Errors.Create(ErrorCode.Code);
                opcode = operation switch
                {
                    IrOp.FloatAdd => ArmEncoding.FloatAdd32,
                    IrOp.FloatSubtract => ArmEncoding.FloatSubtract32,
                    IrOp.FloatMultiply => ArmEncoding.FloatMultiply32,
                    IrOp.FloatDivide => ArmEncoding.FloatDivide32,
                    IrOp.FloatSqrt => ArmEncoding.FloatSqrt32,
                    _ => throw Errors.Create(ErrorCode.Code)
                };
                if (type == DataType.F64) opcode |= ArmEncoding.ScalarDoubleBit;
            }
            if (operation != IrOp.FloatSqrt) opcode |= Register(right) << ArmEncoding.SecondRegisterShift;
            Code.UInt32(opcode | (Register(left) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void VectorMemory(DataType type, bool load, int value, int address, int displacement)
        {
            int bytes = Bytes(type);
            uint opcode = type switch
            {
                DataType.F32 => load ? ArmEncoding.FloatLoad32 : ArmEncoding.FloatStore32,
                DataType.F64 => load ? ArmEncoding.FloatLoad64 : ArmEncoding.FloatStore64,
                DataType.V128 => load ? ArmEncoding.VectorLoad128 : ArmEncoding.VectorStore128,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            uint immediate;
            if (displacement >= 0 && displacement % bytes == 0 && displacement / bytes <= ArmEncoding.ImmediateMaximum)
                immediate = (uint)(displacement / bytes) << ArmEncoding.ImmediateShift;
            else
            {
                if (displacement < ArmEncoding.UnscaledMinimum || displacement > ArmEncoding.UnscaledMaximum)
                    throw Errors.Create(ErrorCode.Code);
                opcode &= ~ArmEncoding.FloatingUnscaledBit;
                immediate = (unchecked((uint)displacement) & ArmEncoding.UnscaledImmediateMask)
                    << ArmEncoding.UnscaledImmediateShift;
            }
            Code.UInt32(opcode | immediate | (Register(address) << ArmEncoding.RegisterShift) | Register(value));
        }

        internal void FloatingBits(bool toGeneral, DataType type, int destination, int source)
        {
            uint opcode = type switch
            {
                DataType.F32 => toGeneral ? ArmEncoding.FloatToGeneral32 : ArmEncoding.GeneralToFloat32,
                DataType.F64 => toGeneral ? ArmEncoding.FloatToGeneral64 : ArmEncoding.GeneralToFloat64,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Code.UInt32(opcode | (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void ReverseVector(int destination, int source)
        {
            Code.UInt32(ArmEncoding.VectorReverse64 |
                (Register(source) << ArmEncoding.RegisterShift) | Register(destination));
            Code.UInt32(ArmEncoding.VectorExtract |
                (Register(destination) << ArmEncoding.SecondRegisterShift) |
                ((uint)sizeof(ulong) << ArmEncoding.VectorExtractByteShift) |
                (Register(destination) << ArmEncoding.RegisterShift) | Register(destination));
        }

        internal void FloatingControl(bool write, bool status, int register)
            => Code.UInt32((status
                ? (write ? ArmEncoding.WriteFpsr : ArmEncoding.ReadFpsr)
                : (write ? ArmEncoding.WriteFpcr : ArmEncoding.ReadFpcr)) | Register(register));

        internal void ReadFloatingStatus(int context, int destination)
        {
            FloatingControl(false, true, ArmEncoding.Scratch);
            Store(ArmEncoding.Scratch, context, ContextOffsets.GuestFpsr, sizeof(ulong));
            Move(ArmEncoding.SecondScratch, ArmEncoding.Scratch, false);
            MoveImmediate(ArmEncoding.ThirdScratch, FloatingEncoding.ArmPrimaryStatusMask, false);
            Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, false);
            MoveImmediate(ArmEncoding.ThirdScratch, FloatingEncoding.ArmInputDenormal, false);
            Arithmetic(IrOp.And, ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, false);
            ShiftImmediate(IrOp.ShiftRight, ArmEncoding.SecondScratch, ArmEncoding.SecondScratch, FloatingEncoding.ArmDenormalStatusShift, false);
            Arithmetic(IrOp.Or, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.SecondScratch, false);
            if (destination != ArmEncoding.Scratch)
                Move(destination, ArmEncoding.Scratch, false);
        }

        internal void ClearFloatingStatus(int context)
        {
            FloatingControl(false, true, ArmEncoding.Scratch);
            MoveImmediate(ArmEncoding.SecondScratch, ~FloatingEncoding.ArmStatusMask, false);
            Arithmetic(IrOp.And, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.SecondScratch, false);
            Store(ArmEncoding.Scratch, context, ContextOffsets.GuestFpsr, sizeof(ulong));
            FloatingControl(true, true, ArmEncoding.Scratch);
        }

        private void Pair(uint opcode, int first, int second, int address, int offset)
        {
            int scaled = offset / ArmEncoding.PairScale;
            if (offset % ArmEncoding.PairScale != 0 ||
                scaled < ArmEncoding.PairMinimum || scaled > ArmEncoding.PairMaximum)
                throw Errors.Create(ErrorCode.Code);
            Code.UInt32(opcode |
                ((unchecked((uint)scaled) & ArmEncoding.PairMask) << ArmEncoding.PairImmediateShift) |
                (Register(second) << ArmEncoding.PairSecondShift) |
                (Register(address) << ArmEncoding.RegisterShift) | Register(first));
        }

        internal byte[] Finish(nint baseAddress = 0)
        {
            foreach (Reference branch in _branches)
            {
                long delta = (long)Code.LabelOffset(branch.Label) - branch.Position;
                int bits = branch.Conditional ? ArmEncoding.ConditionalBranchBits : ArmEncoding.BranchBits;
                long words = delta / ArmEncoding.InstructionBytes;
                if (delta % ArmEncoding.InstructionBytes != 0 ||
                    words < -(1L << (bits - 1)) || words >= (1L << (bits - 1)))
                    throw Errors.Create(ErrorCode.Code);
                uint mask = branch.Conditional ? ArmEncoding.ConditionalBranchMask : ArmEncoding.BranchMask;
                int shift = branch.Conditional ? ArmEncoding.RegisterShift : 0;
                uint immediate = (unchecked((uint)words) << shift) & mask;
                Code.PatchUInt32(branch.Position, branch.Opcode | immediate);
            }
            return Code.Finish(baseAddress);
        }

        private void Three(uint opcode, int destination, int left, int right, bool wide)
            => Code.UInt32(opcode | Width(wide) |
                (Register(right) << ArmEncoding.SecondRegisterShift) |
                (Register(left) << ArmEncoding.RegisterShift) | Register(destination));

        private static uint Width(bool wide) => wide ? ArmEncoding.Wide : 0;
        private static uint Register(int register)
            => (uint)register <= ArmEncoding.RegisterMask ? (uint)register
                : throw Errors.Create(ErrorCode.Code);
    }
}
