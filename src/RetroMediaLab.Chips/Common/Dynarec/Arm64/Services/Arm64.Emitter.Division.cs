namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void DivideInteger(Register left, Register right, Register destination,
            bool signed, bool wide = false)
            => Three(signed ? IntegerDivisionConstants.Arm64Signed
                : IntegerDivisionConstants.Arm64Unsigned, left, right, destination, wide);
    }
}
