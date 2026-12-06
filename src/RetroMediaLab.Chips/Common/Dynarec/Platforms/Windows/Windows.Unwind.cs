using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Windows
{
    internal static class Unwind
    {
        internal static void Register(nint table, nint baseAddress)
        {
            if (!RtlAddFunctionTable(table, 1, unchecked((ulong)baseAddress)))
                throw new InvalidOperationException("Windows rejected the native function's unwind table.");
        }

        internal static bool Unregister(nint table) => RtlDeleteFunctionTable(table);

        [DllImport("kernel32.dll")][return: MarshalAs(UnmanagedType.U1)] private static extern bool RtlAddFunctionTable(nint table, uint count, ulong baseAddress);
        [DllImport("kernel32.dll")][return: MarshalAs(UnmanagedType.U1)] private static extern bool RtlDeleteFunctionTable(nint table);
    }
}
