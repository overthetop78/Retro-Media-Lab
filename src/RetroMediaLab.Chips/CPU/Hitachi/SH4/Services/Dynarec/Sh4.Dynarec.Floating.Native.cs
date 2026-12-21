using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatCommit32Service(Dynarec.NativeContext* context,
        uint opcode, uint pc, uint destination, float value)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.CommitNativeFloating(context, opcode, pc, destination,
                BitConverter.SingleToUInt32Bits(value), false);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatCommit64Service(Dynarec.NativeContext* context,
        uint opcode, uint pc, uint destination, double value)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.CommitNativeFloating(context, opcode, pc, destination,
                unchecked((ulong)BitConverter.DoubleToInt64Bits(value)), true);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint CommitNativeFloating(Dynarec.NativeContext* context,
        uint opcode, uint pc, uint destination, ulong bits, bool wide)
    {
        PrepareService(wide ? Sh4CompilationConstants.Helper.FloatCommit64
            : Sh4CompilationConstants.Helper.FloatCommit32);
        try
        {
            uint bytes = checked((uint)(wide ? sizeof(ulong) : sizeof(uint)));
            if ((destination & (sizeof(uint) - 1)) != 0 ||
                destination > Sh4ContextLayout.Size || bytes > Sh4ContextLayout.Size - destination)
                throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);

            bool arm = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
            ulong status = arm
                ? context->GuestFpsr & Sh4CompilationConstants.HostFpsrStatusMask
                : context->GuestMxcsr & Sh4CompilationConstants.HostMxcsrStatusMask;
            ulong inexact = arm ? Sh4CompilationConstants.HostFpsrInexact
                : Sh4CompilationConstants.HostMxcsrInexact;
            context->GuestMxcsr &= ~Sh4CompilationConstants.HostMxcsrStatusMask;
            context->GuestFpsr &= ~Sh4CompilationConstants.HostFpsrStatusMask;

            ulong magnitude = bits & (wide ? Sh4CompilationConstants.DoubleMagnitude
                : Sh4CompilationConstants.FloatMagnitude);
            ulong exponent = magnitude & (wide ? Sh4CompilationConstants.DoubleInfinity
                : Sh4CompilationConstants.FloatExponent);
            bool ordinary = magnitude == 0 || exponent != 0 && exponent !=
                (wide ? Sh4CompilationConstants.DoubleInfinity : Sh4CompilationConstants.FloatExponent);
            bool precision = (status & inexact) != 0 ||
                (opcode & Sh4CompilationConstants.ReciprocalSqrtOpcodeMask) == Sh4CompilationConstants.ReciprocalSqrtOpcode;
            if (!ordinary || (status & ~inexact) != 0 ||
                precision && _context.Fpscr.EnableInexact)
            {
                uint failed = unchecked((uint)Sh4OpcodeTable.ExecuteProtectedFallback(
                    _driver, _context, opcode, pc));
                if (failed != 0) AbandonPrepayment();
                return failed;
            }

            _context.Fpscr.PublishCauses(precision ? Sh4FpuCause.Inexact : Sh4FpuCause.None);
            uint* result = (uint*)(_context.NativeAddress + destination);
            if (wide)
            {
                result[0] = unchecked((uint)(bits >> checked((int)Sh4CompilationConstants.RegisterBits)));
                result[1] = unchecked((uint)bits);
            }
            else result[0] = unchecked((uint)bits);
            return 0;
        }
        finally
        {
            CompleteService(context);
        }
    }
}
