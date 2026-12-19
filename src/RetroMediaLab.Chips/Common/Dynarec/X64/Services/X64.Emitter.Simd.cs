namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        internal void LoadMxcsr(X64.Register @base, int displacement) => MxcsrMemory(2, @base, displacement);

        internal void StoreMxcsr(X64.Register @base, int displacement) => MxcsrMemory(3, @base, displacement);

        private void MxcsrMemory(int extension, X64.Register @base, int displacement)
        {
            Prefix(X64.Width.Dword, null, @base, memory: true);
            Byte(0x0F);
            Byte(0xAE);
            Memory(extension, @base, displacement);
        }

        public void LoadXmmDword(int target, X64.Register @base, int displacement) =>
            XmmDwordMemory(target, @base, displacement, 0x6e);

        public void StoreXmmDword(int source, X64.Register @base, int displacement) =>
            XmmDwordMemory(source, @base, displacement, 0x7e);

        private void XmmDwordMemory(int register, X64.Register @base, int displacement, int opcode)
        {
            Byte(0x66);
            Prefix(X64.Width.Dword, (X64.Register)register, @base, memory: true);
            Byte(0x0f);
            Byte(opcode);
            VectorMemory(register, @base, displacement, 1);
        }

        public void LoadXmmDwordRipRelative(int target, nuint codeStart, nuint address) =>
            XmmDwordRipRelative(target, codeStart, address, 0x6e);

        public void StoreXmmDwordRipRelative(int source, nuint codeStart, nuint address) =>
            XmmDwordRipRelative(source, codeStart, address, 0x7e);

        private void XmmDwordRipRelative(int register, nuint codeStart, nuint address, int opcode)
        {
            Byte(0x66);
            Prefix(X64.Width.Dword, (X64.Register)register, X64.Register.Rax, memory: true);
            Byte(0x0f);
            Byte(opcode);
            RipRelative(register, codeStart, address);
        }

        public void LoadAlignedPackedSingle(int target, X64.Register @base, int displacement, int bits) =>
            AlignedPackedSingle(target, @base, displacement, bits, 0x28);

        public void StoreAlignedPackedSingle(int source, X64.Register @base, int displacement, int bits) =>
            AlignedPackedSingle(source, @base, displacement, bits, 0x29);

        private void AlignedPackedSingle(int register, X64.Register @base, int displacement, int bits, int opcode)
        {
            int rexR = (register & 8) << 4;
            int rexB = ((int)@base & 8) << 2;
            switch (bits)
            {
                case 128:
                    Prefix(X64.Width.Dword, (X64.Register)register, @base, memory: true);
                    Byte(0x0f);
                    break;
                case 256 when rexB == 0:
                    Byte(0xc5);
                    Byte(0xfc ^ rexR);
                    break;
                case 256:
                    Byte(0xc4);
                    Byte(0xe1 ^ rexR ^ rexB);
                    Byte(0x7c);
                    break;
                case 512:
                    Byte(0x62);
                    Byte(0xf1 ^ rexR ^ rexB ^ (register & 16));
                    Byte(0x7c);
                    Byte(0x48);
                    break;
                default:
                    throw new X64.EmitterException("bad size of register");
            }
            Byte(opcode);
            VectorMemory(register, @base, displacement, bits == 512 ? 64 : 1);
        }

        private void VectorMemory(int register, X64.Register @base, int displacement, int disp8Scale)
        {
            int encodedBase = Encoded(@base) & 7;
            int scaledDisplacement = displacement / disp8Scale;
            int mode = displacement == 0 && encodedBase != 5 ? 0
                : displacement % disp8Scale == 0 && scaledDisplacement is >= sbyte.MinValue and <= sbyte.MaxValue ? 1 : 2;
            Byte((mode << 6) | ((register & 7) << 3) | encodedBase);
            if (encodedBase == 4)
                Byte(0x24);
            if (mode == 1)
                Byte(scaledDisplacement);
            else if (mode == 2)
                Integer(unchecked((uint)displacement), 4);
        }

        public void FusedMultiplyAdd231ScalarSingle(int destination, int left, int right)
        {
            Byte(0xc4);
            Byte(0xe2 ^ ((destination & 8) << 4) ^ ((right & 8) << 2));
            Byte(((~left & 15) << 3) | 1);
            Byte(0xb9);
            Byte(0xc0 | ((destination & 7) << 3) | (right & 7));
        }

        private void FloatingSingle(int opcode, int source, int destination, bool scalar)
        {
            if ((uint)source >= 16 || (uint)destination >= 16) throw new ArgumentOutOfRangeException(nameof(source));
            if (scalar) Byte(0xf3);
            int rex = 0x40 | ((destination & 8) >> 1) | ((source & 8) >> 3);
            if (rex != 0x40) Byte(rex);
            Byte(0x0f); Byte(opcode); Byte(0xc0 | ((destination & 7) << 3) | (source & 7));
        }
        public void AddSingle(int source, int destination, bool scalar = true) => FloatingSingle(0x58, source, destination, scalar);
        public void SubtractSingle(int source, int destination, bool scalar = true) => FloatingSingle(0x5c, source, destination, scalar);
        public void MultiplySingle(int source, int destination, bool scalar = true) => FloatingSingle(0x59, source, destination, scalar);
        public void DivideSingle(int source, int destination, bool scalar = true) => FloatingSingle(0x5e, source, destination, scalar);
        public void SqrtSingle(int source, int destination, bool scalar = true) => FloatingSingle(0x51, source, destination, scalar);

    }
}

