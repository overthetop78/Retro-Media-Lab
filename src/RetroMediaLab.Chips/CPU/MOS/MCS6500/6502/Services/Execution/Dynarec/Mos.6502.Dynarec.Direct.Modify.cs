using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using BusPhase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint CommitModifyService(Dynarec.NativeContext* context, uint address,
            uint original, uint modified, uint cycles, uint middleFlags, uint finalFlags)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                if (owner._cpu.cmos || cycles < Cpu6502CompilationConstants.ZeroPageModifyCycles
                    || cycles > Cpu6502CompilationConstants.AbsoluteIndexedModifyCycles)
                    throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner._cpu._branchIrqSample = owner._cpu._branchNmiSample = null;
                    for (uint cycle = 0; cycle < cycles - 2; cycle++)
                    {
                        owner._cpu.SetNmosSync(cycle == 0);
                        owner._cpu.Tick();
                        owner._cpu.bus.CompleteDirectReadCycle();
                    }
                    if ((owner.WriteBusCycle(checked((ushort)address), checked((byte)original))
                        & Cpu6502CompilationConstants.ReadSuccess) == 0)
                        throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                    owner._cpu.FinishPortableClock();
                    owner._cpu._p = checked((byte)middleFlags);
                    owner._cpu._nmosData = checked((byte)modified);
                    owner._cpu._nmosPhase = BusPhase.RmwResult;
                    if ((owner.WriteBusCycle(checked((ushort)address), checked((byte)modified))
                        & Cpu6502CompilationConstants.ReadSuccess) == 0)
                        throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                    owner._cpu.FinishPortableClock();
                    owner._cpu._p = checked((byte)finalFlags);
                    owner._cpu.CompleteNmosInstruction();
#if RML_DYNAREC_DIAGNOSTICS
                    owner._diagnosticNativeInstructions++;
#endif
                    uint status = 0;
                    if (owner._canContinue?.Invoke() != true) status |= Cpu6502CompilationConstants.ReadBudgetReached;
                    if (owner._cpu._irqPending || owner._cpu._nmiAccepted)
                        status |= Cpu6502CompilationConstants.ReadInterruptPending;
                    else if (!owner._cpu.CanDeferReadCycles)
                        status |= Cpu6502CompilationConstants.ReadCapabilityChanged;
                    return status;
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
    }
}
