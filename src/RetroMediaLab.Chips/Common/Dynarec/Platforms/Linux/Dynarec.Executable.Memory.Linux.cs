using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ExecutableMemory
    {
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.MemfdCreate,
            SetLastError = true)]
        private static extern int MemfdCreate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, uint flags);
        [DllImport(PlatformConstants.LibC, EntryPoint = PlatformConstants.Close)]
        private static extern int Close(int descriptor);
        [DllImport(PlatformConstants.LibGcc, EntryPoint = PlatformConstants.ClearCache)]
        private static extern void ClearCache(nint begin, nint end);
    }
}