internal static partial class X64
{
    internal partial class Emitter
    {
        public void LoadSingle(X64.Register @base, int offset, int destination)
            => SseMemory(X86.SimdEncoding.PrefixSingle, X86.SimdEncoding.Load, destination, @base, offset);
        public void StoreSingle(int source, X64.Register @base, int offset)
            => SseMemory(X86.SimdEncoding.PrefixSingle, X86.SimdEncoding.Store, source, @base, offset);
        public void LoadDouble(X64.Register @base, int offset, int destination)
            => SseMemory(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Load, destination, @base, offset);
        public void StoreDouble(int source, X64.Register @base, int offset)
            => SseMemory(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Store, source, @base, offset);
        public void LoadVector128(X64.Register @base, int offset, int destination)
            => SseMemory(0, X86.SimdEncoding.Load, destination, @base, offset);
        public void StoreVector128(int source, X64.Register @base, int offset)
            => SseMemory(0, X86.SimdEncoding.Store, source, @base, offset);
        public void MoveVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.MoveAligned, source, destination);
        public void AddDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Add, source, destination);
        public void SubtractDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Subtract, source, destination);
        public void MultiplyDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Multiply, source, destination);
        public void DivideDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Divide, source, destination);
        public void SqrtDouble(int source, int destination)
            => SseRegister(X86.SimdEncoding.PrefixDouble, X86.SimdEncoding.Sqrt, source, destination);
        public void AndVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.And, source, destination);
        public void OrVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.Or, source, destination);
        public void XorVector128(int source, int destination)
            => SseRegister(0, X86.SimdEncoding.Xor, source, destination);

        private static void SseRegisterNumber(int value)
        {
            if ((uint)value >= X86.SimdEncoding.X64RegisterCount)
                throw new ArgumentOutOfRangeException(nameof(value));
        }

        private void SseRegister(int prefix, int opcode, int source, int destination)
        {
            SseRegisterNumber(source);
            SseRegisterNumber(destination);
            if (prefix != 0) Byte(prefix);
            Prefix(X64.Width.Dword, (X64.Register)destination, (X64.Register)source);
            Byte(X86.SimdEncoding.Escape);
            Byte(opcode);
            Byte(X86.SimdEncoding.RegisterMode |
                ((destination & X86.SimdEncoding.RegisterMask) << X86.SimdEncoding.RegisterShift) |
                (source & X86.SimdEncoding.RegisterMask));
        }

        private void SseMemory(int prefix, int opcode, int vector, X64.Register @base, int offset)
        {
            SseRegisterNumber(vector);
            if (prefix != 0) Byte(prefix);
            Prefix(X64.Width.Dword, (X64.Register)vector, @base, memory: true);
            Byte(X86.SimdEncoding.Escape);
            Byte(opcode);
            VectorMemory(vector, @base, offset, 1);
        }

        public void MoveGeneralToScalar(X64.Register source, int destination, X64.Width width)
            => SseGeneralMove(X86.SimdEncoding.FromGeneral, source, destination, width);

        public void MoveScalarToGeneral(int source, X64.Register destination, X64.Width width)
            => SseGeneralMove(X86.SimdEncoding.ToGeneral, destination, source, width);

        private void SseGeneralMove(int opcode, X64.Register general, int vector, X64.Width width)
        {
            SseRegisterNumber(vector);
            if (general > X64.Register.R15 || width is not (X64.Width.Dword or X64.Width.Qword))
                throw new ArgumentOutOfRangeException(nameof(width));
            Byte(X86.SimdEncoding.PrefixInteger);
            Prefix(width, (X64.Register)vector, general);
            Byte(X86.SimdEncoding.Escape);
            Byte(opcode);
            Byte(X86.SimdEncoding.RegisterMode |
                ((vector & X86.SimdEncoding.RegisterMask) << X86.SimdEncoding.RegisterShift) |
                ((int)general & X86.SimdEncoding.RegisterMask));
        }
    }
}

