namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        internal void CountLeadingZeros32(Register source, Register destination)
        {
            if ((uint)source >= 16 || (uint)destination >= 16) throw new ArgumentOutOfRangeException();
            Prefix(Width.Dword, destination, source);
            Byte(NativeLeadingZerosEncoding.Escape);
            Byte(NativeLeadingZerosEncoding.BitScanReverse);
            Byte(NativeLeadingZerosEncoding.RegisterForm |
                (((int)destination & NativeLeadingZerosEncoding.RegisterMask) << NativeLeadingZerosEncoding.RegisterShift) |
                ((int)source & NativeLeadingZerosEncoding.RegisterMask));
            int zero = ReserveJump(X64.Condition.Zero);
            BinaryImmediate(X64.Arithmetic.Xor, NativeLeadingZerosEncoding.HighestWordBit, destination, Width.Dword);
            int done = ReserveJump();
            PatchJump(zero, Position);
            MoveImmediate(NativeLeadingZerosEncoding.ZeroResult, destination, Width.Dword);
            PatchJump(done, Position);
        }
    }
}
