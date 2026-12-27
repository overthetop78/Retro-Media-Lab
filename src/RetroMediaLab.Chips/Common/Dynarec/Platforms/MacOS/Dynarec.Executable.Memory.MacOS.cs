using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class ExecutableMemory
    {
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.CreateRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern nint CreateRegion(int bytes, out nint executable, out int error);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.WriteRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int WriteRegion(nint region, int offset, byte* source, int bytes);
        [DllImport(PlatformConstants.MacLibrary, EntryPoint = PlatformConstants.DestroyRegion,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int DestroyRegion(nint region);
    }
}