internal static partial class X64
{
    internal partial class Emitter
    {
        internal void ConvertSignedWordToFloat(Register source, int destination, bool wide)
        {
            if ((uint)source >= 16 || (uint)destination >= 16)
                throw new ArgumentOutOfRangeException();
            Byte(wide ? NativeConversionEncoding.DoublePrefix : NativeConversionEncoding.SinglePrefix);
            Prefix(Width.Dword, (Register)destination, source, memory: false);
            Byte(NativeConversionEncoding.Escape);
            Byte(NativeConversionEncoding.IntegerToFloat);
            Byte(NativeConversionEncoding.RegisterForm |
                ((destination & NativeConversionEncoding.RegisterMask) << NativeConversionEncoding.ModRmRegisterShift) |
                ((int)source & NativeConversionEncoding.RegisterMask));
        }
        internal void ConvertFloatToSignedWordTruncate(int source, Register destination, bool wide)
        {
            if ((uint)source >= 16 || (uint)destination >= 16)
                throw new ArgumentOutOfRangeException();
            Byte(wide ? NativeConversionEncoding.DoublePrefix : NativeConversionEncoding.SinglePrefix);
            Prefix(Width.Dword, destination, (Register)source, memory: false);
            Byte(NativeConversionEncoding.Escape);
            Byte(NativeConversionEncoding.FloatToIntegerTruncate);
            Byte(NativeConversionEncoding.RegisterForm |
                (((int)destination & NativeConversionEncoding.RegisterMask) << NativeConversionEncoding.ModRmRegisterShift) |
                (source & NativeConversionEncoding.RegisterMask));
        }
    }
}

internal static partial class X64
{
    internal partial class Emitter
    {
        public void FusedMultiplyAdd231ScalarDouble(int destination, int left, int right)
        {
            if ((uint)destination >= 16 || (uint)left >= 16 || (uint)right >= 16)
                throw new ArgumentOutOfRangeException(nameof(destination));
            Byte(Native.FmaEncoding.VexPrefix);
            Byte(Native.FmaEncoding.IntelMap ^ ((destination & 8) << 4) ^ ((right & 8) << 2));
            Byte(((~left & 15) << 3) | Native.FmaEncoding.IntelDouble);
            Byte(Native.FmaEncoding.IntelOpcode);
            Byte(Native.FmaEncoding.RegisterForm | ((destination & 7) << 3) | (right & 7));
        }
    }
}

internal static partial class X64
{
    internal partial class Emitter
    {
        public void SaveFloatingState(X64.Register @base, int offset)
        {
            Prefix(X64.Width.Dword, null, @base, memory: true);
            Byte(X86.InstructionEncoding.Escape);
            Byte(X86.SimdEncoding.Environment);
            Memory(Native.FloatingConstants.FxSaveExtension, @base, offset);
        }
    }
}
