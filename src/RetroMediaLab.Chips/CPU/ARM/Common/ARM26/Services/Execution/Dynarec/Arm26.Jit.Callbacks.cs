using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        public J.CallbackEffect InvokeHelper(
            int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            switch (helper)
            {
                case N.BeginHelper:
                    return BeginInstruction(arguments, out result);
                case N.MergeCycleHelper:
                    return MergeCycle(arguments);
                case N.ProgramCounterHelper:
                    return PublishProgramCounter(arguments);
                case N.StatusHelper:
                    return PublishStatus(arguments);
                case N.SoftwareInterruptHelper:
                    return TakeSoftwareInterrupt(arguments);
                case N.ReadBusHelper:
                    return ReadBus(arguments, out result);
                case N.WriteBusHelper:
                    return WriteBus(arguments, out result);
                case N.SwapBusHelper:
                    return SwapBus(arguments, out result);
                case N.MultiplyCyclesHelper:
                    return MultiplyCycles(arguments);
                case N.ReadUserRegisterHelper:
                    return ReadUserRegister(arguments, out result);
                case N.WriteUserRegisterHelper:
                    return WriteUserRegister(arguments);
                case N.InternalCycleHelper:
                    return AdvanceInternalCycle(arguments);
                case N.NormalMultiplyCyclesHelper:
                    return AdvanceNormalMultiply(arguments);
                case N.ReadCacheHelper:
                    return ReadCache(arguments, out result);
                case N.WriteCacheHelper:
                    return WriteCache(arguments);
                default:
                    throw new InvalidOperationException(N.StateInvariant);
            }
        }

        private J.CallbackEffect BeginInstruction(
            ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            if (arguments.Length != 2)
                throw new InvalidOperationException(N.StateInvariant);
            result = new J.Slot { Low = N.BeginInterpret };
            if (_canContinue?.Invoke() != true)
            {
                result.Low = N.BeginBudget;
                _cpu.ExportPortableControl();
                return new(J.CallbackResult.Completed);
            }
            if (!_cpu._pipelineReady || _cpu._deferredOperandMode.HasValue)
            {
                _cpu.ExportPortableControl();
                return new(J.CallbackResult.Completed);
            }
            if (_cpu._address != (uint)arguments[0].Low
                || _cpu._pipeline[0] != (uint)arguments[1].Low)
            {
                Invalidate();
                _cpu.ExportPortableControl();
                return new(J.CallbackResult.Completed);
            }
            if (_cpu.PortableInterruptPending)
            {
                result.Low = N.BeginInterrupt;
                _cpu.ExportPortableControl();
                return new(J.CallbackResult.Completed);
            }

            long before = _cpu.Cycles;
            bool ready = _cpu.TryBeginInstruction(out uint instruction);
            uint elapsed = checked((uint)(_cpu.Cycles - before));
            _cpu.ExportPortableControl();
            if (!ready)
                return new(J.CallbackResult.Completed, elapsed, 0, true);

            if (instruction != (uint)arguments[1].Low || elapsed == 0)
                throw new InvalidOperationException(N.StateInvariant);
            _cpu.CompiledInstructions++;
            _cpu.NativeInstructions++;
            result.Low = N.BeginReady;
            return new(J.CallbackResult.Completed, elapsed - 1, 1, true);
        }

        private J.CallbackEffect MergeCycle(ReadOnlySpan<J.Slot> arguments)
        {
            if (!arguments.IsEmpty)
                throw new InvalidOperationException(N.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.MergeInternalCycle();
            uint elapsed = checked((uint)(_cpu.Cycles - before));
            _cpu.ExportPortableControl();
            if (elapsed == 0)
                throw new InvalidOperationException(N.StateInvariant);
            return new(J.CallbackResult.Completed, elapsed - 1, 1, true);
        }
    }
}
