namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X86
{
    internal sealed partial class Emitter
    {
        public void DivideInteger32(Register divisor, bool signed)
        {
            Reg(divisor);
            Byte(IntegerDivisionConstants.X86DwordGroup);
            ModRm(signed ? IntegerDivisionConstants.X86SignedGroup
                : IntegerDivisionConstants.X86UnsignedGroup, divisor);
        }

        public void SignExtendIntegerDividend32()
            => Byte(IntegerDivisionConstants.X86SignExtendDividend);
    }
}
