using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Windows
{
    internal static class Unwind
    {
        internal static void Register(nint table, nint baseAddress)
        {
            if (!TryRegister(table, baseAddress, 1))
                throw new InvalidOperationException(Native.MappingErrors.Unwind);
        }

        internal static bool TryRegister(
            nint table,
            nint baseAddress,
            uint count)
        {
            if (table == 0 || count == 0)
                return false;

            return RtlAddFunctionTable(
                table,
                count,
                unchecked((ulong)(nuint)baseAddress));
        }

        internal static bool Unregister(nint table)
            => RtlDeleteFunctionTable(table);

        [DllImport(Native.MappingConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlAddFunctionTable(
            nint table,
            uint count,
            ulong baseAddress);

        [DllImport(Native.MappingConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlDeleteFunctionTable(nint table);
    }
}
