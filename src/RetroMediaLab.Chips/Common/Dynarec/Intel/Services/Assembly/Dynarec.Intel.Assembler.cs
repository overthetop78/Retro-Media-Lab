using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class IntelAssembler
    {
        internal CodeBuffer Code { get; } = new();
        private readonly bool _x64;
        internal IntelAssembler(bool x64) => _x64 = x64;

        internal void MoveImmediate(int destination, ulong value, bool wide)
        {
            Register(destination);
            Width(wide);
            if (!wide && value > uint.MaxValue) throw Errors.Create(ErrorCode.Code);
            Prefix(wide, 0, destination);
            Code.Byte((byte)(IntelEncoding.MoveImmediate + Low(destination)));
            if (wide) Code.UInt64(value);
            else Code.UInt32((uint)value);
        }

        internal void LoadAddress(int destination, int label)
        {
            Register(destination);
            Prefix(_x64, 0, destination);
            Code.Byte((byte)(IntelEncoding.MoveImmediate + Low(destination)));
            Code.AbsoluteLabel(label, _x64 ? sizeof(ulong) : sizeof(uint));
        }

        internal void VectorMemory(bool load, int vector, int address, int displacement)
        {
            Register(vector);
            Register(address);
            Code.Byte(IntelEncoding.SseUnalignedPrefix);
            Prefix(false, vector, address);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(load ? IntelEncoding.VectorLoad : IntelEncoding.VectorStore);
            MemoryOperand(vector, address, displacement);
        }

        internal void SseMove(DataType type, int destination, int source)
            => SseRegister(SsePrefix(type), type == DataType.V128
                ? IntelEncoding.VectorLoad : IntelEncoding.ScalarLoad, destination, source);

        internal void SseMemory(DataType type, bool load, int vector, int address, int displacement, int index = Limits.NoIndex)
        {
            Register(vector); Register(address);
            Code.Byte(type == DataType.V128 ? IntelEncoding.SseUnalignedPrefix : SsePrefix(type));
            Prefix(false, vector, address, index: index);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(type == DataType.V128
                ? (load ? IntelEncoding.VectorLoad : IntelEncoding.VectorStore)
                : (load ? IntelEncoding.ScalarLoad : IntelEncoding.ScalarStore));
            MemoryOperand(vector, address, displacement, index);
        }

        internal void SseLiteral(DataType type, int vector, int label)
        {
            Register(vector);
            Code.Byte(type == DataType.V128 ? IntelEncoding.SseUnalignedPrefix : SsePrefix(type));
            Prefix(false, vector, 0);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(type == DataType.V128 ? IntelEncoding.VectorLoad : IntelEncoding.ScalarLoad);
            Code.Byte((byte)((Low(vector) << IntelEncoding.RegFieldShift) | IntelEncoding.RipRelative));
            if (_x64) Code.Relative32(label);
            else Code.AbsoluteLabel(label, sizeof(uint));
        }

        private void FmaPrefix(DataType type, int destination, int multiplier, int operand)
        {
            if (!System.Runtime.Intrinsics.X86.Fma.IsSupported)
                throw Errors.Create(ErrorCode.Target);
            if (type is not (DataType.F32 or DataType.F64))
                throw Errors.Create(ErrorCode.Code);
            Register(destination); Register(multiplier); Register(operand);
            Code.Byte(IntelEncoding.Vex3);
            Code.Byte((byte)(((destination < IntelEncoding.ExtendedRegister ? 1 : 0)
                    << IntelEncoding.VexDestinationShift) |
                IntelEncoding.VexNoIndex |
                ((operand < IntelEncoding.ExtendedRegister ? 1 : 0)
                    << IntelEncoding.VexBaseShift) | IntelEncoding.VexMap0F38));
            Code.Byte((byte)((type == DataType.F64 ? IntelEncoding.VexWide : 0) |
                ((~multiplier & IntelEncoding.VexRegisterMask) << IntelEncoding.VexSourceShift) |
                IntelEncoding.VexScalar66));
            Code.Byte(IntelEncoding.FusedMultiplyAdd213);
        }

        internal void FusedMultiplyAdd(DataType type, int destination, int multiplier, int addend)
        {
            FmaPrefix(type, destination, multiplier, addend);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(addend)));
        }

        internal void FusedMultiplyAddMemory(DataType type, int destination,
            int multiplier, int address, int displacement)
        {
            FmaPrefix(type, destination, multiplier, address);
            MemoryOperand(destination, address, displacement);
        }

        internal void SseArithmetic(IrOp operation, DataType type, int destination, int source)
        {
            byte opcode = operation switch
            {
                IrOp.FloatAdd => IntelEncoding.AddFloat,
                IrOp.FloatSubtract => IntelEncoding.SubtractFloat,
                IrOp.FloatMultiply => IntelEncoding.MultiplyFloat,
                IrOp.FloatDivide => IntelEncoding.DivideFloat,
                IrOp.FloatSqrt => IntelEncoding.SqrtFloat,
                IrOp.VectorAnd => IntelEncoding.VectorAnd,
                IrOp.VectorOr => IntelEncoding.VectorOr,
                IrOp.VectorXor => IntelEncoding.VectorXor,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            SseRegister(SsePrefix(type), opcode, destination, source);
        }

        internal void VectorBits(bool toVector, int vector, int general, bool wide)
        {
            Register(vector); Register(general); Width(wide);
            Code.Byte(IntelEncoding.Operand16);
            Prefix(wide, vector, general);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(toVector ? IntelEncoding.BitsToVector : IntelEncoding.BitsFromVector);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(vector) << IntelEncoding.RegFieldShift) | Low(general)));
        }

        internal void CombineLowHalves(int destination, int source)
            => SseRegister(IntelEncoding.Operand16, IntelEncoding.UnpackLowQuadwords, destination, source);

        internal void VectorHighToLow(int destination, int source)
            => SseRegister(0, IntelEncoding.MoveHighToLow, destination, source);

        internal void PackedRegister(byte opcode, int destination, int source)
            => SseRegister(IntelEncoding.Operand16, opcode, destination, source);

        internal void PackedMemory(byte opcode, int destination, int address, int displacement)
        {
            Register(destination); Register(address);
            Code.Byte(IntelEncoding.Operand16); Prefix(false, destination, address);
            Code.Byte(IntelEncoding.Escape); Code.Byte(opcode);
            MemoryOperand(destination, address, displacement);
        }

        internal void PackedShift(byte opcode, int group, int vector, byte count)
        {
            Register(vector);
            if ((uint)group > IntelEncoding.LowRegisterMask) throw Errors.Create(ErrorCode.Code);
            Code.Byte(IntelEncoding.Operand16); Prefix(false, group, vector);
            Code.Byte(IntelEncoding.Escape); Code.Byte(opcode);
            Code.Byte((byte)(IntelEncoding.ModRegister | (group << IntelEncoding.RegFieldShift) | Low(vector)));
            Code.Byte(count);
        }

        internal void PackedShuffle(byte prefix, int destination, int source, byte control)
        {
            SseRegister(prefix, PackedEncoding.Shuffle, destination, source);
            Code.Byte(control);
        }

        internal void StoreX87Return(DataType type, int address, int displacement)
        {
            if (_x64 || type is not (DataType.F32 or DataType.F64)) throw Errors.Create(ErrorCode.Target);
            Register(address);
            Code.Byte(type == DataType.F32 ? PackedEncoding.Fstp32 : PackedEncoding.Fstp64);
            MemoryOperand(PackedEncoding.FstpGroup, address, displacement);
        }

        private void SseRegister(byte prefix, byte opcode, int destination, int source)
        {
            Register(destination); Register(source);
            if (prefix != 0) Code.Byte(prefix);
            Prefix(false, destination, source);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(opcode);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(source)));
        }

        private static byte SsePrefix(DataType type) => type switch
        {
            DataType.F32 => IntelEncoding.Scalar32,
            DataType.F64 => IntelEncoding.Scalar64,
            DataType.V128 => IntelEncoding.Operand16,
            _ => throw Errors.Create(ErrorCode.Code)
        };

        internal void FloatingControl(bool load, int address, int displacement)
        {
            Register(address);
            int group = load ? IntelEncoding.LoadMxcsrGroup : IntelEncoding.StoreMxcsrGroup;
            Prefix(false, group, address);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(IntelEncoding.FloatingControl);
            MemoryOperand(group, address, displacement);
        }

        internal void ReadFloatingStatus(int context, int destination)
        {
            FloatingControl(false, context, ContextOffsets.GuestMxcsr);
            Load(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint), false, false);
            Move(IntelRegisters.Count, IntelRegisters.Accumulator, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, FloatingEncoding.MxcsrPrimaryStatusMask, false);
            ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, FloatingEncoding.MxcsrPrimaryStatusShift, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Count, (int)FloatingStatus.Invalid, false);
            Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
            Load(IntelRegisters.Count, context, ContextOffsets.GuestMxcsr, sizeof(uint), false, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Count, FloatingEncoding.MxcsrInputDenormal, false);
            ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Count, FloatingEncoding.MxcsrDenormalStatusShift, false);
            Arithmetic(IrOp.Or, IntelRegisters.Accumulator, IntelRegisters.Count, false);
            if (destination != IntelRegisters.Accumulator)
                Move(destination, IntelRegisters.Accumulator, false);
        }

        internal void ClearFloatingStatus(int context)
        {
            FloatingControl(false, context, ContextOffsets.GuestMxcsr);
            Load(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint), false, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, unchecked((int)~FloatingEncoding.MxcsrStatusMask), false);
            Store(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint));
            FloatingControl(true, context, ContextOffsets.GuestMxcsr);
        }

        internal void Move(int destination, int source, bool wide)
            => RegisterInstruction(IntelEncoding.MoveRegister, source, destination, wide);

        internal void Arithmetic(IrOp operation, int destination, int source, bool wide)
        {
            byte opcode = operation switch
            {
                IrOp.Add => IntelEncoding.Add,
                IrOp.Subtract => IntelEncoding.Subtract,
                IrOp.And => IntelEncoding.And,
                IrOp.Or => IntelEncoding.Or,
                IrOp.Xor => IntelEncoding.Xor,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            RegisterInstruction(opcode, source, destination, wide);
        }

        internal void Multiply(int destination, int source, bool wide)
            => RegisterInstruction(IntelEncoding.Multiply, destination, source, wide, true);

        internal void Compare(int left, int right, bool wide)
            => RegisterInstruction(IntelEncoding.Compare, right, left, wide);

        internal void Address(int destination, int address, int displacement, bool wide)
        {
            Register(destination); Register(address); Width(wide);
            Prefix(wide, destination, address);
            Code.Byte(IntelEncoding.Address);
            MemoryOperand(destination, address, displacement);
        }

        internal void CompareMemory(int left, int address, int displacement, bool wide)
        {
            Register(left); Register(address); Width(wide);
            Prefix(wide, left, address);
            Code.Byte(IntelEncoding.CompareMemory);
            MemoryOperand(left, address, displacement);
        }

        internal void CompareMemoryZero(int address, int displacement, bool wide)
        {
            Register(address);
            Width(wide);
            Prefix(wide, 0, address);
            Code.Byte(IntelEncoding.ImmediateGroup8);
            MemoryOperand(IntelEncoding.CompareGroup, address, displacement);
            Code.Byte(0);
        }

        internal void TestMemory(int address, int displacement, uint mask)
        {
            Register(address);
            Prefix(false, 0, address);
            Code.Byte(IntelEncoding.UnaryGroup);
            MemoryOperand(0, address, displacement);
            Code.UInt32(mask);
        }

        internal void SwapBytes(int register, int bytes)
        {
            Register(register);
            if (bytes == sizeof(byte)) return;
            if (bytes == sizeof(ushort))
            {
                ShiftNarrow(IrOp.RotateRight, register, bytes, Limits.ByteBits);
                return;
            }
            if (bytes is not (sizeof(uint) or sizeof(ulong)))
                throw Errors.Create(ErrorCode.Code);
            Width(bytes == sizeof(ulong));
            Prefix(bytes == sizeof(ulong), 0, register);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte((byte)(IntelEncoding.ByteSwap + Low(register)));
        }

        internal void Test(int left, int right, bool wide)
            => RegisterInstruction(IntelEncoding.Test, right, left, wide);

        internal void Load(int destination, int address, int displacement,
            int bytes, bool signed, bool wide, int index = Limits.NoIndex, int scaleShift = 0)
        {
            Register(destination);
            Register(address);
            Width(wide);
            if (bytes is not (1 or 2 or 4 or 8) || (bytes == 8 && !wide))
                throw Errors.Create(ErrorCode.Code);
            bool extend = bytes < sizeof(int);
            // A 32-bit MOV zero-extends its result on x64. REX.W here would
            // incorrectly turn an unsigned dword load into an eight-byte read.
            bool rexWide = wide && (bytes != sizeof(int) || signed);
            Prefix(rexWide, destination, address, index: index);
            if (extend)
            {
                Code.Byte(IntelEncoding.Escape);
                Code.Byte(bytes == 1
                    ? (signed ? IntelEncoding.SignExtendByte : IntelEncoding.ZeroExtendByte)
                    : (signed ? IntelEncoding.SignExtendWord : IntelEncoding.ZeroExtendWord));
            }
            else
            {
                Code.Byte(bytes == sizeof(int) && signed && wide
                    ? IntelEncoding.SignExtendDword : IntelEncoding.Load);
            }
            MemoryOperand(destination, address, displacement, index, scaleShift);
        }

        internal void Store(int source, int address, int displacement, int bytes, int index = Limits.NoIndex)
        {
            Register(source);
            Register(address);
            bool wide = bytes == sizeof(long);
            Width(wide);
            if (bytes is not (1 or 2 or 4 or 8)) throw Errors.Create(ErrorCode.Code);
            if (!_x64 && bytes == 1 && source >= IntelEncoding.StackAddress)
                throw Errors.Create(ErrorCode.Code);
            if (bytes == sizeof(short)) Code.Byte(IntelEncoding.Operand16);
            Prefix(wide, source, address, bytes == 1 && source >= IntelEncoding.StackAddress, index);
            Code.Byte(bytes == 1 ? IntelEncoding.StoreByte : IntelEncoding.Store);
            MemoryOperand(source, address, displacement, index);
        }

        internal void ArithmeticImmediate(IrOp operation, int destination,
            int immediate, bool wide)
        {
            int group = operation switch
            {
                IrOp.Add => IntelEncoding.AddGroup,
                IrOp.Subtract => IntelEncoding.SubtractGroup,
                IrOp.And => IntelEncoding.AndGroup,
                IrOp.Or => IntelEncoding.OrGroup,
                IrOp.Xor => IntelEncoding.XorGroup,
                _ => throw Errors.Create(ErrorCode.Code)
            };
            Immediate(group, destination, immediate, wide);
        }

        internal void CompareImmediate(int register, int immediate, bool wide)
            => Immediate(IntelEncoding.CompareGroup, register, immediate, wide);

        internal void Unary(IrOp operation, int register, bool wide)
            => RegisterInstruction(IntelEncoding.UnaryGroup, operation switch
            {
                IrOp.Not => IntelEncoding.NotGroup,
                IrOp.Negate => IntelEncoding.NegateGroup,
                _ => throw Errors.Create(ErrorCode.Code)
            }, register, wide);

        internal void ShiftImmediate(IrOp operation, int register, byte count, bool wide)
        {
            RegisterInstruction(IntelEncoding.ShiftImmediate,
                ShiftGroup(operation), register, wide);
            Code.Byte(count);
        }

        // The compiler places the count in CL and protects any live RCX value.
        internal void ShiftCl(IrOp operation, int register, bool wide)
            => RegisterInstruction(IntelEncoding.ShiftCl,
                ShiftGroup(operation), register, wide);

        internal void SetCondition(byte condition, int destination)
        {
            Register(destination);
            if (condition >= IntelEncoding.ConditionCount ||
                (!_x64 && destination >= IntelEncoding.StackAddress))
                throw Errors.Create(ErrorCode.Code);
            Prefix(false, 0, destination,
                destination >= IntelEncoding.StackAddress);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte((byte)(IntelEncoding.SetCondition + condition));
            Code.Byte((byte)(IntelEncoding.ModRegister | Low(destination)));
            // MOVZX keeps the comparison flags and clears the unused bits.
            Prefix(false, destination, destination,
                destination >= IntelEncoding.StackAddress);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(IntelEncoding.ZeroExtendByte);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(destination)));
        }

        internal void ConditionalMove(byte condition, int destination, int source, bool wide)
        {
            if (condition >= IntelEncoding.ConditionCount)
                throw Errors.Create(ErrorCode.Code);
            RegisterInstruction((byte)(IntelEncoding.ConditionalMove + condition),
                destination, source, wide, true);
        }

        private void Immediate(int group, int register, int value, bool wide)
        {
            bool compact = value >= sbyte.MinValue && value <= sbyte.MaxValue;
            RegisterInstruction(compact ? IntelEncoding.ImmediateGroup8 :
                IntelEncoding.ImmediateGroup, group, register, wide);
            if (compact) Code.Byte(unchecked((byte)value));
            else Code.UInt32(unchecked((uint)value));
        }

        private static int ShiftGroup(IrOp operation) => operation switch
        {
            IrOp.ShiftLeft => IntelEncoding.ShiftLeftGroup,
            IrOp.ShiftRight => IntelEncoding.ShiftRightGroup,
            IrOp.ShiftArithmetic => IntelEncoding.ShiftArithmeticGroup,
            IrOp.RotateRight => IntelEncoding.RotateRightGroup,
            _ => throw Errors.Create(ErrorCode.Code)
        };

        internal void ExtendRegister(int destination, int source,
            int sourceBytes, bool signed, bool wide)
        {
            Register(destination); Register(source); Width(wide);
            if (sourceBytes == sizeof(ulong))
            {
                if (!wide) throw Errors.Create(ErrorCode.Code);
                Move(destination, source, true);
                return;
            }
            if (sourceBytes == sizeof(uint))
            {
                if (signed && wide)
                    RegisterInstruction(IntelEncoding.SignExtendDword, destination, source, true);
                else Move(destination, source, false);
                return;
            }
            if (sourceBytes is not (sizeof(byte) or sizeof(ushort)) ||
                (!_x64 && sourceBytes == sizeof(byte) && source >= IntelEncoding.StackAddress))
                throw Errors.Create(ErrorCode.Code);
            Prefix(wide, destination, source, sourceBytes == sizeof(byte) && source >= IntelEncoding.StackAddress);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte(sourceBytes == sizeof(byte)
                ? (signed ? IntelEncoding.SignExtendByte : IntelEncoding.ZeroExtendByte)
                : (signed ? IntelEncoding.SignExtendWord : IntelEncoding.ZeroExtendWord));
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(source)));
        }

        internal void ShiftNarrow(IrOp operation, int register, int bytes, byte? count)
        {
            Register(register);
            if (bytes is not (sizeof(byte) or sizeof(ushort)) ||
                (!_x64 && bytes == sizeof(byte) && register >= IntelEncoding.StackAddress))
                throw Errors.Create(ErrorCode.Code);
            if (bytes == sizeof(ushort)) Code.Byte(IntelEncoding.Operand16);
            int group = ShiftGroup(operation);
            Prefix(false, group, register, bytes == sizeof(byte) && register >= IntelEncoding.StackAddress);
            Code.Byte(bytes == sizeof(byte)
                ? (count.HasValue ? IntelEncoding.ShiftByteImmediate : IntelEncoding.ShiftByteCl)
                : (count.HasValue ? IntelEncoding.ShiftImmediate : IntelEncoding.ShiftCl));
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (group << IntelEncoding.RegFieldShift) | Low(register)));
            if (count is { } immediate) Code.Byte(immediate);
        }

        internal void Push(int register)
        {
            Register(register);
            Prefix(false, 0, register);
            Code.Byte((byte)(IntelEncoding.Push + Low(register)));
        }

        internal void Pop(int register)
        {
            Register(register);
            Prefix(false, 0, register);
            Code.Byte((byte)(IntelEncoding.Pop + Low(register)));
        }

        internal void Call(int register)
            => RegisterInstruction(IntelEncoding.Indirect,
                IntelEncoding.CallGroup, register, false);

        internal void JumpRegister(int register)
            => RegisterInstruction(IntelEncoding.Indirect,
                IntelEncoding.JumpGroup, register, false);

        internal void Jump(int label)
        {
            Code.Byte(IntelEncoding.Jump);
            Code.Relative32(label);
        }

        internal void JumpCondition(byte condition, int label)
        {
            if (condition >= IntelEncoding.ConditionCount)
                throw Errors.Create(ErrorCode.Code);
            Code.Byte(IntelEncoding.Escape);
            Code.Byte((byte)(IntelEncoding.ConditionalJump + condition));
            Code.Relative32(label);
        }

        internal void Return() => Code.Byte(IntelEncoding.Return);

        private void RegisterInstruction(byte opcode, int reg, int rm,
            bool wide, bool escaped = false)
        {
            Register(reg);
            Register(rm);
            Width(wide);
            Prefix(wide, reg, rm);
            if (escaped) Code.Byte(IntelEncoding.Escape);
            Code.Byte(opcode);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(reg) << IntelEncoding.RegFieldShift) | Low(rm)));
        }

        private void MemoryOperand(int reg, int address, int displacement,
            int index = Limits.NoIndex, int scaleShift = 0)
        {
            if ((uint)scaleShift > Limits.Pointer64Shift || (index < 0 && scaleShift != 0))
                throw Errors.Create(ErrorCode.Code);
            if (index >= 0)
            {
                Register(index);
                if (index == IntelEncoding.StackAddress) throw Errors.Create(ErrorCode.Code);
            }
            int rm = Low(address);
            byte mode = displacement == 0 && rm != IntelEncoding.FrameAddress
                ? (byte)0 : displacement >= sbyte.MinValue && displacement <= sbyte.MaxValue
                    ? IntelEncoding.ModDisp8 : IntelEncoding.ModDisp32;
            bool indexed = index >= 0 || rm == IntelEncoding.StackAddress;
            Code.Byte((byte)(mode | (Low(reg) << IntelEncoding.RegFieldShift) |
                (indexed ? IntelEncoding.StackAddress : rm)));
            if (indexed)
                Code.Byte((byte)((scaleShift << IntelEncoding.SibScaleShift) |
                    ((index >= 0 ? Low(index) : IntelEncoding.StackAddress) << IntelEncoding.RegFieldShift) | rm));
            if (mode == IntelEncoding.ModDisp8) Code.Byte(unchecked((byte)displacement));
            else if (mode == IntelEncoding.ModDisp32) Code.UInt32(unchecked((uint)displacement));
        }

        private void Prefix(bool wide, int reg, int rm, bool force = false, int index = Limits.NoIndex)
        {
            if (!_x64) return;
            byte rex = (byte)(IntelEncoding.Rex |
                (wide ? IntelEncoding.RexW : 0) |
                (reg >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexR : 0) |
                (index >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexX : 0) |
                (rm >= IntelEncoding.ExtendedRegister ? IntelEncoding.RexB : 0));
            if (force || rex != IntelEncoding.Rex) Code.Byte(rex);
        }

        private void Width(bool wide)
        {
            if (wide && !_x64) throw Errors.Create(ErrorCode.Code);
        }

        private void Register(int register)
        {
            if ((uint)register >= (_x64 ? IntelEncoding.RegisterLimit64 : IntelEncoding.RegisterLimit32))
                throw Errors.Create(ErrorCode.Code);
        }

        private static int Low(int register) => register & IntelEncoding.LowRegisterMask;
    }
}
