using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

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
        private JitApi.CallbackEffect AdvanceNormalMultiply(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (arguments.Length != 1)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            uint multiplier = (uint)arguments[0].Low;
            int bits = Arm26Constants.WordBits - System.Numerics.BitOperations.LeadingZeroCount(multiplier);
            int iterations = Math.Min(Arm26Constants.MaximumMultiplyCycles,
                Math.Max(1, (bits + Arm26Constants.MultiplyBitsPerCycle) / Arm26Constants.MultiplyBitsPerCycle));
            long before = _cpu.Cycles;
            _cpu.AdvancePortableMultiply(iterations);
            _cpu.ExportPortableControl();
            return new(JitApi.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private JitApi.CallbackEffect AdvanceInternalCycle(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (!arguments.IsEmpty)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.InternalCycle();
            _cpu.ExportPortableControl();
            return new(JitApi.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private JitApi.CallbackEffect MultiplyCycles(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (arguments.Length != 1 || arguments[0].Low is 0 or > Arm26Constants.MaximumMultiplyCycles)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.AdvancePortableMultiply((int)arguments[0].Low);
            _cpu.ExportPortableControl();
            return new(JitApi.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private JitApi.CallbackEffect ReadUserRegister(ReadOnlySpan<JitApi.Slot> arguments, out JitApi.Slot result)
        {
            if (arguments.Length != 1 || arguments[0].Low >= Arm26Constants.RegisterCount)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            result = new JitApi.Slot { Low = _cpu.UserRegister((int)arguments[0].Low) };
            return new(JitApi.CallbackResult.Completed);
        }

        private JitApi.CallbackEffect WriteUserRegister(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (arguments.Length != 2 || arguments[0].Low >= Arm26Constants.ProgramCounter)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            _cpu.SetUserRegister((int)arguments[0].Low, (uint)arguments[1].Low);
            return new(JitApi.CallbackResult.Completed);
        }
    }
}
