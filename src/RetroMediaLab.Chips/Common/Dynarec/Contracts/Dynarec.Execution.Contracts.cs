using System;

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

    internal interface IRegionFrontend
    {
        ExecutionTimingModel TimingModel => ExecutionTimingModel.RuntimeBudget;
        TranslationIdentity Identity { get; }
        int StateBytes { get; }
        IrRegion Translate(TranslationLocation location, GuestMemory memory);
        bool IsCurrent(CodeDependency dependency);
    }

    internal interface INativeBackend
    {
        HostTarget Target { get; }
        NativeImage CreateEntry(HostLayout layout);
        NativeImage CreateMissing(HostLayout layout, NativeImage entry);
        CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services,
            DispatchGeometry dispatch, NativeImage entry);
        PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services);
    }

    internal readonly record struct FloatingEnvironment(uint Mxcsr, ulong Fpcr, ulong Fpsr)
    {
        internal static FloatingEnvironment Default
            => new(FloatingEncoding.MxcsrDefault, 0, 0);

        internal void Validate(HostTarget target)
        {
            if (target.Architecture == HostArchitecture.Arm64)
            {
                if ((Fpcr & ~FloatingEncoding.FpcrBaselineMask) != 0 ||
                    (Fpsr & ~FloatingEncoding.FpsrBaselineMask) != 0)
                    throw Errors.Create(ErrorCode.State);
            }
            else if ((Mxcsr & ~FloatingEncoding.MxcsrBaselineMask) != 0 ||
                (Mxcsr & FloatingEncoding.MxcsrExceptionMasks) != FloatingEncoding.MxcsrExceptionMasks)
                throw Errors.Create(ErrorCode.State);
        }
    }

    internal readonly record struct NativeExecutionResult(
        TranslationLocation Location, ExitReason Reason,
        ulong Executed, ulong Committed, ulong Remaining,
        uint ExitMap, Pending Pending, FloatingEnvironment Floating)
    {
        internal ulong Uncommitted => checked(Executed - Committed);
    }
}
