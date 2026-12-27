namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static bool SupportsFusedMultiplyAdd => HostTarget.Current.Architecture switch
    {
        HostArchitecture.X86 or HostArchitecture.X64
            => System.Runtime.Intrinsics.X86.Fma.IsSupported,
        HostArchitecture.Arm64 => System.Runtime.Intrinsics.Arm.AdvSimd.Arm64.IsSupported,
        _ => false
    };

    internal static INativeBackend CreateBackend()
    {
        HostTarget target = HostTarget.Current;
        return target.Architecture switch
        {
            HostArchitecture.X86 => new X86Backend(target),
            HostArchitecture.X64 => new X64Backend(target),
            HostArchitecture.Arm64 => new Arm64Backend(target),
            _ => throw Errors.Create(ErrorCode.Target)
        };
    }
}
