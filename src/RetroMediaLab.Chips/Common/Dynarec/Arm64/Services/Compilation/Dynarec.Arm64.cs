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
    internal static NativeImage EmitArmEntry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new ArmAssembler();
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        int stack = Limits.Arm64StackRegister;
        assembler.PushPair(Limits.Arm64FrameRegister, Limits.Arm64LinkRegister);
        actions.Add(new(code.Position, FrameActionKind.PushPairGeneral,
            Limits.Arm64FrameRegister, Limits.StackAlignment, 0, Limits.Arm64LinkRegister));
        assembler.AddImmediate(Limits.Arm64FrameRegister, stack, 0, true);
        actions.Add(new(code.Position, FrameActionKind.SetFrame, Limits.Arm64FrameRegister, 0, 0));
        for (int first = ArmEncoding.FirstCalleeSaved; first < Limits.Arm64FrameRegister; first += 2)
        {
            assembler.PushPair(first, first + 1);
            actions.Add(new(code.Position, FrameActionKind.PushPairGeneral,
                first, Limits.StackAlignment, 0, first + 1));
        }
        ReadOnlySpan<int> vectors = layout.UsesVectorRegisters
            ? layout.Abi.SavedVectors : ReadOnlySpan<int>.Empty;
        int vectorBytes = checked(vectors.Length * Limits.Arm64PreservedVectorBytes);
        int frameBytes = checked(vectorBytes + layout.OutgoingBytes);
        if (frameBytes != 0)
        {
            assembler.AddImmediate(stack, stack, frameBytes, true, true);
            actions.Add(new(code.Position, FrameActionKind.Allocate, Limits.NoIndex, frameBytes, 0));
            for (int i = 0; i < vectors.Length; i += 2)
            {
                int offset = checked(layout.OutgoingBytes + i * Limits.Arm64PreservedVectorBytes);
                assembler.DoublePair(false, vectors[i], vectors[i + 1], stack, offset);
                actions.Add(new(code.Position, FrameActionKind.SaveVectorPair,
                    vectors[i], Limits.StackAlignment, offset, vectors[i + 1]));
            }
        }
        int prologueBytes = code.Position;
        int contextArgument = layout.Abi.Layout([DataType.I64])[0].Register;
        assembler.Move(layout.Context, contextArgument, true);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(ulong), false, true);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(ulong), false, true);
        assembler.Load(layout.Memory, layout.Context, ContextOffsets.Memory, sizeof(ulong), false, true);
        assembler.Load(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
        assembler.Load(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
        if (layout.GuestFloatingEnvironment) SwapArmEnvironment(assembler, layout.Context, true);
        int epilogue = code.Label();
        assembler.LoadAddress(ArmEncoding.Scratch, epilogue);
        assembler.Store(ArmEncoding.Scratch, layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong));
        assembler.Load(ArmEncoding.Scratch, layout.Context, ContextOffsets.DispatchAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(ArmEncoding.Scratch);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        assembler.Store(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong));
        assembler.Store(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong));
        if (layout.GuestFloatingEnvironment) SwapArmEnvironment(assembler, layout.Context, false);
        if (frameBytes != 0)
        {
            for (int i = 0; i < vectors.Length; i += 2)
            {
                int offset = checked(layout.OutgoingBytes + i * Limits.Arm64PreservedVectorBytes);
                assembler.DoublePair(true, vectors[i], vectors[i + 1], stack, offset);
                epilogueActions.Add(new(code.Position, FrameActionKind.RestoreVectorPair,
                    vectors[i], Limits.StackAlignment, offset, vectors[i + 1]));
            }
            assembler.AddImmediate(stack, stack, frameBytes, true);
            epilogueActions.Add(new(code.Position, FrameActionKind.Release, Limits.NoIndex, frameBytes, 0));
        }
        for (int first = Limits.Arm64FrameRegister - 2; first >= ArmEncoding.FirstCalleeSaved; first -= 2)
        {
            assembler.PopPair(first, first + 1);
            epilogueActions.Add(new(code.Position, FrameActionKind.PopPairGeneral,
                first, Limits.StackAlignment, 0, first + 1));
        }
        assembler.PopPair(Limits.Arm64FrameRegister, Limits.Arm64LinkRegister);
        epilogueActions.Add(new(code.Position, FrameActionKind.PopPairGeneral,
            Limits.Arm64FrameRegister, Limits.StackAlignment, 0, Limits.Arm64LinkRegister));
        assembler.Return();
        int generalBytes = checked((Limits.Arm64LinkRegister - ArmEncoding.FirstCalleeSaved + 1) * sizeof(ulong));
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(generalBytes + frameBytes), actions.ToArray(), assembler.Finish, epilogueActions.ToArray());
    }

    private static void SwapArmEnvironment(ArmAssembler assembler, int context, bool enter)
    {
        int scratch = ArmEncoding.Scratch;
        assembler.FloatingControl(false, false, scratch);
        assembler.Store(scratch, context, enter ? ContextOffsets.HostFpcr : ContextOffsets.GuestFpcr, sizeof(ulong));
        assembler.FloatingControl(false, true, scratch);
        assembler.Store(scratch, context, enter ? ContextOffsets.HostFpsr : ContextOffsets.GuestFpsr, sizeof(ulong));
        assembler.Load(scratch, context, enter ? ContextOffsets.GuestFpcr : ContextOffsets.HostFpcr, sizeof(ulong), false, true);
        assembler.FloatingControl(true, false, scratch);
        assembler.Load(scratch, context, enter ? ContextOffsets.GuestFpsr : ContextOffsets.HostFpsr, sizeof(ulong), false, true);
        assembler.FloatingControl(true, true, scratch);
    }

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

    internal sealed class ArmControlEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ArmValueEmitter _values;
        private readonly ArmAssembler _assembler;
        private readonly DispatchGeometry _dispatch;
        private readonly int[] _blocks;
        private readonly Action<StateBinding> _materialize;
        private readonly Action<int, int> _phiEdge;
        private readonly Dictionary<(ExitReason Reason, int Map), int> _exits = [];
        private readonly Dictionary<int, int> _serviceExits = [];

        internal ArmControlEmitter(IrRegion region, HostLayout layout,
            ArmValueEmitter values, DispatchGeometry dispatch,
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
                CheckPending(instruction.Auxiliary);
                CompareBudget(instruction.Immediate);
                _assembler.Jump(ExitLabel(ExitReason.Budget, instruction.Auxiliary), ArmEncoding.BelowCondition);
                return true;
            }
            if (instruction.Op == IrOp.ChargeCycles)
            {
                if (instruction.Immediate != 0)
                {
                    _assembler.MoveImmediate(ArmEncoding.Scratch, instruction.Immediate, true);
                    if (_layout.TimingModel == ExecutionTimingModel.RuntimeBudget)
                        _assembler.Arithmetic(IrOp.Subtract, _layout.Budget,
                            _layout.Budget, ArmEncoding.Scratch, true);
                    _assembler.Arithmetic(IrOp.Add, _layout.Executed,
                        _layout.Executed, ArmEncoding.Scratch, true);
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
                    _phiEdge(block.Id, end.Taken); _assembler.Jump(_blocks[end.Taken]);
                    _assembler.Code.Bind(otherwise);
                    _phiEdge(block.Id, end.NotTaken); _assembler.Jump(_blocks[end.NotTaken]);
                    break;
                case TerminalKind.Exit:
                    if (end.Reason == ExitReason.None &&
                        _layout.TimingModel == ExecutionTimingModel.GuestCounter)
                        CheckPending(end.ExitMap);
                    EmitExit(end.Reason, end.ExitMap);
                    break;
                default: throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void EmitCallbackBudget(ulong required, int successMap)
        {
            if (required == 0) return;
            CompareBudget(required);
            _assembler.Jump(ExitLabel(ExitReason.Budget, successMap), ArmEncoding.BelowCondition);
        }

        internal void EmitCallbackChecks(int faultMap, int successMap)
        {
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Reason, sizeof(uint), false, false);
            _assembler.MoveImmediate(ArmEncoding.SecondScratch, (uint)ExitReason.Fault, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.SecondScratch, false);
            _assembler.Jump(ExitLabel(ExitReason.Fault, faultMap), ArmEncoding.EqualCondition);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.RegisterMask, false);
            if (!_serviceExits.TryGetValue(successMap, out int label))
            { label = _assembler.Code.Label(); _serviceExits.Add(successMap, label); }
            _assembler.Jump(label, ArmEncoding.NotEqualCondition);
            CheckPending(successMap);
        }

        internal void EmitColdExits()
        {
            foreach (var pair in _exits)
            { _assembler.Code.Bind(pair.Value); EmitExit(pair.Key.Reason, pair.Key.Map); }
            foreach (var pair in _serviceExits)
            { _assembler.Code.Bind(pair.Value); EmitExit(ExitReason.Service, pair.Key, true); }
        }

        private int ExitLabel(ExitReason reason, int map)
        {
            if ((uint)map >= (uint)_region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
            if (_exits.TryGetValue((reason, map), out int label)) return label;
            label = _assembler.Code.Label(); _exits.Add((reason, map), label); return label;
        }
        private void CompareBudget(ulong required)
        {
            _assembler.MoveImmediate(ArmEncoding.Scratch, required, true);
            _assembler.Compare(_layout.Budget, ArmEncoding.Scratch, true);
        }
        private void CheckPending(int map)
        {
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Pending, sizeof(uint), false, false);
            _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.RegisterMask, false);
            _assembler.Jump(ExitLabel(ExitReason.Pending, map), ArmEncoding.NotEqualCondition);
        }

        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = map.Location.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _)) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamic(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, map.Location.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, map.Location.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, map.Location.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, map.Location.Continuation, _region.Location.Continuation);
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
            }
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex, preserveReason);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone && !_values.IsConstant(dynamic, out fixedValue, out _))
                { StoreDynamic(field, dynamic); dynamicFields |= 1u << (int)field; return false; }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                bool wide = field != LocationField.Continuation;
                _assembler.Load(ArmEncoding.Scratch, _layout.Context,
                    checked(ContextOffsets.Location + LocationOffset(field)),
                    wide ? sizeof(ulong) : sizeof(uint), false, true);
                _assembler.MoveImmediate(ArmEncoding.SecondScratch, expected, wide);
                _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.SecondScratch, wide);
                _assembler.Jump(different, ArmEncoding.NotEqualCondition);
            }
        }

        private void ReturnToHost(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if (!preserveReason)
            {
                _assembler.MoveImmediate(ArmEncoding.Scratch, (uint)reason, false);
                _assembler.Store(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Reason, sizeof(uint));
            }
            _assembler.MoveImmediate(ArmEncoding.Scratch, (uint)mapIndex, false);
            _assembler.Store(ArmEncoding.Scratch, _layout.Context, ContextOffsets.ExitMap, sizeof(uint));
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
            _assembler.JumpRegister(ArmEncoding.Scratch);
        }
        private void StoreLocation(int offset, ulong value, int bytes)
        {
            _assembler.MoveImmediate(ArmEncoding.Scratch, value, bytes == sizeof(ulong));
            _assembler.Store(ArmEncoding.Scratch, _layout.Context, checked(ContextOffsets.Location + offset), bytes);
        }
        private void StoreDynamic(LocationField field, Value value)
        {
            int source = _values.ReadInteger(value, ArmEncoding.Scratch);
            _assembler.Store(source, _layout.Context, checked(ContextOffsets.Location + LocationOffset(field)),
                field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
        }
        private static int LocationOffset(LocationField field) => field switch
        {
            LocationField.Pc => LocationOffsets.Pc, LocationField.Mode => LocationOffsets.Mode,
            LocationField.Variant => LocationOffsets.Variant, LocationField.MemoryView => LocationOffsets.MemoryView,
            LocationField.Continuation => LocationOffsets.Continuation,
            _ => throw Errors.Create(ErrorCode.Graph)
        };

        private void DispatchConstant(ulong pc)
        {
            if ((_dispatch.AddressBits < Limits.AddressBits && (pc >> _dispatch.AddressBits) != 0) ||
                (pc & ((1UL << _dispatch.AlignmentShift) - 1)) != 0) throw Errors.Create(ErrorCode.Code);
            ulong index = pc >> _dispatch.AlignmentShift;
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                int part = (int)((index >> (level * Limits.DispatchIndexBits)) & Limits.DispatchMask);
                _assembler.Load(ArmEncoding.Scratch, ArmEncoding.Scratch, checked(part * sizeof(ulong)), sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(ArmEncoding.Scratch);
        }

        private void DispatchDynamic(int map)
        {
            int invalid = _assembler.Code.Label();
            _assembler.Load(ArmEncoding.SecondScratch, _layout.Context,
                checked(ContextOffsets.Location + LocationOffsets.Pc), sizeof(ulong), false, true);
            if (_dispatch.AddressBits < Limits.AddressBits)
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, _dispatch.AddressBits, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(invalid, ArmEncoding.NotEqualCondition);
            }
            if (_dispatch.AlignmentShift != 0)
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (1UL << _dispatch.AlignmentShift) - 1, true);
                _assembler.Arithmetic(IrOp.And, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, ArmEncoding.ThirdScratch, true);
                _assembler.Compare(ArmEncoding.ThirdScratch, ArmEncoding.RegisterMask, true);
                _assembler.Jump(invalid, ArmEncoding.NotEqualCondition);
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.SecondScratch,
                    ArmEncoding.SecondScratch, _dispatch.AlignmentShift, true);
            }
            _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.Dispatch, sizeof(ulong), false, true);
            for (int level = _dispatch.Levels - 1; level >= 0; level--)
            {
                _assembler.ShiftImmediate(IrOp.ShiftRight, ArmEncoding.ThirdScratch,
                    ArmEncoding.SecondScratch, level * Limits.DispatchIndexBits, true);
                _assembler.Extend(ArmEncoding.ThirdScratch, ArmEncoding.ThirdScratch, sizeof(byte), false, true);
                _assembler.ShiftImmediate(IrOp.ShiftLeft, ArmEncoding.ThirdScratch,
                    ArmEncoding.ThirdScratch, Limits.Pointer64Shift, true);
                _assembler.Arithmetic(IrOp.Add, ArmEncoding.Scratch, ArmEncoding.Scratch, ArmEncoding.ThirdScratch, true);
                _assembler.Load(ArmEncoding.Scratch, ArmEncoding.Scratch, 0, sizeof(ulong), false, true);
            }
            _assembler.JumpRegister(ArmEncoding.Scratch);
            _assembler.Code.Bind(invalid);
            ReturnToHost(ExitReason.Unsupported, map);
        }
    }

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
                    _assembler.FloatingBits(false, instruction.Result.Type, 0, general);
                    Write(instruction.Result, 0);
                }
                else
                {
                    int vector = Read(instruction.A, 0);
                    _assembler.FloatingBits(true, instruction.A.Type, ArmEncoding.Scratch, vector);
                    _values.WriteInteger(instruction.Result, ArmEncoding.Scratch);
                }
                return true;
            }
            if (instruction.Op == IrOp.StoreState)
            {
                if (!Vector(instruction.A.Type)) return false;
                StateField field = _region.Fields[instruction.Auxiliary];
                int source = Read(instruction.A, 0);
                _assembler.VectorMemory(field.Type, false, source, _values.StateAddress(instruction.B), field.Offset);
                return true;
            }
            if (instruction.Result.IsNone || !Vector(instruction.Result.Type)) return false;
            Value result = instruction.Result;
            ValueLocation location = _values.Allocation[result];
            int target = location.IsSpilled ? 0 : location.Register;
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
                    int yes = Read(instruction.B, 0), no = Read(instruction.C, 1);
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
                    int first = Read(instruction.A, 0);
                    if (first != 0) _assembler.VectorMove(result.Type, 0, first);
                    int second = Read(instruction.B, 1);
                    if (second != 1) _assembler.VectorMove(result.Type, 1, second);
                    int addend = Read(instruction.C,
                        location.IsSpilled ? ArmEncoding.FmaBorrowedVector : target);
                    _assembler.FusedMultiplyAdd(result.Type, target, 0, 1, addend);
                    if (location.IsSpilled)
                        _assembler.VectorMemory(DataType.V128, true, ArmEncoding.FmaBorrowedVector,
                            _layout.Spills, _copyScratchOffset);
                    Write(result, target);
                    return true;
                }
                case IrOp.FloatAdd: case IrOp.FloatSubtract: case IrOp.FloatMultiply: case IrOp.FloatDivide:
                case IrOp.FloatSqrt: case IrOp.VectorAnd: case IrOp.VectorOr: case IrOp.VectorXor:
                    int left = Read(instruction.A, 0);
                    int right = instruction.B.IsNone ? 0 : Read(instruction.B, 1);
                    _assembler.FloatingArithmetic(instruction.Op, result.Type, target, left, right);
                    Write(result, target); return true;
                default: return false;
            }
        }
        internal void Copy(PhysicalCopy copy)
        {
            int target = copy.Destination.IsSpilled ? 0 : copy.Destination.Register;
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
            int target = location.IsSpilled ? 0 : location.Register;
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
            int source = Read(value, 0);
            if (access.BigEndian)
            {
                if (value.Type == DataType.V128)
                { _assembler.ReverseVector(0, source); source = 0; }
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

    internal sealed class ArmCallEmitter
    {
        private readonly IrRegion _region;
        private readonly HostLayout _layout;
        private readonly ServiceSet _services;
        private readonly ArmValueEmitter _values;
        private readonly ArmFloatingEmitter _floating;
        private readonly ArmControlEmitter _control;
        private readonly CallPreservation _preservation;
        private readonly RegionBudgetPlan _budget;
        private readonly ArmAssembler _assembler;
        private readonly Action<StateBinding> _materialize;
        internal int SpillBytes { get; }
        internal int BufferOffset => _preservation.MemoryBufferOffset;

        internal ArmCallEmitter(IrRegion region, HostLayout layout, ServiceSet services,
            ArmValueEmitter values, ArmFloatingEmitter floating,
            ArmControlEmitter control, CallPreservation preservation,
            RegionBudgetPlan budget, Action<StateBinding> materialize)
        {
            if (layout.OutgoingBytes < services.MaximumOutgoingBytes(layout.Abi))
                throw Errors.Create(ErrorCode.Capacity);
            _region = region; _layout = layout; _services = services; _values = values;
            _floating = floating; _control = control; _preservation = preservation; _budget = budget;
            _assembler = values.Assembler; _materialize = materialize;
            SpillBytes = HostAbi.Align(checked(preservation.SpillBytes +
                services.MaximumArgumentCount() * sizeof(ulong)), Limits.StorageAlignmentBytes);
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
            ReadOnlySpan<NativeCallArgument> arguments, Value result,
            int faultMap, int successMap, int integerResultBytes = 0,
            bool signedResult = false, Action? captureResult = null)
        {
            if ((uint)faultMap >= (uint)_region.Exits.Length ||
                (uint)successMap >= (uint)_region.Exits.Length ||
                arguments.Length != definition.Parameters.Length)
                throw Errors.Create(ErrorCode.Service);
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].Type != definition.Parameters[i])
                    throw Errors.Create(ErrorCode.Service);
            if (!result.IsNone && result.Type is DataType.F32 or DataType.F64)
            {
                if (definition.Result != result.Type) throw Errors.Create(ErrorCode.Service);
            }
            ReadOnlySpan<SavedRegister> saved = _preservation.At(block, position);
            foreach (SavedRegister register in saved)
            {
                if (register.Vector)
                    _assembler.VectorMemory(DataType.V128, false, register.Register, _layout.Spills, register.Offset);
                else _assembler.Store(register.Register, _layout.Spills, register.Offset, sizeof(ulong));
            }
            foreach (StateBinding binding in _region.Exits[faultMap].Bindings)
                if (definition.Effects.Reads.Contains(binding.Field)) _materialize(binding);
            MarshalArguments(definition, arguments);
            bool timing = definition.Effects.Timing != TimingEffects.None;
            if (timing)
            {
                _assembler.Store(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong));
                _assembler.Store(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong));
            }
            if (_layout.GuestFloatingEnvironment) SwapArmEnvironment(_assembler, _layout.Context, false);
            _assembler.MoveImmediate(ArmEncoding.Scratch, unchecked((ulong)definition.Address), true);
            _assembler.Call(ArmEncoding.Scratch);
            if (_layout.GuestFloatingEnvironment)
            {
                _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.GuestFpcr, sizeof(ulong), false, true);
                _assembler.FloatingControl(true, false, ArmEncoding.Scratch);
                _assembler.Load(ArmEncoding.Scratch, _layout.Context, ContextOffsets.GuestFpsr, sizeof(ulong), false, true);
                _assembler.FloatingControl(true, true, ArmEncoding.Scratch);
            }
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
            {
                _assembler.Load(_layout.Budget, _layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
                _assembler.Load(_layout.Executed, _layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
            }
            if (!result.IsNone)
            {
                if (result.Type is DataType.F32 or DataType.F64)
                    _floating.Write(result, 0);
                else
                {
                    if (definition.Result is not (DataType.I32 or DataType.I64))
                        throw Errors.Create(ErrorCode.Service);
                    if (integerResultBytes != 0)
                        _assembler.Extend(0, 0, integerResultBytes, signedResult, result.Type == DataType.I64);
                    else if (definition.Result == DataType.I32 && result.Type == DataType.I64)
                        _assembler.Move(0, 0, false);
                    _values.WriteInteger(result, 0);
                }
            }
            captureResult?.Invoke();
            for (int i = saved.Length - 1; i >= 0; i--)
            {
                SavedRegister register = saved[i];
                if (register.Vector)
                    _assembler.VectorMemory(DataType.V128, true, register.Register, _layout.Spills, register.Offset);
                else _assembler.Load(register.Register, _layout.Spills, register.Offset, sizeof(ulong), false, true);
            }
            _control.EmitCallbackChecks(faultMap, successMap);
            if ((definition.Effects.Timing & (TimingEffects.Advance | TimingEffects.Reschedule)) != 0)
                _control.EmitCallbackBudget(_budget.At(block, position), successMap);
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
                {
                    capture = () =>
                    {
                        ValueLocation target = _values.Allocation[value];
                        int register = target.IsSpilled ? 0 : target.Register;
                        _assembler.VectorMemory(DataType.V128, true, register, _layout.Spills, BufferOffset);
                        _floating.Write(value, register);
                    };
                }
                else
                {
                    int source = _floating.Read(value, 0);
                    _assembler.VectorMemory(DataType.V128, false, source, _layout.Spills, BufferOffset);
                }
            }
            else if (!load)
                arguments[1] = NativeCallArgument.From(value, definition.Parameters[1]);
            bool integer = value.Type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            Emit(block, position, definition, arguments, result,
                checked((int)instruction.Immediate), checked((int)instruction.High),
                load && integer ? access.Bytes : 0, access.Signed, capture);
        }

        private void MarshalArguments(ServiceDefinition definition, ReadOnlySpan<NativeCallArgument> arguments)
        {
            DataType[] types = definition.NativeArguments(_layout.Abi);
            ArgumentLocation[] locations = _layout.Abi.Layout(types);
            var sources = new NativeCallArgument[types.Length];
            int first = definition.WithContext ? 1 : 0;
            if (definition.WithContext) sources[0] = NativeCallArgument.Context(_layout.Abi);
            arguments.CopyTo(sources.AsSpan(first));
            var physical = new PhysicalCopy[types.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                NativeCallArgument argument = sources[i];
                if (argument.Kind == CallArgumentKind.Context)
                    physical[i] = new(types[i], Value.None, new(_layout.Context, Limits.NoIndex), default);
                else if (argument.Kind == CallArgumentKind.Value)
                {
                    Value value = argument.Value;
                    if (value.IsNone) throw Errors.Create(ErrorCode.Service);
                    if (value.Type != types[i])
                    {
                        if (Vector(value.Type) || Vector(types[i])) throw Errors.Create(ErrorCode.Service);
                        int source = _values.ReadInteger(value, ArmEncoding.Scratch);
                        int offset = checked(_preservation.SpillBytes + i * sizeof(ulong));
                        _assembler.Store(source, _layout.Spills, offset, Bytes(types[i]));
                        physical[i] = new(types[i], Value.None, new(Limits.NoIndex, offset), default);
                    }
                    else
                    {
                        Value constant = _values.IsConstant(value, out _, out _) ? value : Value.None;
                        physical[i] = new(types[i], constant,
                            constant.IsNone ? _values.Allocation[value] : default, default);
                    }
                }
                else if (argument.Kind == CallArgumentKind.SpillAddress)
                {
                    if (argument.Offset < 0 || argument.Offset > SpillBytes - Limits.CopyScratchBytes)
                        throw Errors.Create(ErrorCode.Capacity);
                }
                else throw Errors.Create(ErrorCode.Service);
            }

            // Stack arguments are written before any argument register is overwritten.
            for (int i = 0; i < sources.Length; i++)
            {
                ArgumentLocation location = locations[i];
                if (location.Register >= 0) continue;
                int offset = checked(location.StackOffset - _layout.Abi.ReturnAddressBytes);
                if (offset < 0 || offset > _layout.OutgoingBytes - location.Bytes)
                    throw Errors.Create(ErrorCode.Capacity);
                if (sources[i].Kind == CallArgumentKind.SpillAddress)
                {
                    ArgumentAddress(ArmEncoding.Scratch, sources[i].Offset);
                    _assembler.Store(ArmEncoding.Scratch, Limits.Arm64StackRegister, offset, sizeof(ulong));
                }
                else
                {
                    PhysicalCopy source = physical[i];
                    if (Vector(types[i]))
                    {
                        ReadVectorSource(source, 0);
                        _assembler.VectorMemory(types[i], false, 0, Limits.Arm64StackRegister, offset);
                    }
                    else
                    {
                        ReadIntegerSource(source, ArmEncoding.Scratch);
                        _assembler.Store(ArmEncoding.Scratch, Limits.Arm64StackRegister, offset, Bytes(types[i]));
                    }
                }
            }
            var moves = new List<PhysicalCopy>();
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind != CallArgumentKind.SpillAddress)
                    moves.Add(physical[i] with { Destination = new(locations[i].Register, Limits.NoIndex) });
            foreach (PhysicalCopy copy in ParallelCopies.SchedulePhysical(moves.ToArray(), _preservation.CopyScratchOffset))
            {
                if (Vector(copy.Type)) _floating.Copy(copy);
                else _values.CopyInteger(copy);
            }
            for (int i = 0; i < sources.Length; i++)
                if (locations[i].Register >= 0 && sources[i].Kind == CallArgumentKind.SpillAddress)
                    ArgumentAddress(locations[i].Register, sources[i].Offset);
        }

        private void ArgumentAddress(int destination, int offset)
        {
            if (offset <= ArmEncoding.ImmediateMaximum)
                _assembler.AddImmediate(destination, _layout.Spills, offset, true);
            else
            {
                _assembler.MoveImmediate(ArmEncoding.ThirdScratch, (uint)offset, true);
                _assembler.Arithmetic(IrOp.Add, destination, _layout.Spills, ArmEncoding.ThirdScratch, true);
            }
        }

        private void ReadIntegerSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _values.ReadInteger(source.Constant, target);
                if (register != target) _assembler.Move(target, register, source.Type == DataType.I64);
            }
            else if (source.Source.IsSpilled)
                _assembler.Load(target, _layout.Spills, source.Source.SpillOffset,
                    Bytes(source.Type), false, source.Type == DataType.I64);
            else _assembler.Move(target, source.Source.Register, source.Type == DataType.I64);
        }
        private void ReadVectorSource(PhysicalCopy source, int target)
        {
            if (!source.Constant.IsNone)
            {
                int register = _floating.Read(source.Constant, target);
                if (register != target) _assembler.VectorMove(source.Type, target, register);
            }
            else if (source.Source.IsSpilled)
                _assembler.VectorMemory(source.Type, true, target, _layout.Spills, source.Source.SpillOffset);
            else _assembler.VectorMove(source.Type, target, source.Source.Register);
        }
        private static bool Vector(DataType type) => type is DataType.F32 or DataType.F64 or DataType.V128;
    }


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

    internal static CompiledRegionImage CompileArmRegion(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 ||
            HostTarget.Current.Architecture != HostArchitecture.Arm64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region, layout.TimingModel);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.Arm64Values, AbiRegisters.Arm64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new ArmAssembler();
        var values = new ArmValueEmitter(region, layout, allocation, assembler);
        var floating = new ArmFloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new ArmControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new ArmCallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new ArmMemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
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
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, assembler.Finish);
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

    internal static NativeImage EmitArmMissing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new ArmAssembler();
        assembler.MoveImmediate(ArmEncoding.Scratch, (uint)ExitReason.CodeMissing, false);
        assembler.Store(ArmEncoding.Scratch, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(ArmEncoding.Scratch, layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(ArmEncoding.Scratch);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, assembler.Finish);
    }


    internal sealed class Arm64Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal Arm64Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.Arm64)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitArmEntry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitArmMissing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileArmRegion(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }

}
