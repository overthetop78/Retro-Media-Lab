namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        internal void ConvertSignedWordToFloat(Register source, int destination, bool wide)
        {
            if ((uint)source >= 16 || (uint)destination >= 16)
                throw new ArgumentOutOfRangeException();
            Byte(wide ? NativeConversionEncoding.DoublePrefix : NativeConversionEncoding.SinglePrefix);
            Prefix(Width.Dword, (Register)destination, source, memory: false);
            Byte(NativeConversionEncoding.Escape);
            Byte(NativeConversionEncoding.IntegerToFloat);
            Byte(NativeConversionEncoding.RegisterForm |
                ((destination & NativeConversionEncoding.RegisterMask) << NativeConversionEncoding.ModRmRegisterShift) |
                ((int)source & NativeConversionEncoding.RegisterMask));
        }
        internal void ConvertFloatToSignedWordTruncate(int source, Register destination, bool wide)
        {
            if ((uint)source >= 16 || (uint)destination >= 16)
                throw new ArgumentOutOfRangeException();
            Byte(wide ? NativeConversionEncoding.DoublePrefix : NativeConversionEncoding.SinglePrefix);
            Prefix(Width.Dword, destination, (Register)source, memory: false);
            Byte(NativeConversionEncoding.Escape);
            Byte(NativeConversionEncoding.FloatToIntegerTruncate);
            Byte(NativeConversionEncoding.RegisterForm |
                (((int)destination & NativeConversionEncoding.RegisterMask) << NativeConversionEncoding.ModRmRegisterShift) |
                (source & NativeConversionEncoding.RegisterMask));
        }
    }
}
