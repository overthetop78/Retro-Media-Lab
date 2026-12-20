using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private void PublishProgramCounter(uint target, uint flags)
        {
            _cpu.SetProgramCounter(target, flags != 0);
            _cpu.ExportPortableControl();
        }

        private void PublishStatus(uint status, uint deferBankReads)
        {
            _cpu.SetStatus(status, deferBankReads: deferBankReads != 0);
            _cpu.ExportPortableControl();
        }

        private void TakeSoftwareInterrupt()
        {
            _cpu.EnterException(Arm26Constants.SoftwareInterruptVector, Arm26Mode.Supervisor,
                _cpu.InstructionAddress + Arm26Constants.ExceptionReturnOffset);
            _cpu.ExportPortableControl();
        }
    }
}
