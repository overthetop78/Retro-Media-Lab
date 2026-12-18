using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed unsafe partial class PortableFrontend
    {
        private uint PrepareInstruction()
        {
            if (_cpu.HoldResetAtBoundary() || _cpu.HoldAtInstructionBoundary())
                return N.BoundaryConsumed;
            _cpu._portable6809Start = _cpu._processorCycles;
            if (_cpu._freeRun)
                return N.BoundaryReady;
            if (_cpu._pendingPage == 0 && _cpu.ServiceInterrupt())
                return N.BoundaryConsumed;
            if (_cpu._sync || _cpu._cwai)
            {
                _cpu.GrantDma();
                _cpu.ClockBusCycle();
                return N.BoundaryConsumed;
            }
            _cpu._indexedCycles = 0;
            _cpu._portable6809Page = _cpu._pendingPage;
            _cpu._portable6809Prefixes = 0;
            _cpu._portable6809Stage = N.Stage.FetchOpcode;
            return N.BoundaryReady;
        }

        public J.CallbackEffect InvokeHelper(
            int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            long before = _cpu.Cycles;
            bool transfer = false;
            try
            {
                switch (helper)
                {
                    case N.BeforeHelper:
                        result.Low = PrepareInstruction();
                        break;
                    case N.ReadHelper:
                        result.Low = _cpu.Read((ushort)arguments[0].Low);
                        transfer = true;
                        break;
                    case N.WriteHelper:
                        _cpu.Write((ushort)arguments[0].Low, (byte)arguments[1].Low);
                        transfer = true;
                        break;
                    case N.IdleHelper:
                        _cpu.Idle(checked((int)arguments[0].Low));
                        break;
                    case N.PadHelper:
                        _cpu.Pad(_cpu._portable6809Start,
                            checked((int)arguments[0].Low + _cpu._indexedCycles
                                + _cpu._portable6809Prefixes
                                - (_cpu._portable6809Page == 0 ? 0 : 1)));
                        break;
                    case N.BusStatusHelper:
                        _cpu.SetBusStatus(arguments[0].Low != 0, arguments[1].Low != 0);
                        break;
                    case N.SynchronizeHelper:
                        break;
                    case N.FinishHelper:
                        _cpu.AbandonPortable6809Continuation();
                        break;
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
                uint elapsed = checked((uint)(_cpu.Cycles - before));
                uint advancedBase = transfer && elapsed != 0 ? 1u : 0u;
                return new(J.CallbackResult.Completed, elapsed - advancedBase, advancedBase, true);
            }
            finally
            {
                // RESET peut interrompre ProcessorCycle avant ou après le cycle.
                // Les registres déjà publiés et les broches ne sont pas annulés.
                _cpu.ExportPortable6809();
            }
        }
    }
}
