using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;
using Z80CompilationFlags = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationFlags;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
internal unsafe interface IZ80InstructionNativeServices
{
    uint Before(Dynarec.NativeContext* context);
    uint Input(Dynarec.NativeContext* context, uint port);
    void Output(Dynarec.NativeContext* context, uint port, uint value);
    uint ReadData(Dynarec.NativeContext* context, ulong address);
    void WriteData(Dynarec.NativeContext* context, ulong address, uint value);
    uint ReadCode(Dynarec.NativeContext* context, ulong address);
}
internal static unsafe class Z80InstructionNativeServices
{
    private static IZ80InstructionNativeServices Owner(Dynarec.NativeContext* context)
        => context != null && context->ServiceOwner != 0 &&
            GCHandle.FromIntPtr(context->ServiceOwner).Target is IZ80InstructionNativeServices owner
            ? owner : throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
    internal static Dynarec.ServiceSet Create()
    {
        var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, false);
        return new([
            new(Z80InstructionCompilationConstants.BeforeHelper,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&BeforeService,
                Dynarec.DataType.I32, [],
                effects, true),
            new(Z80InstructionCompilationConstants.InputHelper,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&InputService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32],
                effects, true),
            new(Z80InstructionCompilationConstants.OutputHelper,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&OutputService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32],
                effects, true),
            Z80CompilationFlags.Definition(Z80InstructionCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Sz),
            Z80CompilationFlags.Definition(Z80InstructionCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Bit),
            Z80CompilationFlags.Definition(Z80InstructionCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Parity),
            Z80CompilationFlags.Definition(Z80InstructionCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Increment),
            Z80CompilationFlags.Definition(Z80InstructionCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Decrement),
            Z80CompilationFlags.Definition(Z80InstructionCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Add),
            Z80CompilationFlags.Definition(Z80InstructionCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Subtract),
            new(Z80InstructionCompilationConstants.ReadDataHelper,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadDataService,
                Dynarec.DataType.I32, [Dynarec.DataType.I64],
                effects, true),
            new(Z80InstructionCompilationConstants.WriteDataHelper,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteDataService,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32],
                effects, true),
            new(Z80InstructionCompilationConstants.ReadCodeHelper,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadCodeService,
                Dynarec.DataType.I32, [Dynarec.DataType.I64],
                effects, true)
        ]);
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint BeforeService(Dynarec.NativeContext* context)
    {
        try { return Owner(context).Before(context); }
        catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint InputService(Dynarec.NativeContext* context, uint port)
    {
        try { return Owner(context).Input(context, port); }
        catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OutputService(Dynarec.NativeContext* context, uint port, uint value)
    {
        try { Owner(context).Output(context, port, value); }
        catch (Exception error) { Dynarec.ReportFault(context, error); }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadDataService(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).ReadData(context, address); }
        catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void WriteDataService(Dynarec.NativeContext* context, ulong address, uint value)
    {
        try { Owner(context).WriteData(context, address, value); }
        catch (Exception error) { Dynarec.ReportFault(context, error); }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadCodeService(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).ReadCode(context, address); }
        catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
    }
}
public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend : IZ80InstructionNativeServices
    {
        private uint PrepareInstruction()
        {
            if (_cpu._executionState.Registers.cycles >= _cpu._executionState.Target) return Z80InstructionCompilationConstants.BoundaryConsumed;
            if (_cpu._executionState.Registers.irq_state != 0 && _cpu.IFF1 != 0 && _cpu._executionState.Registers.after_ei == 0)
            {
                _cpu.TakeInterrupt();
                if (_cpu._executionState.Registers.cycles >= _cpu._executionState.Target) return Z80InstructionCompilationConstants.BoundaryConsumed;
            }
            return Z80InstructionCompilationConstants.BoundaryReady;
        }
        private void AfterService(Dynarec.NativeContext* context, bool refresh)
        {
            try
            {
                Dynarec.TranslationLocation entry = context->Location;
                Dynarec.TranslationLocation current = _cpu.UpdateExecutionLocation();
                // A helper inside a region must not replace its dispatch domain
                // with the instruction's temporary acquisition/execution phase.
                context->Location = new(current.Pc, entry.Mode, entry.Variant,
                    entry.MemoryView, entry.Continuation);
            }
            finally { if (refresh) RefreshWindows(); }
        }
        uint IZ80InstructionNativeServices.Before(Dynarec.NativeContext* context)
        {
            try { return PrepareInstruction(); }
            finally { AfterService(context, true); }
        }
        uint IZ80InstructionNativeServices.Input(Dynarec.NativeContext* context, uint port)
        {
            long started = _cpu.BeginPortableBus();
            try
            {
                return unchecked((uint)_cpu.IN(unchecked((int)port)));
            }
            finally
            {
                try { AfterService(context, true); }
                finally { _cpu.EndPortableBus(started); }
            }
        }
        void IZ80InstructionNativeServices.Output(Dynarec.NativeContext* context, uint port, uint value)
        {
            long started = _cpu.BeginPortableBus();
            try
            {
                _cpu.OUT(unchecked((int)port), unchecked((int)value));
            }
            finally
            {
                try { AfterService(context, true); }
                finally { _cpu.EndPortableBus(started); }
            }
        }
        uint IZ80InstructionNativeServices.ReadData(Dynarec.NativeContext* context, ulong address)
        {
            long started = _cpu.BeginPortableBus();
            try
            {
                return unchecked((byte)_cpu.RM(unchecked((int)address)));
            }
            finally
            {
                try { AfterService(context, true); }
                finally { _cpu.EndPortableBus(started); }
            }
        }
        void IZ80InstructionNativeServices.WriteData(Dynarec.NativeContext* context, ulong address, uint value)
        {
            long started = _cpu.BeginPortableBus();
            try
            {
                _cpu.WM(unchecked((int)address), unchecked((byte)value));
            }
            finally
            {
                try { AfterService(context, true); }
                finally { _cpu.EndPortableBus(started); }
            }
        }
        uint IZ80InstructionNativeServices.ReadCode(Dynarec.NativeContext* context, ulong address)
        {
            long started = _cpu.BeginPortableBus();
            try
            {
                return unchecked((byte)_cpu.ReadOpcode(unchecked((int)address)));
            }
            finally
            {
                try { AfterService(context, false); }
                finally { _cpu.EndPortableBus(started); }
            }
        }
    }
}
