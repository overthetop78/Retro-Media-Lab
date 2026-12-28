using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.ExceptionServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

internal unsafe interface IM68000NativeServices
{
    bool DeferAddressFault(System.Exception error);
    uint AdvanceInstruction(Dynarec.NativeContext* context);
    uint DecodeInstruction(ulong offset);
    uint Immediate16(Dynarec.NativeContext* context);
    uint Immediate32(Dynarec.NativeContext* context);
    uint Read8(Dynarec.NativeContext* context, uint address);
    uint Read16(Dynarec.NativeContext* context, uint address);
    uint Read32(Dynarec.NativeContext* context, uint address);
    void Write8(Dynarec.NativeContext* context, uint address, uint value);
    void Write16(Dynarec.NativeContext* context, uint address, uint value);
    void Write32(Dynarec.NativeContext* context, uint address, uint value);
    uint ReadPcRelative8(Dynarec.NativeContext* context, uint address);
    uint ReadPcRelative16(Dynarec.NativeContext* context, uint address);
    uint ReadPcRelative32(Dynarec.NativeContext* context, uint address);
    void ChargeClocks(Dynarec.NativeContext* context, uint clocks);
    void SkipRefresh(Dynarec.NativeContext* context);
    void Finish(Dynarec.NativeContext* context);
    void Synchronize(Dynarec.NativeContext* context);
    void TasWrite(Dynarec.NativeContext* context, uint address, uint value);
    void SupervisorAndCheck(Dynarec.NativeContext* context, uint value);
    uint ReadUserStack(Dynarec.NativeContext* context);
    void WriteUserStack(Dynarec.NativeContext* context, uint value);
    void ResetTiming(Dynarec.NativeContext* context);
    void FinishStop(Dynarec.NativeContext* context);
    void FinishRte(Dynarec.NativeContext* context);
    void Exception(Dynarec.NativeContext* context, uint action, uint number);
    void ConditionalTrap(Dynarec.NativeContext* context, uint condition, uint vector, uint clocks);
    uint ConditionalImmediate16(Dynarec.NativeContext* context, uint condition);
    void MuluTiming(Dynarec.NativeContext* context, uint value);
    void MulsTiming(Dynarec.NativeContext* context, uint value);
    void DivuTiming(Dynarec.NativeContext* context, uint condition, uint dividend, uint divisor);
    void DivsTiming(Dynarec.NativeContext* context, uint dividend, uint divisor);
    void ConditionalWrite8(Dynarec.NativeContext* context, uint condition, uint address, uint value);
    uint MemoryReadRegister(Dynarec.NativeContext* context, ulong address);
    void MemoryWriteRegister(Dynarec.NativeContext* context, ulong address, uint value);
    uint MemoryRead8(Dynarec.NativeContext* context, ulong address);
    uint MemoryRead16(Dynarec.NativeContext* context, ulong address);
    uint MemoryReadPc8(Dynarec.NativeContext* context, ulong address);
    uint MemoryReadPc16(Dynarec.NativeContext* context, ulong address);
    void MemoryWrite8(Dynarec.NativeContext* context, ulong address, uint value);
    void MemoryWrite16(Dynarec.NativeContext* context, ulong address, uint value);
}
internal static unsafe class M68000NativeServices
{
    private static IM68000NativeServices Owner(Dynarec.NativeContext* context)
    {
        if (context == null || context->ServiceOwner == 0 ||
            GCHandle.FromIntPtr(context->ServiceOwner).Target is not IM68000NativeServices owner)
            throw new InvalidOperationException(M68000NativeConstants.StateError);
        return owner;
    }
    private static void ReportFailure(Dynarec.NativeContext* context, System.Exception error)
    {
        try
        {
            if (Owner(context).DeferAddressFault(error))
            {
                context->Reason = Dynarec.ExitReason.Service;
                return;
            }
        }
        catch (System.Exception secondary) { error = new AggregateException(error, secondary); }
        Dynarec.ReportFault(context, error);
    }
    internal static Dynarec.ServiceSet Create()
    {
        var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, false);
        return new([
            new((int)M68000NativeConstants.Helper.Immediate16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&Immediate16Service,
                Dynarec.DataType.I32, [], hardware, true),
            new((int)M68000NativeConstants.Helper.Immediate32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&Immediate32Service,
                Dynarec.DataType.I32, [], hardware, true),
            new((int)M68000NativeConstants.Helper.Read8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.Read16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.Read32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.Write8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write8Service,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.Write16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write16Service,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.Write32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write32Service,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ReadPcRelative8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadPcRelative8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ReadPcRelative16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadPcRelative16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ReadPcRelative32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadPcRelative32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ChargeClocks,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&ChargeClocksService,
                null, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.SkipRefresh,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SkipRefreshService,
                null, [], hardware, true),
            new((int)M68000NativeConstants.Helper.Finish,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&FinishService,
                null, [], hardware, true),
            new((int)M68000NativeConstants.Helper.Synchronize,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SynchronizeService,
                null, [], hardware, true),
            new((int)M68000NativeConstants.Helper.TasWrite,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&TasWriteService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.SupervisorAndCheck,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&SupervisorAndCheckService,
                null, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ReadUserStack,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&ReadUserStackService,
                Dynarec.DataType.I32, [], hardware, true),
            new((int)M68000NativeConstants.Helper.WriteUserStack,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&WriteUserStackService,
                null, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ResetTiming,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResetTimingService,
                null, [], hardware, true),
            new((int)M68000NativeConstants.Helper.FinishStop,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&FinishStopService,
                null, [], hardware, true),
            new((int)M68000NativeConstants.Helper.FinishRte,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&FinishRteService,
                null, [], hardware, true),
            new((int)M68000NativeConstants.Helper.Exception,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&ExceptionService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ConditionalTrap,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&ConditionalTrapService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ConditionalImmediate16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ConditionalImmediate16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.MuluTiming,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&MuluTimingService,
                null, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.MulsTiming,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&MulsTimingService,
                null, [Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.DivuTiming,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&DivuTimingService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.DivsTiming,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&DivsTimingService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.ConditionalWrite8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&ConditionalWrite8Service,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryReadRegister,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&MemoryReadRegisterService,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryWriteRegister,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&MemoryWriteRegisterService,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryRead8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&MemoryRead8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryRead16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&MemoryRead16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryReadPc8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&MemoryReadPc8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryReadPc16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&MemoryReadPc16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryWrite8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&MemoryWrite8Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.MemoryWrite16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&MemoryWrite16Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
            new((int)M68000NativeConstants.Helper.AdvanceInstruction,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&AdvanceInstructionService,
                Dynarec.DataType.I32, [], hardware, true),
            new((int)M68000NativeConstants.Helper.DecodeInstruction,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&DecodeInstructionService,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
        ]);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint DecodeInstructionService(Dynarec.NativeContext* context, ulong offset)
    {
        try { return Owner(context).DecodeInstruction(offset); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint AdvanceInstructionService(Dynarec.NativeContext* context)
    {
        try { return Owner(context).AdvanceInstruction(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Immediate16Service(Dynarec.NativeContext* context)
    {
        try { return Owner(context).Immediate16(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Immediate32Service(Dynarec.NativeContext* context)
    {
        try { return Owner(context).Immediate32(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read8Service(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).Read8(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read16Service(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).Read16(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read32Service(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).Read32(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write8Service(Dynarec.NativeContext* context, uint address, uint value)
    {
        try { Owner(context).Write8(context, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write16Service(Dynarec.NativeContext* context, uint address, uint value)
    {
        try { Owner(context).Write16(context, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write32Service(Dynarec.NativeContext* context, uint address, uint value)
    {
        try { Owner(context).Write32(context, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadPcRelative8Service(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).ReadPcRelative8(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadPcRelative16Service(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).ReadPcRelative16(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadPcRelative32Service(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).ReadPcRelative32(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void ChargeClocksService(Dynarec.NativeContext* context, uint clocks)
    {
        try { Owner(context).ChargeClocks(context, clocks); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SkipRefreshService(Dynarec.NativeContext* context)
    {
        try { Owner(context).SkipRefresh(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FinishService(Dynarec.NativeContext* context)
    {
        try { Owner(context).Finish(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SynchronizeService(Dynarec.NativeContext* context)
    {
        try { Owner(context).Synchronize(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void TasWriteService(Dynarec.NativeContext* context, uint address, uint value)
    {
        try { Owner(context).TasWrite(context, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SupervisorAndCheckService(Dynarec.NativeContext* context, uint value)
    {
        try { Owner(context).SupervisorAndCheck(context, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadUserStackService(Dynarec.NativeContext* context)
    {
        try { return Owner(context).ReadUserStack(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void WriteUserStackService(Dynarec.NativeContext* context, uint value)
    {
        try { Owner(context).WriteUserStack(context, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void ResetTimingService(Dynarec.NativeContext* context)
    {
        try { Owner(context).ResetTiming(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FinishStopService(Dynarec.NativeContext* context)
    {
        try { Owner(context).FinishStop(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FinishRteService(Dynarec.NativeContext* context)
    {
        try { Owner(context).FinishRte(context); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void ExceptionService(Dynarec.NativeContext* context, uint action, uint number)
    {
        try { Owner(context).Exception(context, action, number); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void ConditionalTrapService(Dynarec.NativeContext* context, uint condition, uint vector, uint clocks)
    {
        try { Owner(context).ConditionalTrap(context, condition, vector, clocks); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ConditionalImmediate16Service(Dynarec.NativeContext* context, uint condition)
    {
        try { return Owner(context).ConditionalImmediate16(context, condition); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void MuluTimingService(Dynarec.NativeContext* context, uint value)
    {
        try { Owner(context).MuluTiming(context, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void MulsTimingService(Dynarec.NativeContext* context, uint value)
    {
        try { Owner(context).MulsTiming(context, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void DivuTimingService(Dynarec.NativeContext* context, uint condition, uint dividend, uint divisor)
    {
        try { Owner(context).DivuTiming(context, condition, dividend, divisor); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void DivsTimingService(Dynarec.NativeContext* context, uint dividend, uint divisor)
    {
        try { Owner(context).DivsTiming(context, dividend, divisor); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void ConditionalWrite8Service(Dynarec.NativeContext* context, uint condition, uint address, uint value)
    {
        try { Owner(context).ConditionalWrite8(context, condition, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint MemoryReadRegisterService(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).MemoryReadRegister(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void MemoryWriteRegisterService(Dynarec.NativeContext* context, ulong address, uint value)
    {
        try { Owner(context).MemoryWriteRegister(context, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint MemoryRead8Service(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).MemoryRead8(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint MemoryRead16Service(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).MemoryRead16(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint MemoryReadPc8Service(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).MemoryReadPc8(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint MemoryReadPc16Service(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).MemoryReadPc16(context, address); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void MemoryWrite8Service(Dynarec.NativeContext* context, ulong address, uint value)
    {
        try { Owner(context).MemoryWrite8(context, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void MemoryWrite16Service(Dynarec.NativeContext* context, ulong address, uint value)
    {
        try { Owner(context).MemoryWrite16(context, address, value); }
        catch (System.Exception error)
        {
            ReportFailure(context, error);

        }
    }
}
public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private ExceptionDispatchInfo? _deferredAddressFault;
        bool IM68000NativeServices.DeferAddressFault(System.Exception error)
        {
            if (error is not AddressFault) return false;
            if (_deferredAddressFault is not null) throw new InvalidOperationException(M68000NativeConstants.StateError);
            _deferredAddressFault = ExceptionDispatchInfo.Capture(error);
            return true;
        }
        private void ThrowDeferredAddressFault()
        {
            ExceptionDispatchInfo? fault = _deferredAddressFault;
            _deferredAddressFault = null;
            fault?.Throw();
        }
        private void AfterService(Dynarec.NativeContext* context)
        {
            try { ObserveWindows(); }
            finally { context->Location = _cpu.GetJitKey(); }
        }
        private void HandleFault()
        {
            switch ((M68000NativeConstants.Fault)_cpu.JitScratch(M68000NativeConstants.Temporary.Fault))
            {
                case M68000NativeConstants.Fault.Privilege: _cpu.m68ki_exception_privilege_violation(); break;
                case M68000NativeConstants.Fault.DivideZero:
                    _cpu.FLAG_C = _cpu.CFLAG_CLEAR;
                    _cpu.m68ki_exception_trap(_cpu.EXCEPTION_ZERO_DIVIDE);
                    break;
                default: throw new InvalidOperationException(M68000NativeConstants.StateError);
            }
            _cpu.JitScratch(M68000NativeConstants.Temporary.Point) = (uint)M68000NativeConstants.Point.Complete;
            _cpu.GetJitKey();
        }

        uint IM68000NativeServices.DecodeInstruction(ulong offset)
            => InstructionMap[checked((int)(offset >> M68000NativeConstants.InstructionAlignmentShift))];

        uint IM68000NativeServices.AdvanceInstruction(Dynarec.NativeContext* context)
        {
            if (context->Budget <= M68000NativeConstants.BodyBudget || _deadline == 0
                || _cpu._portableDisposePending || Volatile.Read(ref _cpu._executionExitRequested) != 0
                || _cpu.JitScratch(M68000NativeConstants.Temporary.WindowReady) == 0) return 0;

            int next = unchecked(_cpu._state.cycles + _cpu.ScaledCycles(_cpu.InstructionCycles));
            if (unchecked((uint)next) >= _deadline) return 0;

            // Charge the completed instruction before the bus can observe the
            // next fetch. A translation miss keeps that latched word in REG_IR.
            _cpu._state.cycles = next;
            var configuration = _cpu.Configuration;
            _cpu.FetchInstruction(configuration.TrackInstructionAddress,
                configuration.RefreshPeriod, configuration.RefreshStall);
            ObserveWindows();
            _cpu.PrepareJitInstruction();
            return 1;
        }

        uint IM68000NativeServices.Immediate16(Dynarec.NativeContext* context)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_imm_16();
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.Immediate32(Dynarec.NativeContext* context)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_imm_32();
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.Read8(Dynarec.NativeContext* context, uint address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_8(address);
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.Read16(Dynarec.NativeContext* context, uint address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_16(address);
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.Read32(Dynarec.NativeContext* context, uint address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_32(address);
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.Write8(Dynarec.NativeContext* context, uint address, uint value)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                _cpu.m68ki_write_8(address, value);
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.Write16(Dynarec.NativeContext* context, uint address, uint value)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                _cpu.m68ki_write_16(address, value);
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.Write32(Dynarec.NativeContext* context, uint address, uint value)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                _cpu.m68ki_write_32(address, value);
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.ReadPcRelative8(Dynarec.NativeContext* context, uint address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_pcrel_8(address);
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.ReadPcRelative16(Dynarec.NativeContext* context, uint address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_pcrel_16(address);
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.ReadPcRelative32(Dynarec.NativeContext* context, uint address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return _cpu.m68ki_read_pcrel_32(address);
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.ChargeClocks(Dynarec.NativeContext* context, uint clocks)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.USE_CYCLES(unchecked((long)(int)clocks * _cpu.MUL));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.SkipRefresh(Dynarec.NativeContext* context)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.SKIP_BUS_REFRESH();
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.Finish(Dynarec.NativeContext* context)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.JitScratch(M68000NativeConstants.Temporary.Point) = (uint)M68000NativeConstants.Point.Complete;
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.Synchronize(Dynarec.NativeContext* context)
        {
            _cpu.NativeControlCallCount++;
            try
            {

            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.TasWrite(Dynarec.NativeContext* context, uint address, uint value)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                if (_cpu.m68ki_tas_callback() != 0) _cpu.m68ki_write_8(address, value);
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.SupervisorAndCheck(Dynarec.NativeContext* context, uint value)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.m68ki_set_s_flag(value);
                _cpu.m68ki_check_interrupts();
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.ReadUserStack(Dynarec.NativeContext* context)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                return _cpu.REG_USP;
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.WriteUserStack(Dynarec.NativeContext* context, uint value)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.REG_USP = value;
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.ResetTiming(Dynarec.NativeContext* context)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.USE_CYCLES(_cpu.CYC_RESET);
                unchecked { _cpu._state.refresh_cycles += _cpu.Configuration.ResetRefreshAdvance; }
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.FinishStop(Dynarec.NativeContext* context)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                if (_cpu.CPU_STOPPED != 0) _cpu.SET_CYCLES(unchecked(_cpu._state.cycle_end - (uint)(4 * _cpu.MUL)));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.FinishRte(Dynarec.NativeContext* context)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                if (_cpu._addressErrors) _cpu.CPU_INSTR_MODE = _cpu.INSTRUCTION_YES;
                _cpu.CPU_RUN_MODE = _cpu.RUN_MODE_NORMAL;
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.Exception(Dynarec.NativeContext* context, uint action, uint number)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                switch ((M68000NativeConstants.ExceptionAction)action)
                {
                    case M68000NativeConstants.ExceptionAction.Trap: _cpu.m68ki_exception_trap(number); break;
                    case M68000NativeConstants.ExceptionAction.TrapN: _cpu.m68ki_exception_trapN(number); break;
                    case M68000NativeConstants.ExceptionAction.Illegal: _cpu.m68ki_exception_illegal(); break;
                    case M68000NativeConstants.ExceptionAction.LineA: _cpu.m68ki_exception_1010(); break;
                    case M68000NativeConstants.ExceptionAction.LineF: _cpu.m68ki_exception_1111(); break;
                    default: throw new InvalidOperationException(M68000NativeConstants.StateError);
                }
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.ConditionalTrap(Dynarec.NativeContext* context, uint condition, uint vector, uint clocks)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                if (condition != 0) _cpu.m68ki_exception_trap(vector);
                else _cpu.USE_CYCLES(unchecked((long)(int)clocks * _cpu.MUL));
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.ConditionalImmediate16(Dynarec.NativeContext* context, uint condition)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return condition != 0 ? _cpu.m68ki_read_imm_16() : 0;
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.MuluTiming(Dynarec.NativeContext* context, uint value)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.UseMuluCycles(unchecked((ushort)value));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.MulsTiming(Dynarec.NativeContext* context, uint value)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.UseMulsCycles(unchecked((short)value));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.DivuTiming(Dynarec.NativeContext* context, uint condition, uint dividend, uint divisor)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                if (condition != 0) _cpu.UseDivuCycles(dividend, divisor);
                else _cpu.USE_CYCLES(unchecked(10L * _cpu.MUL));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.DivsTiming(Dynarec.NativeContext* context, uint dividend, uint divisor)
        {
            _cpu.NativeControlCallCount++;
            try
            {
                _cpu.UseDivsCycles(unchecked((int)dividend), unchecked((short)divisor));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.ConditionalWrite8(Dynarec.NativeContext* context, uint condition, uint address, uint value)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                if (condition != 0) _cpu.m68ki_write_8(address, value);
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.MemoryReadRegister(Dynarec.NativeContext* context, ulong address)
        {

            try
            {
                return ReadRegisterMemory(address);
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.MemoryWriteRegister(Dynarec.NativeContext* context, ulong address, uint value)
        {

            try
            {
                WriteRegisterMemory(address, value);
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.MemoryRead8(Dynarec.NativeContext* context, ulong address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return ReadGuestMemory(M68000NativeConstants.DataReadSpace, address, sizeof(byte));
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.MemoryRead16(Dynarec.NativeContext* context, ulong address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return ReadGuestMemory(M68000NativeConstants.DataReadSpace, address, sizeof(ushort));
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.MemoryReadPc8(Dynarec.NativeContext* context, ulong address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return ReadGuestMemory(M68000NativeConstants.MappedReadSpace, address, sizeof(byte));
            }
            finally { AfterService(context); }
        }

        uint IM68000NativeServices.MemoryReadPc16(Dynarec.NativeContext* context, ulong address)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                return ReadGuestMemory(M68000NativeConstants.MappedReadSpace, address, sizeof(ushort));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.MemoryWrite8(Dynarec.NativeContext* context, ulong address, uint value)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                WriteGuestMemory(address, value, sizeof(byte));
            }
            finally { AfterService(context); }
        }

        void IM68000NativeServices.MemoryWrite16(Dynarec.NativeContext* context, ulong address, uint value)
        {
            _cpu.NativeBusAccessCount++;
            try
            {
                WriteGuestMemory(address, value, sizeof(ushort));
            }
            finally { AfterService(context); }
        }
    }
}
