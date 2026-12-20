using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;
using Z80CompilationFlags = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationFlags;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;
namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;
public sealed partial class CpuZ80
{
    private sealed unsafe partial class BusPortableFrontend
    {
        private static BusPortableFrontend Owner(Dynarec.NativeContext* context)
            => context != null && context->ServiceOwner != 0 &&
                GCHandle.FromIntPtr(context->ServiceOwner).Target is BusPortableFrontend owner
                ? owner : throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
        private static Dynarec.ServiceSet CreateServices()
        {
            var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            return new([
                new((int)Z80BusCompilationConstants.Helper.Retire,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&RetireService,
                    null, [], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Fetch,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&FetchService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Cycle,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, uint, void>)&CycleService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Internal,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&InternalService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new((int)Z80BusCompilationConstants.Helper.InterruptControl,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&InterruptControlService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Control,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&ControlService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new((int)Z80BusCompilationConstants.Helper.ReleaseWrite,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ReleaseWriteService,
                    null, [], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Boundary,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&BoundaryService,
                    null, [], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Unsupported,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&UnsupportedService,
                    null, [Dynarec.DataType.I32], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Finish,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&FinishService,
                    null, [], effects, true),
                new((int)Z80BusCompilationConstants.Helper.Synchronize,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SynchronizeService,
                    null, [], effects, true),
                new((int)Z80BusCompilationConstants.Helper.ConditionalInternal,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&ConditionalInternalService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new((int)Z80BusCompilationConstants.Helper.ConditionalRead,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&ConditionalReadService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                Z80CompilationFlags.Definition(Z80BusCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Sz),
                Z80CompilationFlags.Definition(Z80BusCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Bit),
                Z80CompilationFlags.Definition(Z80BusCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Parity),
                Z80CompilationFlags.Definition(Z80BusCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Increment),
                Z80CompilationFlags.Definition(Z80BusCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Decrement),
                Z80CompilationFlags.Definition(Z80BusCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Add),
                Z80CompilationFlags.Definition(Z80BusCompilationConstants.FirstFlagsReadHelper, Z80FlagsTable.Subtract)
            ]);
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void RetireService(Dynarec.NativeContext* context)
        {
            try { Owner(context).Retire(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Retire(Dynarec.NativeContext* context)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu.RetireInstruction();
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void FetchService(Dynarec.NativeContext* context, uint ed, uint cb, uint index)
        {
            try { Owner(context).Fetch(context, ed, cb, index); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Fetch(Dynarec.NativeContext* context, uint ed, uint cb, uint index)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu.BeginFetch(ed != 0, cb != 0, index != 0);
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void CycleService(Dynarec.NativeContext* context, uint kind, uint address, uint refresh, uint value, uint hold)
        {
            try { Owner(context).Cycle(context, kind, address, refresh, value, hold); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Cycle(Dynarec.NativeContext* context, uint kind, uint address, uint refresh, uint value, uint hold)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu._bus.BeginCycle((Z80BusCycle)kind, unchecked((ushort)address), unchecked((ushort)refresh), unchecked((byte)value), hold != 0);
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void InternalService(Dynarec.NativeContext* context, uint clocks, uint flow)
        {
            try { Owner(context).Internal(context, clocks, flow); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Internal(Dynarec.NativeContext* context, uint clocks, uint flow)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu.BeginInternal(checked((int)clocks), (CpuZ80Flow)flow);
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void InterruptControlService(Dynarec.NativeContext* context, uint action, uint value)
        {
            try { Owner(context).InterruptControl(context, action, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void InterruptControl(Dynarec.NativeContext* context, uint action, uint value)
        {
            _cpu.ImportBusJit();
            try
            {
                switch ((Z80BusCompilationConstants.InterruptAction)action)
                {
                    case Z80BusCompilationConstants.InterruptAction.Disable: _cpu._interrupts.DisableInterrupts(); break;
                    case Z80BusCompilationConstants.InterruptAction.Enable: _cpu._interrupts.EnableInterrupts(); break;
                    case Z80BusCompilationConstants.InterruptAction.SetMode: _cpu._interrupts.SetMode((Z80InterruptMode)value); break;
                    case Z80BusCompilationConstants.InterruptAction.ReturnNmi: _cpu._interrupts.ReturnFromNonMaskableInterrupt(); break;
                    default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
                }
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ControlService(Dynarec.NativeContext* context, uint action, uint value)
        {
            try { Owner(context).Control(context, action, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Control(Dynarec.NativeContext* context, uint action, uint value)
        {
            _cpu.ImportBusJit();
            try
            {
                switch ((Z80BusCompilationConstants.ControlAction)action)
                {
                    case Z80BusCompilationConstants.ControlAction.Halted: _cpu._control.Halted = value != 0; break;
                    case Z80BusCompilationConstants.ControlAction.InterruptSequence: _cpu._control.InterruptSequence = value != 0; break;
                    default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
                }
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ReleaseWriteService(Dynarec.NativeContext* context)
        {
            try { Owner(context).ReleaseWrite(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void ReleaseWrite(Dynarec.NativeContext* context)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu._bus.ReleaseWriteData();
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void BoundaryService(Dynarec.NativeContext* context)
        {
            try { Owner(context).Boundary(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Boundary(Dynarec.NativeContext* context)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu.ContinueAtInstructionBoundary();
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void UnsupportedService(Dynarec.NativeContext* context, uint opcode)
        {
            try { Owner(context).Unsupported(context, opcode); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Unsupported(Dynarec.NativeContext* context, uint opcode)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu.Unsupported(unchecked((byte)opcode));
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void FinishService(Dynarec.NativeContext* context)
        {
            try { Owner(context).Finish(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Finish(Dynarec.NativeContext* context)
        {
            _cpu.ImportBusJit();
            try
            {
                _cpu._busJitPoint = Z80BusCompilationConstants.Point.Complete;
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void SynchronizeService(Dynarec.NativeContext* context)
        {
            try { Owner(context).Synchronize(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Synchronize(Dynarec.NativeContext* context)
        {
            _cpu.ImportBusJit();
            try
            {
                
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ConditionalInternalService(Dynarec.NativeContext* context, uint condition, uint clocks, uint flow)
        {
            try { Owner(context).ConditionalInternal(context, condition, clocks, flow); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void ConditionalInternal(Dynarec.NativeContext* context, uint condition, uint clocks, uint flow)
        {
            _cpu.ImportBusJit();
            try
            {
                if (condition != 0) _cpu.BeginInternal(checked((int)clocks), (CpuZ80Flow)flow);
                else _cpu.RetireInstruction();
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ConditionalReadService(Dynarec.NativeContext* context, uint condition, uint address, uint flow)
        {
            try { Owner(context).ConditionalRead(context, condition, address, flow); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void ConditionalRead(Dynarec.NativeContext* context, uint condition, uint address, uint flow)
        {
            _cpu.ImportBusJit();
            try
            {
                if (condition != 0) _cpu.ReadMemory(unchecked((ushort)address), (CpuZ80Flow)flow);
                else _cpu.RetireInstruction();
            }
            finally { context->Location = _cpu.ExportBusJit(); }
        }
    }
}
