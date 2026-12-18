namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal static class CodeBufferConstants
    {
        internal const byte UnwindVersion = 1;
        internal const int UnwindHeaderBytes = 4;
        internal const int UnwindSlotBytes = 2;
        internal const int UnwindAlignment = sizeof(uint);
        internal const int RuntimeFunctionBytes = 3 * sizeof(uint);
        internal const string UnwindDescription = "Expected aligned Windows x64 UNWIND_INFO v1 without a frame register or handlers.";
    }
}
