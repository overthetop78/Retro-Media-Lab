namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class FloatingEncoding
    {
        internal const uint MxcsrDefault = 0x1F80;
        internal const uint MxcsrStatusMask = 0x3F;
        internal const int MxcsrPrimaryStatusMask = 0x3C;
        internal const int MxcsrInputDenormal = 0x02;
        internal const byte MxcsrPrimaryStatusShift = 1, MxcsrDenormalStatusShift = 4;
        internal const uint ArmStatusMask = 0x9F, ArmPrimaryStatusMask = 0x1F;
        internal const uint ArmInputDenormal = 0x80;
        internal const int ArmDenormalStatusShift = 2;
        internal const uint MxcsrBaselineMask = 0xFFBF;
        internal const uint MxcsrExceptionMasks = 0x1F80;
        internal const ulong FpcrBaselineMask = 0x03C00000;
        internal const ulong FpsrBaselineMask = 0x0800009F;
    }
}
