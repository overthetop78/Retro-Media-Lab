namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum CallingConvention
    {
        WindowsX86Cdecl, WindowsX86Stdcall, WindowsX64, WindowsArm64,
        LinuxX86Cdecl, LinuxX64SystemV, LinuxArm64,
        MacOSX64SystemV, MacOSArm64
    }
}
