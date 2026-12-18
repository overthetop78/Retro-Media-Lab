namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class MappingConstants
    {
        internal const string WindowsLibrary = "kernel32.dll";
        internal const string LibC = "libc";
        internal const string LibGcc = "libgcc_s.so.1";
        internal const string DarwinLibrary = "/usr/lib/libSystem.B.dylib";
        internal const string MacLibrary = "retromedialab.chips.dynarec.macos";
        internal const string RegionName = "RML.NativeCode";
        internal static readonly nint AnonymousFile = -1;
        internal static readonly nint InvalidMap = -1;
        internal const uint WindowsMaximumProtection = 0x40;
        internal const uint WindowsReadWriteView = 0x0004 | 0x0002;
        internal const uint WindowsReadExecuteView = 0x0004 | 0x0020;
        internal const uint LinuxCloseOnExec = 0x0001;
        internal const int UnixReadWrite = 0x01 | 0x02;
        internal const int UnixReadExecute = 0x01 | 0x04;
        internal const int UnixShared = 0x01;
        internal const int CodeAlignment = 16;
        internal const int DefaultArenaBytes = 16 * 1024 * 1024;
        internal const int Arm64InstructionBytes = sizeof(uint);
    }
    internal static class MappingErrors
    {
        internal const string NullAddress = "A native code mapping cannot use the null address.";
        internal const string Unavailable = "Native compilation is unavailable for this execution.";
        internal const string Unwind = "Invalid native frame description.";
        internal const string FloatingControl = "Invalid native floating-point execution control.";
        internal const string PoolBusy = "Executable arena capacity cannot change while allocations are live.";
        internal const string Full = "The executable code arena is full.";
        internal const string Published = "Published native code is immutable.";
        internal const string Relocation = "Native code relocation is outside its supported range.";
        internal const string Allocation = "Invalid executable arena allocation.";
    }
}
