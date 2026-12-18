namespace RetroMediaLab.Chips.Common.Dynarec;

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
