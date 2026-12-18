namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        internal void CountLeadingZeros32(Register source, Register destination)
        {
            Reg(source);
            Reg(destination);
            Label zero = CreateLabel();
            Label done = CreateLabel();
            Byte(NativeLeadingZerosEncoding.Escape);
            Byte(NativeLeadingZerosEncoding.BitScanReverse);
            Byte(NativeLeadingZerosEncoding.RegisterForm |
                ((int)destination << NativeLeadingZerosEncoding.RegisterShift) | (int)source);
            Jump(zero, Condition.Zero);
            BinaryImmediate(Arithmetic.Xor, NativeLeadingZerosEncoding.HighestWordBit, destination);
            Jump(done);
            Mark(zero);
            MoveImmediate(NativeLeadingZerosEncoding.ZeroResult, destination);
            Mark(done);
        }
    }
}
