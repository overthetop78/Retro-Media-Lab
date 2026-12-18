namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        internal void CountLeadingZeros32(Register source, Register destination)
        {
            if ((uint)source >= 31 || (uint)destination >= 31) throw new ArgumentOutOfRangeException();
            Word(NativeLeadingZerosEncoding.ArmCountLeadingZerosWord |
                ((uint)source << NativeLeadingZerosEncoding.ArmSourceShift) | (uint)destination);
        }
    }
}
