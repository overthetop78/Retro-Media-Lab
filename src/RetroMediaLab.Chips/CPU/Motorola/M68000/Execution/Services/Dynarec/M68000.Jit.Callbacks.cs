using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        public J.StepResult HandleFault()
        {
            switch ((N.Fault)_cpu.JitScratch(N.Temporary.Fault))
            {
                case N.Fault.Privilege: _cpu.m68ki_exception_privilege_violation(); break;
                case N.Fault.DivideZero:
                    _cpu.FLAG_C = _cpu.CFLAG_CLEAR;
                    _cpu.m68ki_exception_trap(_cpu.EXCEPTION_ZERO_DIVIDE);
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
            _cpu.JitScratch(N.Temporary.Point) = (uint)N.Point.Complete;
            _cpu.GetJitKey();
            return new(0, J.Exit.Stopped, true);
        }

        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            if ((N.Helper)helper is N.Helper.Immediate16 or N.Helper.Immediate32 or
                N.Helper.Read8 or N.Helper.Read16 or N.Helper.Read32 or N.Helper.Write8 or
                N.Helper.Write16 or N.Helper.Write32 or N.Helper.ReadPcRelative8 or
                N.Helper.ReadPcRelative16 or N.Helper.ReadPcRelative32 or N.Helper.TasWrite or
                N.Helper.ConditionalWrite8 or N.Helper.ConditionalImmediate16)
                _cpu.NativeBusAccessCount++;
            else _cpu.NativeControlCallCount++;
            try
            {
                switch ((N.Helper)helper)
                {
                    case N.Helper.Immediate16: result.Low = _cpu.m68ki_read_imm_16(); break;
                    case N.Helper.Immediate32: result.Low = _cpu.m68ki_read_imm_32(); break;
                    case N.Helper.Read8:
                        result.Low = _cpu.m68ki_read_8(unchecked((uint)arguments[0].Low)); break;
                    case N.Helper.Read16:
                        result.Low = _cpu.m68ki_read_16(unchecked((uint)arguments[0].Low)); break;
                    case N.Helper.Read32:
                        result.Low = _cpu.m68ki_read_32(unchecked((uint)arguments[0].Low)); break;
                    case N.Helper.Write8:
                        _cpu.m68ki_write_8(unchecked((uint)arguments[0].Low), unchecked((uint)arguments[1].Low)); break;
                    case N.Helper.Write16:
                        _cpu.m68ki_write_16(unchecked((uint)arguments[0].Low), unchecked((uint)arguments[1].Low)); break;
                    case N.Helper.Write32:
                        _cpu.m68ki_write_32(unchecked((uint)arguments[0].Low), unchecked((uint)arguments[1].Low)); break;
                    case N.Helper.ReadPcRelative8:
                        result.Low = _cpu.m68ki_read_pcrel_8(unchecked((uint)arguments[0].Low)); break;
                    case N.Helper.ReadPcRelative16:
                        result.Low = _cpu.m68ki_read_pcrel_16(unchecked((uint)arguments[0].Low)); break;
                    case N.Helper.ReadPcRelative32:
                        result.Low = _cpu.m68ki_read_pcrel_32(unchecked((uint)arguments[0].Low)); break;
                    case N.Helper.ChargeClocks:
                        _cpu.USE_CYCLES(unchecked((long)(int)arguments[0].Low * _cpu.MUL));
                        break;
                    case N.Helper.SkipRefresh: _cpu.SKIP_BUS_REFRESH(); break;
                    case N.Helper.TasWrite:
                        if (_cpu.m68ki_tas_callback() != 0)
                            _cpu.m68ki_write_8(unchecked((uint)arguments[0].Low), unchecked((uint)arguments[1].Low));
                        break;
                    case N.Helper.SupervisorAndCheck:
                        _cpu.m68ki_set_s_flag(unchecked((uint)arguments[0].Low));
                        _cpu.m68ki_check_interrupts();
                        break;
                    case N.Helper.ReadUserStack: result.Low = _cpu.REG_USP; break;
                    case N.Helper.WriteUserStack: _cpu.REG_USP = unchecked((uint)arguments[0].Low); break;
                    case N.Helper.ResetTiming:
                        _cpu.USE_CYCLES(_cpu.CYC_RESET);
                        unchecked { _cpu._state.refresh_cycles += _cpu.Configuration.ResetRefreshAdvance; }
                        break;
                    case N.Helper.FinishStop:
                        if (_cpu.CPU_STOPPED != 0)
                            _cpu.SET_CYCLES(unchecked(_cpu._state.cycle_end - (uint)(4 * _cpu.MUL)));
                        break;
                    case N.Helper.FinishRte:
                        if (_cpu._addressErrors) _cpu.CPU_INSTR_MODE = _cpu.INSTRUCTION_YES;
                        _cpu.CPU_RUN_MODE = _cpu.RUN_MODE_NORMAL;
                        break;
                    case N.Helper.Exception:
                        switch ((N.ExceptionAction)arguments[0].Low)
                        {
                            case N.ExceptionAction.Trap: _cpu.m68ki_exception_trap(unchecked((uint)arguments[1].Low)); break;
                            case N.ExceptionAction.TrapN: _cpu.m68ki_exception_trapN(unchecked((uint)arguments[1].Low)); break;
                            case N.ExceptionAction.Illegal: _cpu.m68ki_exception_illegal(); break;
                            case N.ExceptionAction.LineA: _cpu.m68ki_exception_1010(); break;
                            case N.ExceptionAction.LineF: _cpu.m68ki_exception_1111(); break;
                            default: throw new InvalidOperationException(N.StateError);
                        }
                        break;
                    case N.Helper.ConditionalTrap:
                        if (arguments[0].Low != 0) _cpu.m68ki_exception_trap(unchecked((uint)arguments[1].Low));
                        else _cpu.USE_CYCLES(unchecked((long)(int)arguments[2].Low * _cpu.MUL));
                        break;
                    case N.Helper.ConditionalImmediate16:
                        if (arguments[0].Low != 0) result.Low = _cpu.m68ki_read_imm_16();
                        break;
                    case N.Helper.MuluTiming: _cpu.UseMuluCycles(unchecked((ushort)arguments[0].Low)); break;
                    case N.Helper.MulsTiming: _cpu.UseMulsCycles(unchecked((short)arguments[0].Low)); break;
                    case N.Helper.DivuTiming:
                        if (arguments[0].Low != 0)
                            _cpu.UseDivuCycles(unchecked((uint)arguments[1].Low), unchecked((uint)arguments[2].Low));
                        else _cpu.USE_CYCLES(unchecked(10L * _cpu.MUL));
                        break;
                    case N.Helper.DivsTiming:
                        _cpu.UseDivsCycles(unchecked((int)arguments[0].Low), unchecked((short)arguments[1].Low));
                        break;
                    case N.Helper.ConditionalWrite8:
                        if (arguments[0].Low != 0)
                            _cpu.m68ki_write_8(unchecked((uint)arguments[1].Low), unchecked((uint)arguments[2].Low));
                        break;
                    case N.Helper.Finish:
                        _cpu.JitScratch(N.Temporary.Point) = (uint)N.Point.Complete;
                        break;
                    case N.Helper.Synchronize: break;
                    default: throw new InvalidOperationException(N.StateError);
                }
                return new(J.CallbackResult.Completed, 0, 0, true);
            }
            finally
            {
                try { RefreshWindows(); }
                finally { _cpu.GetJitKey(); }
            }
        }
    }
}
