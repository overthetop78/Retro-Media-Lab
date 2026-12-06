using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Linux
{
    internal sealed class ExecutableMemory : Native.ExecutableMemory
    {
        internal ExecutableMemory(int length) : base(length)
        {
            SetHandle(mmap(0, (nuint)length, 3, 0x22, -1, 0));
            if (IsInvalid) throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        protected override void ProtectAndSynchronize()
        {
            if (mprotect(handle, (nuint)Length, 5) != 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
                ClearCache(handle, handle + Length);
        }

        protected override bool ReleaseHandle() => munmap(handle, (nuint)Length) == 0;

        [DllImport("libc", SetLastError = true)] private static extern nint mmap(nint address, nuint length, int protection, int flags, int fd, nint offset);
        [DllImport("libc", SetLastError = true)] private static extern int mprotect(nint address, nuint length, int protection);
        [DllImport("libc", SetLastError = true)] private static extern int munmap(nint address, nuint length);
        [DllImport("libgcc_s.so.1", EntryPoint = "__clear_cache")] private static extern void ClearCache(nint begin, nint end);
    }
}
