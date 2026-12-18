namespace RetroMediaLab.Chips.Common.Dynarec;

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
