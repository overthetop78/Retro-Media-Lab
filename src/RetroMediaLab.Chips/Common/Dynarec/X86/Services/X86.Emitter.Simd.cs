namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        private static int Xmm(int register) => (uint)register < 8 ? register : throw new ArgumentOutOfRangeException(nameof(register));
        private void Simd(int opcode, int source, int destination, bool scalar)
        {
            Xmm(source); Xmm(destination);
            if (scalar) Byte(0xf3);
            Byte(0x0f); Byte(opcode); Byte(0xc0 | (destination << 3) | source);
        }
        public void AddSingle(int source, int destination, bool scalar = true) => Simd(0x58, source, destination, scalar);
        public void SubtractSingle(int source, int destination, bool scalar = true) => Simd(0x5c, source, destination, scalar);
        public void MultiplySingle(int source, int destination, bool scalar = true) => Simd(0x59, source, destination, scalar);
        public void DivideSingle(int source, int destination, bool scalar = true) => Simd(0x5e, source, destination, scalar);
        public void SqrtSingle(int source, int destination, bool scalar = true) => Simd(0x51, source, destination, scalar);
        public void LoadSingle(Register @base, int displacement, int destination, bool scalar = true)
        { Reg(@base); Xmm(destination); if (scalar) Byte(0xf3); Byte(0x0f); Byte(0x10); Memory(destination, @base, displacement); }
        public void StoreSingle(int source, Register @base, int displacement, bool scalar = true)
        { Reg(@base); Xmm(source); if (scalar) Byte(0xf3); Byte(0x0f); Byte(0x11); Memory(source, @base, displacement); }
        public void LoadX87Single(Register @base, int displacement) { Reg(@base); Byte(0xd9); Memory(0, @base, displacement); }
        public void StoreX87Single(Register @base, int displacement, bool pop = false) { Reg(@base); Byte(0xd9); Memory(pop ? 3 : 2, @base, displacement); }

    }
}

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void LoadDouble(Register @base, int offset, int destination)
            => SseCommonMemory(SimdEncoding.PrefixDouble, SimdEncoding.Load, destination, @base, offset);
        public void StoreDouble(int source, Register @base, int offset)
            => SseCommonMemory(SimdEncoding.PrefixDouble, SimdEncoding.Store, source, @base, offset);
        public void LoadVector128(Register @base, int offset, int destination)
            => LoadSingle(@base, offset, destination, scalar: false);
        public void StoreVector128(int source, Register @base, int offset)
            => StoreSingle(source, @base, offset, scalar: false);
        public void MoveVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.MoveAligned, source, destination);
        public void AddDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Add, source, destination);
        public void SubtractDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Subtract, source, destination);
        public void MultiplyDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Multiply, source, destination);
        public void DivideDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Divide, source, destination);
        public void SqrtDouble(int source, int destination)
            => SseCommonRegister(SimdEncoding.PrefixDouble, SimdEncoding.Sqrt, source, destination);
        public void AndVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.And, source, destination);
        public void OrVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.Or, source, destination);
        public void XorVector128(int source, int destination)
            => SseCommonRegister(0, SimdEncoding.Xor, source, destination);

        private void SseCommonRegister(int prefix, int opcode, int source, int destination)
        {
            Xmm(source);
            Xmm(destination);
            if (prefix != 0) Byte(prefix);
            Byte(SimdEncoding.Escape);
            Byte(opcode);
            Byte(SimdEncoding.RegisterMode |
                (destination << SimdEncoding.RegisterShift) | source);
        }

        private void SseCommonMemory(int prefix, int opcode, int vector, Register @base, int offset)
        {
            Xmm(vector);
            Reg(@base);
            if (prefix != 0) Byte(prefix);
            Byte(SimdEncoding.Escape);
            Byte(opcode);
            Memory(vector, @base, offset);
        }

        public void MoveGeneralToScalar(Register source, int destination)
            => SseCommonGeneralMove(SimdEncoding.FromGeneral, source, destination);
        public void MoveScalarToGeneral(int source, Register destination)
            => SseCommonGeneralMove(SimdEncoding.ToGeneral, destination, source);

        private void SseCommonGeneralMove(int opcode, Register general, int vector)
        {
            Reg(general);
            Xmm(vector);
            Byte(SimdEncoding.PrefixInteger);
            Byte(SimdEncoding.Escape);
            Byte(opcode);
            Byte(SimdEncoding.RegisterMode |
                (vector << SimdEncoding.RegisterShift) | (int)general);
        }

        internal void LoadMxcsr(Register @base, int offset)
            => SseEnvironment(SimdEncoding.LoadEnvironmentExtension, @base, offset);
        internal void StoreMxcsr(Register @base, int offset)
            => SseEnvironment(SimdEncoding.StoreEnvironmentExtension, @base, offset);

        private void SseEnvironment(int extension, Register @base, int offset)
        {
            Reg(@base);
            Byte(SimdEncoding.Escape);
            Byte(SimdEncoding.Environment);
            Memory(extension, @base, offset);
        }
    }
}

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        internal void ConvertSignedWordToFloat(Register source, int destination, bool wide)
        {
            Reg(source);
            Xmm(destination);
            Byte(wide ? NativeConversionEncoding.DoublePrefix : NativeConversionEncoding.SinglePrefix);
            Byte(NativeConversionEncoding.Escape);
            Byte(NativeConversionEncoding.IntegerToFloat);
            Byte(NativeConversionEncoding.RegisterForm |
                (destination << NativeConversionEncoding.ModRmRegisterShift) | (int)source);
        }
        internal void ConvertFloatToSignedWordTruncate(int source, Register destination, bool wide)
        {
            Xmm(source);
            Reg(destination);
            Byte(wide ? NativeConversionEncoding.DoublePrefix : NativeConversionEncoding.SinglePrefix);
            Byte(NativeConversionEncoding.Escape);
            Byte(NativeConversionEncoding.FloatToIntegerTruncate);
            Byte(NativeConversionEncoding.RegisterForm |
                ((int)destination << NativeConversionEncoding.ModRmRegisterShift) | source);
        }
    }
}

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        private void FusedMultiplyAdd231(int destination, int left, int right, bool wide)
        {
            Xmm(destination); Xmm(left); Xmm(right);
            Byte(Native.FmaEncoding.VexPrefix);
            Byte(Native.FmaEncoding.IntelMap);
            Byte(((~left & 15) << 3) | (wide ? Native.FmaEncoding.IntelDouble : Native.FmaEncoding.IntelSingle));
            Byte(Native.FmaEncoding.IntelOpcode);
            Byte(Native.FmaEncoding.RegisterForm | (destination << 3) | right);
        }
        public void FusedMultiplyAdd231ScalarSingle(int destination, int left, int right)
            => FusedMultiplyAdd231(destination, left, right, false);
        public void FusedMultiplyAdd231ScalarDouble(int destination, int left, int right)
            => FusedMultiplyAdd231(destination, left, right, true);
    }
}

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void SaveFloatingState(Register @base, int offset)
        {
            Reg(@base);
            Byte(InstructionEncoding.Escape);
            Byte(SimdEncoding.Environment);
            Memory(Native.FloatingConstants.FxSaveExtension, @base, offset);
        }
    }
}
