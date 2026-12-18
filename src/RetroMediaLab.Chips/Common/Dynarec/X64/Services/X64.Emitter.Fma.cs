namespace RetroMediaLab.Chips.Common.Dynarec;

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
