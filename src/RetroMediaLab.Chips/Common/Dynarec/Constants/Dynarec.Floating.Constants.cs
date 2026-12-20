namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class FloatingEncoding
    {
        internal const uint MxcsrDefault = 0x1F80;
        internal const uint MxcsrBaselineMask = 0xFFBF;
        internal const uint MxcsrExceptionMasks = 0x1F80;
        internal const ulong FpcrBaselineMask = 0x03C00000;
        internal const ulong FpsrBaselineMask = 0x0800009F;
    }
}
