namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X86
{
    internal static class InstructionEncoding
    {
        internal const int Escape = 0x0f;
        internal const int ByteSwap = 0xc8;
        internal const int RegisterMask = 7;
    }
}
