using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    [Flags]
    internal enum HostFeatures : ulong
    {
        None = 0, Sse2 = 1UL << 0, Avx2 = 1UL << 1, Fma = 1UL << 2,
        Neon = 1UL << 3, Lzcnt = 1UL << 4, Popcnt = 1UL << 5, Daz = 1UL << 6
    }

    internal readonly record struct Target(
        Architecture Architecture, CallingConvention Convention, HostFeatures Features)
    {
        internal Abi Abi => Convention switch
        {
            CallingConvention.WindowsX86Cdecl => Windows.X86.Abi,
            CallingConvention.WindowsX86Stdcall => Windows.X86.Stdcall,
            CallingConvention.WindowsX64 => Windows.X64.Abi,
            CallingConvention.WindowsArm64 => Windows.Arm64.Abi,
            CallingConvention.LinuxX86Cdecl => Linux.X86.Abi,
            CallingConvention.LinuxX64SystemV => Linux.X64.Abi,
            CallingConvention.LinuxArm64 => Linux.Arm64.Abi,
            CallingConvention.MacOSX64SystemV => MacOS.X64.Abi,
            CallingConvention.MacOSArm64 => MacOS.Arm64.Abi,
            _ => throw new PlatformNotSupportedException(AbiErrors.Platform)
        };
    }

    internal static class Platform
    {
        private static readonly Target? Detected = Detect();
        internal static bool IsSupported => Detected.HasValue;
        internal static Target Current => Detected ?? throw new PlatformNotSupportedException(AbiErrors.Platform);
        internal static Architecture Architecture => Current.Architecture;
        internal static CallingConvention CallingConvention => Current.Convention;
        internal static Abi Abi => Current.Abi;
        internal static bool TryGetTarget(out Target target)
        {
            target = Detected.GetValueOrDefault();
            return Detected.HasValue;
        }

        private static Target? Detect()
        {
            Architecture? architecture = RuntimeInformation.ProcessArchitecture switch
            {
                System.Runtime.InteropServices.Architecture.X86 => Native.Architecture.X86,
                System.Runtime.InteropServices.Architecture.X64 => Native.Architecture.X64,
                System.Runtime.InteropServices.Architecture.Arm64 => Native.Architecture.Arm64,
                _ => null
            };
            if (!architecture.HasValue) return null;
            CallingConvention? convention;
            if (OperatingSystem.IsWindows())
                convention = architecture.Value switch
                {
                    Native.Architecture.X86 => Native.CallingConvention.WindowsX86Cdecl,
                    Native.Architecture.X64 => Native.CallingConvention.WindowsX64,
                    Native.Architecture.Arm64 => Native.CallingConvention.WindowsArm64,
                    _ => null
                };
            else if (OperatingSystem.IsLinux())
                convention = architecture.Value switch
                {
                    Native.Architecture.X86 => Native.CallingConvention.LinuxX86Cdecl,
                    Native.Architecture.X64 => Native.CallingConvention.LinuxX64SystemV,
                    Native.Architecture.Arm64 => Native.CallingConvention.LinuxArm64,
                    _ => null
                };
            else if (OperatingSystem.IsMacOS())
                convention = architecture.Value switch
                {
                    Native.Architecture.X64 => Native.CallingConvention.MacOSX64SystemV,
                    Native.Architecture.Arm64 => Native.CallingConvention.MacOSArm64,
                    _ => null
                };
            else return null;
            if (!convention.HasValue) return null;
            HostFeatures features = HostFeatures.None;
            if (Sse2.IsSupported) features |= HostFeatures.Sse2;
            if (Avx2.IsSupported) features |= HostFeatures.Avx2;
            if (Fma.IsSupported) features |= HostFeatures.Fma;
            if (AdvSimd.IsSupported) features |= HostFeatures.Neon;
            if (Lzcnt.IsSupported) features |= HostFeatures.Lzcnt;
            if (Popcnt.IsSupported) features |= HostFeatures.Popcnt;
            var target = new Target(architecture.Value, convention.Value, features);
            if (TryReadMxcsrMask(target, out uint mask) &&
                (mask & FloatingConstants.MxcsrDenormalsZero) != 0)
                features |= HostFeatures.Daz;
            return new(architecture.Value, convention.Value, features);
        }
    }
}
