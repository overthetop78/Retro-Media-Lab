namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class CallbackSlots
    {
        internal const int Invoke = 0;
        internal const int ReadMemory = 1;
        internal const int WriteMemory = 2;
        internal const int Count = 3;
    }
}
