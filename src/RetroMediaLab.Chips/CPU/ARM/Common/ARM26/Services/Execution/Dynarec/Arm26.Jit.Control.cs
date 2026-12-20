using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private JitApi.CallbackEffect PublishProgramCounter(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (arguments.Length != 2)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.SetProgramCounter((uint)arguments[0].Low, arguments[1].Low != 0);
            _cpu.ExportPortableControl();
            return new(JitApi.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private JitApi.CallbackEffect PublishStatus(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (arguments.Length != 2)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            _cpu.SetStatus((uint)arguments[0].Low, deferBankReads: arguments[1].Low != 0);
            _cpu.ExportPortableControl();
            return new(JitApi.CallbackResult.Completed);
        }

        private JitApi.CallbackEffect TakeSoftwareInterrupt(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (!arguments.IsEmpty)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.EnterException(Arm26Constants.SoftwareInterruptVector, Arm26Mode.Supervisor,
                _cpu.InstructionAddress + Arm26Constants.ExceptionReturnOffset);
            _cpu.ExportPortableControl();
            return new(JitApi.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }
    }
}
