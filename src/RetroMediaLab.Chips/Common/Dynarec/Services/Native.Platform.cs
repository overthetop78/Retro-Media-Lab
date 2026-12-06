using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal static class Platform
    {
        internal static Architecture Architecture => RuntimeInformation.ProcessArchitecture switch
        {
            System.Runtime.InteropServices.Architecture.X86 => Native.Architecture.X86,
            System.Runtime.InteropServices.Architecture.X64 => Native.Architecture.X64,
            System.Runtime.InteropServices.Architecture.Arm64 => Native.Architecture.Arm64,
            _ => throw new PlatformNotSupportedException("Unsupported native instruction architecture.")
        };

        internal static CallingConvention CallingConvention => (OperatingSystem.IsWindows(), OperatingSystem.IsLinux(), Architecture) switch
        {
            (true, _, Native.Architecture.X86) => Native.CallingConvention.WindowsX86Cdecl,
            (true, _, Native.Architecture.X64) => Native.CallingConvention.WindowsX64,
            (true, _, Native.Architecture.Arm64) => Native.CallingConvention.WindowsArm64,
            (_, true, Native.Architecture.X86) => Native.CallingConvention.LinuxX86Cdecl,
            (_, true, Native.Architecture.X64) => Native.CallingConvention.LinuxX64SystemV,
            (_, true, Native.Architecture.Arm64) => Native.CallingConvention.LinuxArm64,
            _ => throw new PlatformNotSupportedException("Native execution requires a supported Windows or Linux ABI.")
        };
    }
}
