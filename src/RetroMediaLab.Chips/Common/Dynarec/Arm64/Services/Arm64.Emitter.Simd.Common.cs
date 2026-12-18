namespace RetroMediaLab.Chips.Common.Dynarec;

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
