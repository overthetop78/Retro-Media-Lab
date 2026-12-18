using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private J.CallbackEffect PublishProgramCounter(ReadOnlySpan<J.Slot> arguments)
        {
            if (arguments.Length != 2)
                throw new InvalidOperationException(N.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.SetProgramCounter((uint)arguments[0].Low, arguments[1].Low != 0);
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private J.CallbackEffect PublishStatus(ReadOnlySpan<J.Slot> arguments)
        {
            if (arguments.Length != 2)
                throw new InvalidOperationException(N.StateInvariant);
            _cpu.SetStatus((uint)arguments[0].Low, deferBankReads: arguments[1].Low != 0);
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed);
        }

        private J.CallbackEffect TakeSoftwareInterrupt(ReadOnlySpan<J.Slot> arguments)
        {
            if (!arguments.IsEmpty)
                throw new InvalidOperationException(N.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.EnterException(C.SoftwareInterruptVector, Arm26Mode.Supervisor,
                _cpu.InstructionAddress + C.ExceptionReturnOffset);
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }
    }
}
