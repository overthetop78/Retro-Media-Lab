using RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Enums;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed unsafe partial class BusPortableFrontend
    {
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            try
            {
                switch ((N.Helper)helper)
                {
                    case N.Helper.Retire: _cpu.RetireInstruction(); break;
                    case N.Helper.Fetch:
                        _cpu.BeginFetch(arguments[0].Low != 0, arguments[1].Low != 0, arguments[2].Low != 0);
                        break;
                    case N.Helper.Cycle:
                        _cpu._bus.BeginCycle((Z80BusCycle)arguments[0].Low,
                            unchecked((ushort)arguments[1].Low), unchecked((ushort)arguments[2].Low),
                            unchecked((byte)arguments[3].Low), arguments[4].Low != 0);
                        break;
                    case N.Helper.Internal:
                        _cpu.BeginInternal(checked((int)arguments[0].Low), (CpuZ80Flow)arguments[1].Low);
                        break;
                    case N.Helper.InterruptControl:
                        switch ((N.InterruptAction)arguments[0].Low)
                        {
                            case N.InterruptAction.Disable: _cpu._interrupts.DisableInterrupts(); break;
                            case N.InterruptAction.Enable: _cpu._interrupts.EnableInterrupts(); break;
                            case N.InterruptAction.SetMode:
                                _cpu._interrupts.SetMode((Z80InterruptMode)arguments[1].Low); break;
                            case N.InterruptAction.ReturnNmi:
                                _cpu._interrupts.ReturnFromNonMaskableInterrupt(); break;
                            default: throw new InvalidOperationException(N.StateError);
                        }
                        break;
                    case N.Helper.Control:
                        switch ((N.ControlAction)arguments[0].Low)
                        {
                            case N.ControlAction.Halted: _cpu._control.Halted = arguments[1].Low != 0; break;
                            case N.ControlAction.InterruptSequence:
                                _cpu._control.InterruptSequence = arguments[1].Low != 0; break;
                            default: throw new InvalidOperationException(N.StateError);
                        }
                        break;
                    case N.Helper.ReleaseWrite: _cpu._bus.ReleaseWriteData(); break;
                    case N.Helper.Boundary: _cpu.ContinueAtInstructionBoundary(); break;
                    case N.Helper.Unsupported: _cpu.Unsupported(unchecked((byte)arguments[0].Low)); break;
                    case N.Helper.Finish: _cpu._busJitPoint = N.Point.Complete; break;
                    case N.Helper.Synchronize: break;
                    case N.Helper.ConditionalInternal:
                        if (arguments[0].Low != 0)
                            _cpu.BeginInternal(checked((int)arguments[1].Low), (CpuZ80Flow)arguments[2].Low);
                        else _cpu.RetireInstruction();
                        break;
                    case N.Helper.ConditionalRead:
                        if (arguments[0].Low != 0)
                            _cpu.ReadMemory(unchecked((ushort)arguments[1].Low), (CpuZ80Flow)arguments[2].Low);
                        else _cpu.RetireInstruction();
                        break;
                    default: throw new InvalidOperationException(N.StateError);
                }
                return new(J.CallbackResult.Completed, 0, 0, true);
            }
            finally { _cpu.ExportBusJit(); }
        }
    }
}
