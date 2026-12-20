using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;
internal sealed unsafe partial class Sh2PortableFrontend
{
    private static Sh2PortableFrontend Owner(Dynarec.NativeContext* context)
    {
        if (context == null || context->ServiceOwner == 0 ||
            GCHandle.FromIntPtr(context->ServiceOwner).Target is not Sh2PortableFrontend frontend ||
            frontend._bus is null)
            throw new InvalidOperationException(Sh2CompilationConstants.StateError);
        return frontend;
    }
    private static Dynarec.ServiceSet CreateServices()
    {
        var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, false);
        return new([
            new((int)Sh2CompilationConstants.Helper.Read8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read8,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Read16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read16,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Read32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read32,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Write8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write8,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Write16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write16,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Write32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write32,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.CheckWait,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&CheckWait,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.HandleBiosFunction,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&HandleBiosFunction,
                Dynarec.DataType.I32, [], hardware, true),
            new((int)Sh2CompilationConstants.Helper.ReadRegister,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadRegister,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)Sh2CompilationConstants.Helper.WriteRegister,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteRegister,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
        ]);
    }

    private static int RegisterIndex(ulong address)
    {
        if (address >= Sh2CompilationConstants.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
            throw new InvalidOperationException(Sh2CompilationConstants.StateError);
        return checked((int)(address / sizeof(uint)));
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadRegister(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context)._state.R[RegisterIndex(address)]; }
        catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void WriteRegister(Dynarec.NativeContext* context, ulong address, uint value)
    {
        try { Owner(context)._state.R[RegisterIndex(address)] = value; }
        catch (Exception error) { Dynarec.ReportFault(context, error); }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read8(Dynarec.NativeContext* context, uint address)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { return frontend._bus!.Read8(address); }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read16(Dynarec.NativeContext* context, uint address)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { return frontend._bus!.Read16(address); }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read32(Dynarec.NativeContext* context, uint address)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { return frontend._bus!.Read32(address); }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write8(Dynarec.NativeContext* context, uint address, uint value)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { frontend._bus!.Write8(address, (byte)value); }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write16(Dynarec.NativeContext* context, uint address, uint value)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { frontend._bus!.Write16(address, (ushort)value); }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write32(Dynarec.NativeContext* context, uint address, uint value)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { frontend._bus!.Write32(address, value); }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint CheckWait(Dynarec.NativeContext* context, uint address, uint size)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { return frontend._bus!.CheckWait(address, (int)size) ? 1u : 0u; }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint HandleBiosFunction(Dynarec.NativeContext* context)
    {
        try
        {
            Sh2PortableFrontend frontend = Owner(context);
            try { return frontend._bus!.HandleBiosFunction() ? 1u : 0u; }
            finally { context->Location = frontend._state.GetJitKey(); }
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }
}
