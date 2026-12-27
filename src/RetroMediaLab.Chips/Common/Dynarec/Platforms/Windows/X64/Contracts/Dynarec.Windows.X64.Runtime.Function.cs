using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static partial class WindowsX64Unwind
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RuntimeFunction
        {
            internal uint Begin;
            internal uint End;
            internal uint Unwind;
        }
    }
}
