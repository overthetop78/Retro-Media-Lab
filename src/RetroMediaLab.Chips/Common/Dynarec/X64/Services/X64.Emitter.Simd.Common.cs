namespace RetroMediaLab.Chips.Common.Dynarec;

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
