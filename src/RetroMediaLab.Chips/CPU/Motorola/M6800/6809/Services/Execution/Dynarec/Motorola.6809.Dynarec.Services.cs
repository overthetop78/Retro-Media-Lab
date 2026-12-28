using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.ExceptionServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;
public sealed partial class Cpu6809
{
    private sealed unsafe partial class PortableFrontend
    {
        private ExceptionDispatchInfo? _resetFault;
        private uint PrepareInstruction()
        {
            if (_cpu.HoldResetAtBoundary() || _cpu.HoldAtInstructionBoundary())
                return Cpu6809NativeConstants.BoundaryConsumed;
            _cpu._portable6809Start = _cpu._processorCycles;
            if (_cpu._freeRun) return Cpu6809NativeConstants.BoundaryReady;
            if (_cpu._pendingPage == 0 && _cpu.ServiceInterrupt())
                return Cpu6809NativeConstants.BoundaryConsumed;
            if (_cpu._sync || _cpu._cwai)
            {
                _cpu.GrantDma();
                _cpu.ClockBusCycle();
                return Cpu6809NativeConstants.BoundaryConsumed;
            }
            _cpu._indexedCycles = 0;
            _cpu._portable6809Page = _cpu._pendingPage;
            _cpu._portable6809Prefixes = 0;
            _cpu._portable6809Stage = Cpu6809NativeConstants.Stage.FetchOpcode;
            return Cpu6809NativeConstants.BoundaryReady;
        }
        private static PortableFrontend Owner(Dynarec.NativeContext* context)
            => context != null && context->ServiceOwner != 0 &&
                GCHandle.FromIntPtr(context->ServiceOwner).Target is PortableFrontend owner
                ? owner : throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
        private static void Failure(Dynarec.NativeContext* context, Exception error)
        {
            if (error is ResetAcceptedException)
            {
                Owner(context)._resetFault = ExceptionDispatchInfo.Capture(error);
                context->Reason = Dynarec.ExitReason.Service;
            }
            else Dynarec.ReportFault(context, error);
        }
        private static Dynarec.ServiceSet CreateServices()
        {
            var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            return new([
                new(Cpu6809NativeConstants.BeforeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&BeforeService,
                    Dynarec.DataType.I32, [], effects, true),
                new(Cpu6809NativeConstants.ReadHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu6809NativeConstants.WriteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu6809NativeConstants.IdleHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&IdleService,
                    null, [Dynarec.DataType.I32], effects, true),
                new(Cpu6809NativeConstants.PadHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&PadService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu6809NativeConstants.BusStatusHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&BusStatusService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu6809NativeConstants.SynchronizeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SynchronizeService,
                    null, [], effects, true),
                new(Cpu6809NativeConstants.FinishHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&FinishService,
                    null, [], effects, true)
            ]);
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint BeforeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try { return owner.PrepareInstruction(); }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadService(Dynarec.NativeContext* context, uint address)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try { return owner._cpu.Read((ushort)address); }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteService(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try { owner._cpu.Write((ushort)address, (byte)value); }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void IdleService(Dynarec.NativeContext* context, uint cycles)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try { owner._cpu.Idle(checked((int)cycles)); }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint PadService(Dynarec.NativeContext* context, uint cycles)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try
                {
                    Cpu6809 cpu = owner._cpu;
                    cpu.Pad(cpu._portable6809Start,
                        checked((int)cycles + cpu._indexedCycles + cpu._portable6809Prefixes
                        - (cpu._portable6809Page == 0 ? 0 : 1)));
                    cpu._portable6809ReplayPost = false;
                    cpu.AbandonPortable6809Continuation();
                    return owner._canContinue?.Invoke() == true
                        ? Cpu6809NativeConstants.BoundaryReady : Cpu6809NativeConstants.BoundaryConsumed;
                }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void BusStatusService(Dynarec.NativeContext* context, uint first, uint second)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try { owner._cpu.SetBusStatus(first != 0, second != 0); }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void SynchronizeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try {  }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void FinishService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6809();
                try { owner._cpu.AbandonPortable6809Continuation(); }
                finally { context->Location = owner._cpu.ExportPortable6809(); }
            }
            catch (Exception error) { Failure(context, error); }
        }
    }
}
