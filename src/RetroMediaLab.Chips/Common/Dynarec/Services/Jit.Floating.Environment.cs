namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static void ValidateFloatingEnvironment(Native.Target target, FloatingEnvironment environment)
    {
        switch (target.Architecture)
        {
            case Native.Architecture.X86:
            case Native.Architecture.X64:
                uint allowed = Native.FloatingConstants.MxcsrBaseline;
                if ((target.Features & Native.HostFeatures.Daz) != 0)
                    allowed |= Native.FloatingConstants.MxcsrDenormalsZero;
                if ((environment.Mxcsr & ~allowed) != 0 ||
                    (environment.Mxcsr & Native.FloatingConstants.MxcsrExceptionMasks) !=
                        Native.FloatingConstants.MxcsrExceptionMasks)
                    throw new ArgumentException(Native.MappingErrors.FloatingControl);
                break;
            case Native.Architecture.Arm64:
                if ((environment.Fpcr & ~Native.FloatingConstants.ArmControl) != 0 ||
                    (environment.Fpsr & ~Native.FloatingConstants.ArmStatus) != 0)
                    throw new ArgumentException(Native.MappingErrors.FloatingControl);
                break;
            default:
                throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi);
        }
    }

    internal static unsafe FloatingEnvironment ReadFloatingEnvironment(ExecutionFrame* frame)
        => new(frame->GuestMxcsr, frame->GuestFpcr, frame->GuestFpsr);

    internal static unsafe void WriteFloatingEnvironment(ExecutionFrame* frame, FloatingEnvironment environment)
    {
        frame->GuestMxcsr = environment.Mxcsr;
        frame->GuestFpcr = environment.Fpcr;
        frame->GuestFpsr = environment.Fpsr;
    }
}
