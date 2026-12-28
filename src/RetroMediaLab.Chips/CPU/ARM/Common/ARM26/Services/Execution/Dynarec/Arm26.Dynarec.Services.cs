using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;
public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static PortableFrontend Owner(Dynarec.NativeContext* context)
        {
            if (context == null || context->ServiceOwner == 0 ||
                GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend frontend)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            frontend._cpu.ImportPortableStatus();
            return frontend;
        }
        private static Dynarec.ServiceSet CreateServices()
        {
            var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            return new([
                new(Arm26CompilationConstants.BeginHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&BeginInstructionService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.MergeCycleHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&MergeCycleService,
                    null, [], hardware, true),
                new(Arm26CompilationConstants.ProgramCounterHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&PublishProgramCounterService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.StatusHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&PublishStatusService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.SoftwareInterruptHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&TakeSoftwareInterruptService,
                    null, [], hardware, true),
                new(Arm26CompilationConstants.ReadBusHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, ulong>)&ReadBusService,
                    Dynarec.DataType.I64, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.WriteBusHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, uint, uint>)&WriteBusService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.SwapBusHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, ulong>)&SwapBusService,
                    Dynarec.DataType.I64, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.MultiplyCyclesHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&MultiplyCyclesService,
                    null, [Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.ReadUserRegisterHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadUserRegisterService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.WriteUserRegisterHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteUserRegisterService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.InternalCycleHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&AdvanceInternalCycleService,
                    null, [], hardware, true),
                new(Arm26CompilationConstants.NormalMultiplyCyclesHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&AdvanceNormalMultiplyService,
                    null, [Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.ReadCacheHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadCacheService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
                new(Arm26CompilationConstants.WriteCacheHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteCacheService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            ]);
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint BeginInstructionService(Dynarec.NativeContext* context, uint address, uint instruction)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                uint result = frontend.BeginInstruction(address, instruction);
                if (result == Arm26CompilationConstants.BeginReady)
                {
                    // A successful fetch changes the PC and instruction address only.
                    // Flags remain in the shared register array; mode changes take the full export path.
                    frontend._cpu._registers[Arm26CompilationConstants.AddressWord] = frontend._cpu._address;
                    frontend._cpu._registers[Arm26CompilationConstants.InstructionAddressWord] = frontend._cpu.InstructionAddress;
                    context->Location = new(frontend._cpu._address, frontend._cpu.PortableModeKey, 0, 0);
                }
                else
                    context->Location = frontend._cpu.ExportPortableControl();
                return result;
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void MergeCycleService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.MergeCycle();
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void PublishProgramCounterService(Dynarec.NativeContext* context, uint target, uint flags)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.PublishProgramCounter(target, flags);
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void PublishStatusService(Dynarec.NativeContext* context, uint status, uint deferBankReads)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.PublishStatus(status, deferBankReads);
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void TakeSoftwareInterruptService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.TakeSoftwareInterrupt();
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static ulong ReadBusService(Dynarec.NativeContext* context, uint address, uint sequential, uint user, uint octet)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                ulong result = frontend.ReadBus(address, sequential, user, octet);
                context->Location = frontend._cpu.ExportPortableControl();
                return result;
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint WriteBusService(Dynarec.NativeContext* context, uint address, uint value, uint sequential, uint user, uint octet)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                uint result = frontend.WriteBus(address, value, sequential, user, octet);
                context->Location = frontend._cpu.ExportPortableControl();
                return result;
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static ulong SwapBusService(Dynarec.NativeContext* context, uint address, uint value, uint user, uint octet)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                ulong result = frontend.SwapBus(address, value, user, octet);
                context->Location = frontend._cpu.ExportPortableControl();
                return result;
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void MultiplyCyclesService(Dynarec.NativeContext* context, uint iterations)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.MultiplyCycles(iterations);
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadUserRegisterService(Dynarec.NativeContext* context, uint register)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                uint result = frontend.ReadUserRegister(register);
                context->Location = frontend._cpu.ExportPortableControl();
                return result;
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteUserRegisterService(Dynarec.NativeContext* context, uint register, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.WriteUserRegister(register, value);
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void AdvanceInternalCycleService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.AdvanceInternalCycle();
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void AdvanceNormalMultiplyService(Dynarec.NativeContext* context, uint multiplier)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.AdvanceNormalMultiply(multiplier);
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadCacheService(Dynarec.NativeContext* context, uint register)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                uint result = frontend.ReadCache(register);
                context->Location = frontend._cpu.ExportPortableControl();
                return result;
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteCacheService(Dynarec.NativeContext* context, uint register, uint value)
        {
            try
            {
                PortableFrontend frontend = Owner(context);
                frontend.WriteCache(register, value);
                context->Location = frontend._cpu.ExportPortableControl();

            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);

            }
        }

        private uint BeginInstruction(uint address, uint expectedInstruction)
        {
            if (_canContinue?.Invoke() != true || _invalidated)
            {
                return Arm26CompilationConstants.BeginBudget;
            }
            if (!_cpu._pipelineReady || _cpu._deferredOperandMode.HasValue || _cpu._address != address)
                return Arm26CompilationConstants.BeginBudget;
            if (_cpu._pipeline[0] != expectedInstruction)
            {
                // Leave before the fetch. The next dispatch resumes on this exact word.
                _changedWord = address;
                _invalidated = true;
                return Arm26CompilationConstants.BeginBudget;
            }
            // TryBeginInstruction échantillonne FIQ et IRQ et prend lui-même
            // l'exception ou l'abandon de prélecture avant de rendre la main.
            if (!_cpu.TryBeginInstruction(out uint instruction))
                return Arm26CompilationConstants.BeginException;
            if (instruction != expectedInstruction)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            _cpu.CompiledInstructions++;
            _cpu.NativeInstructions++;
            return Arm26CompilationConstants.BeginReady;
        }
        private void MergeCycle()
        {
            _cpu.MergeInternalCycle();
        }
    }
}
