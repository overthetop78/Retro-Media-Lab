namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static class PlatformConstants
    {
        internal const string WindowsLibrary = "kernel32.dll";
        internal const string LibC = "libc";
        internal const string LibGcc = "libgcc_s.so.1";
        internal const string MacLibrary = "retromedialab.chips.dynarec.macos";
        internal const string DarwinLibrary = "/usr/lib/libSystem.B.dylib";
        internal const string RegisterFrame = "__register_frame";
        internal const string DeregisterFrame = "__deregister_frame";
        internal const string RegionName = "RML.NativeCode";
        internal const string CreateRegion = "rml_jit_region_create";
        internal const string WriteRegion = "rml_jit_region_write";
        internal const string DestroyRegion = "rml_jit_region_destroy";
        internal const string MemfdCreate = "memfd_create";
        internal const string Close = "close";
        internal const string ClearCache = "__clear_cache";
        internal static readonly nint AnonymousFile = -1;
        internal const uint WindowsMaximumProtection = 0x40;
        internal const uint WindowsReadWriteView = 0x0004 | 0x0002;
        internal const uint WindowsReadExecuteView = 0x0004 | 0x0020;
        internal const uint LinuxCloseOnExec = 0x0001;
    }
}
