namespace RetroMediaLab.Chips.Common.Dynarec;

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
