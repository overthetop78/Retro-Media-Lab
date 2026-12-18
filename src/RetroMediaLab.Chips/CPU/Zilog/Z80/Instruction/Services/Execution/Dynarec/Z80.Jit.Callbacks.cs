using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private uint PrepareInstruction()
        {
            if (_cpu._state.cycles >= _cpu._portableTarget) return N.BoundaryConsumed;
            if (_cpu._state.irq_state != 0 && _cpu.IFF1 != 0 && _cpu._state.after_ei == 0)
            {
                _cpu.TakeInterrupt();
                if (_cpu._state.cycles >= _cpu._portableTarget) return N.BoundaryConsumed;
            }
            return N.BoundaryReady;
        }

        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            uint before = _cpu.Cycles;
            bool refresh = false;
            bool guestBus = helper is N.InputHelper or N.OutputHelper;
            long timingStart = guestBus ? _cpu.BeginPortableBus() : 0;
            try
            {
                switch (helper)
                {
                    case N.BeforeHelper: result.Low = PrepareInstruction(); break;
                    case N.InputHelper: result.Low = unchecked((uint)_cpu.IN(unchecked((int)arguments[0].Low))); break;
                    case N.OutputHelper:
                        _cpu.OUT(unchecked((int)arguments[0].Low), unchecked((int)arguments[1].Low));
                        break;
                    case N.ChargeHelper:
                        if (arguments[2].Low != 0)
                        {
                            int[] cycles = checked((int)arguments[0].Low) switch
                            {
                                0 => _cpu.cc_op,
                                1 => _cpu.cc_cb,
                                2 => _cpu.cc_ed,
                                3 => _cpu.cc_xy,
                                4 => _cpu.cc_xycb,
                                N.ExtraTable => _cpu.cc_ex,
                                _ => throw new InvalidOperationException(N.StateError)
                            };
                            int opcode = checked((int)arguments[1].Low);
                            _cpu.USE_CYCLES(cycles[opcode]);
                        }
                        break;
                    case N.FinishHelper: _cpu.AbandonPortable(); break;
                    case N.SynchronizeHelper: break;
                    default: throw new InvalidOperationException(N.StateError);
                }
                refresh = helper is N.BeforeHelper or N.InputHelper or N.OutputHelper;
                return new(J.CallbackResult.Completed, unchecked(_cpu.Cycles - before), 0, true);
            }
            finally
            {
                try
                {
                    _cpu.ExportPortable();
                    if (refresh) RefreshWindows();
                }
                finally
                {
                    if (guestBus) _cpu.EndPortableBus(timingStart);
                }
            }
        }
    }
}
