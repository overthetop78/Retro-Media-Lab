using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    private static unsafe bool TryReadMxcsrMask(Target target, out uint mask)
    {
        mask = 0;
        bool hostMatches = target.Architecture switch
        {
            Architecture.X64 => RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.X64,
            Architecture.X86 => RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.X86,
            _ => false
        };
        if (!hostMatches || (target.Features & HostFeatures.Sse2) == 0)
            return false;
        bool abiMatches = target.Convention switch
        {
            CallingConvention.WindowsX64 or CallingConvention.WindowsX86Cdecl => OperatingSystem.IsWindows(),
            CallingConvention.LinuxX64SystemV or CallingConvention.LinuxX86Cdecl => OperatingSystem.IsLinux(),
            CallingConvention.MacOSX64SystemV => OperatingSystem.IsMacOS(),
            _ => false
        };
        if (!abiMatches || target.Abi.PointerBytes != IntPtr.Size)
            return false;

        void* buffer = null;
        CodeOwner? code = null;
        try
        {
            buffer = NativeMemory.AlignedAlloc(FloatingConstants.FxSaveBytes, FloatingConstants.FxSaveAlignment);
            if (buffer == null)
                throw new OutOfMemoryException();
            NativeMemory.Clear(buffer, FloatingConstants.FxSaveBytes);
            code = CodeOwner.Publish(BuildFloatingProbe(target));
            var capture = (delegate* unmanaged[Cdecl]<nint, void>)code.Entry;
            capture((nint)buffer);
            mask = *(uint*)((byte*)buffer + FloatingConstants.MxcsrMaskOffset);
            return true;
        }
        catch (Exception exception) when (TryClassifyUnavailable(exception, out _))
        {
            return false;
        }
        finally
        {
            try
            {
                code?.Dispose();
            }
            finally
            {
                NativeMemory.AlignedFree(buffer);
            }
        }
    }

    private static MachineImage BuildFloatingProbe(Target target)
    {
        byte[] bytes;
        ArgumentLocation argument = target.Abi.IntegerArgument(0);
        if (target.Architecture == Architecture.X64)
        {
            if (!argument.IsRegister)
                throw new ArgumentException(AbiErrors.Description);
            var emitter = new X64.Emitter();
            emitter.SaveFloatingState((X64.Register)argument.Register, 0);
            emitter.Return();
            bytes = emitter.ToArray();
        }
        else if (target.Architecture == Architecture.X86)
        {
            var emitter = new X86.Emitter();
            emitter.Load(X86.Register.Esp, argument.StackOffset, X86.Register.Eax);
            emitter.SaveFloatingState(X86.Register.Eax, 0);
            emitter.Return();
            bytes = emitter.ToArray();
        }
        else
            throw new ArgumentException(AbiErrors.Platform);

        var layout = new EntryLayout(target, 0, target.Abi.ReturnAddressBytes,
            0, 0, [], [], []);
        var unwind = new UnwindDefinition(layout, CodeShape.Entry, bytes.Length, 0, []);
        return new MachineImage(target, bytes, 0, [], unwind);
    }
}
