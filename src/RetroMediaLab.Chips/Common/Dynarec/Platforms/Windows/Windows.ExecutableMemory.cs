using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Windows
{
    internal sealed class ExecutableMemory : Native.ExecutableMemory
    {
        internal ExecutableMemory(int length) : base(length)
        {
            SetHandle(VirtualAlloc(0, (nuint)length, 0x3000, 4));
            if (IsInvalid) throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        protected override void ProtectAndSynchronize()
        {
            if (!VirtualProtect(handle, (nuint)Length, 0x20, out _)
                || !FlushInstructionCache(GetCurrentProcess(), handle, (nuint)Length))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        protected override bool ReleaseHandle() => VirtualFree(handle, 0, 0x8000);

        [DllImport("kernel32.dll", SetLastError = true)] private static extern nint VirtualAlloc(nint address, nuint size, uint type, uint protection);
        [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool VirtualProtect(nint address, nuint size, uint protection, out uint old);
        [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool VirtualFree(nint address, nuint size, uint type);
        [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool FlushInstructionCache(nint process, nint address, nuint size);
        [DllImport("kernel32.dll")] private static extern nint GetCurrentProcess();
    }
}
