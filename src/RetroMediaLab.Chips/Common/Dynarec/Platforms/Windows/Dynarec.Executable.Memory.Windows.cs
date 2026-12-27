using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ExecutableMemory
    {
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint CreateFileMappingW(nint file, nint attributes,
            uint protection, uint high, uint low, nint name);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        private static extern nint MapViewOfFile(nint mapping, uint access,
            uint high, uint low, nuint bytes);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnmapViewOfFile(nint address);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
        [DllImport(PlatformConstants.WindowsLibrary, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FlushInstructionCache(nint process, nint address, nuint bytes);
        [DllImport(PlatformConstants.WindowsLibrary)]
        private static extern nint GetCurrentProcess();
    }
}
