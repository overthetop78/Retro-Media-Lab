using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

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
            bus.MultiplyCycles((InstructionAddress + C.StoredPcOffset) & C.AddressMask, iterations);
            _nextFetchSequential = false;
        }
    }

    private sealed unsafe partial class PortableFrontend
    {
        private J.CallbackEffect AdvanceNormalMultiply(ReadOnlySpan<J.Slot> arguments)
        {
            if (arguments.Length != 1)
                throw new InvalidOperationException(N.StateInvariant);
            uint multiplier = (uint)arguments[0].Low;
            int bits = C.WordBits - System.Numerics.BitOperations.LeadingZeroCount(multiplier);
            int iterations = Math.Min(C.MaximumMultiplyCycles,
                Math.Max(1, (bits + C.MultiplyBitsPerCycle) / C.MultiplyBitsPerCycle));
            long before = _cpu.Cycles;
            _cpu.AdvancePortableMultiply(iterations);
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private J.CallbackEffect AdvanceInternalCycle(ReadOnlySpan<J.Slot> arguments)
        {
            if (!arguments.IsEmpty)
                throw new InvalidOperationException(N.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.InternalCycle();
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private J.CallbackEffect MultiplyCycles(ReadOnlySpan<J.Slot> arguments)
        {
            if (arguments.Length != 1 || arguments[0].Low is 0 or > C.MaximumMultiplyCycles)
                throw new InvalidOperationException(N.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.AdvancePortableMultiply((int)arguments[0].Low);
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private J.CallbackEffect ReadUserRegister(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            if (arguments.Length != 1 || arguments[0].Low >= C.RegisterCount)
                throw new InvalidOperationException(N.StateInvariant);
            result = new J.Slot { Low = _cpu.UserRegister((int)arguments[0].Low) };
            return new(J.CallbackResult.Completed);
        }

        private J.CallbackEffect WriteUserRegister(ReadOnlySpan<J.Slot> arguments)
        {
            if (arguments.Length != 2 || arguments[0].Low >= C.ProgramCounter)
                throw new InvalidOperationException(N.StateInvariant);
            _cpu.SetUserRegister((int)arguments[0].Low, (uint)arguments[1].Low);
            return new(J.CallbackResult.Completed);
        }
    }
}
