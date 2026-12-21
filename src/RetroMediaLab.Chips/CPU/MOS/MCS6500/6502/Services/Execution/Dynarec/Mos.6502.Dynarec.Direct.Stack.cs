using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using BusPhase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint CommitStackService(Dynarec.NativeContext* context,
            uint address, uint value, uint nextStack, uint low, uint call)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner._cpu._branchIrqSample = owner._cpu._branchNmiSample = null;
                    for (int cycle = 0; cycle < 2; cycle++)
                    {
                        owner._cpu.SetNmosSync(cycle == 0);
                        owner._cpu.Tick();
                        owner._cpu.bus.CompleteDirectReadCycle();
                    }
                    if (call != 0)
                    {
                        if ((owner.ReadBusCycle(checked((ushort)address), false, false)
                            & Cpu6502CompilationConstants.ReadSuccess) == 0)
                            throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                        owner._cpu._nmosPhase = BusPhase.PushHigh;
                        owner._cpu.FinishPortableClock();
                        if ((owner.WriteBusCycle(checked((ushort)address), (byte)(value >> Cpu6502Constants.HighByteShift))
                            & Cpu6502CompilationConstants.ReadSuccess) == 0)
                            throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                        owner._cpu._s = unchecked((byte)(nextStack + 1));
                        owner._cpu._nmosPhase = BusPhase.PushLow;
                        owner._cpu.FinishPortableClock();
                        if ((owner.WriteBusCycle((ushort)(Cpu6502Constants.StackBase | owner._cpu._s), (byte)value)
                            & Cpu6502CompilationConstants.ReadSuccess) == 0)
                            throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                        owner._cpu._s = checked((byte)nextStack);
                        owner._cpu._nmosPhase = BusPhase.OperandHigh;
                        owner._cpu.FinishPortableClock();
                        uint high = owner.ReadBusCycle(checked((ushort)value), false, false);
                        if ((high & Cpu6502CompilationConstants.ReadSuccess) == 0)
                            throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                        owner._cpu._nmosBase = (ushort)(low | ((uint)(byte)high << Cpu6502Constants.HighByteShift));
                        owner._cpu._pc = owner._cpu._nmosBase;
                    }
                    else
                    {
                        if ((owner.WriteBusCycle(checked((ushort)address), checked((byte)value))
                            & Cpu6502CompilationConstants.ReadSuccess) == 0)
                            throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                        owner._cpu._s = checked((byte)nextStack);
                    }
                    owner._cpu.CompleteNmosInstruction();
                    owner._cpu.FinishPortableClock();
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
