namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        private static uint Vector(int register) => (uint)register < 32 ? (uint)register : throw new ArgumentOutOfRangeException(nameof(register));
        private void Floating(uint opcode, int left, int right, int destination) => Word(opcode | (Vector(right) << 16) | (Vector(left) << 5) | Vector(destination));
        public void AddSingle(int left, int right, int destination) => Floating(0x1e202800, left, right, destination);
        public void SubtractSingle(int left, int right, int destination) => Floating(0x1e203800, left, right, destination);
        public void MultiplySingle(int left, int right, int destination) => Floating(0x1e200800, left, right, destination);
        public void DivideSingle(int left, int right, int destination) => Floating(0x1e201800, left, right, destination);
        public void SqrtSingle(int source, int destination) => Word(0x1e21c000u | (Vector(source) << 5) | Vector(destination));
        public void AddPackedSingle(int left, int right, int destination) => Floating(0x4e20d400, left, right, destination);
        public void MultiplyPackedSingle(int left, int right, int destination) => Floating(0x6e20dc00, left, right, destination);
        private void VectorMemory(bool load, int value, Register @base, int offset, bool packed)
        {
            int bytes = packed ? 16 : 4;
            if (offset < 0 || offset % bytes != 0 || offset / bytes > 4095) throw new ArgumentOutOfRangeException(nameof(offset));
            if (@base == Register.Zero) throw new ArgumentException("Memory base cannot be ZR.", nameof(@base));
            uint opcode = packed ? (load ? 0x3dc00000u : 0x3d800000u) : (load ? 0xbd400000u : 0xbd000000u);
            Word(opcode | ((uint)(offset / bytes) << 10) | (Reg(@base, true) << 5) | Vector(value));
        }
        public void LoadSingle(Register @base, int offset, int destination, bool packed = false) => VectorMemory(true, destination, @base, offset, packed);
        public void StoreSingle(int source, Register @base, int offset, bool packed = false) => VectorMemory(false, source, @base, offset, packed);
    }
}

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void AddDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.AddDouble, left, right, destination);
        public void SubtractDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.SubtractDouble, left, right, destination);
        public void MultiplyDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.MultiplyDouble, left, right, destination);
        public void DivideDouble(int left, int right, int destination)
            => Floating(SimdCommonEncoding.DivideDouble, left, right, destination);
        public void SqrtDouble(int source, int destination)
            => Word(SimdCommonEncoding.SqrtDouble |
                (Vector(source) << SimdCommonEncoding.BaseShift) | Vector(destination));
        public void AndVector128(int left, int right, int destination)
            => Floating(SimdCommonEncoding.And, left, right, destination);
        public void OrVector128(int left, int right, int destination)
            => Floating(SimdCommonEncoding.Or, left, right, destination);
        public void XorVector128(int left, int right, int destination)
            => Floating(SimdCommonEncoding.Xor, left, right, destination);
        public void MoveVector128(int source, int destination)
            => OrVector128(source, source, destination);

        public void MoveGeneralToScalar(Register source, int destination, bool wide)
            => Word((wide ? SimdCommonEncoding.GeneralToDouble : SimdCommonEncoding.GeneralToSingle) |
                (Reg(source) << SimdCommonEncoding.BaseShift) | Vector(destination));
        public void MoveScalarToGeneral(int source, Register destination, bool wide)
            => Word((wide ? SimdCommonEncoding.DoubleToGeneral : SimdCommonEncoding.SingleToGeneral) |
                (Vector(source) << SimdCommonEncoding.BaseShift) | Reg(destination));

        public void LoadDouble(Register @base, int offset, int destination)
            => CommonVectorMemory(true, destination, @base, offset, sizeof(ulong));
        public void StoreDouble(int source, Register @base, int offset)
            => CommonVectorMemory(false, source, @base, offset, sizeof(ulong));
        public void LoadVector128(Register @base, int offset, int destination)
            => CommonVectorMemory(true, destination, @base, offset, SimdCommonEncoding.VectorBytes);
        public void StoreVector128(int source, Register @base, int offset)
            => CommonVectorMemory(false, source, @base, offset, SimdCommonEncoding.VectorBytes);

        private void CommonVectorMemory(bool load, int value, Register @base, int offset, int bytes)
        {
            if (@base == Register.Zero)
                throw new ArgumentOutOfRangeException(nameof(@base));
            uint opcode;
            uint immediate;
            if (offset >= 0 && offset % bytes == 0 && offset / bytes <= SimdCommonEncoding.UnsignedMaximum)
            {
                opcode = bytes switch
                {
                    sizeof(uint) => SimdCommonEncoding.StoreSingle,
                    sizeof(ulong) => SimdCommonEncoding.StoreDouble,
                    SimdCommonEncoding.VectorBytes => SimdCommonEncoding.StoreVector,
                    _ => throw new ArgumentOutOfRangeException(nameof(bytes))
                };
                immediate = checked((uint)(offset / bytes)) << SimdCommonEncoding.UnsignedShift;
            }
            else if (offset is >= SimdCommonEncoding.SignedMinimum and <= SimdCommonEncoding.SignedMaximum)
            {
                opcode = bytes switch
                {
                    sizeof(uint) => SimdCommonEncoding.StoreSingleUnscaled,
                    sizeof(ulong) => SimdCommonEncoding.StoreDoubleUnscaled,
                    SimdCommonEncoding.VectorBytes => SimdCommonEncoding.StoreVectorUnscaled,
                    _ => throw new ArgumentOutOfRangeException(nameof(bytes))
                };
                immediate = (unchecked((uint)offset) & SimdCommonEncoding.SignedMask) << SimdCommonEncoding.SignedShift;
            }
            else
                throw new ArgumentOutOfRangeException(nameof(offset));
            Word(opcode | (load ? SimdCommonEncoding.LoadBit : 0) | immediate |
                (Reg(@base, true) << SimdCommonEncoding.BaseShift) | Vector(value));
        }
    }
}

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        internal void ConvertSignedWordToFloat(Register source, int destination, bool wide)
        {
            if ((uint)source >= 31)
                throw new ArgumentOutOfRangeException(nameof(source));
            Word((wide ? NativeConversionEncoding.ArmSignedWordToDouble : NativeConversionEncoding.ArmSignedWordToSingle) |
                ((uint)source << NativeConversionEncoding.ArmSourceShift) | Vector(destination));
        }
        internal void ConvertFloatToSignedWordTruncate(int source, Register destination, bool wide)
        {
            if ((uint)destination >= 31)
                throw new ArgumentOutOfRangeException(nameof(destination));
            Word((wide ? NativeConversionEncoding.ArmDoubleToSignedWordTruncate : NativeConversionEncoding.ArmSingleToSignedWordTruncate) |
                (Vector(source) << NativeConversionEncoding.ArmSourceShift) | (uint)destination);
        }
    }
}

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        private void FusedMultiplyAdd(int accumulator, int left, int right, int destination, bool wide)
        {
            Word((wide ? Native.FmaEncoding.ArmDouble : Native.FmaEncoding.ArmSingle) |
                (Vector(right) << Native.FmaEncoding.ArmRightShift) |
                (Vector(accumulator) << Native.FmaEncoding.ArmAccumulatorShift) |
                (Vector(left) << Native.FmaEncoding.ArmLeftShift) | Vector(destination));
        }
        public void FusedMultiplyAddSingle(int accumulator, int left, int right, int destination)
            => FusedMultiplyAdd(accumulator, left, right, destination, false);
        public void FusedMultiplyAddDouble(int accumulator, int left, int right, int destination)
            => FusedMultiplyAdd(accumulator, left, right, destination, true);
    }
}
