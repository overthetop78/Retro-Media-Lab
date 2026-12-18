namespace RetroMediaLab.Chips.Common.Dynarec;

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
