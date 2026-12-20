using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void AdvancePortableMultiply(int iterations)
    {
        if (model == Arm26Model.Arm3)
        {
            for (int cycle = 0; cycle < iterations; cycle++)
                InternalCycle();
        }
        else
        {
            Cycles += iterations;
            bus.MultiplyCycles((InstructionAddress + Arm26Constants.StoredPcOffset) & Arm26Constants.AddressMask, iterations);
            _nextFetchSequential = false;
        }
    }

    private sealed unsafe partial class PortableFrontend
    {
        private void AdvanceNormalMultiply(uint multiplier)
        {
            int bits = Arm26Constants.WordBits - System.Numerics.BitOperations.LeadingZeroCount(multiplier);
            int iterations = Math.Min(Arm26Constants.MaximumMultiplyCycles,
                Math.Max(1, (bits + Arm26Constants.MultiplyBitsPerCycle) / Arm26Constants.MultiplyBitsPerCycle));
            _cpu.AdvancePortableMultiply(iterations);
            _cpu.ExportPortableControl();
        }

        private void AdvanceInternalCycle()
        {
            _cpu.InternalCycle();
            _cpu.ExportPortableControl();
        }

        private void MultiplyCycles(uint iterations)
        {
            if (iterations is 0 or > Arm26Constants.MaximumMultiplyCycles)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            _cpu.AdvancePortableMultiply((int)iterations);
            _cpu.ExportPortableControl();
        }

        private uint ReadUserRegister(uint register)
        {
            if (register >= Arm26Constants.RegisterCount)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            return _cpu.UserRegister((int)register);
        }

        private void WriteUserRegister(uint register, uint value)
        {
            if (register >= Arm26Constants.ProgramCounter)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            _cpu.SetUserRegister((int)register, value);
        }
    }
}
