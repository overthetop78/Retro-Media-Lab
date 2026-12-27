namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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
        ulong Executed, ulong Remaining,
        uint ExitMap, Pending Pending, FloatingEnvironment Floating);
}
