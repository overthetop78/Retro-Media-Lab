namespace RetroMediaLab.Chips.Common.Dynarec;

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
