namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static void ValidateExecutionTarget(Native.Target target)
    {
        if (!BitConverter.IsLittleEndian ||
            !Native.Platform.TryGetTarget(out Native.Target current) ||
            target.Architecture != current.Architecture ||
            target.Convention != current.Convention ||
            target.Abi.PointerBytes != IntPtr.Size ||
            (target.Features & ~current.Features) != 0)
        {
            throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi);
        }

        Native.HostFeatures required = target.Architecture == Native.Architecture.Arm64
            ? Native.HostFeatures.Neon
            : Native.HostFeatures.Sse2;
        if ((target.Features & required) != required)
            throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi);
    }

    internal static Native.MachineImage BuildEntry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        return target.Architecture switch
        {
            Native.Architecture.X86 => BuildX86Entry(target),
            Native.Architecture.X64 => BuildX64Entry(target),
            Native.Architecture.Arm64 => BuildArm64Entry(target),
            _ => throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi)
        };
    }
}
