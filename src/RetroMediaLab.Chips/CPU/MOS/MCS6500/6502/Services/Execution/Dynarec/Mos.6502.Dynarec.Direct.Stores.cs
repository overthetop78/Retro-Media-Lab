using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint CommitStoreService(Dynarec.NativeContext* context, uint address, uint value, uint cycles)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                if (owner._cpu.cmos || cycles < Cpu6502CompilationConstants.ZeroPageStoreCycles
                    || cycles > Cpu6502CompilationConstants.IndirectStoreCycles)
                    throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                owner._cpu.ImportPortable6502();
                bool continuing = false;
                try
                {
                    owner._cpu._branchIrqSample = owner._cpu._branchNmiSample = null;
                    for (uint cycle = 0; cycle < cycles - 1; cycle++)
                    {
                        owner._cpu.SetNmosSync(cycle == 0);
                        owner._cpu.Tick();
                        owner._cpu.bus.CompleteDirectReadCycle();
                    }
                    if ((owner.WriteBusCycle(checked((ushort)address), checked((byte)value))
                        & Cpu6502CompilationConstants.ReadSuccess) == 0)
                        throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
                    owner._cpu.CompleteNmosInstruction();
                    owner._cpu.FinishPortableClock();
                    uint status = owner.DirectInstructionStatus();
                    continuing = status == 0;
                    return status;
                }
                finally
                {
                    if (continuing) owner.PublishDirectWrite();
                    else context->Location = owner._cpu.ExportPortable6502();
                }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
    }
}
